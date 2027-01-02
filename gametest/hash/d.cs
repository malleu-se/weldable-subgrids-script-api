var so = mk("MyObjectBuilder_MotorSuspension", "Suspension1x1", new VRageMath.Vector3I(-1, 0, 0));
var sb = ((VRage.Game.ModAPI.IMyCubeGrid)rig).AddBlock(so, false); Console.WriteLine("D SUSPENSION " + (sb != null));
if (sb == null) yield break;
for (int i = 0; i < 30; i++) yield return null;
var sus = sb.FatBlock as Sandbox.Game.Entities.Blocks.MyMechanicalConnectionBlockBase;
if (sus.TopGrid == null) { sus.RecreateTop(me, 0, true); for (int i = 0; i < 90; i++) yield return null; }
Console.WriteLine("D WHEEL " + (sus.TopGrid == null ? "none" : sus.TopBlock.BlockDefinition.Id.SubtypeName));
var grp = Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(rig);
var list = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid> { (VRage.Game.MyObjectBuilder_CubeGrid)rig.GetObjectBuilder(true) };
foreach (var n in grp.Nodes) if (n.NodeData != rig) list.Add((VRage.Game.MyObjectBuilder_CubeGrid)n.NodeData.GetObjectBuilder(true));
var noWheel = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>(); foreach (var g in list) if (!isWheel(g)) noWheel.Add(g);
string c = ""; foreach (var g in list) c += g.CubeBlocks.Count + (isWheel(g) ? "w+" : "+"); Console.WriteLine("D BP grids " + c);
mp.SetProjectedGrid(null); for (int i = 0; i < 60; i++) yield return null;
p.SetNewBlueprint(list);
for (int i = 0; i < 360; i++) yield return null;
Console.WriteLine("D WS.Hash " + wh()); Console.WriteLine("D expect no wheel " + hx(noWheel)); Console.WriteLine("D with wheel would be " + hx(list));
Console.WriteLine("D " + ws()); Console.WriteLine("D " + v1());
