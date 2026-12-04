using System;
using System.Buffers.Binary;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;

namespace TheGrass.Simulation.Tests.Arquitectura;

internal enum ForbiddenUseKind
{
    TypeDeclaration,
    Field,
    ReturnType,
    Parameter,
    Local,
    Instruction,
}

internal sealed record ForbiddenUse(string TypeName, string MemberName, ForbiddenUseKind Kind, string Api);

// Walks metadata and IL looking for banned numeric types and members, and for global randomness, clocks
// and per-process hashes. The list starts at ADR-0004 D5/D6 and ADR-0005 and is wider than both: it also
// closes the other .NET types that reach the same operations.
internal static class ForbiddenApiScanner
{
    // Closed list of types, by full name, that may keep float32 storage (ADR-0004, note 2026-12-02).
    // It will hold the water state types; adding any entry needs a decision from the user.
    public static IReadOnlyList<string> ProductionFloatStorageExemptions { get; } = [];

    public static IReadOnlyList<ForbiddenUse> Scan(Assembly assembly, IReadOnlyCollection<string> floatStorageExemptions)
    {
        using var stream = File.OpenRead(assembly.Location);
        using var peReader = new PEReader(stream);
        var metadata = peReader.GetMetadataReader();

        return metadata.TypeDefinitions
            .SelectMany(type => new TypeScan(peReader, metadata, type, floatStorageExemptions).Run())
            .Concat(StringHashCalls.Find(assembly))
            .Distinct()
            .ToList();
    }
}

file static class ForbiddenApis
{
    public const string Float = "System.Single";

    public const string StringHashCode = "System.String.GetHashCode";

    public const string TextEqualityHashCode = "System.Collections.Generic.EqualityComparer<System.String>.GetHashCode";

    private const string IntrinsicsNamespace = "System.Runtime.Intrinsics.";

    // The System.Numerics structs are float32 storage and arithmetic under another name.
    private static readonly FrozenSet<string> Types = FrozenSet.ToFrozenSet(
    [
        Float, "System.MathF", "System.Numerics.Vector", "System.Numerics.Vector`1",
        "System.Numerics.Vector2", "System.Numerics.Vector3", "System.Numerics.Vector4",
        "System.Numerics.Quaternion", "System.Numerics.Plane",
        "System.Numerics.Matrix3x2", "System.Numerics.Matrix4x4",
        // Other numeric types whose functions are no more reproducible than those of double.
        "System.Half", "System.Numerics.Complex", "System.Runtime.InteropServices.NFloat",
        // Randomness and clocks. HashCode is seeded anew in every process, whatever it hashes.
        "System.Random", "System.Security.Cryptography.RandomNumberGenerator", "System.DateTime",
        "System.DateTimeOffset", "System.Diagnostics.Stopwatch", "System.TimeProvider", "System.HashCode",
    ]);

    // Banned members of types that are otherwise allowed.
    private static readonly FrozenSet<string> QualifiedMembers = FrozenSet.ToFrozenSet(
    [
        "System.Guid.NewGuid", "System.Environment.get_TickCount", "System.Environment.get_TickCount64",
        "System.Numerics.BigInteger.Log", "System.Numerics.BigInteger.Log10",
        StringHashCode, "System.StringComparer.GetHashCode",
    ]);

    // Every door to the same operations: Math, double itself and the generic math interfaces declaring them.
    private static readonly FrozenSet<string> MemberOwners = FrozenSet.ToFrozenSet(
    [
        "System.Math", "System.Double",
        "System.Numerics.IExponentialFunctions`1", "System.Numerics.ILogarithmicFunctions`1",
        "System.Numerics.IPowerFunctions`1", "System.Numerics.ITrigonometricFunctions`1",
        "System.Numerics.IHyperbolicFunctions`1", "System.Numerics.IRootFunctions`1",
        "System.Numerics.IFloatingPointIeee754`1",
    ]);

    private static readonly FrozenSet<string> Members = FrozenSet.ToFrozenSet(
    [
        "Exp", "ExpM1", "Exp2", "Exp2M1", "Exp10", "Exp10M1",
        "Log", "LogP1", "Log2", "Log2P1", "Log10", "Log10P1", "Pow",
        "Sin", "Cos", "Tan", "SinCos", "SinPi", "CosPi", "TanPi", "SinCosPi",
        "Asin", "Acos", "Atan", "Atan2", "AsinPi", "AcosPi", "AtanPi", "Atan2Pi",
        "Sinh", "Cosh", "Tanh", "Asinh", "Acosh", "Atanh",
        "Cbrt", "Hypot", "RootN", "FusedMultiplyAdd", "ReciprocalEstimate", "ReciprocalSqrtEstimate",
    ]);

    public static bool IsForbiddenType(string typeName) =>
        Types.Contains(typeName) || typeName.StartsWith(IntrinsicsNamespace, StringComparison.Ordinal);

    public static bool IsForbiddenMember(string qualifiedName)
    {
        var dot = qualifiedName.LastIndexOf('.');

        return QualifiedMembers.Contains(qualifiedName)
            || (dot > 0 && MemberOwners.Contains(qualifiedName[..dot]) && Members.Contains(qualifiedName[(dot + 1)..]));
    }
}

