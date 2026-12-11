using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;

namespace TheGrass.Simulation.Commands;

/// <summary>What a command type declares about itself when it is registered (ADR-0003 D10).</summary>
public sealed record CommandDeclaration(
    string TextId, int Version, ApplyStage Stage, ImmutableArray<CommandOrigin> Origins);

/// <summary>A registered command type.</summary>
public sealed record CommandRegistration(CommandDeclaration Declaration, Type CommandType, Type OwnerType);

/// <summary>
/// Checks the fields of one command: returns why it is malformed, or null. It receives only the command, so
/// that it cannot depend on the state, which is validated by the owner when the command applies (ADR-0003 D2).
/// </summary>
public delegate string? CommandShapeCheck<TCommand>(in TCommand command)
    where TCommand : struct;

/// <summary>The command types of a game, registered at start-up and closed before the first step.</summary>
public sealed partial class CommandTypeRegistry
{
    private const string BirthsTypeId = "lifecycle.give_birth";
    private const int FirstVersion = 1;
    private const int MillisecondsPerSecond = 1_000;

    // Only looked up, never iterated.
    private readonly Dictionary<Type, Entry> _byType = [];
    private readonly Dictionary<string, Entry> _byTextId = new(StringComparer.Ordinal);
    private readonly List<CommandRegistration> _registrations = [];
    private readonly int? _stepMilliseconds;
    private bool _isClosed;

    /// <summary>A registry for a game without timed commands.</summary>
    public CommandTypeRegistry()
    {
    }

    /// <summary>A registry that also takes timed commands, whose instant has to fall within a step.</summary>
    public CommandTypeRegistry(int worldStepSeconds) =>
        _stepMilliseconds = checked(worldStepSeconds * MillisecondsPerSecond);

    /// <summary>
    /// Registers a command type with the check of its shape. Throws <see cref="ArgumentException"/> on a text
    /// id that is not <c>&lt;system&gt;.&lt;name&gt;</c>, on no allowed origin and on the Births stage for any type
    /// but <c>lifecycle.give_birth</c>,
    /// <see cref="ArgumentOutOfRangeException"/> on a version below 1 and
    /// <see cref="InvalidOperationException"/> on a repeated id or type, on a timed type in a registry without a
    /// world step and once closed.
    /// </summary>
    public void Register<TCommand, TOwner>(CommandDeclaration declaration, CommandShapeCheck<TCommand> shapeCheck)
        where TCommand : struct, ICommand<TOwner>
    {
        RejectIfClosed(declaration.TextId);
        RejectMalformed(declaration);
        RejectBirthsStageForOthers(declaration);
        RejectRepeated(declaration.TextId, typeof(TCommand));

        var registration = new CommandRegistration(declaration, typeof(TCommand), typeof(TOwner));
        var check = RejectingUnsetArrays(RejectingInstantOutsideStep(declaration.TextId, shapeCheck));
        var entry = new Entry(registration, check);
        _byType.Add(typeof(TCommand), entry);
        _byTextId.Add(declaration.TextId, entry);
        _registrations.Add(registration);
    }

    /// <summary>Every registered type, in the order of registration.</summary>
    public IReadOnlyList<CommandRegistration> Registrations => _registrations.AsReadOnly();

    /// <summary>Ends the registration.</summary>
    public void Close() => _isClosed = true;

    public CommandRegistration Get(Type commandType) =>
        _byType.TryGetValue(commandType, out var entry)
            ? entry.Registration
            : throw new KeyNotFoundException($"Command type '{commandType.Name}' is not registered.");

    public CommandRegistration Get(string textId) =>
        _byTextId.TryGetValue(textId, out var entry)
            ? entry.Registration
            : throw new KeyNotFoundException($"Command '{textId}' is not registered.");

    /// <summary>
    /// Checks the shape of a command an emitter of <paramref name="origin"/> is about to send, without reading
    /// any state. A failure is a programming error of the emitter and throws <see cref="ArgumentException"/>, or
    /// <see cref="ArgumentOutOfRangeException"/> for an instant outside the step.
    /// </summary>
    public CommandRegistration CheckShape<TCommand>(CommandOrigin origin, in TCommand command)
        where TCommand : struct
    {
        if (!_byType.TryGetValue(typeof(TCommand), out var entry))
        {
            throw new ArgumentException(
                $"Command type '{typeof(TCommand).Name}' is not registered.", nameof(command));
        }

        var declaration = entry.Registration.Declaration;
        if (!declaration.Origins.Contains(origin))
        {
            throw new ArgumentException(
                $"Command '{declaration.TextId}' cannot be sent by origin {origin}.", nameof(origin));
        }

        var flaw = ((CommandShapeCheck<TCommand>)entry.ShapeCheck)(in command);
        return flaw is null
            ? entry.Registration
            : throw new ArgumentException($"Command '{declaration.TextId}' is malformed: {flaw}.", nameof(command));
    }

