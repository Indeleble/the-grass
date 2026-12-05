using System;
using System.Buffers.Binary;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.CompilerServices;

namespace TheGrass.Simulation.Tests.Arquitectura;

// The hashes of a text that a member reference alone does not tell apart. "text".GetHashCode() compiles
// to a virtual call on System.Object, so the types on the evaluation stack have to be followed; and a
// reference to EqualityComparer`1 needs resolving to know that it closes over string.
internal static class StringHashCalls
{
    public const string StringHashCode = "System.String.GetHashCode";

    public const string TextEqualityHashCode = "System.Collections.Generic.EqualityComparer<System.String>.GetHashCode";

    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly MethodInfo TextEquality =
        typeof(EqualityComparer<string>).GetMethod(nameof(GetHashCode), [typeof(string)])!;

    public static IEnumerable<ForbiddenUse> Find(Assembly assembly) =>
        from type in assembly.GetTypes()
        from method in type.GetMembers(Declared).OfType<MethodBase>()
        from api in HashesAskedBy(method)
        select new ForbiddenUse(type.FullName!, method.Name, ForbiddenUseKind.Instruction, api);

    private static IEnumerable<string> HashesAskedBy(MethodBase method)
    {
        if (method.GetMethodBody() is not { } body)
        {
            yield break;
        }

        var code = new MethodIl(method, body);
        if (new ReceiverTracker(code).HashesAString())
        {
            yield return StringHashCode;
        }

        if (!IsHashCodeWrittenByTheCompiler(method) && AsksTheTextEqualityComparerForAHash(code))
        {
            yield return TextEqualityHashCode;
        }
    }

    // The GetHashCode that the compiler writes for a record hashes every string member this way. Only that
    // method is let through: lambdas and local functions carry the same attribute but are user code.
    private static bool IsHashCodeWrittenByTheCompiler(MethodBase method) =>
        method.Name == nameof(GetHashCode) && method.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false);

    // Calls and delegates alike: both name the method as their operand.
    private static bool AsksTheTextEqualityComparerForAHash(MethodIl code) => code.Instructions.Exists(instruction =>
        instruction.Code.OperandType == OperandType.InlineMethod
        && code.ResolveMethod(instruction).Equals(TextEquality));
}

// One method body, with its tokens resolved in the generic context of that method.
internal sealed class MethodIl(MethodBase method, MethodBody body)
{
    public MethodBase Method { get; } = method;

    public MethodBody Body { get; } = body;

    public List<Instruction> Instructions { get; } = IlReader.Read(body.GetILAsByteArray() ?? []);

    public MethodBase ResolveMethod(Instruction instruction) =>
        Method.Module.ResolveMethod(instruction.Argument, TypeArguments(), MethodArguments())!;

    public Type ResolveType(Instruction instruction) =>
        Method.Module.ResolveType(instruction.Argument, TypeArguments(), MethodArguments());

    public FieldInfo ResolveField(Instruction instruction) =>
        Method.Module.ResolveField(instruction.Argument, TypeArguments(), MethodArguments())!;

    private Type[]? TypeArguments() => Method.DeclaringType?.GetGenericArguments();

    private Type[]? MethodArguments() => Method.IsGenericMethod ? Method.GetGenericArguments() : null;
}

