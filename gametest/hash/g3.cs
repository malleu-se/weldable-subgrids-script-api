var so = mk("MyObjectBuilder_MotorSuspension", "Suspension1x1", new VRageMath.Vector3I(-1, 0, 0));
var sb = ((VRage.Game.ModAPI.IMyCubeGrid)rig).AddBlock(so, false); Console.WriteLine("G3 SUSPENSION " + (sb != null));
if (sb == null) yield break;
for (int i = 0; i < 30; i++) yield return null;
var sus = sb.FatBlock as Sandbox.Game.Entities.Blocks.MyMechanicalConnectionBlockBase;
if (sus.TopGrid == null) { sus.RecreateTop(me, 0, true); for (int i = 0; i < 90; i++) yield return null; }
var list = real(); var noWheel = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>(); foreach (var g in list) if (!isWheel(g)) noWheel.Add(g);
Console.WriteLine("G3 BP grids " + cnt(list));
mp.SetProjectedGrid(null); for (int i = 0; i < 60; i++) yield return null;
p.SetNewBlueprint(list); for (int i = 0; i < 360; i++) yield return null;
Console.WriteLine("G3 WS.Hash " + wh() + " PbM_Hash " + ph()); Console.WriteLine("G3 expect no wheel " + hx(noWheel)); Console.WriteLine("G3 with wheel " + hx(list));
Console.WriteLine("G3 " + ws()); Console.WriteLine("G3 " + v1());
