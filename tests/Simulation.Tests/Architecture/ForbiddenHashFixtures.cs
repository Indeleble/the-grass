using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

namespace TheGrass.Simulation.Tests.Architecture;

// Deliberate violations and look-alikes: they only exist so the IL tracking has something to follow.

// A text held where its static type no longer says so.
internal static class ErasedTextHashFixture
{
    public static int InObjectLocal(string text)
    {
        object held = text;
        return held.GetHashCode();
    }

    public static int LiteralInObjectLocal()
    {
        object held = "a";
        return held.GetHashCode();
    }

    public static int AssignedInOneBranch(bool first, string text, object other)
    {
        object held = other;
        if (first)
        {
            held = text;
        }

        return held.GetHashCode();
    }

    // The store comes after the hash in the IL, and reaches it through the back edge.
    public static int AssignedLaterInALoop(string text, object other)
    {
        object held = other;
        var sum = 0;
        for (var turn = 0; turn < 2; turn++)
        {
            sum += held.GetHashCode();
            held = text;
        }

        return sum;
    }

    public static int InReassignedObjectParameter(object held, string text)
    {
        held = text;
        return held.GetHashCode();
    }

    public static int CopiedBetweenLocals(string text)
    {
        object first = text;
        object second = first;
        return second.GetHashCode() + first.GetHashCode();
    }

    public static int InGenericLocal<T>(string text)
    {
        T held = (T)(object)text;
        return held!.GetHashCode();
    }

    public static int AsGenericArgument(string text) => GenericHasher.Of(text);

    public static int AsReferenceConstrainedArgument(string text) => GenericHasher.OfReference(text);

    public static Func<string, int> AsGenericDelegate() => GenericHasher.Of<string>;

    public static int InGenericType(string text) => new GenericHolder<string>(text).Hash();
}

internal static class ErasedNumberHashFixture
{
    public static int InObjectLocal(int number)
    {
        object held = number;
        return held.GetHashCode();
    }

    public static int AsGenericArgument(int number) => GenericHasher.Of(number);

    public static int InGenericType(int number) => new GenericHolder<int>(number).Hash();

    public static int GenericThatDoesNotHash(string text) => GenericHasher.Ignore(text);

    // The local that held the text is not the one that is hashed.
    public static int NextToATextLocal(string text, object other)
    {
        object held = text;
        object hashed = other;
        return hashed.GetHashCode() + (held is null ? 0 : 1);
    }
}

internal static class GenericHasher
{
    public static int Of<T>(T value) => value!.GetHashCode();

    public static int OfReference<T>(T value)
        where T : class => value.GetHashCode();

    public static int Ignore<T>(T value) => value is null ? 0 : 1;
}

internal sealed class GenericHolder<T>(T value)
{
    public int Hash() => value!.GetHashCode();
}

internal static class ComparerInterfaceHashFixture
{
    public static int Generic(string text) => ((IEqualityComparer<string>)StringComparer.Ordinal).GetHashCode(text);

    public static int GenericFromAParameter(IEqualityComparer<string> comparer, string text) => comparer.GetHashCode(text);

    public static Func<string, int> GenericAsDelegate(IEqualityComparer<string> comparer) => comparer.GetHashCode;

    public static int NonGeneric(string text) => ((IEqualityComparer)StringComparer.Ordinal).GetHashCode(text);

    public static int NonGenericFromAParameter(IEqualityComparer comparer, string text) => comparer.GetHashCode(text);

    public static int NonGenericOverATextTuple(IEqualityComparer comparer, string text) => comparer.GetHashCode((text, 1));
}

internal static class AllowedComparerInterfaceFixture
{
    public static int OfNumbers(IEqualityComparer<int> comparer, int number) => comparer.GetHashCode(number);

    public static int NonGenericOfANumber(IEqualityComparer comparer, int number) => comparer.GetHashCode(number);

    public static bool Equality(IEqualityComparer<string> comparer, string text) => comparer.Equals(text, text);
}

