using System;
using System.Buffers.Binary;
using System.Collections;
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
internal static class TextHashCalls
{
    public const string StringHashCode = "System.String.GetHashCode";

    public const string TextEqualityHashCode = "System.Collections.Generic.EqualityComparer<System.String>.GetHashCode";

    public const string TextInterfaceHashCode = "System.Collections.Generic.IEqualityComparer<System.String>.GetHashCode";

    public const string PlainInterfaceHashCode = "System.Collections.IEqualityComparer.GetHashCode";

    public const string TextHolderHashCode = "GetHashCode of a tuple or record holding text";

    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    // Comparers whose signature already says that they hash a text.
    private static readonly FrozenDictionary<MethodBase, string> TextComparers = new Dictionary<MethodBase, string>
    {
        [typeof(EqualityComparer<string>).GetMethod(nameof(GetHashCode), [typeof(string)])!] = TextEqualityHashCode,
        [typeof(IEqualityComparer<string>).GetMethod(nameof(GetHashCode), [typeof(string)])!] = TextInterfaceHashCode,
    }.ToFrozenDictionary();

    // Other assemblies whose generics are opened when the scanned one binds a text to them.
    public static IReadOnlyList<Assembly> ForeignGenericsOpened { get; } = [];

    public static IEnumerable<ForbiddenUse> Find(Assembly assembly) =>
        from type in assembly.GetTypes()
        from method in type.GetMembers(Declared).OfType<MethodBase>()
        from api in HashesAskedBy(method)
        select new ForbiddenUse(type.FullName!, method.Name, ForbiddenUseKind.Instruction, api);

    private static IEnumerable<string> HashesAskedBy(MethodBase method)
    {
        if (method.GetMethodBody() is not { } body)
        {
            return [];
        }

        var code = new MethodIl(method, body);
        var asked = new ReceiverTracker(code).TextHashes()
            .Concat(TextComparersAsked(code))
            .Concat(GenericTextHashes.AskedBy(code));

        // The GetHashCode that the compiler writes for a record hashes its members. Only a string hashed
        // directly, which it never does, is still reported there.
        return IsHashCodeWrittenByTheCompiler(method) ? asked.Where(api => api == StringHashCode) : asked;
    }

    // Lambdas and local functions carry the same attribute as a compiler-written hash but are user code.
    private static bool IsHashCodeWrittenByTheCompiler(MethodBase method) =>
        method.Name == nameof(GetHashCode) && method.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false);

    // Calls and delegates alike: both name the method as their operand.
    private static IEnumerable<string> TextComparersAsked(MethodIl code) => code.Instructions
        .Where(instruction => instruction.Code.OperandType == OperandType.InlineMethod)
        .Select(instruction => TextComparers.GetValueOrDefault(code.ResolveMethod(instruction)))
        .OfType<string>();
}

// What hashing a value of a type ends up hashing.
internal static class TextHolders
{
    // The banned API that a GetHashCode on this receiver amounts to, if any.
    public static string? ApiFor(Type? receiver)
    {
        var type = receiver is { IsByRef: true } ? receiver.GetElementType() : receiver;
        if (type == typeof(string))
        {
            return TextHashCalls.StringHashCode;
        }

        return Holds(type) ? TextHashCalls.TextHolderHashCode : null;
    }

    // True for a text, and for a tuple or record whose hash reaches one.
    public static bool Holds(Type? type) => type is not null && Holds(type, []);

    private static bool Holds(Type type, HashSet<Type> seen)
    {
        if (type.IsByRef)
        {
            return Holds(type.GetElementType()!, seen);
        }

        return type == typeof(string) || (seen.Add(type) && PartsHashedWith(type).Any(part => Holds(part, seen)));
    }

    private static IEnumerable<Type> PartsHashedWith(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return [underlying];
        }

        if (typeof(ITuple).IsAssignableFrom(type))
        {
            return type.GetGenericArguments();
        }

        return HasCompilerWrittenHash(type) ? InstanceFields(type) : [];
    }

    // Records, in practice. A hand-written GetHashCode is scanned on its own.
    private static bool HasCompilerWrittenHash(Type type) =>
        !type.IsGenericParameter
        && type.GetMethod(nameof(GetHashCode), Type.EmptyTypes) is { } hash
        && hash.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false);

    private static IEnumerable<Type> InstanceFields(Type type)
    {
        const BindingFlags own = BindingFlags.Public | BindingFlags.NonPublic
            | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        // A base with a hand-written hash decides for itself what it does with its own fields.
        for (var current = type; current is not null && HasCompilerWrittenHash(current); current = current.BaseType)
        {
            foreach (var field in current.GetFields(own))
            {
                yield return field.FieldType;
            }
        }
    }
}

