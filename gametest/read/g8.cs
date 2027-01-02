var list = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid> { (VRage.Game.MyObjectBuilder_CubeGrid)rig.GetObjectBuilder(true) };
var free = new VRage.Game.MyObjectBuilder_CubeGrid { GridSizeEnum = VRage.Game.MyCubeSize.Large, IsStatic = false, DisplayName = "Docked",
  PersistentFlags = VRage.ObjectBuilders.MyPersistentEntityFlags2.InScene | VRage.ObjectBuilders.MyPersistentEntityFlags2.CastShadows,
  PositionAndOrientation = new VRage.MyPositionAndOrientation(rig.GridIntegerToWorld(new VRageMath.Vector3I(9, 0, 0)), (VRageMath.Vector3)rig.WorldMatrix.Forward, (VRageMath.Vector3)rig.WorldMatrix.Up) };
free.CubeBlocks = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeBlock> { mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", new VRageMath.Vector3I(0, 0, 0)), mk("MyObjectBuilder_Reactor", "LargeBlockSmallGenerator", new VRageMath.Vector3I(1, 0, 0)), mk("MyObjectBuilder_Reactor", "LargeBlockSmallGenerator", new VRageMath.Vector3I(2, 0, 0)) };
var only = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>(list); list.Add(free);
((Sandbox.ModAPI.IMyFunctionalBlock)p).Enabled = false; for (int i = 0; i < 60; i++) yield return null;
mp.SetProjectedGrid(null); for (int i = 0; i < 60; i++) yield return null;
Console.WriteLine("G8 off, removed: projecting " + mp.IsProjecting + " stored " + (stored() == null ? "null" : cnt(stored())) + " " + ws() + " hash " + wh() + " PbM " + ph());
p.SetNewBlueprint(list);
Console.WriteLine("G8 off, new blueprint, same frame: projecting " + mp.IsProjecting + " stored " + (stored() == null ? "null" : cnt(stored())) + " hash " + wh() + " PbM " + ph());
for (int i = 0; i < 120; i++) yield return null;
Console.WriteLine("G8 off, later: projecting " + mp.IsProjecting + " " + ws() + " hash " + wh() + " PbM " + ph() + " expect " + hx(only).Substring(0, 10) + " all " + hx(list).Substring(0, 10));
((Sandbox.ModAPI.IMyFunctionalBlock)p).Enabled = true;
Console.WriteLine("G8 on same frame: " + ws() + " hash " + wh());
for (int i = 0; i < 240; i++) yield return null;
Console.WriteLine("G8 on settled: projecting " + mp.IsProjecting + " " + ws() + " hash " + wh() + " PbM " + ph()); Console.WriteLine("G8 " + v1());