internal static class TextHolderHashFixture
{
    public static int Tuple(string text) => (text, 1).GetHashCode();

    public static int TupleParameter((int Count, string Name) pair) => pair.GetHashCode();

    public static int NestedTuple(((string Name, int Count) Inner, int Outer) pair) => pair.GetHashCode();

    public static int LongTuple(string text) => (1, 2, 3, 4, 5, 6, 7, text).GetHashCode();

    public static int NullableTuple((string Name, int Count)? pair) => pair.GetHashCode();

    public static int ReferenceTuple(Tuple<string, int> pair) => pair.GetHashCode();

    public static int BoxedTuple(string text)
    {
        object held = (text, 1);
        return held.GetHashCode();
    }

    public static int TupleAsGenericArgument(string text) => GenericHasher.Of((text, 1));

    public static int Record(PlainRecordFixture record) => record.GetHashCode();

    public static int RecordStruct(PlainRecordStructFixture record) => record.GetHashCode();

    public static int RecordInObjectLocal(PlainRecordFixture record)
    {
        object held = record;
        return held.GetHashCode();
    }

    public static Func<int> RecordAsDelegate(PlainRecordFixture record) => record.GetHashCode;

    public static int RecordHoldingATuple(WrappingRecordFixture record) => record.GetHashCode();

    public static int RecordInheritingTheText(DerivedTextRecordFixture record) => record.GetHashCode();

    public static int GenericRecord(GenericRecordFixture<string> record) => record.GetHashCode();
}

internal static class AllowedHolderHashFixture
{
    public static int NumberTuple(int number) => (number, number).GetHashCode();

    public static int NumberRecord(NumberRecordFixture record) => record.GetHashCode();

    public static int GenericRecord(GenericRecordFixture<int> record) => record.GetHashCode();

    // Its hand-written hash is scanned on its own, so asking for it is fine.
    public static int RecordWithItsOwnHash(StableHashRecordFixture record) => record.GetHashCode();

    public static int SelfReferencingRecord(LinkRecordFixture record) => record.GetHashCode();

    // The text sits in the base record, behind a hand-written hash.
    public static int RecordOverItsOwnHash(DerivedStableRecordFixture record) => record.GetHashCode();
}

internal record StableBaseRecordFixture(string Name)
{
    public override int GetHashCode() => Name.Length;
}

internal sealed record DerivedStableRecordFixture(string Name, int Count) : StableBaseRecordFixture(Name);

internal sealed record WrappingRecordFixture((string Name, int Count) Pair);

internal record TextRecordFixture(string Name);

internal sealed record DerivedTextRecordFixture(string Name, int Count) : TextRecordFixture(Name);

internal sealed record GenericRecordFixture<T>(T Value);

internal sealed record NumberRecordFixture(int Count);

internal sealed record StableHashRecordFixture(string Name)
{
    public override int GetHashCode() => Name.Length;
}

internal sealed record LinkRecordFixture(LinkRecordFixture? Next, int Count);

internal static class NestedGenericHashFixture
{
    public static int TwoLevels(string text) => GenericRelay.Once(text);

    public static int ThreeLevels(string text) => GenericRelay.Twice(text);

    public static Func<string, int> AsDelegate() => GenericRelay.Once<string>;

    public static int GenericTypeThenGenericMethod(string text) => new RelayingHolder<string>(text).Hash();

    public static int WithinTheSameGenericType(string text) => new SelfCallingHolder<string>(text).Outer();

    public static int Recursive(string text) => GenericRelay.Repeated(text, 2);

    public static int RecursiveWithSwappedParameters(string text) => GenericRelay.Swapping(1, text, 1);

    public static int WrappedInATuple(string text) => GenericRelay.Paired(text);
}

internal static class AllowedNestedGenericFixture
{
    public static int TwoLevels(int number) => GenericRelay.Once(number);

    public static int WithinTheSameGenericType(int number) => new SelfCallingHolder<int>(number).Outer();

    public static int RelayThatDoesNotHash(string text) => GenericRelay.Ignoring(text);

