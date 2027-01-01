using System.Collections.Generic;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Previa r646 M-1: with the dialog of discarding open, Escape closes it and Enter accepts it, without confirming what is below (rule 15).</summary>
public sealed class DialogInputGuardTests
{
    private readonly FakeDialog _dialog = new();
    private readonly List<BackTrigger> _backs = [];
    private readonly DialogInputGuard _guard;

    public DialogInputGuardTests() => _guard = new DialogInputGuard(_dialog, _backs.Add);

    [Theory]
    [InlineData(BackTrigger.Escape)]
    [InlineData(BackTrigger.RightClick)]
    public void Back_WithTheDialogOpen_ClosesItAndDoesNotGoBack(BackTrigger trigger)
    {
        _dialog.IsOpen = true;

        _guard.Back(trigger);

        Assert.False(_dialog.IsOpen);
        Assert.Empty(_backs);
    }

    [Fact]
    public void Back_WithNoDialog_GoesBack()
    {
        _guard.Back(BackTrigger.Escape);

        Assert.Equal([BackTrigger.Escape], _backs);
    }

    [Fact]
    public void Confirm_WithTheDialogOpen_AcceptsItAndDoesNotConfirmBelow()
    {
        _dialog.IsOpen = true;
        var confirmed = 0;

        var taken = _guard.Confirm(() => ++confirmed > 0);

        // Taken, so that the same key does not go on to confirm the stroke.
        Assert.True(taken);
        Assert.Equal(1, _dialog.Accepted);
        Assert.False(_dialog.IsOpen);
        Assert.Equal(0, confirmed);
    }

    [Fact]
    public void Confirm_WithNoDialog_ConfirmsAndAcceptsNothing()
    {
        Assert.True(_guard.Confirm(() => true));
        Assert.Equal(0, _dialog.Accepted);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Delivers_APress_OnlyWithNoDialog(bool open, bool delivered)
    {
        _dialog.IsOpen = open;

        Assert.Equal(delivered, _guard.Delivers(down: true));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Delivers_ARelease_Always(bool open)
    {
        _dialog.IsOpen = open;

        Assert.True(_guard.Delivers(down: false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Blocks_WhileTheDialogIsOpen(bool open)
    {
        _dialog.IsOpen = open;

        Assert.Equal(open, _guard.Blocks);
    }

    private sealed class FakeDialog : IModalDialog
    {
        public bool IsOpen { get; set; }

        public int Accepted { get; private set; }

        public void Accept()
        {
            Accepted++;
            IsOpen = false;
        }

        public void Close() => IsOpen = false;
    }
}
