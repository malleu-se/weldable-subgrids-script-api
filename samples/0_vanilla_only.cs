// Reference: the script before it knows anything about Weldable Subgrids.
// It reports a projector's progress and starts a timer once when the build is complete.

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

public void Main()
{
    int total = projector.TotalBlocks;
    int left = projector.RemainingBlocks;
    int ready = projector.BuildableBlocksCount;
    bool complete = total > 0 && left == 0;

    Echo(left + " of " + total + " left, " + ready + " can be placed");

    if (complete && !told)
        done.Trigger();

    told = complete;
}
