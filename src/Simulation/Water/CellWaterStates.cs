using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The state of a cell for the day (hydrology, «Estados y transiciones»).</summary>
public enum CellWaterState : byte
{
    Dry,
    Damp,
    Wet,
    Flooded,
}

/// <summary>The moisture of the soil by cell, in percent, until the photo of H exists (historia 025).</summary>
public interface ICellMoisture
{
    double PercentAt(CellIndex cell);
}

/// <summary>
/// The states of the last day evaluated and the game days each cell has been without visible water (hydrology F0,
/// step 7; W10). Evaluated once per game day on the photo of its last step: the calendar factor does not enter.
/// </summary>
public sealed class CellWaterStates
{
    /// <summary>The days without visible water of a cell that has had none since the game began.</summary>
    public const int NeverWet = int.MaxValue;

    // Universal: a unit of elevation is 0.1 mm.
    private const int UnitsPerMetre = (int)CpuWaterSolver.UnitsPerElevationUnit * 10_000;

    // Digits kept before rounding the visible depth up, so that 0.05 m is an exact number of units.
    private const int RoundingDigits = 6;

    private readonly CellWaterState[] _states;
    private readonly int[] _daysWithoutSheet;
    private readonly int _visibleUnits;
    private readonly double _dryMaxMoisturePct;
    private readonly int _mudStripDays;

    public CellWaterStates(GridShape shape, double visibleMinDepthM, double dryMaxMoisturePct, int mudStripDays)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(visibleMinDepthM);
        ArgumentOutOfRangeException.ThrowIfNegative(dryMaxMoisturePct);
        ArgumentOutOfRangeException.ThrowIfNegative(mudStripDays);

        _states = new CellWaterState[shape.CellCount];
        _daysWithoutSheet = new int[shape.CellCount];
        Array.Fill(_daysWithoutSheet, NeverWet);
        _visibleUnits = VisibleUnits(visibleMinDepthM);
        _dryMaxMoisturePct = dryMaxMoisturePct;
        _mudStripDays = mudStripDays;
    }

    public CellWaterState At(CellIndex cell) => _states[cell.Value];

    /// <summary>0 if the cell had visible water on the last day evaluated; <see cref="NeverWet"/> if never.</summary>
    public int DaysWithoutSheetAt(CellIndex cell) => _daysWithoutSheet[cell.Value];

    /// <summary>The first <c>dias_franja_barro</c> game days without visible water (W10).</summary>
    public bool IsInMudStrip(CellIndex cell)
    {
        var days = _daysWithoutSheet[cell.Value];

        return days >= 1 && days <= _mudStripDays;
    }

    /// <summary>The least water a cell holds when its sheet is seen, rounded up.</summary>
    internal static int VisibleUnits(double visibleMinDepthM) =>
        (int)Math.Ceiling(Math.Round(visibleMinDepthM * UnitsPerMetre, RoundingDigits));

    /// <param name="flood">Which cells are Flooded; none without it.</param>
    internal void Evaluate(WaterSheet photo, ICellMoisture moisture, FloodStates? flood = null)
    {
        ArgumentNullException.ThrowIfNull(photo);
        ArgumentNullException.ThrowIfNull(moisture);
        if (photo.Water.Length != _states.Length)
        {
            throw new ArgumentException(
                $"A photo of {photo.Water.Length} cells cannot be evaluated on a map of {_states.Length}.", nameof(photo));
        }

        var water = photo.Water.Span;
        flood?.Evaluate(water, _visibleUnits, _states);
        for (var index = 0; index < _states.Length; index++)
        {
            var cell = new CellIndex(index);
            var visible = water[index] >= _visibleUnits;
            _states[index] = visible ? WithSheet(index, flood) : WithoutSheet(moisture.PercentAt(cell));
            _daysWithoutSheet[index] = visible ? 0 : OneMoreDay(_daysWithoutSheet[index]);
        }
    }

    internal void WriteState(ICanonicalWriter writer)
    {
        writer.WriteCount(_states.Length);
        for (var index = 0; index < _states.Length; index++)
        {
            writer.Write((byte)_states[index]);
            writer.Write(_daysWithoutSheet[index]);
        }
    }

    // Replaces the states only once the whole list has been read.
    internal void ReadState(ICanonicalReader reader)
    {
        WaterSectionFormat.ExpectCount(reader, _states.Length, "cell states");
        var states = new CellWaterState[_states.Length];
        var days = new int[_states.Length];
        for (var index = 0; index < states.Length; index++)
        {
            var state = (CellWaterState)reader.ReadByte();
            states[index] = Enum.IsDefined(state) ? state : throw WaterSectionFormat.Corrupt("cell state", (int)state);
            days[index] = (int)WaterSectionFormat.AtLeast(reader.ReadInt32(), 0, "days without visible water");
        }

        states.CopyTo(_states, 0);
        days.CopyTo(_daysWithoutSheet, 0);
    }

    // A cell that never had water stays that way rather than counting from the start of the game.
    private static int OneMoreDay(int days) => days == NeverWet ? NeverWet : days + 1;

    private static CellWaterState WithSheet(int cell, FloodStates? flood) =>
        flood?.IsFlooded(cell) == true ? CellWaterState.Flooded : CellWaterState.Wet;

    private CellWaterState WithoutSheet(double moisturePct) =>
        moisturePct >= _dryMaxMoisturePct ? CellWaterState.Damp : CellWaterState.Dry;
}
