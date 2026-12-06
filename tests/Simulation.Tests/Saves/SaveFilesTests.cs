using System;
using System.Collections.Generic;
using System.Text;
using TheGrass.Content.Saves;
using Xunit;

namespace TheGrass.Simulation.Tests.Saves;

public class SaveFilesTests
{
    private static string Name(string visible, params string[] taken)
    {
        var set = new HashSet<string>(taken, StringComparer.OrdinalIgnoreCase);
        return SaveFiles.NewFileName(visible, set.Contains);
    }

    [Theory]
    [InlineData("My city", "My city.tgsave")]
    [InlineData("a<b>c:d\"e/f\\g|h?i*j", "a_b_c_d_e_f_g_h_i_j.tgsave")]
    [InlineData("tab\there", "tab_here.tgsave")]
    [InlineData("  padded  ", "padded.tgsave")]
    [InlineData("name. . ", "name.tgsave")]
    [InlineData("..hidden", "hidden.tgsave")]
    public void NewFileName_SanitisesTheVisibleName(string visible, string expected) =>
        Assert.Equal(expected, Name(visible));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("...")]
    public void NewFileName_EmptyAfterSanitising_UsesGame(string visible) =>
        Assert.Equal("game.tgsave", Name(visible));

    [Theory]
    [InlineData("CON", "_CON.tgsave")]
    [InlineData("nul", "_nul.tgsave")]
    [InlineData("COM1", "_COM1.tgsave")]
    [InlineData("lpt9.backup", "_lpt9.backup.tgsave")]
    [InlineData("CONSOLE", "CONSOLE.tgsave")]
    [InlineData("COM10", "COM10.tgsave")]
    public void NewFileName_ReservedWindowsNames_GetAPrefix(string visible, string expected) =>
        Assert.Equal(expected, Name(visible));

    [Fact]
    public void NewFileName_ComposedAndDecomposedForms_GiveTheSameName() =>
        Assert.Equal(Name("café"), Name("café"));

    [Fact]
    public void NewFileName_TooLong_CutsAtUtf8BytesWithoutSplittingACharacter()
    {
        var name = Name(new string('é', 300));

        Assert.True(Encoding.UTF8.GetByteCount(name) <= 200);
        Assert.EndsWith(".tgsave", name);
        Assert.DoesNotContain('�', name);
        Assert.Equal(new string('é', (name.Length - ".tgsave".Length)), name[..^".tgsave".Length]);
    }

    [Fact]
    public void NewFileName_TooLongAndTaken_StillFitsWithTheCounterSuffix()
    {
        var first = Name(new string('a', 300));

        var second = Name(new string('a', 300), first);

        Assert.NotEqual(first, second);
        Assert.True(Encoding.UTF8.GetByteCount(second) <= 200);
        Assert.EndsWith(" (2).tgsave", second);
    }

    [Fact]
    public void NewFileName_Taken_AddsCounterBeforeTheExtensionIgnoringCase()
    {
        Assert.Equal("My city (2).tgsave", Name("My city", "my CITY.tgsave"));
        Assert.Equal("My city (3).tgsave", Name("My city", "My city.tgsave", "My city (2).tgsave"));
    }

    [Theory]
    [InlineData("a.tgsave", true)]
    [InlineData("A.TGSAVE", true)]
    [InlineData("a.tgsave.0123456789abcdef0123456789abcdef.tmp", false)]
    [InlineData("a.tgsave.bak", false)]
    [InlineData("a.txt", false)]
    [InlineData(".tgsave", false)]
    [InlineData("", false)]
    public void IsSaveFile_OnlyNamesEndingInTheExtension(string fileName, bool expected) =>
        Assert.Equal(expected, SaveFiles.IsSaveFile(fileName));
}