    private CommandShapeCheck<TCommand> RejectingInstantOutsideStep<TCommand>(
        string textId, CommandShapeCheck<TCommand> next)
        where TCommand : struct
    {
        var timing = CommandTiming<TCommand>.Read;
        if (timing is null)
        {
            return next;
        }

        var limit = _stepMilliseconds ?? throw new InvalidOperationException(
            $"Command '{textId}' is timed, and this registry was given no world step.");

        // Thrown here rather than returned as a flaw, so that the caller learns it is a matter of range.
        return (in TCommand command) =>
        {
            var instant = timing(in command).InstantMs;
            return instant >= 0 && instant < limit
                ? next(in command)
                : throw new ArgumentOutOfRangeException(
                    nameof(command), instant, $"Command '{textId}' needs an instant from 0 to {limit - 1} ms.");
        };
    }

    // An array left at default is never a valid command, whatever its type: it is refused before the check of the
    // type, which would crash on reading it. Only the command's own fields are looked at.
    private static CommandShapeCheck<TCommand> RejectingUnsetArrays<TCommand>(CommandShapeCheck<TCommand> shapeCheck)
        where TCommand : struct
    {
        var check = shapeCheck;
        foreach (var field in typeof(TCommand).GetFields(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (field.FieldType.IsGenericType
                && field.FieldType.GetGenericTypeDefinition() == typeof(ImmutableArray<>))
            {
                check = RequiringSet(field, check);
            }
        }

        return check;
    }

    // Compiled at registration, so that reading the field at every emission neither reflects nor boxes.
    private static CommandShapeCheck<TCommand> RequiringSet<TCommand>(
        FieldInfo array, CommandShapeCheck<TCommand> next)
        where TCommand : struct
    {
        var command = Expression.Parameter(typeof(TCommand).MakeByRefType());
        var isDefault = Expression.Property(
            Expression.Field(command, array), nameof(ImmutableArray<int>.IsDefault));
        var isUnset = Expression.Lambda<FieldTest<TCommand>>(isDefault, command).Compile();

        // The field behind a property is named <Property>k__BackingField.
        var flaw = $"array '{array.Name.TrimStart('<').Split('>')[0]}' is unset";
        return (in TCommand sent) => isUnset(in sent) ? flaw : next(in sent);
    }

    private void RejectIfClosed(string textId)
    {
        if (_isClosed)
        {
            throw new InvalidOperationException($"Command '{textId}' cannot be registered: the registry is closed.");
        }
    }

    private static void RejectMalformed(CommandDeclaration declaration)
    {
        if (!TextIdForm().IsMatch(declaration.TextId))
        {
            throw new ArgumentException(
                $"Command id '{declaration.TextId}' is not of the form <system>.<name>.", nameof(declaration));
        }

        if (declaration.Version < FirstVersion)
        {
            throw new ArgumentOutOfRangeException(
                nameof(declaration), declaration.Version,
                $"Command '{declaration.TextId}' needs a version of {FirstVersion} or more.");
        }

        if (declaration.Origins.IsDefaultOrEmpty)
        {
            throw new ArgumentException(
                $"Command '{declaration.TextId}' allows no origin, so nobody could send it.", nameof(declaration));
        }
    }

    // The list of the Births stage is closed (ADR-0003 D4): a technical id, not a balance value.
    private static void RejectBirthsStageForOthers(CommandDeclaration declaration)
    {
        if (declaration.Stage == ApplyStage.Births && declaration.TextId != BirthsTypeId)
        {
            throw new ArgumentException(
                $"Command '{declaration.TextId}' cannot declare the Births stage: only '{BirthsTypeId}' can.",
                nameof(declaration));
        }
    }

    private void RejectRepeated(string textId, Type commandType)
    {
        if (_byTextId.ContainsKey(textId))
        {
            throw new InvalidOperationException($"Command '{textId}' is registered twice.");
        }

        if (_byType.TryGetValue(commandType, out var other))
        {
            throw new InvalidOperationException(
                $"Command '{textId}' cannot be registered: type '{commandType.Name}' is already registered as "
                + $"'{other.Registration.Declaration.TextId}'.");
        }
    }

    // Lowercase ASCII, digits and '_' on both sides of one dot. \z, because $ accepts a final newline.
    [GeneratedRegex(@"\A[a-z0-9_]+\.[a-z0-9_]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex TextIdForm();

    private delegate bool FieldTest<TCommand>(in TCommand command);

    private sealed record Entry(CommandRegistration Registration, Delegate ShapeCheck);
}