// A generic that hashes its own type parameter is harmless until a text is bound to it. Only generics of
// the scanned assembly are opened, and only the hashes written in their own body.
internal static class GenericTextHashes
{
    public static IEnumerable<string> AskedBy(MethodIl code, IReadOnlyList<Assembly> opened) =>
        throw new NotImplementedException();

    public static IEnumerable<string> AskedBy(MethodIl code) =>
        from instruction in code.Instructions
        where instruction.Code.OperandType == OperandType.InlineMethod
        let called = code.ResolveMethod(instruction)
        where IsLocalInstantiation(called, code.Method.Module)
        from parameter in ParametersHashedBy(called.Module.ResolveMethod(called.MetadataToken)!)
        let api = TextHolders.ApiFor(BoundTo(called, parameter))
        where api is not null
        select api;

    private static bool IsLocalInstantiation(MethodBase called, Module module) =>
        called.Module == module
        && (called.IsGenericMethod || called.DeclaringType is { IsConstructedGenericType: true });

    // T.GetHashCode() compiles to a constrained or boxed call on System.Object.
    private static IEnumerable<Type> ParametersHashedBy(MethodBase definition)
    {
        if (definition.GetMethodBody() is not { } body)
        {
            yield break;
        }

        var code = new MethodIl(definition, body);
        for (var index = 1; index < code.Instructions.Count; index++)
        {
            var previous = code.Instructions[index - 1];
            if (previous.OpCode is ILOpCode.Constrained or ILOpCode.Box
                && code.IsObjectHashCall(code.Instructions[index])
                && code.ResolveType(previous) is { IsGenericParameter: true } parameter)
            {
                yield return parameter;
            }
        }
    }

    private static Type BoundTo(MethodBase called, Type parameter)
    {
        var arguments = parameter.DeclaringMethod is null
            ? called.DeclaringType!.GetGenericArguments()
            : called.GetGenericArguments();

        return arguments[parameter.GenericParameterPosition];
    }
}

// One method body, with its tokens resolved in the generic context of that method.
internal sealed class MethodIl(MethodBase method, MethodBody body)
{
    private static readonly MethodInfo ObjectHashCode = typeof(object).GetMethod(nameof(GetHashCode))!;

    public MethodBase Method { get; } = method;

    public MethodBody Body { get; } = body;

    public List<Instruction> Instructions { get; } = IlReader.Read(body.GetILAsByteArray() ?? []);

    public MethodBase ResolveMethod(Instruction instruction) =>
        Method.Module.ResolveMethod(instruction.Argument, TypeArguments(), MethodArguments())!;

    public Type ResolveType(Instruction instruction) =>
        Method.Module.ResolveType(instruction.Argument, TypeArguments(), MethodArguments());

    public FieldInfo ResolveField(Instruction instruction) =>
        Method.Module.ResolveField(instruction.Argument, TypeArguments(), MethodArguments())!;

    // Calls and delegates alike: both name the method as their operand.
    public static bool NamesAMethodToRun(Instruction instruction) =>
        instruction.OpCode is ILOpCode.Call or ILOpCode.Callvirt or ILOpCode.Ldftn or ILOpCode.Ldvirtftn;

    public bool IsObjectHashCall(Instruction instruction) =>
        NamesAMethodToRun(instruction) && ResolveMethod(instruction).Equals(ObjectHashCode);

    private Type[]? TypeArguments() => Method.DeclaringType?.GetGenericArguments();

    private Type[]? MethodArguments() => Method.IsGenericMethod ? Method.GetGenericArguments() : null;
}

