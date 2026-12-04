using System;
using System.Diagnostics.CodeAnalysis;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Content;

/// <summary>Converts the numbers of one file into exact amounts from their text (ADR-0004, D4).</summary>
public sealed class QuantityConverter(string file, JsoncDocument document)
{
    public bool TryVolume(string jsonPointer, out Volume volume, [NotNullWhen(false)] out ContentError? error) =>
        throw new NotImplementedException($"{file} {jsonPointer} {document}");

    public bool TryWater(string jsonPointer, out WaterVolume water, [NotNullWhen(false)] out ContentError? error) =>
        throw new NotImplementedException();

    public bool TryMass(string jsonPointer, out Mass mass, [NotNullWhen(false)] out ContentError? error) =>
        throw new NotImplementedException();

    public bool TryDuration(string jsonPointer, out Duration duration, [NotNullWhen(false)] out ContentError? error) =>
        throw new NotImplementedException();

    public bool TryFactor(string jsonPointer, out Ratio factor, [NotNullWhen(false)] out ContentError? error) =>
        throw new NotImplementedException();

    public bool TryReal(string jsonPointer, out double real, [NotNullWhen(false)] out ContentError? error) =>
        throw new NotImplementedException();
}
