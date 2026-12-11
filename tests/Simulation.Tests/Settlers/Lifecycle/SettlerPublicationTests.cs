using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class SettlerPublicationTests
{
    // Steps of 60 seconds from 06:00: the first day closes after 18 hours and each later one 24 hours after.
    private const long FirstDayClose = 1_080;
    private const long StepsPerDay = 1_440;

    private static readonly Calendar Calendar = new(60, 15, 6 * 3_600);
    private static readonly SettlerNames Names = new(["Ada"], ["Leo"], ["Ari"]);

    // CA-83: years after a death the sheet still says who they were, with the id of when they lived.
    [Fact]
    public void Publish_AfterADeath_KeepsNameParentsPartnerAndId()
    {
        var world = new World();
        var mother = world.Add(Sex.Female, -9_000);
        var father = world.Add(Sex.Male, -9_000);
        var child = world.Add(Sex.Female, -7_000, mother, father);
        var partner = world.Add(Sex.Male, -7_000);
        world.Settlers.SetPartner(child, partner);
        world.Settlers.SetPartner(partner, child);
        world.Take(1, publication => Assert.Contains(
            publication.Shared<LivingSheets>()[0].Sheets, sheet => sheet.Id == child));

        world.Die(child, step: 2, DeathCauses.NaturalCauses);
        world.Settlers.SetPartner(partner, father);
        var born = world.Add(Sex.Female, 0, mother, father);

        world.Take(Close(400), publication =>
        {
            var dead = Assert.Single(publication.Shared<DeceasedRegister>()[0].Sheets);
            Assert.Equal(new SettlerSheet(child, "Ada", Sex.Female, Orientation.Heterosexual, mother, father, partner), dead.Settler);
            Assert.NotEqual(child, born);
            Assert.DoesNotContain(publication.Shared<LivingSheets>()[0].Sheets, sheet => sheet.Id == child);
        });
    }

    // CA-67 and CA-17 (data).
    [Fact]
    public void Publish_APregnantSettler_SaysSoWithNoDueDate()
    {
        var world = new World();
        var mother = world.Add(Sex.Female, -9_000, orientation: Orientation.Bisexual);
        var father = world.Add(Sex.Male, -9_000);
        world.Pregnancies.Start(mother, new Pregnancy(father, new Ratio(300, 1)));

        world.Take(1, publication =>
        {
            var row = publication.Rows<LivingSettlerRow>()[0];
            Assert.Equal(mother, row.Id);
            Assert.True(row.IsPregnant);
            Assert.Equal(LifeStageId.Adulthood, row.Stage);
            Assert.Equal(SettlerAge.YearsAt(World.CounterAt(1), new Ratio(-9_000, 1)), row.AgeYears);
            var sheet = publication.Shared<LivingSheets>()[0].Sheets[0];
            Assert.Equal(Sex.Female, sheet.Sex);
            Assert.Equal(Orientation.Bisexual, sheet.Orientation);
        });
        Assert.DoesNotContain(
            PublishedPropertyNames(),
            name => name.Contains("Due", StringComparison.Ordinal) || name.Contains("Expect", StringComparison.Ordinal));
    }

    [Fact]
    public void Publish_ADeadSettler_SaysWhenAtWhatAgeOfWhatAndTheTree()
    {
        var world = new World();
        var settler = world.Add(Sex.Male, -1_461);
        world.Die(settler, step: 5, DeathCauses.WaterDeprivation);

        world.Take(6, publication =>
        {
            var dead = publication.Shared<DeceasedRegister>()[0].Sheets[0];
            var record = world.Settlers.Get(settler);
            Assert.Equal(record.Death.Counter, dead.DiedAtCounter);
            Assert.Equal(record.Death.AgeYears, dead.AgeAtDeathYears);
            Assert.Equal("reasons.lifecycle.water_deprivation", dead.CauseKey);
            Assert.Equal(FuneraryTreeState.None, dead.Tree);
            Assert.Equal(0, publication.Rows<LivingSettlerRow>().Length);
        });
    }

    // CA-68 (data).
    [Fact]
    public void Publish_TheSummary_CountsStagesYesterdayAndTheMeanAgeAtDeath()
    {
        var world = new World();
        var mother = world.Add(Sex.Female, -14_610); // 40 years
        var father = world.Add(Sex.Male, -1_461 * 5); // 20 years
        var old = world.Add(Sex.Male, -1_461 * 15); // 60 years
        var other = world.Add(Sex.Male, -1_461 * 10); // 40 years

        // A birth at the close of day 2, and two deaths during day 3.
        world.Add(Sex.Female, World.CounterAt(Close(2)), mother, father);
        world.Die(old, Close(2) + 10, DeathCauses.NaturalCauses);
        world.Die(other, Close(2) + 10, DeathCauses.NaturalCauses);
        var meanAge = (ToDouble(world.Settlers.Get(old).Death.AgeYears) + ToDouble(world.Settlers.Get(other).Death.AgeYears)) / 2;

        world.Take(Close(2) + 20, publication =>
        {
            var summary = publication.Rows<LifecycleSummaryRow>()[0];
            Assert.Equal((1, 0, 2, 0, 0), (summary.Childhood, summary.Adolescence, summary.Adulthood, summary.Maturity, summary.OldAge));
            Assert.Equal((1, 0), (summary.BirthsYesterday, summary.DeathsYesterday));
            Assert.Equal(2, summary.Deceased);
            Assert.Equal(meanAge, summary.MeanAgeAtDeathYears, 9);
        });
        world.Take(Close(3) + 1, publication =>
        {
            var summary = publication.Rows<LifecycleSummaryRow>()[0];
            Assert.Equal((0, 2), (summary.BirthsYesterday, summary.DeathsYesterday));
        });
        world.Take(Close(4) + 1, publication =>
        {
            var summary = publication.Rows<LifecycleSummaryRow>()[0];
            Assert.Equal((0, 0), (summary.BirthsYesterday, summary.DeathsYesterday));
        });
    }

    [Fact]
    public void Publish_OnTheFirstDay_CountsNoBirthOfTheFounders()
    {
        var world = new World();
        world.Add(Sex.Female, 0);

        world.Take(1, publication =>
        {
            var summary = publication.Rows<LifecycleSummaryRow>()[0];
            Assert.Equal((0, 0, 0.0), (summary.BirthsYesterday, summary.Deceased, summary.MeanAgeAtDeathYears));
        });
    }

    // ADR-0010 D6: the dead are not copied step by step.
    [Fact]
    public void Publish_WithoutChanges_SharesTheSameSheetsAndRegister()
    {
        var world = new World();
        var first = world.Add(Sex.Female, -9_000);
        var second = world.Add(Sex.Male, -9_000);
        world.Add(Sex.Male, -9_000);
        world.Die(first, 2, DeathCauses.NaturalCauses);
        DeceasedRegister? register = null;
        LivingSheets? living = null;
        world.Take(3, publication =>
        {
            register = publication.Shared<DeceasedRegister>()[0];
            living = publication.Shared<LivingSheets>()[0];
        });

        world.Take(4, publication =>
        {
            Assert.Same(register, publication.Shared<DeceasedRegister>()[0]);
            Assert.Same(living, publication.Shared<LivingSheets>()[0]);
        });

        world.Die(second, 5, DeathCauses.NaturalCauses);
        world.Take(6, publication =>
        {
            var grown = publication.Shared<DeceasedRegister>()[0];
            Assert.NotSame(register, grown);
            Assert.Same(register!.Sheets[0], grown.Sheets[0]);
            Assert.Equal(2, grown.Sheets.Count);
        });
    }

    [Fact]
    public void Publish_DoesNotChangeTheHash()
    {
        var published = World.Populated();
        var untouched = World.Populated();

        for (var step = 1L; step <= 5; step++)
        {
            published.Take(step, _ => { });
        }

        Assert.Equal(untouched.Hash(), published.Hash());
    }

    [Fact]
    public void Data_DeclaresTheCadenceOfEachPublishedDatum()
    {
        var path = Path.Combine(DataFolderTests.Find(), LifecycleDataBindings.DataPath);
        using var data = JsonDocument.Parse(
            File.ReadAllText(path),
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });

        var cadences = data.RootElement.GetProperty("publication_cadence").EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetString());

        Assert.All(["age", "stage", "pregnancy", "summary"], name => Assert.Equal("step", cadences[name]));
        Assert.All(["identity", "death"], name => Assert.Equal("daily", cadences[name]));
        Assert.Equal(6, cadences.Count);
    }

    private static long Close(long day) => FirstDayClose + ((day - 1) * StepsPerDay);

    private static double ToDouble(Ratio value) => (double)value.Numerator / value.Denominator;

    private static string[] PublishedPropertyNames() =>
    [
        .. new[]
        {
            typeof(LivingSettlerRow), typeof(SettlerSheet), typeof(DeceasedSheet), typeof(LifecycleSummaryRow),
        }.SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance)).Select(p => p.Name),
    ];

    private sealed class FakeDeclineAges : IDeclineAges
    {
        public Ratio DeclineStartAgeYears => new(50, 1);

        public Ratio StrongDeclineAgeYears => new(65, 1);
    }

    private sealed class World
    {
        private readonly PublisherRegistry _registry = new();
        private readonly LifecycleSavableState _state;

        public World()
        {
            _state = new LifecycleSavableState(Settlers, Pregnancies, Names);
            var stages = new LifeStageResolver(DeathRiskTests.DefinitionWith(new Ratio(1, 2)), new FakeDeclineAges());
            _registry.Register(new SettlerPublication(
                new LifecycleViewSources(Settlers, Pregnancies, stages, Calendar, _state.NameOf)));
        }

        public SettlerTable Settlers { get; } = new();

        public PregnancyTable Pregnancies { get; } = new();

        public static World Populated()
        {
            var world = new World();
            var mother = world.Add(Sex.Female, -9_000);
            var father = world.Add(Sex.Male, -9_000);
            var dead = world.Add(Sex.Male, -9_000);
            world.Pregnancies.Start(mother, new Pregnancy(father, new Ratio(300, 1)));
            world.Die(dead, 1, DeathCauses.NaturalCauses);
            return world;
        }

        public SettlerId Add(
            Sex sex, long birth, SettlerId mother = default, SettlerId father = default,
            Orientation orientation = Orientation.Heterosexual) =>
            Add(sex, new Ratio(birth, 1), mother, father, orientation);

        public SettlerId Add(
            Sex sex, Ratio birth, SettlerId mother = default, SettlerId father = default,
            Orientation orientation = Orientation.Heterosexual)
        {
            var list = sex == Sex.Female ? NameList.Female : NameList.Male;
            return Settlers.Add(new NewSettler(sex, orientation, new NameRef(list, 0), birth, mother, father));
        }

        public static Ratio CounterAt(long step) => NaturalDays.At(Calendar, step);

        public void Die(SettlerId settler, long step, string cause)
        {
            var counter = CounterAt(step);
            var age = SettlerAge.YearsAt(counter, Settlers.Get(settler).BirthCounter);
            Settlers.MarkDeceased(settler, new Death(counter, age, DeathCauses.CodeOf(cause)));
        }

        public void Take(long step, Action<StepPublication> read)
        {
            var date = Calendar.DateAt(step);
            _registry.Publish(new StepContext(step, 60, date, date, step, CounterAt(step), ClosesDay: false));
            Assert.True(_registry.View.TryTakeNext(out var publication));
            read(publication);
            _registry.View.Release(publication);
        }

        public byte[] Hash() => SavableStateRoundTrip.Hashed(_state);
    }
}