file sealed class TypeScan
{
    private readonly PEReader _peReader;
    private readonly MetadataReader _metadata;
    private readonly TypeDefinitionHandle _handle;
    private readonly TypeDefinition _type;
    private readonly string _typeName;
    private readonly bool _mayStoreFloat;
    private readonly TypeNameProvider _names = new();
    private readonly List<ForbiddenUse> _found = [];

    public TypeScan(
        PEReader peReader,
        MetadataReader metadata,
        TypeDefinitionHandle handle,
        IReadOnlyCollection<string> floatStorageExemptions)
    {
        _peReader = peReader;
        _metadata = metadata;
        _handle = handle;
        _type = metadata.GetTypeDefinition(handle);
        _typeName = TypeNameProvider.FullName(metadata, handle);
        _mayStoreFloat = floatStorageExemptions.Contains(_typeName);
    }

    public List<ForbiddenUse> Run()
    {
        ScanDeclaration();
        ScanFields();
        foreach (var method in _type.GetMethods())
        {
            ScanMethod(_metadata.GetMethodDefinition(method));
        }

        return _found;
    }

    private void ScanDeclaration()
    {
        var parents = _type.GetInterfaceImplementations()
            .Select(handle => _metadata.GetInterfaceImplementation(handle).Interface)
            .Append(_type.BaseType)
            .Where(handle => !handle.IsNil);

        var name = _metadata.GetString(_type.Name);
        foreach (var parent in parents)
        {
            Report(name, ForbiddenUseKind.TypeDeclaration, NamesInToken(parent));
        }
    }

    private void ScanFields()
    {
        foreach (var handle in _type.GetFields())
        {
            var field = _metadata.GetFieldDefinition(handle);
            var names = field.DecodeSignature(_names, null);

            Report(_metadata.GetString(field.Name), ForbiddenUseKind.Field, _mayStoreFloat ? WithoutFloat(names) : names);
        }
    }

    private void ScanMethod(MethodDefinition method)
    {
        var name = _metadata.GetString(method.Name);
        var signature = method.DecodeSignature(_names, null);
        Report(name, ForbiddenUseKind.ReturnType, signature.ReturnType);
        Report(name, ForbiddenUseKind.Parameter, signature.ParameterTypes.SelectMany(names => names));

        if (method.RelativeVirtualAddress != 0)
        {
            ScanBody(name, _peReader.GetMethodBody(method.RelativeVirtualAddress));
        }
    }

    private void ScanBody(string methodName, MethodBodyBlock body)
    {
        if (!body.LocalSignature.IsNil)
        {
            var locals = _metadata.GetStandaloneSignature(body.LocalSignature).DecodeLocalSignature(_names, null);
            Report(methodName, ForbiddenUseKind.Local, locals.SelectMany(names => names));
        }

        foreach (var instruction in IlReader.Read(body.GetILBytes() ?? []))
        {
            ScanInstruction(methodName, instruction);
        }
    }

    private void ScanInstruction(string methodName, Instruction instruction)
    {
        if (IlReader.IsFloatConstant(instruction.OpCode)
            || (IlReader.MovesFloatStorage(instruction.OpCode) && !_mayStoreFloat))
        {
            Report(methodName, ForbiddenUseKind.Instruction, [ForbiddenApis.Float]);
        }

        if (instruction.Token is { } token)
        {
            var names = NamesInToken(token);
            var isStorage = _mayStoreFloat && IsStorageAccess(instruction.OpCode, token);
            Report(methodName, ForbiddenUseKind.Instruction, isStorage ? WithoutFloat(names) : names);
        }
    }

    private bool IsStorageAccess(ILOpCode opCode, EntityHandle token)
    {
        if (IlReader.AllocatesOrAddressesElements(opCode))
        {
            return true;
        }

        return token.Kind == HandleKind.FieldDefinition
            && _metadata.GetFieldDefinition((FieldDefinitionHandle)token).GetDeclaringType() == _handle;
    }

    private static IEnumerable<string> WithoutFloat(IEnumerable<string> names) =>
        names.Where(name => name != ForbiddenApis.Float);

    private void Report(string memberName, ForbiddenUseKind kind, IEnumerable<string> names)
    {
        // Referenced members arrive already qualified, so they are not types and need their own check.
        var forbidden = names.Where(name => ForbiddenApis.IsForbiddenType(name) || ForbiddenApis.IsForbiddenMember(name));

        _found.AddRange(forbidden.Select(api => new ForbiddenUse(_typeName, memberName, kind, api)));
    }

    // Every type name (and referenced member) that an IL token or a type handle brings into the code.
    private IEnumerable<string> NamesInToken(EntityHandle token) => token.Kind switch
    {
        HandleKind.TypeReference => [TypeNameProvider.FullName(_metadata, (TypeReferenceHandle)token)],
        HandleKind.TypeSpecification =>
            _metadata.GetTypeSpecification((TypeSpecificationHandle)token).DecodeSignature(_names, null),
        HandleKind.FieldDefinition =>
            _metadata.GetFieldDefinition((FieldDefinitionHandle)token).DecodeSignature(_names, null),
        HandleKind.MethodDefinition =>
            TypeNameProvider.Flatten(_metadata.GetMethodDefinition((MethodDefinitionHandle)token).DecodeSignature(_names, null)),
        HandleKind.MemberReference => NamesInMember(_metadata.GetMemberReference((MemberReferenceHandle)token)),
        HandleKind.MethodSpecification => NamesInGenericCall(_metadata.GetMethodSpecification((MethodSpecificationHandle)token)),
        HandleKind.StandaloneSignature => TypeNameProvider.Flatten(
            _metadata.GetStandaloneSignature((StandaloneSignatureHandle)token).DecodeMethodSignature(_names, null)),
        _ => [],
    };

    private IEnumerable<string> NamesInMember(MemberReference member)
    {
        var parent = NamesInToken(member.Parent).ToList();
        var signature = member.GetKind() == MemberReferenceKind.Field
            ? member.DecodeFieldSignature(_names, null)
            : TypeNameProvider.Flatten(member.DecodeMethodSignature(_names, null));
        var memberName = _metadata.GetString(member.Name);

        // The declaring type comes first; any other parent name is a generic argument and owns nothing.
        var qualified = parent.Take(1).Select(typeName => $"{typeName}.{memberName}");

        return parent.Concat(signature).Concat(qualified);
    }

    private IEnumerable<string> NamesInGenericCall(MethodSpecification call) =>
        call.DecodeSignature(_names, null).SelectMany(names => names).Concat(NamesInToken(call.Method));
}