    public static int Recursive(int number) => GenericRelay.Swapping(number, number, 1);
}

internal static class GenericRelay
{
    public static int Once<T>(T value) => GenericHasher.Of(value);

    public static int Twice<T>(T value) => Once(value);

    public static int Ignoring<T>(T value) => GenericHasher.Ignore(value);

    public static int Paired<T>(T value) => GenericHasher.Of((value, 1));

    public static int Repeated<T>(T value, int turns) => turns == 0 ? Once(value) : Repeated(value, turns - 1);

    // Only the first parameter is hashed in this body; the second gets there by trading places.
    public static int Swapping<TFirst, TSecond>(TFirst first, TSecond second, int turns) =>
        turns == 0 ? first!.GetHashCode() : Swapping(second, first, turns - 1);
}

internal sealed class RelayingHolder<T>(T value)
{
    public int Hash() => GenericHasher.Of(value);
}

internal sealed class SelfCallingHolder<T>(T value)
{
    public int Outer() => Inner();

    private int Inner() => value!.GetHashCode();
}

internal static class ForeignGenericHashFixture
{
    public static int Combine(string text) => HashCode.Combine(text);
}

internal static class ComparerOfHolderHashFixture
{
    public static int DefaultOfATuple(string text) => EqualityComparer<(string, int)>.Default.GetHashCode((text, 1));

    public static int DefaultOfARecord(PlainRecordFixture record) =>
        EqualityComparer<PlainRecordFixture>.Default.GetHashCode(record);

    public static int InterfaceOfATuple(IEqualityComparer<(string, int)> comparer, string text) =>
        comparer.GetHashCode((text, 1));

    public static int InterfaceOfARecord(IEqualityComparer<PlainRecordFixture> comparer, PlainRecordFixture record) =>
        comparer.GetHashCode(record);

    public static Func<(string, int), int> DefaultAsDelegate() => EqualityComparer<(string, int)>.Default.GetHashCode;

    public static int GenericDefaultOfATuple(string text) => DefaultHasher.Of((text, 1));
}

internal static class GenericComparerHashFixture
{
    public static int Default(string text) => DefaultHasher.Of(text);

    public static int Interface(IEqualityComparer<string> comparer, string text) => DefaultHasher.Through(comparer, text);

    public static Func<string, int> DefaultAsDelegate() => DefaultHasher.AsDelegate<string>();

    public static int TwoLevels(string text) => DefaultHasher.Relayed(text);

    public static int WrappedInATuple(string text) => DefaultHasher.OfPair(text);

    public static int NonGeneric(IEqualityComparer comparer, string text) => DefaultHasher.ThroughPlain(comparer, text);
}

internal static class AllowedComparerOfNumbersFixture
{
    public static int DefaultOfATuple(int number) => EqualityComparer<(int, int)>.Default.GetHashCode((number, number));

    public static int InterfaceOfARecord(IEqualityComparer<NumberRecordFixture> comparer, NumberRecordFixture record) =>
        comparer.GetHashCode(record);

    public static int RecordWithItsOwnHash(StableHashRecordFixture record) =>
        EqualityComparer<StableHashRecordFixture>.Default.GetHashCode(record);

    public static int GenericDefault(int number) => DefaultHasher.Of(number) + DefaultHasher.OfPair(number);

    public static int GenericNonGeneric(IEqualityComparer comparer, int number) =>
        DefaultHasher.ThroughPlain(comparer, number);

    public static bool GenericEquality(string text) => DefaultHasher.Same(text);
}

internal static class DefaultHasher
{
    public static int Of<T>(T value) => EqualityComparer<T>.Default.GetHashCode(value!);

    public static int OfPair<T>(T value) => EqualityComparer<(T, int)>.Default.GetHashCode((value, 1));

    public static int Through<T>(IEqualityComparer<T> comparer, T value) => comparer.GetHashCode(value!);

    public static Func<T, int> AsDelegate<T>() => value => EqualityComparer<T>.Default.GetHashCode(value!);

