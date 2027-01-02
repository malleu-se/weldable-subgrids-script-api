// The same script with Weldable Subgrids 1.2.0 supported, and still working without the mod.

const string Mod = "WeldableSubgrids.";

IMyProjector projector;
IMyTimerBlock done;
bool told;
// The mod's counts were used for the build in progress. Saved: see Main.
bool whole;

public Program()
{
    projector = GridTerminalSystem.GetBlockWithName("Projector") as IMyProjector;
    done = GridTerminalSystem.GetBlockWithName("Build Done") as IMyTimerBlock;
    told = Storage.StartsWith("1");
    whole = Storage.EndsWith("W");
    Runtime.UpdateFrequency = UpdateFrequency.Update100;
}

public void Save()
{
    Storage = (told ? "1" : "0") + (whole ? "W" : "");
}

// A property of the mod, or the given value without the mod.
T Read<T>(string name, T without)
{
    var property = projector.GetProperty(Mod + name)?.As<T>();

    return property != null ? property.GetValue(projector) : without;
}

public void Main()
{
    // The mod's counts may be used only together, and only when it knows the build:
    // what remains is -1 when it does not, the total can be known while what remains
    // is not, and a projector it does not handle reads 0 everywhere.
    bool known = Read("RemainingBlocks", -1) >= 0 && Read("TotalBlocks", 0) > 0;

    int total = known ? Read("TotalBlocks", 0) : projector.TotalBlocks;
    int left = known ? Read("RemainingBlocks", 0) : projector.RemainingBlocks;
    int ready = known ? Read("BuildableBlocks", 0) : projector.BuildableBlocksCount;
    bool complete = total > 0 && left == 0;

    if (known)
    {
        // Placed is not finished: joints may be open and blocks not welded up.
        // The unfinished count can stay -1 after the projection is gone.
        complete = complete && Read("IsComplete", false) && Read("UnfinishedBlocks", 0) <= 0;
        whole = true;
    }
    else if (whole)
    {
        // The properties are missing for a moment after a world load. The game's
        // counts then say "complete" as soon as the first grid is, so a build the
        // mod was counting must not end on them.
        if (projector.IsProjecting)
            complete = false;
        else
            whole = false;
    }

    Echo(left + " of " + total + " left, " + ready + " can be placed");

    if (complete && !told)
        done.Trigger();

    told = complete;
}
