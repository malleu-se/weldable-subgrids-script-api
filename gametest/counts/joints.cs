System.Func<Sandbox.Game.Entities.MyCubeGrid, VRageMath.Vector3I, VRageMath.Vector3I> cell = (g, c) => rig.WorldToGridInteger(g.GridIntegerToWorld(c));
System.Func<Sandbox.Game.Entities.MyCubeGrid, VRageMath.Vector3I, VRageMath.Vector3I, VRageMath.Vector3I> dirTo = (g, from, away) => { foreach (var d in VRageMath.Base6Directions.IntDirections) if (cell(g, from + d) - cell(g, from) == away) return d; return VRageMath.Vector3I.Zero; };
var Y = new VRageMath.Vector3I(0, 1, 0);
// joint 1: rotor on the base
var s1 = ((VRage.Game.ModAPI.IMyCubeGrid)rig).AddBlock(mk("MyObjectBuilder_MotorStator", "LargeStator", new VRageMath.Vector3I(3, 1, 0)), false);
var h1 = ((VRage.Game.ModAPI.IMyCubeGrid)rig).AddBlock(mk("MyObjectBuilder_MotorAdvancedStator", "LargeHinge", new VRageMath.Vector3I(5, 1, 0)), false);
Console.WriteLine("STATOR " + (s1 != null) + " HINGE " + (h1 != null));
for (int i = 0; i < 20; i++) yield return null;
var st1 = s1.FatBlock as Sandbox.Game.Entities.Blocks.MyMechanicalConnectionBlockBase;
if (st1.TopGrid == null) { st1.RecreateTop(me, 0, true); for (int i = 0; i < 60; i++) yield return null; }
if (st1.TopGrid == null) { Console.WriteLine("NO HEAD 1"); yield break; }
var g1 = st1.TopGrid; var t1 = st1.TopBlock.Position; var d1 = dirTo(g1, t1, Y);
Console.WriteLine("HEAD1 at rig cell " + cell(g1, t1) + " dir " + d1);
var ig1 = (VRage.Game.ModAPI.IMyCubeGrid)g1;
Console.WriteLine("ARM1 " + (ig1.AddBlock(mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", t1 + d1), false) != null) + (ig1.AddBlock(mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", t1 + d1 * 2), false) != null) + (ig1.AddBlock(mk("MyObjectBuilder_Reactor", "LargeBlockSmallGenerator", t1 + d1 * 3), false) != null));
// joint 2: a rotor on the arm
var so = mk("MyObjectBuilder_MotorStator", "LargeStator", t1 + d1 * 4);
{ var upDir = VRageMath.Base6Directions.GetDirection(d1); var fw = VRageMath.Base6Directions.GetPerpendicular(upDir); so.BlockOrientation = new VRage.Game.SerializableBlockOrientation(fw, upDir); }
var s2 = ig1.AddBlock(so, false); Console.WriteLine("STATOR2 " + (s2 != null));
for (int i = 0; i < 20; i++) yield return null;
if (s2 != null) { var st2 = s2.FatBlock as Sandbox.Game.Entities.Blocks.MyMechanicalConnectionBlockBase;
  if (st2.TopGrid == null) { st2.RecreateTop(me, 0, true); for (int i = 0; i < 60; i++) yield return null; }
  if (st2.TopGrid != null) { var g2 = st2.TopGrid; var t2 = st2.TopBlock.Position; var d2 = dirTo(g2, t2, Y); var ig2 = (VRage.Game.ModAPI.IMyCubeGrid)g2;
    Console.WriteLine("HEAD2 at rig cell " + cell(g2, t2) + " dir " + d2 + " ARM2 " + (ig2.AddBlock(mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", t2 + d2), false) != null) + (ig2.AddBlock(mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", t2 + d2 * 2), false) != null)); }
  else Console.WriteLine("NO HEAD 2"); }
// joint 3: hinge on the base
if (h1 != null) { var hn = h1.FatBlock as Sandbox.Game.Entities.Blocks.MyMechanicalConnectionBlockBase;
  if (hn.TopGrid == null) { hn.RecreateTop(me, 0, true); for (int i = 0; i < 60; i++) yield return null; }
  if (hn.TopGrid != null) { var g3 = hn.TopGrid; var t3 = hn.TopBlock.Position; var away = cell(g3, t3) - new VRageMath.Vector3I(5, 1, 0); var d3 = dirTo(g3, t3, away == VRageMath.Vector3I.Zero ? Y : away); var ig3 = (VRage.Game.ModAPI.IMyCubeGrid)g3;
    Console.WriteLine("HINGEHEAD at rig cell " + cell(g3, t3) + " away " + away + " dir " + d3 + " ARM3 " + (ig3.AddBlock(mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", t3 + d3), false) != null) + " at " + cell(g3, t3 + d3)); }
  else Console.WriteLine("NO HINGE HEAD"); }
for (int i = 0; i < 30; i++) yield return null;
var grp = Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(rig);
foreach (var n in grp.Nodes) Console.WriteLine("GROUP " + n.NodeData.EntityId + " " + n.NodeData.DisplayName + " blocks " + n.NodeData.BlocksCount + " static " + n.NodeData.IsStatic);
Console.WriteLine("LOG " + (pb == null ? "nopb" : pb.CustomData.Split('\n')[0]));
