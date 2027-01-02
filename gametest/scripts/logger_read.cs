IMyProjector p; int n; string first; string last = ""; List<string> hist = new List<string>();
public Program()
{
    p = GridTerminalSystem.GetBlockWithName("WS Projector") as IMyProjector;
    Runtime.UpdateFrequency = UpdateFrequency.Update1;
    first = "ctor " + Line();
}
T Read<T>(string name, T without)
{
    var q = p.GetProperty("WS." + name)?.As<T>();
    return q != null ? q.GetValue(p) : without;
}
string Line()
{
    var types = Read("RemainingBlocksPerType", p.RemainingBlocksPerType);
    int typed = 0;
    foreach (var t in types) typed += t.Value;
    return "WS t=" + Read("TotalBlocks", -9) + " r=" + Read("RemainingBlocks", -9) + " b=" + Read("BuildableBlocksCount", -9)
        + " a=" + Read("RemainingArmorBlocks", -9) + " typed=" + typed + " fin=" + Read("IsFinished", false)
        + " h=" + Read("Hash", "NOPROP") + " | game t=" + p.TotalBlocks + " r=" + p.RemainingBlocks + " b=" + p.BuildableBlocksCount + " on=" + p.IsProjecting;
}
public void Main()
{
    n++;
    var line = Line();
    if (line != last)
    {
        hist.Add("n=" + n + " " + line);
        if (hist.Count > 14) hist.RemoveAt(0);
        last = line;
    }
    Me.CustomData = first + "\n" + string.Join("\n", hist);
}
