var list = real();
var free = new VRage.Game.MyObjectBuilder_CubeGrid { GridSizeEnum = VRage.Game.MyCubeSize.Large, IsStatic = false, DisplayName = "Docked",
  PersistentFlags = VRage.ObjectBuilders.MyPersistentEntityFlags2.InScene | VRage.ObjectBuilders.MyPersistentEntityFlags2.CastShadows,
  PositionAndOrientation = new VRage.MyPositionAndOrientation(rig.GridIntegerToWorld(new VRageMath.Vector3I(9, 0, 0)), (VRageMath.Vector3)rig.WorldMatrix.Forward, (VRageMath.Vector3)rig.WorldMatrix.Up) };
free.CubeBlocks = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeBlock> { mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", new VRageMath.Vector3I(0, 0, 0)), mk("MyObjectBuilder_Reactor", "LargeBlockSmallGenerator", new VRageMath.Vector3I(1, 0, 0)) };
var joined = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>(list); var noWheel = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>(); foreach (var g in joined) if (!isWheel(g)) noWheel.Add(g);
list.Add(free); Console.WriteLine("G5 BP grids " + cnt(list));
mp.SetProjectedGrid(null); for (int i = 0; i < 60; i++) yield return null;
p.SetNewBlueprint(list); for (int i = 0; i < 360; i++) yield return null;
Console.WriteLine("G5 WS.Hash " + wh() + " PbM_Hash " + ph()); Console.WriteLine("G5 expect joined no wheel " + hx(noWheel)); Console.WriteLine("G5 all stored " + hx(list));
Console.WriteLine("G5 " + ws()); Console.WriteLine("G5 " + v1());
