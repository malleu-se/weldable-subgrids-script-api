var kill = new System.Collections.Generic.List<Sandbox.Game.Entities.MyCubeGrid>();
foreach (var e in Sandbox.Game.Entities.MyEntities.GetEntities()) { var g = e as Sandbox.Game.Entities.MyCubeGrid; if (g == null || g.IsPreview || g == rig) continue; if (g.DisplayName.StartsWith("WS Welder")) kill.Add(g); else foreach (var f in g.GetFatBlocks()) { var q = f as Sandbox.Game.Entities.Blocks.MyProgrammableBlock; if (q != null && q.CustomName.ToString() == "WS Logger") kill.Add(g); } }
foreach (var g in kill) { Console.WriteLine("CLOSE " + g.DisplayName); g.Close(); }
for (int i = 0; i < 30; i++) yield return null;
var pbo = (Sandbox.Common.ObjectBuilders.MyObjectBuilder_MyProgrammableBlock)mk("MyObjectBuilder_MyProgrammableBlock", "LargeProgrammableBlock", new VRageMath.Vector3I(1, 0, 0));
pbo.Program = System.IO.File.ReadAllText(@"GAMETEST_DIR\scripts\logger.cs"); pbo.CustomName = "WS Logger";
Console.WriteLine("PB added " + (((VRage.Game.ModAPI.IMyCubeGrid)rig).AddBlock(pbo, false) != null));
var grp = Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(rig);
foreach (var n in grp.Nodes) { var g = n.NodeData; if (g.BlocksCount == 1) { var b = System.Linq.Enumerable.First(g.GetBlocks()); if (b.BlockDefinition.Id.SubtypeName == "LargeRotor") { g.RazeBlock(b.Position, 0UL); Console.WriteLine("RAZED head 2"); break; } } }
for (int i = 0; i < 300; i++) yield return null;
foreach (var f in rig.GetFatBlocks()) { var q = f as Sandbox.Game.Entities.Blocks.MyProgrammableBlock; if (q != null) Console.WriteLine("PB working=" + q.IsWorking + " data: " + q.CustomData.Replace("\n", " // ")); }
Console.WriteLine(ws()); Console.WriteLine(v1());
grp = Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(rig); int k = 0;
foreach (var n in grp.Nodes) { var ob = n.NodeData.GetObjectBuilder(false); var path = @"GAMETEST_DIR\out\g" + (k++) + ".xml"; Console.WriteLine("SERIALIZED " + n.NodeData.DisplayName + " blocks " + n.NodeData.BlocksCount + " ok=" + VRage.ObjectBuilders.MyObjectBuilderSerializer.SerializeXML(path, false, ob) + " " + path); }