    public static int ThroughPlain<T>(IEqualityComparer comparer, T value) => comparer.GetHashCode(value!);

    public static int Relayed<T>(T value) => Of(value);

    public static bool Same<T>(T value) => EqualityComparer<T>.Default.Equals(value, value);
}

internal record GenericBaseRecordFixture<T>(T Value);

// The hash that the compiler writes here calls the one of its generic base.
internal sealed record DerivedFromGenericTextRecordFixture(string Name, int Count) : GenericBaseRecordFixture<string>(Name);

internal static class PlainComparerDelegateFixture
{
    public static Func<object, int> FromAParameter(IEqualityComparer comparer) => comparer.GetHashCode;

    public static Func<object, int> FromAnOrdinalComparer() => ((IEqualityComparer)StringComparer.Ordinal).GetHashCode;
}

internal sealed class InstanceObjectFieldHashFixture
{
    private object _held = 0;

    public int Hash(string text)
    {
        _held = text;
        return _held.GetHashCode();
    }
}

internal sealed class FieldStoredElsewhereHashFixture
{
    private object _held = 0;

    public int Read() => _held.GetHashCode();

    public void Store(string text) => _held = text;
}

internal static class StaticObjectFieldHashFixture
{
    private static object s_held = 0;

    public static void Store(string text) => s_held = text;

    public static int Read() => s_held.GetHashCode();
}

internal sealed class InitializedObjectFieldHashFixture
{
    private readonly object _held = "a";

    public int Read() => _held.GetHashCode();
}

// The copy comes before the store that brings the text in.
internal sealed class CopiedBetweenFieldsHashFixture
{
    private object _first = 0;
    private object _second = 0;

    public int Read() => _second.GetHashCode();

    public void Copy() => _second = _first;

    public void Store(string text) => _first = text;
}

internal sealed class GenericObjectFieldHashFixture<T>
{
    private object? _held;

    public void Store(string text) => _held = text;

    public int Read() => _held!.GetHashCode();
}

internal static class LambdaCaptureHashFixture
{
    public static Func<int> Capture(string text)
    {
        object held = text;
        return () => held.GetHashCode();
    }
}

internal static class IteratorHashFixture
{
    public static IEnumerable<int> Hashes(string text)
    {
        object held = text;
        yield return 0;
        yield return held.GetHashCode();
    }
}

internal static class AsyncHashFixture
{
    public static async Task<int> Hash(string text)
    {
        object held = text;
        await Task.Yield();
        return held.GetHashCode();
    }
}

internal sealed class TupleInObjectFieldHashFixture
{
    private object _held = 0;

    public void Store(string text) => _held = (text, 1);

    public int Read() => _held.GetHashCode();
}

// A field that can be written is hashed through its address, not through a copy of its value.
internal sealed class TupleFieldHashFixture
{
    private (string Name, int Count) _pair;

    public void Store(string text) => _pair = (text, 1);

    public int Read() => _pair.GetHashCode();
}

internal static class AllowedObjectFieldFixture
{
    private static object s_number = 0;
    private static object? s_text;

    public static void Store(int number, string text)
    {
        s_number = number;
        s_text = text;
    }

    // The field that holds the text is not the one that is hashed.
    public static int Read() => s_number.GetHashCode() + (s_text is null ? 0 : 1);
}

// Shapes of IL that the tracking has to get through before it reaches the hashed string.
internal static class ControlFlowHashFixture
{
    public static int AfterSwitch(int selector, string text)
    {
        switch (selector)
        {
            case 0:
                return 1;
            case 1:
                return 2;
            case 2:
                return 3;
            case 3:
                return 4;
            default:
                return text.GetHashCode();
        }
    }

    public static int InsideFilter(string text)
    {
        try
        {
            return int.Parse(text, CultureInfo.InvariantCulture);
        }
        catch (FormatException error) when (error.Message.GetHashCode() > 0)
        {
            return 0;
        }
    }

