// The same script against the proposed properties: each one answers like the
// projector's own member, for the whole build when the mod knows it, else the game's value.

IMyProjector projector;
IMyTimerBlock done;
bool told;

public Program()
{
    projector = GridTerminalSystem.GetBlockWithName("Projector") as IMyProjector;
    done = GridTerminalSystem.GetBlockWithName("Build Done") as IMyTimerBlock;
    told = Storage == "1";
    Runtime.UpdateFrequency = UpdateFrequency.Update100;
}

public void Save()
{
    Storage = told ? "1" : "";
}

// A property of the mod, or the given value without the mod.
T Read<T>(string name, T without)
{
    var property = projector.GetProperty("WS." + name)?.As<T>();

    return property != null ? property.GetValue(projector) : without;
}

public void Main()
{
    int total = Read("TotalBlocks", projector.TotalBlocks);
    int left = Read("RemainingBlocks", projector.RemainingBlocks);
    int ready = Read("BuildableBlocksCount", projector.BuildableBlocksCount);
    bool complete = Read("IsFinished", total > 0 && left == 0);

    Echo(left + " of " + total + " left, " + ready + " can be placed");

    if (complete && !told)
        done.Trigger();

    told = complete;
}