// The hashes of a text that a member reference alone does not tell apart. "text".GetHashCode() compiles
// to a virtual call on System.Object, so the types on the evaluation stack have to be followed; and a
// reference to EqualityComparer`1 needs resolving to know that it closes over string.
file static class StringHashCalls
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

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

        var tracker = new ReceiverTracker(method, body);
        if (tracker.HashesAString())
        {
            yield return ForbiddenApis.StringHashCode;
        }

        if (!IsHashCodeWrittenByTheCompiler(method) && tracker.AsksTheTextEqualityComparerForAHash())
        {
            yield return ForbiddenApis.TextEqualityHashCode;
        }
    }

    // The GetHashCode that the compiler writes for a record hashes every string member this way. Only that
    // method is let through: lambdas and local functions carry the same attribute but are user code.
    private static bool IsHashCodeWrittenByTheCompiler(MethodBase method) =>
        method.Name == nameof(GetHashCode) && method.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false);
}

// Follows the static type of every stack slot through one method body. Unknown types are null.
file sealed class ReceiverTracker
{
    private static readonly MethodInfo ObjectHashCode = typeof(object).GetMethod(nameof(GetHashCode))!;
    private static readonly MethodInfo TextEqualityHashCode =
        typeof(EqualityComparer<string>).GetMethod(nameof(GetHashCode), [typeof(string)])!;

    private readonly MethodBase _method;
    private readonly MethodBody _body;
    private readonly List<Instruction> _instructions;

    // Stacks carried by the jumps (and exception handlers) that lead to an offset.
    private readonly Dictionary<int, List<Type?>> _incoming = [];
    private List<Type?> _stack = [];
    private bool _fallsThrough = true;

    public ReceiverTracker(MethodBase method, MethodBody body)
    {
        _method = method;
        _body = body;
        _instructions = IlReader.Read(body.GetILAsByteArray() ?? []);
    }

    public bool HashesAString()
    {
        if (!_instructions.Exists(UsesObjectHashCode))
        {
            return false;
        }

        SeedExceptionHandlers();
        foreach (var instruction in _instructions)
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

    // Calls and delegates alike: both name the method as their operand.
    public bool AsksTheTextEqualityComparerForAHash() => _instructions.Exists(instruction =>
        instruction.Code.OperandType == OperandType.InlineMethod
        && ResolveMethod(instruction).Equals(TextEqualityHashCode));

    private bool UsesObjectHashCode(Instruction instruction) =>
        (instruction.OpCode is ILOpCode.Call or ILOpCode.Callvirt or ILOpCode.Ldvirtftn)
        && ResolveMethod(instruction).Equals(ObjectHashCode);

    private void SeedExceptionHandlers()
    {
        foreach (var clause in _body.ExceptionHandlingClauses)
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
            throw new NotSupportedException($"Function pointer call next to GetHashCode in {_method.Name}.");
        }

        var called = ResolveMethod(instruction);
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
            StackBehaviour.Varpush => ReturnedBy(ResolveMethod(instruction)),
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
            or ILOpCode.Ldloc_2 or ILOpCode.Ldloc_3 => _body.LocalVariables[instruction.VariableIndex].LocalType,
        ILOpCode.Ldfld or ILOpCode.Ldsfld =>
            _method.Module.ResolveField(instruction.Argument, TypeArguments(), MethodArguments())!.FieldType,
        ILOpCode.Newobj => ResolveMethod(instruction).DeclaringType,
        ILOpCode.Castclass or ILOpCode.Isinst or ILOpCode.Ldelem or ILOpCode.Ldobj or ILOpCode.Unbox_any =>
            _method.Module.ResolveType(instruction.Argument, TypeArguments(), MethodArguments()),
        ILOpCode.Ldelem_ref or ILOpCode.Ldind_ref => popped[0]?.GetElementType(),
        _ => null,
    };

    private Type? ArgumentType(int index)
    {
        if (!_method.IsStatic)
        {
            if (index == 0)
            {
                return _method.DeclaringType;
            }

            index--;
        }

        return _method.GetParameters()[index].ParameterType;
    }

    private MethodBase ResolveMethod(Instruction instruction) =>
        _method.Module.ResolveMethod(instruction.Argument, TypeArguments(), MethodArguments())!;

    private Type[]? TypeArguments() => _method.DeclaringType?.GetGenericArguments();

    private Type[]? MethodArguments() => _method.IsGenericMethod ? _method.GetGenericArguments() : null;
}

