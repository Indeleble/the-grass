using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace TheGrass.Simulation.Tests.Architecture;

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
    // It holds the water state types; adding any entry needs a decision from the user.
    public static IReadOnlyList<string> ProductionFloatStorageExemptions { get; } =
        ["TheGrass.Simulation.Water.WaterState"];

    public static IReadOnlyList<ForbiddenUse> ScanClockAndRandom(Assembly assembly) =>
        Walk(assembly, [], ForbiddenApis.IsClockOrRandom);

    public static IReadOnlyList<ForbiddenUse> ScanThreads(Assembly assembly) =>
        Walk(assembly, [], ForbiddenApis.IsThread);

    public static IReadOnlyList<ForbiddenUse> ScanFiles(Assembly assembly) => Walk(assembly, [], ForbiddenApis.IsFile);

    public static IReadOnlyList<ForbiddenUse> Scan(Assembly assembly, IReadOnlyCollection<string> floatStorageExemptions) =>
        Walk(assembly, floatStorageExemptions, ForbiddenApis.IsForbidden)
            .Concat(TextHashCalls.Find(assembly))
            .Distinct()
            .ToList();

    private static List<ForbiddenUse> Walk(
        Assembly assembly, IReadOnlyCollection<string> floatStorageExemptions, Func<string, bool> isReported)
    {
        using var stream = File.OpenRead(assembly.Location);
        using var peReader = new PEReader(stream);
        var metadata = peReader.GetMetadataReader();

        return metadata.TypeDefinitions
            .SelectMany(type => new TypeScan(peReader, metadata, type, floatStorageExemptions, isReported).Run())
            .Distinct()
            .ToList();
    }
}

file static class ForbiddenApis
{
    public const string Float = "System.Single";

    private const string IntrinsicsNamespace = "System.Runtime.Intrinsics.";

    // The System.Numerics structs are float32 storage and arithmetic under another name.
    private static readonly FrozenSet<string> Types = FrozenSet.ToFrozenSet(
    [
        Float, "System.MathF","System.Numerics.Vector","System.Numerics.Vector`1",
        "System.Numerics.Vector2", "System.Numerics.Vector3", "System.Numerics.Vector4",
        "System.Numerics.Quaternion", "System.Numerics.Plane",
        "System.Numerics.Matrix3x2", "System.Numerics.Matrix4x4",
        // Other numeric types whose functions are no more reproducible than those of double.
        "System.Half", "System.Numerics.Complex", "System.Runtime.InteropServices.NFloat",
        // HashCode is seeded anew in every process, whatever it hashes.
        "System.HashCode",
    ]);

    // Banned members of types that are otherwise allowed.
    private static readonly FrozenSet<string> QualifiedMembers = FrozenSet.ToFrozenSet(
    [
        "System.Numerics.BigInteger.Log", "System.Numerics.BigInteger.Log10",
        TextHashCalls.StringHashCode, "System.StringComparer.GetHashCode",
    ]);

    // Types and members alike: a clock and a draw are banned outside Simulation too.
    private static readonly FrozenSet<string> ClocksAndRandom = FrozenSet.ToFrozenSet(
    [
        "System.Random", "System.Security.Cryptography.RandomNumberGenerator", "System.DateTime",
        "System.DateTimeOffset", "System.Diagnostics.Stopwatch", "System.TimeProvider",
        "System.Guid.NewGuid", "System.IO.Path.GetRandomFileName", "System.Environment.get_TickCount", "System.Environment.get_TickCount64",
    ]);

    // Locks, atomics and cancellation are not here: they start nothing. An 'async void' shows only as its builder.
    private static readonly FrozenSet<string> Threads = FrozenSet.ToFrozenSet(
    [
        "System.Threading.Thread", "System.Threading.ThreadPool", "System.Threading.Timer",
        "System.Threading.PeriodicTimer", "System.Timers.Timer", "System.ComponentModel.BackgroundWorker",
        "System.Threading.Tasks.Task", "System.Threading.Tasks.Task`1", "System.Threading.Tasks.TaskFactory",
        "System.Threading.Tasks.TaskFactory`1", "System.Threading.Tasks.ValueTask",
        "System.Threading.Tasks.ValueTask`1", "System.Threading.Tasks.Parallel", "System.Linq.ParallelEnumerable",
        "System.Threading.Tasks.TaskCompletionSource", "System.Threading.Tasks.TaskCompletionSource`1",
        "System.Threading.Tasks.TaskScheduler", "System.Runtime.CompilerServices.AsyncVoidMethodBuilder",
        "System.Diagnostics.Process",
    ]);

    // Streams and readers over memory reach no disk; these open it by themselves or may take a path.
    private static readonly FrozenSet<string> Files = FrozenSet.ToFrozenSet(
    [
        "System.IO.File", "System.IO.FileInfo", "System.IO.FileStream", "System.IO.Directory",
        "System.IO.DirectoryInfo", "System.IO.DriveInfo", "System.IO.FileSystemWatcher", "System.IO.RandomAccess",
        "System.IO.StreamReader", "System.IO.StreamWriter", "System.IO.MemoryMappedFiles.MemoryMappedFile",
        "System.IO.Path.GetTempFileName", "System.IO.Path.GetTempPath",
        "System.IO.Compression.ZipFile", "System.IO.IsolatedStorage.IsolatedStorageFile",
        "System.Xml.Linq.XDocument.Load", "System.Xml.Linq.XElement.Load", "System.Xml.XmlReader.Create",
        "System.Xml.XmlWriter.Create", "System.Reflection.Assembly.LoadFrom", "System.Reflection.Assembly.LoadFile",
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

    // What Simulation and ModApi may not touch.
    public static bool IsForbidden(string name) =>
        IsForbiddenType(name) || IsForbiddenMember(name) || IsClockOrRandom(name);

    public static bool IsClockOrRandom(string name) => ClocksAndRandom.Contains(name);

    public static bool IsThread(string name) => Threads.Contains(name);

    public static bool IsFile(string name) => Files.Contains(name);

    private static bool IsForbiddenType(string typeName) =>
        Types.Contains(typeName) || typeName.StartsWith(IntrinsicsNamespace, StringComparison.Ordinal);

    private static bool IsForbiddenMember(string qualifiedName)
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
    private readonly Func<string, bool> _isReported;
    private readonly TypeNameProvider _names = new();
    private readonly List<ForbiddenUse> _found = [];

    public TypeScan(
        PEReader peReader,
        MetadataReader metadata,
        TypeDefinitionHandle handle,
        IReadOnlyCollection<string> floatStorageExemptions,
        Func<string, bool> isReported)
    {
        _isReported = isReported;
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
        var forbidden = names.Where(_isReported);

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
