var list = real();
var free = new VRage.Game.MyObjectBuilder_CubeGrid { GridSizeEnum = VRage.Game.MyCubeSize.Large, IsStatic = false, DisplayName = "Docked",
  PersistentFlags = VRage.ObjectBuilders.MyPersistentEntityFlags2.InScene | VRage.ObjectBuilders.MyPersistentEntityFlags2.CastShadows,
  PositionAndOrientation = new VRage.MyPositionAndOrientation(rig.GridIntegerToWorld(new VRageMath.Vector3I(9, 0, 0)), (VRageMath.Vector3)rig.WorldMatrix.Forward, (VRageMath.Vector3)rig.WorldMatrix.Up) };
free.CubeBlocks = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeBlock> { mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", new VRageMath.Vector3I(0, 0, 0)), mk("MyObjectBuilder_Reactor", "LargeBlockSmallGenerator", new VRageMath.Vector3I(1, 0, 0)) };
var noWheel = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>(); foreach (var g in list) if (!isWheel(g)) noWheel.Add(g);
list.Add(free); Console.WriteLine("G7 BP grids " + cnt(list) + " expect " + hx(noWheel).Substring(0, 10));
Console.WriteLine("G7 before: " + ws() + " hash " + wh());
mp.SetProjectedGrid(null); for (int i = 0; i < 60; i++) yield return null;
Console.WriteLine("G7 removed: " + ws() + " hash " + wh() + " PbM " + ph());
mp.ProjectionOffset = new VRageMath.Vector3I(0, 3, 0); mp.UpdateOffsetAndRotation();
p.SetNewBlueprint(list);
Console.WriteLine("G7 same frame: " + ws() + " hash " + wh() + " PbM " + ph());
for (int k = 1; k <= 4; k++) { yield return null; Console.WriteLine("G7 +" + k + ": " + ws() + " hash " + wh()); }
for (int i = 0; i < 300; i++) yield return null;
Console.WriteLine("G7 settled: " + ws() + " hash " + wh() + " PbM " + ph()); Console.WriteLine("G7 " + v1());
Console.WriteLine("G7 PB:\n" + (pb == null ? "none" : pb.CustomData));
((Sandbox.ModAPI.IMyFunctionalBlock)p).Enabled = false; for (int i = 0; i < 120; i++) yield return null;
Console.WriteLine("G7 OFF: " + ws() + " hash " + wh());
((Sandbox.ModAPI.IMyFunctionalBlock)p).Enabled = true;
Console.WriteLine("G7 ON same frame: " + ws() + " hash " + wh());
for (int i = 0; i < 120; i++) yield return null;
Console.WriteLine("G7 ON settled: " + ws() + " hash " + wh());
mp.ProjectionOffset = VRageMath.Vector3I.Zero; mp.UpdateOffsetAndRotation(); for (int i = 0; i < 120; i++) yield return null;
Console.WriteLine("G7 offset 0: " + ws() + " hash " + wh()); Console.WriteLine("G7 " + v1());
Console.WriteLine("G7 PB:\n" + (pb == null ? "none" : pb.CustomData));