// Follows the static type of every stack slot through one method body. Unknown types are null.
file sealed class ReceiverTracker(MethodIl code)
{
    private static readonly MethodInfo ObjectHashCode = typeof(object).GetMethod(nameof(GetHashCode))!;

    private readonly MethodIl _code = code;

    // Stacks carried by the jumps (and exception handlers) that lead to an offset.
    private readonly Dictionary<int, List<Type?>> _incoming = [];
    private List<Type?> _stack = [];
    private bool _fallsThrough = true;

    public bool HashesAString()
    {
        if (!_code.Instructions.Exists(UsesObjectHashCode))
        {
            return false;
        }

        SeedExceptionHandlers();
        foreach (var instruction in _code.Instructions)
        {
            Arrive(instruction.Offset);
            if (UsesObjectHashCode(instruction) && _stack[^1] == typeof(string))
            {
                return true;
            }

            Execute(instruction);
        }

        return false;
    }

    private bool UsesObjectHashCode(Instruction instruction) =>
        (instruction.OpCode is ILOpCode.Call or ILOpCode.Callvirt or ILOpCode.Ldvirtftn)
        && _code.ResolveMethod(instruction).Equals(ObjectHashCode);

    private void SeedExceptionHandlers()
    {
        foreach (var clause in _code.Body.ExceptionHandlingClauses)
        {
            if (clause.Flags == ExceptionHandlingClauseOptions.Clause)
            {
                _incoming[clause.HandlerOffset] = [clause.CatchType];
            }
            else if (clause.Flags == ExceptionHandlingClauseOptions.Filter)
            {
                _incoming[clause.FilterOffset] = [typeof(object)];
                _incoming[clause.HandlerOffset] = [typeof(object)];
            }
        }
    }

    private void Arrive(int offset)
    {
        if (_incoming.TryGetValue(offset, out var incoming))
        {
            _stack = _fallsThrough ? Merge(_stack, incoming) : [.. incoming];
        }
        else if (!_fallsThrough)
        {
            _stack = [];
        }

        _fallsThrough = true;
    }

    private void Execute(Instruction instruction)
    {
        var popped = Pop(PopCount(instruction));
        _stack.AddRange(Pushed(instruction, popped));
        if (instruction.OpCode is ILOpCode.Leave or ILOpCode.Leave_s)
        {
            _stack.Clear();
        }

        foreach (var target in instruction.Targets)
        {
            _incoming[target] = _incoming.TryGetValue(target, out var known) ? Merge(known, _stack) : [.. _stack];
        }

        _fallsThrough = instruction.Code.FlowControl is not (FlowControl.Branch or FlowControl.Return or FlowControl.Throw);
    }

    // Where two paths meet, a slot that may hold a string counts as one.
    private static List<Type?> Merge(List<Type?> first, List<Type?> second) =>
        first.Zip(second, (left, right) => left == typeof(string) ? left : right).ToList();

    private List<Type?> Pop(int count)
    {
        var popped = _stack.GetRange(_stack.Count - count, count);
        _stack.RemoveRange(_stack.Count - count, count);

        return popped;
    }

    private int PopCount(Instruction instruction) => instruction.Code.StackBehaviourPop switch
    {
        StackBehaviour.Pop0 => 0,
        StackBehaviour.Varpop => VariablePopCount(instruction),
        // The remaining names list one entry per popped value, such as Popref_popi.
        var behaviour => behaviour.ToString().Split('_').Length,
    };

    private int VariablePopCount(Instruction instruction)
    {
        if (instruction.OpCode == ILOpCode.Ret)
        {
            return _stack.Count;
        }

        if (instruction.OpCode == ILOpCode.Calli)
        {
            throw new NotSupportedException($"Function pointer call next to GetHashCode in {_code.Method.Name}.");
        }

        var called = _code.ResolveMethod(instruction);
        var hasReceiver = !called.IsStatic && instruction.OpCode != ILOpCode.Newobj;

        return called.GetParameters().Length + (hasReceiver ? 1 : 0);
    }

    private IEnumerable<Type?> Pushed(Instruction instruction, List<Type?> popped)
    {
        if (instruction.OpCode == ILOpCode.Dup)
        {
            return [popped[0], popped[0]];
        }

        return instruction.Code.StackBehaviourPush switch
        {
            StackBehaviour.Push0 => [],
            StackBehaviour.Varpush => ReturnedBy(_code.ResolveMethod(instruction)),
            _ => [TypeProducedBy(instruction, popped)],
        };
    }

    private static IEnumerable<Type?> ReturnedBy(MethodBase called) =>
        called is MethodInfo method && method.ReturnType != typeof(void) ? [method.ReturnType] : [];

    private Type? TypeProducedBy(Instruction instruction, List<Type?> popped) => instruction.OpCode switch
    {
        ILOpCode.Ldstr => typeof(string),
        ILOpCode.Ldarg or ILOpCode.Ldarg_s or ILOpCode.Ldarg_0 or ILOpCode.Ldarg_1
            or ILOpCode.Ldarg_2 or ILOpCode.Ldarg_3 => ArgumentType(instruction.VariableIndex),
        ILOpCode.Ldloc or ILOpCode.Ldloc_s or ILOpCode.Ldloc_0 or ILOpCode.Ldloc_1
            or ILOpCode.Ldloc_2 or ILOpCode.Ldloc_3 => _code.Body.LocalVariables[instruction.VariableIndex].LocalType,
        ILOpCode.Ldfld or ILOpCode.Ldsfld => _code.ResolveField(instruction).FieldType,
        ILOpCode.Newobj => _code.ResolveMethod(instruction).DeclaringType,
        ILOpCode.Castclass or ILOpCode.Isinst or ILOpCode.Ldelem or ILOpCode.Ldobj or ILOpCode.Unbox_any =>
            _code.ResolveType(instruction),
        ILOpCode.Ldelem_ref or ILOpCode.Ldind_ref => popped[0]?.GetElementType(),
        _ => null,
    };

    private Type? ArgumentType(int index)
    {
        if (!_code.Method.IsStatic)
        {
            if (index == 0)
            {
                return _code.Method.DeclaringType;
            }

            index--;
        }

        return _code.Method.GetParameters()[index].ParameterType;
    }
}

