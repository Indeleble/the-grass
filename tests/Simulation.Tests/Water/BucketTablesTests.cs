using System;
using System.Reflection;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

public sealed class BucketTablesTests
{
    private const int Q16 = 16;
    private const double One = 1 << Q16;
    private const double MaxError = 1.0 / (1 << 15);
    private const long Range = 16L << Q16;

    private static readonly BucketTables Tables = new();

    // Reference at double precision, from DetMath so the test stays off Math.Exp.
    private static double Phi(double x) => x == 0 ? 1.0 : (1.0 - DetMath.Exp(-x)) / x;

    private static double Psi(double x) => x == 0 ? 0.5 : (x - 1.0 + DetMath.Exp(-x)) / (x * x);

    [Fact]
    public void Phi_and_psi_stay_within_the_error_bound_on_a_fine_mesh()
    {
        // 4099 is coprime with the table step, so the mesh visits points between the entries.
        for (long x = 0; x < Range; x += 4099)
        {
            var real = x / One;
            Assert.True(Math.Abs((Tables.PhiQ16(x) / One) - Phi(real)) <= MaxError, $"phi at {real}");
            Assert.True(Math.Abs((Tables.PsiQ16(x) / One) - Psi(real)) <= MaxError, $"psi at {real}");
        }
    }

    [Theory]
    [InlineData(16.0)]
    [InlineData(40.0)]
    [InlineData(1000.0)]
    public void Beyond_the_table_phi_is_the_inverse_of_x_and_psi_follows_the_exact_asymptote(double x)
    {
        var xQ16 = (long)(x * One);

        Assert.True(Math.Abs((Tables.PhiQ16(xQ16) / One) - (1.0 / x)) <= MaxError);
        Assert.True(Math.Abs((Tables.PsiQ16(xQ16) / One) - ((x - 1.0) / (x * x))) <= MaxError);
    }

    [Fact]
    public void Zero_gives_phi_one_and_psi_one_half()
    {
        Assert.Equal(1 << Q16, Tables.PhiQ16(0));
        Assert.Equal(1 << (Q16 - 1), Tables.PsiQ16(0));
    }

    [Fact]
    public void A_negative_x_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Tables.PhiQ16(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Tables.PsiQ16(-1));
    }

    [Fact]
    public void Both_are_non_increasing()
    {
        long previousPhi = Tables.PhiQ16(0);
        long previousPsi = Tables.PsiQ16(0);
        for (long x = 0; x < Range * 2; x += 977)
        {
            var phi = Tables.PhiQ16(x);
            var psi = Tables.PsiQ16(x);
            // One Q16 unit of rounding noise is allowed: the asymptote past the table is computed in two divisions.
            Assert.True(phi <= previousPhi + 1 && psi <= previousPsi + 1, $"at {x}");
            previousPhi = phi;
            previousPsi = psi;
        }
    }

    [Fact]
    public void Golden_vector_of_the_two_tables()
    {
        // Changing the tables changes results: raise the version when this vector changes (ADR-0004 D11).
        Assert.Equal(EntriesPerTable, BucketTables.EntryCount);
        Assert.Equal(GoldenChecksum, Checksum(Tables));
    }

    [Theory]
    [InlineData("_phiQ16")]
    [InlineData("_psiQ16")]
    public void The_golden_vector_notices_a_change_in_the_last_entry(string table)
    {
        var changed = new BucketTables();
        Entries(changed, table)[EntriesPerTable - 1]++;

        Assert.NotEqual(GoldenChecksum, Checksum(changed));
    }

    private const int EntriesPerTable = (16 * 256) + 1;

    private static int[] Entries(BucketTables tables, string field) =>
        (int[])typeof(BucketTables)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(tables)!;

    private static long Checksum(BucketTables tables)
    {
        // Read from the arrays: at x = 16 the public reads use the asymptote and never touch the last entry.
        var phi = Entries(tables, "_phiQ16");
        var psi = Entries(tables, "_psiQ16");
        long checksum = 0;
        for (var entry = 0; entry < EntriesPerTable; entry++)
        {
            checksum = unchecked((checksum * 1_000_003) + phi[entry]);
            checksum = unchecked((checksum * 1_000_003) + psi[entry]);
        }

        return checksum;
    }

    // Taken from the first run in which the error-bound test above was green.
    private const long GoldenChecksum = 4440197764152527838;
}