// Argument is the raw operand: a metadata token or a variable index, depending on the opcode.
file readonly record struct Instruction(int Offset, OpCode Code, int Argument, ImmutableArray<int> Targets)
{
    public ILOpCode OpCode => (ILOpCode)unchecked((ushort)Code.Value);

    public EntityHandle? Token => Code.OperandType is OperandType.InlineField or OperandType.InlineMethod
        or OperandType.InlineSig or OperandType.InlineTok or OperandType.InlineType
            ? MetadataTokens.EntityHandle(Argument)
            : null;

    // The short forms, such as ldarg.2, carry the index in the opcode itself.
    public int VariableIndex => Code.OperandType == OperandType.InlineNone ? Code.Name![^1] - '0' : Argument;
}

file static class IlReader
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

// Decodes a signature into the flat list of type names it mentions, at any depth.
file sealed class TypeNameProvider : ISignatureTypeProvider<ImmutableArray<string>, object?>
{
    public static string FullName(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var type = reader.GetTypeDefinition(handle);
        var declaring = type.GetDeclaringType();

        return declaring.IsNil
            ? Qualify(reader.GetString(type.Namespace), reader.GetString(type.Name))
            : $"{FullName(reader, declaring)}+{reader.GetString(type.Name)}";
    }

    public static string FullName(MetadataReader reader, TypeReferenceHandle handle)
    {
        var type = reader.GetTypeReference(handle);

        return type.ResolutionScope.Kind == HandleKind.TypeReference
            ? $"{FullName(reader, (TypeReferenceHandle)type.ResolutionScope)}+{reader.GetString(type.Name)}"
            : Qualify(reader.GetString(type.Namespace), reader.GetString(type.Name));
    }

    public static ImmutableArray<string> Flatten(MethodSignature<ImmutableArray<string>> signature) =>
        [.. signature.ReturnType, .. signature.ParameterTypes.SelectMany(names => names)];

    public ImmutableArray<string> GetPrimitiveType(PrimitiveTypeCode typeCode) => [Qualify("System", typeCode.ToString())];

    public ImmutableArray<string> GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) =>
        [FullName(reader, handle)];

    public ImmutableArray<string> GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) =>
        [FullName(reader, handle)];

    public ImmutableArray<string> GetTypeFromSpecification(
        MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind) =>
        reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);

    public ImmutableArray<string> GetGenericInstantiation(
        ImmutableArray<string> genericType, ImmutableArray<ImmutableArray<string>> typeArguments) =>
        [.. genericType, .. typeArguments.SelectMany(names => names)];

    public ImmutableArray<string> GetArrayType(ImmutableArray<string> elementType, ArrayShape shape) => elementType;

    public ImmutableArray<string> GetSZArrayType(ImmutableArray<string> elementType) => elementType;

    public ImmutableArray<string> GetByReferenceType(ImmutableArray<string> elementType) => elementType;

    public ImmutableArray<string> GetPointerType(ImmutableArray<string> elementType) => elementType;

    public ImmutableArray<string> GetPinnedType(ImmutableArray<string> elementType) => elementType;

    public ImmutableArray<string> GetFunctionPointerType(MethodSignature<ImmutableArray<string>> signature) =>
        Flatten(signature);

    public ImmutableArray<string> GetModifiedType(
        ImmutableArray<string> modifier, ImmutableArray<string> unmodifiedType, bool isRequired) =>
        [.. modifier, .. unmodifiedType];

    public ImmutableArray<string> GetGenericMethodParameter(object? genericContext, int index) => [];

    public ImmutableArray<string> GetGenericTypeParameter(object? genericContext, int index) => [];

    private static string Qualify(string typeNamespace, string name) =>
        typeNamespace.Length == 0 ? name : $"{typeNamespace}.{name}";
}
