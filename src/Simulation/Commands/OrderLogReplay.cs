using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Commands;

public sealed class OrderLogReplay
{
    public OrderLogReplay(IEnumerable<LoggedOrder> orders) => throw new NotImplementedException();

    public void FeedStep(long step, IPlayerCommandInbox inbox) => throw new NotImplementedException();
}
