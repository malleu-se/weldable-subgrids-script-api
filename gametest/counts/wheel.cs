foreach (var e in Sandbox.Game.Entities.MyEntities.GetEntities()) { var g = e as Sandbox.Game.Entities.MyCubeGrid; if (g != null && g.DisplayName.StartsWith("WS Welder")) g.Close(); }
var so = mk("MyObjectBuilder_MotorSuspension", "Suspension1x1", new VRageMath.Vector3I(-1, 0, 0));
var sb = ((VRage.Game.ModAPI.IMyCubeGrid)rig).AddBlock(so, false); Console.WriteLine("SUSPENSION " + (sb != null));
if (sb == null) yield break;
for (int i = 0; i < 30; i++) yield return null;
var sus = sb.FatBlock as Sandbox.Game.Entities.Blocks.MyMechanicalConnectionBlockBase;
if (sus.TopGrid == null) { sus.RecreateTop(me, 0, true); for (int i = 0; i < 90; i++) yield return null; }
Console.WriteLine("WHEEL " + (sus.TopGrid == null ? "none" : sus.TopBlock.BlockDefinition.Id.SubtypeName + " at rig cell " + rig.WorldToGridInteger(sus.TopGrid.PositionComp.GetPosition())));
var grp = Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(rig);
var list = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid> { (VRage.Game.MyObjectBuilder_CubeGrid)rig.GetObjectBuilder(true) }; int real = rig.BlocksCount;
foreach (var n in grp.Nodes) if (n.NodeData != rig) { list.Add((VRage.Game.MyObjectBuilder_CubeGrid)n.NodeData.GetObjectBuilder(true)); real += n.NodeData.BlocksCount; }
string c = ""; foreach (var g in list) c += g.CubeBlocks.Count + "+"; Console.WriteLine("BP grids " + c + " real " + real);
mp.SetProjectedGrid(null); for (int i = 0; i < 60; i++) yield return null;
p.SetNewBlueprint(list);
for (int i = 0; i < 360; i++) yield return null;
Console.WriteLine("FULL  " + ws()); Console.WriteLine("FULL  " + v1());
if (sus.TopGrid != null) { var wg = sus.TopGrid; wg.RazeBlock(sus.TopBlock.Position, 0UL); }
for (int i = 0; i < 360; i++) yield return null;
Console.WriteLine("NO WHEEL top=" + (sus.TopGrid == null ? "none" : "present")); Console.WriteLine("NO WHEEL  " + ws()); Console.WriteLine("NO WHEEL  " + v1());
rig.RazeBlock(new VRageMath.Vector3I(-1, 0, 0), 0UL);
for (int i = 0; i < 360; i++) yield return null;
Console.WriteLine("NO SUSPENSION rig blocks " + rig.BlocksCount); Console.WriteLine("NO SUSPENSION  " + ws()); Console.WriteLine("NO SUSPENSION  " + v1());