// Follows the type of every stack slot through one method body: the static one, except that a variable
// or argument that was ever given a text, or something holding one, keeps that type. Unknown types are null.
file sealed class ReceiverTracker(MethodIl code)
{
    private static readonly MethodInfo PlainInterfaceHash =
        typeof(IEqualityComparer).GetMethod(nameof(GetHashCode), [typeof(object)])!;

    private readonly MethodIl _code = code;

    // Variables and arguments that were given a text although their declared type does not say so.
    private readonly Dictionary<(bool IsArgument, int Index), Type> _held = [];

    // Stacks carried by the jumps (and exception handlers) that lead to an offset.
    private readonly Dictionary<int, List<Type?>> _incoming = [];
    private readonly HashSet<string> _found = [];
    private List<Type?> _stack = [];
    private bool _fallsThrough = true;
    private bool _heldGrew;

    public IReadOnlyCollection<string> TextHashes()
    {
        if (!_code.Instructions.Exists(IsHashCall))
        {
            return _found;
        }

        // Through a loop, a store further down reaches an earlier load: walk until nothing new is held.
        do
        {
            Walk();
        }
        while (_heldGrew);

        return _found;
    }

    private void Walk()
    {
        _incoming.Clear();
        _stack = [];
        _fallsThrough = true;
        _heldGrew = false;

        SeedExceptionHandlers();
        foreach (var instruction in _code.Instructions)
        {
            Arrive(instruction.Offset);
            if (IsHashCall(instruction) && TextHashedBy(instruction) is { } api)
            {
                _found.Add(api);
            }

            Execute(instruction);
        }
    }

    private bool IsHashCall(Instruction instruction)
    {
        if (!MethodIl.NamesAMethodToRun(instruction))
        {
            return false;
        }

        var called = _code.ResolveMethod(instruction);

        return called.Equals(PlainInterfaceHash)
            || (called is MethodInfo { IsStatic: false, Name: nameof(GetHashCode) } && called.GetParameters().Length == 0);
    }

    private string? TextHashedBy(Instruction instruction)
    {
        var called = _code.ResolveMethod(instruction);
        if (called.Equals(PlainInterfaceHash))
        {
            // The text is the argument; a delegate does not have it yet.
            var passesIt = instruction.OpCode is ILOpCode.Call or ILOpCode.Callvirt;

            return passesIt && TextHolders.Holds(_stack[^1]) ? TextHashCalls.PlainInterfaceHashCode : null;
        }

        // A call on System.Object is virtual: the receiver on the stack decides what is hashed.
        return TextHolders.ApiFor(_code.IsObjectHashCall(instruction) ? _stack[^1] : called.DeclaringType);
    }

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
        Remember(instruction, popped);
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

    private void Remember(Instruction instruction, List<Type?> popped)
    {
        var isArgument = instruction.OpCode is ILOpCode.Starg or ILOpCode.Starg_s;
        var isLocal = instruction.OpCode is ILOpCode.Stloc or ILOpCode.Stloc_s or ILOpCode.Stloc_0
            or ILOpCode.Stloc_1 or ILOpCode.Stloc_2 or ILOpCode.Stloc_3;
        if (!(isArgument || isLocal) || !TextHolders.Holds(popped[0]))
        {
            return;
        }

        var slot = (isArgument, instruction.VariableIndex);
        if (!TextHolders.Holds(SlotType(isArgument, instruction.VariableIndex)))
        {
            _held[slot] = popped[0]!;
            _heldGrew = true;
        }
    }

    private Type? SlotType(bool isArgument, int index) =>
        _held.GetValueOrDefault((isArgument, index))
        ?? (isArgument ? ArgumentType(index) : _code.Body.LocalVariables[index].LocalType);

    // Where two paths meet, a slot that may hold a text counts as one.
    private static List<Type?> Merge(List<Type?> first, List<Type?> second) =>
        first.Zip(second, (left, right) => TextHolders.Holds(left) ? left : right).ToList();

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
        // Only receivers care about addresses, so an address counts as what it points to.
        ILOpCode.Ldarg or ILOpCode.Ldarg_s or ILOpCode.Ldarg_0 or ILOpCode.Ldarg_1 or ILOpCode.Ldarg_2
            or ILOpCode.Ldarg_3 or ILOpCode.Ldarga or ILOpCode.Ldarga_s => SlotType(true, instruction.VariableIndex),
        ILOpCode.Ldloc or ILOpCode.Ldloc_s or ILOpCode.Ldloc_0 or ILOpCode.Ldloc_1 or ILOpCode.Ldloc_2
            or ILOpCode.Ldloc_3 or ILOpCode.Ldloca or ILOpCode.Ldloca_s => SlotType(false, instruction.VariableIndex),
        ILOpCode.Ldfld or ILOpCode.Ldsfld => _code.ResolveField(instruction).FieldType,
        ILOpCode.Newobj => _code.ResolveMethod(instruction).DeclaringType,
        ILOpCode.Ldelem or ILOpCode.Ldobj => _code.ResolveType(instruction),
        ILOpCode.Box => TextHolders.Holds(popped[0]) ? popped[0] : _code.ResolveType(instruction),
        ILOpCode.Castclass or ILOpCode.Isinst or ILOpCode.Unbox_any => Cast(popped[0], _code.ResolveType(instruction)),
        ILOpCode.Ldelem_ref or ILOpCode.Ldind_ref => popped[0]?.GetElementType(),
        _ => null,
    };

    // A cast to a type parameter says less than what is already known: (T)(object)text is still a text.
    private static Type Cast(Type? value, Type target) =>
        target.IsGenericParameter && TextHolders.Holds(value) ? value! : target;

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
