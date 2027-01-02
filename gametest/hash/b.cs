string before = wh(); var grp = Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(rig); bool done = false;
foreach (var n in grp.Nodes) { var g = n.NodeData; if (g == rig || done) continue; foreach (var b in g.GetBlocks()) if (b.FatBlock == null) { Console.WriteLine("B raze armor on grid of " + g.BlocksCount + " at " + b.Position); g.RazeBlock(b.Position, 0UL); done = true; break; } }
if (!done) Console.WriteLine("B NOTHING RAZED");
for (int i = 0; i < 270; i++) yield return null;
Console.WriteLine("B before " + before + " after " + wh()); Console.WriteLine("B " + ws()); Console.WriteLine("B " + v1());
