MySession.Static.Settings.AutoSaveInMinutes = 0;
var grp = Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(rig); bool done = false;
var want = new VRageMath.Vector3I(CX, CY, CZ);
foreach (var n in grp.Nodes) { var g = n.NodeData; foreach (var b in g.GetBlocks()) { if (b.BlockDefinition.Id.SubtypeName == "SUB" && rig.WorldToGridInteger(g.GridIntegerToWorld(b.Position)) == want) { int before = g.BlocksCount; g.RazeBlock(b.Position, 0UL); done = true; Console.WriteLine("RAZED SUB at " + want + " on grid of " + before); break; } } if (done) break; }
if (!done) Console.WriteLine("NOT FOUND SUB at " + want);
for (int i = 0; i < 270; i++) yield return null;
int real = 0; grp = Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(rig); foreach (var n in grp.Nodes) real += n.NodeData.BlocksCount;
Console.WriteLine("REAL blocks in group " + real + " (expect remaining " + (22 - real) + ")");
Console.WriteLine(ws()); Console.WriteLine(v1());
