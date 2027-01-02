IMyProjector p; int n; string first;
public Program()
{
    p = GridTerminalSystem.GetBlockWithName("WS Projector") as IMyProjector;
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
    first = "ctor " + Has();
}
string Has()
{
    var s = "";
    foreach (var k in new[] { "TotalBlocks", "RemainingBlocks", "BuildableBlocksCount", "RemainingArmorBlocks", "RemainingBlocksPerType", "IsFinished" })
        s += p.GetProperty("WS." + k) != null ? "1" : "0";
    return s;
}
T Read<T>(string name, T without)
{
    var q = p.GetProperty("WS." + name)?.As<T>();
    return q != null ? q.GetValue(p) : without;
}
public void Main()
{
    n++;
    if (n == 1) first += " | main1 " + Has();
    var types = Read("RemainingBlocksPerType", p.RemainingBlocksPerType);
    int typed = 0;
    var names = "";
    foreach (var t in types) { typed += t.Value; names += t.Key.ToString() + "=" + t.Value + ";"; }
    var line = "n=" + n + " WS t=" + Read("TotalBlocks", -9) + " r=" + Read("RemainingBlocks", -9) + " b=" + Read("BuildableBlocksCount", -9)
        + " a=" + Read("RemainingArmorBlocks", -9) + " typed=" + typed + " fin=" + Read("IsFinished", false)
        + " h=" + Read("Hash", "NOPROP") + " | game t=" + p.TotalBlocks + " r=" + p.RemainingBlocks + " b=" + p.BuildableBlocksCount + " | " + names;
    Me.CustomData = first + "\n" + line;
    Echo(line);
}