// Argument is the raw operand: a metadata token or a variable index, depending on the opcode.
internal readonly record struct Instruction(int Offset, OpCode Code, int Argument, ImmutableArray<int> Targets)
{
    public ILOpCode OpCode => (ILOpCode)unchecked((ushort)Code.Value);

    public EntityHandle? Token => Code.OperandType is OperandType.InlineField or OperandType.InlineMethod
        or OperandType.InlineSig or OperandType.InlineTok or OperandType.InlineType
            ? MetadataTokens.EntityHandle(Argument)
            : null;

    // The short forms, such as ldarg.2, carry the index in the opcode itself.
    public int VariableIndex => Code.OperandType == OperandType.InlineNone ? Code.Name![^1] - '0' : Argument;
}

internal static class IlReader
{
    private static readonly FrozenDictionary<ushort, OpCode> KnownOpCodes = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null)!)
        .ToFrozenDictionary(opCode => unchecked((ushort)opCode.Value));

    public static bool IsFloatConstant(ILOpCode opCode) => opCode == ILOpCode.Ldc_r4;

    public static bool MovesFloatStorage(ILOpCode opCode) => opCode is
        ILOpCode.Conv_r4 or ILOpCode.Ldelem_r4 or ILOpCode.Stelem_r4 or ILOpCode.Ldind_r4 or ILOpCode.Stind_r4;

    public static bool AllocatesOrAddressesElements(ILOpCode opCode) =>
        opCode is ILOpCode.Newarr or ILOpCode.Ldelema;

    public static List<Instruction> Read(byte[] il)
    {
        var instructions = new List<Instruction>();
        var offset = 0;
        while (offset < il.Length)
        {
            var start = offset;
            ushort code = il[offset++];
            if (code == 0xFE)
            {
                // Two-byte opcodes carry the 0xFE prefix in the high byte.
                code = (ushort)(0xFE00 | il[offset++]);
            }

            var opCode = KnownOpCodes[code];
            var operand = il.AsSpan(offset);
            var next = offset + OperandSize(opCode.OperandType, operand);
            instructions.Add(new Instruction(
                start, opCode, ReadArgument(opCode.OperandType, operand), ReadTargets(opCode.OperandType, operand, next)));
            offset = next;
        }

        return instructions;
    }

    private static int ReadArgument(OperandType operandType, ReadOnlySpan<byte> operand) => operandType switch
    {
        OperandType.ShortInlineVar => operand[0],
        OperandType.InlineVar => BinaryPrimitives.ReadUInt16LittleEndian(operand),
        OperandType.InlineField or OperandType.InlineMethod or OperandType.InlineSig
            or OperandType.InlineTok or OperandType.InlineType or OperandType.InlineString =>
            BinaryPrimitives.ReadInt32LittleEndian(operand),
        _ => 0,
    };

    // Branch operands are relative to the following instruction.
    private static ImmutableArray<int> ReadTargets(OperandType operandType, ReadOnlySpan<byte> operand, int next)
    {
        switch (operandType)
        {
            case OperandType.ShortInlineBrTarget:
                return [next + (sbyte)operand[0]];
            case OperandType.InlineBrTarget:
                return [next + BinaryPrimitives.ReadInt32LittleEndian(operand)];
            case OperandType.InlineSwitch:
                var targets = ImmutableArray.CreateBuilder<int>();
                for (var at = sizeof(int); at < OperandSize(operandType, operand); at += sizeof(int))
                {
                    targets.Add(next + BinaryPrimitives.ReadInt32LittleEndian(operand[at..]));
                }

                return targets.ToImmutable();
            default:
                return [];
        }
    }

    // Operand sizes in bytes, fixed by ECMA-335.
    private static int OperandSize(OperandType operandType, ReadOnlySpan<byte> operand) => operandType switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        OperandType.InlineSwitch => 4 + (4 * BinaryPrimitives.ReadInt32LittleEndian(operand)),
        _ => 4,
    };
}
