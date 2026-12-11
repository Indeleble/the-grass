using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>The rules ADR-0003 (D1, D6) sets for command types and for who may write another owner's state.</summary>
internal static class CommandRulesScanner
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private const BindingFlags InstanceMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    // Only a timed command needs a step, and no instant is checked here: any whole minute will do.
    private const int AnyStepSeconds = 60;

    // The statics the registry takes from a command type.
    private static readonly string[] RegistrationMethods = ["CheckShape", "get_Declaration"];

    public static IEnumerable<Type> CommandTypes(IEnumerable<Type> types) =>
        types.Where(type => !type.IsInterface && Implements(type, typeof(ICommand<>)));

    /// <returns>One <c>Type.Member: reason</c> per broken rule.</returns>
    public static IEnumerable<string> CommandViolations(Type command)
    {
        var shape = command.IsValueType ? [] : new[] { $"{command.Name}: not a struct" };
        var fields = FieldViolations(command, string.Empty);
        var methods = command.GetMethods(Declared)
            .Where(IsBusinessMethod)
            .Select(method => $"{method.Name}: business method");

        return shape.Concat(fields.Concat(methods).Select(flaw => $"{command.Name}.{flaw}"));
    }

    /// <returns>One <c>Type(parameter)</c> per write interface given to a type that is not a handler.</returns>
    public static IEnumerable<string> WriteAccessViolations(Type type) =>
        Implements(type, typeof(ICommandHandler<>))
            ? []
            : type.GetConstructors(InstanceMembers)
                .SelectMany(constructor => constructor.GetParameters())
                .Where(parameter => GivesWriteAccess(parameter.ParameterType))
                .Select(parameter => $"{type.Name}({parameter.Name})");

    /// <summary>A closed registry with every one of <paramref name="commands"/>, as each declares itself.</summary>
    public static CommandTypeRegistry RegistryOf(IEnumerable<Type> commands)
    {
        var registry = new CommandTypeRegistry(AnyStepSeconds);
        var register = typeof(CommandRulesScanner).GetMethod(
            nameof(Register), BindingFlags.NonPublic | BindingFlags.Static)!;
        foreach (var command in commands)
        {
            var owner = command.GetInterfaces()
                .Single(face => face.IsGenericType && face.GetGenericTypeDefinition() == typeof(ICommand<>))
                .GetGenericArguments()[0];
            register.MakeGenericMethod(command, owner).Invoke(null, [registry]);
        }

        registry.Close();
        return registry;
    }

    public static IEnumerable<string> TerrainStageIds(CommandTypeRegistry registry) =>
        registry.Registrations
            .Where(registration => registration.Declaration.Stage == ApplyStage.Terrain)
            .Select(registration => registration.Declaration.TextId)
            .Order(StringComparer.Ordinal);

    private static void Register<TCommand, TOwner>(CommandTypeRegistry registry)
        where TCommand : struct, ICommand<TOwner>
    {
        var declaration = (CommandDeclaration)typeof(TCommand).GetProperty("Declaration")!.GetValue(null)!;

        // A command whose constructor already guarantees its shape declares no check.
        var check = typeof(TCommand).GetMethod("CheckShape")?.CreateDelegate<CommandShapeCheck<TCommand>>()
            ?? (static (in TCommand _) => null);
        registry.Register<TCommand, TOwner>(declaration, check);
    }

    private static bool Implements(Type type, Type definition) =>
        type.GetInterfaces().Any(face => face.IsGenericType && face.GetGenericTypeDefinition() == definition);

    private static IEnumerable<string> FieldViolations(Type type, string path) =>
        type.GetFields(InstanceMembers).SelectMany(field =>
        {
            // The field behind a property is named <Property>k__BackingField.
            var name = path + field.Name.TrimStart('<').Split('>')[0];
            var mutable = field.IsInitOnly ? [] : new[] { $"{name}: mutable" };
            return mutable.Concat(ValueViolations(field.FieldType, name));
        });

    private static IEnumerable<string> ValueViolations(Type type, string name)
    {
        var value = Nullable.GetUnderlyingType(type) ?? type;
        if (value == typeof(float))
        {
            return [$"{name}: float"];
        }

        if (value == typeof(double))
        {
            return [$"{name}: double"];
        }

        if (value.IsGenericType && value.GetGenericTypeDefinition() == typeof(ImmutableArray<>))
        {
            return ValueViolations(value.GetGenericArguments()[0], $"{name}[]");
        }

        if (!value.IsValueType)
        {
            return [$"{name}: reference"];
        }

        return value.IsPrimitive || value.IsEnum ? [] : FieldViolations(value, $"{name}.");
    }

    // What the compiler writes for a record or an auto-property is not logic.
    private static bool IsBusinessMethod(MethodInfo method) =>
        method.GetCustomAttribute<CompilerGeneratedAttribute>() is null
        && !(method.IsStatic && RegistrationMethods.Contains(method.Name));

    private static bool GivesWriteAccess(Type type)
    {
        if (type.IsInterface && typeof(IOwnerWriteAccess).IsAssignableFrom(type))
        {
            return true;
        }

        return type.HasElementType
            ? GivesWriteAccess(type.GetElementType()!)
            : type.IsGenericType && type.GetGenericArguments().Any(GivesWriteAccess);
    }
}