    public static int InsideFilteredHandler(string text)
    {
        try
        {
            return int.Parse(text, CultureInfo.InvariantCulture);
        }
        catch (FormatException error) when (error.HResult != 0)
        {
            return error.Message.GetHashCode();
        }
    }

    // The hashed local comes after more variables than a one byte index can name.
    public static int BeyondByteVariables(int seed, string text)
    {
        int v000 = seed, v001 = seed, v002 = seed, v003 = seed, v004 = seed, v005 = seed, v006 = seed, v007 = seed;
        int v008 = seed, v009 = seed, v010 = seed, v011 = seed, v012 = seed, v013 = seed, v014 = seed, v015 = seed;
        int v016 = seed, v017 = seed, v018 = seed, v019 = seed, v020 = seed, v021 = seed, v022 = seed, v023 = seed;
        int v024 = seed, v025 = seed, v026 = seed, v027 = seed, v028 = seed, v029 = seed, v030 = seed, v031 = seed;
        int v032 = seed, v033 = seed, v034 = seed, v035 = seed, v036 = seed, v037 = seed, v038 = seed, v039 = seed;
        int v040 = seed, v041 = seed, v042 = seed, v043 = seed, v044 = seed, v045 = seed, v046 = seed, v047 = seed;
        int v048 = seed, v049 = seed, v050 = seed, v051 = seed, v052 = seed, v053 = seed, v054 = seed, v055 = seed;
        int v056 = seed, v057 = seed, v058 = seed, v059 = seed, v060 = seed, v061 = seed, v062 = seed, v063 = seed;
        int v064 = seed, v065 = seed, v066 = seed, v067 = seed, v068 = seed, v069 = seed, v070 = seed, v071 = seed;
        int v072 = seed, v073 = seed, v074 = seed, v075 = seed, v076 = seed, v077 = seed, v078 = seed, v079 = seed;
        int v080 = seed, v081 = seed, v082 = seed, v083 = seed, v084 = seed, v085 = seed, v086 = seed, v087 = seed;
        int v088 = seed, v089 = seed, v090 = seed, v091 = seed, v092 = seed, v093 = seed, v094 = seed, v095 = seed;
        int v096 = seed, v097 = seed, v098 = seed, v099 = seed, v100 = seed, v101 = seed, v102 = seed, v103 = seed;
        int v104 = seed, v105 = seed, v106 = seed, v107 = seed, v108 = seed, v109 = seed, v110 = seed, v111 = seed;
        int v112 = seed, v113 = seed, v114 = seed, v115 = seed, v116 = seed, v117 = seed, v118 = seed, v119 = seed;
        int v120 = seed, v121 = seed, v122 = seed, v123 = seed, v124 = seed, v125 = seed, v126 = seed, v127 = seed;
        int v128 = seed, v129 = seed, v130 = seed, v131 = seed, v132 = seed, v133 = seed, v134 = seed, v135 = seed;
        int v136 = seed, v137 = seed, v138 = seed, v139 = seed, v140 = seed, v141 = seed, v142 = seed, v143 = seed;
        int v144 = seed, v145 = seed, v146 = seed, v147 = seed, v148 = seed, v149 = seed, v150 = seed, v151 = seed;
        int v152 = seed, v153 = seed, v154 = seed, v155 = seed, v156 = seed, v157 = seed, v158 = seed, v159 = seed;
        int v160 = seed, v161 = seed, v162 = seed, v163 = seed, v164 = seed, v165 = seed, v166 = seed, v167 = seed;
        int v168 = seed, v169 = seed, v170 = seed, v171 = seed, v172 = seed, v173 = seed, v174 = seed, v175 = seed;
        int v176 = seed, v177 = seed, v178 = seed, v179 = seed, v180 = seed, v181 = seed, v182 = seed, v183 = seed;
        int v184 = seed, v185 = seed, v186 = seed, v187 = seed, v188 = seed, v189 = seed, v190 = seed, v191 = seed;
        int v192 = seed, v193 = seed, v194 = seed, v195 = seed, v196 = seed, v197 = seed, v198 = seed, v199 = seed;
        int v200 = seed, v201 = seed, v202 = seed, v203 = seed, v204 = seed, v205 = seed, v206 = seed, v207 = seed;
        int v208 = seed, v209 = seed, v210 = seed, v211 = seed, v212 = seed, v213 = seed, v214 = seed, v215 = seed;
        int v216 = seed, v217 = seed, v218 = seed, v219 = seed, v220 = seed, v221 = seed, v222 = seed, v223 = seed;
        int v224 = seed, v225 = seed, v226 = seed, v227 = seed, v228 = seed, v229 = seed, v230 = seed, v231 = seed;
        int v232 = seed, v233 = seed, v234 = seed, v235 = seed, v236 = seed, v237 = seed, v238 = seed, v239 = seed;
        int v240 = seed, v241 = seed, v242 = seed, v243 = seed, v244 = seed, v245 = seed, v246 = seed, v247 = seed;
        int v248 = seed, v249 = seed, v250 = seed, v251 = seed, v252 = seed, v253 = seed, v254 = seed, v255 = seed;

        var last = text;

        var sum = v000 + v001 + v002 + v003 + v004 + v005 + v006 + v007 + v008 + v009 + v010 + v011 + v012 + v013;
        sum += v014 + v015 + v016 + v017 + v018 + v019 + v020 + v021 + v022 + v023 + v024 + v025 + v026 + v027;
        sum += v028 + v029 + v030 + v031 + v032 + v033 + v034 + v035 + v036 + v037 + v038 + v039 + v040 + v041;
        sum += v042 + v043 + v044 + v045 + v046 + v047 + v048 + v049 + v050 + v051 + v052 + v053 + v054 + v055;
        sum += v056 + v057 + v058 + v059 + v060 + v061 + v062 + v063 + v064 + v065 + v066 + v067 + v068 + v069;
        sum += v070 + v071 + v072 + v073 + v074 + v075 + v076 + v077 + v078 + v079 + v080 + v081 + v082 + v083;
        sum += v084 + v085 + v086 + v087 + v088 + v089 + v090 + v091 + v092 + v093 + v094 + v095 + v096 + v097;
        sum += v098 + v099 + v100 + v101 + v102 + v103 + v104 + v105 + v106 + v107 + v108 + v109 + v110 + v111;
        sum += v112 + v113 + v114 + v115 + v116 + v117 + v118 + v119 + v120 + v121 + v122 + v123 + v124 + v125;
        sum += v126 + v127 + v128 + v129 + v130 + v131 + v132 + v133 + v134 + v135 + v136 + v137 + v138 + v139;
        sum += v140 + v141 + v142 + v143 + v144 + v145 + v146 + v147 + v148 + v149 + v150 + v151 + v152 + v153;
        sum += v154 + v155 + v156 + v157 + v158 + v159 + v160 + v161 + v162 + v163 + v164 + v165 + v166 + v167;
        sum += v168 + v169 + v170 + v171 + v172 + v173 + v174 + v175 + v176 + v177 + v178 + v179 + v180 + v181;
        sum += v182 + v183 + v184 + v185 + v186 + v187 + v188 + v189 + v190 + v191 + v192 + v193 + v194 + v195;
        sum += v196 + v197 + v198 + v199 + v200 + v201 + v202 + v203 + v204 + v205 + v206 + v207 + v208 + v209;
        sum += v210 + v211 + v212 + v213 + v214 + v215 + v216 + v217 + v218 + v219 + v220 + v221 + v222 + v223;
        sum += v224 + v225 + v226 + v227 + v228 + v229 + v230 + v231 + v232 + v233 + v234 + v235 + v236 + v237;
        sum += v238 + v239 + v240 + v241 + v242 + v243 + v244 + v245 + v246 + v247 + v248 + v249 + v250 + v251;
        sum += v252 + v253 + v254 + v255;

        return last.GetHashCode() + last.Length + sum;
    }
}
