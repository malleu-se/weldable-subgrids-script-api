var list = real();
var free = new VRage.Game.MyObjectBuilder_CubeGrid { GridSizeEnum = VRage.Game.MyCubeSize.Large, IsStatic = false, DisplayName = "Docked",
  PersistentFlags = VRage.ObjectBuilders.MyPersistentEntityFlags2.InScene | VRage.ObjectBuilders.MyPersistentEntityFlags2.CastShadows,
  PositionAndOrientation = new VRage.MyPositionAndOrientation(rig.GridIntegerToWorld(new VRageMath.Vector3I(9, 0, 0)), (VRageMath.Vector3)rig.WorldMatrix.Forward, (VRageMath.Vector3)rig.WorldMatrix.Up) };
free.CubeBlocks = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeBlock> { mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", new VRageMath.Vector3I(0, 0, 0)), mk("MyObjectBuilder_Reactor", "LargeBlockSmallGenerator", new VRageMath.Vector3I(1, 0, 0)) };
var noWheel = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>(); foreach (var g in list) if (!isWheel(g)) noWheel.Add(g);
list.Add(free); Console.WriteLine("G6 BP grids " + cnt(list));
mp.SetProjectedGrid(null); for (int i = 0; i < 60; i++) yield return null;
mp.ProjectionOffset = new VRageMath.Vector3I(3, 2, -4); mp.ProjectionRotation = new VRageMath.Vector3I(1, 0, 1); mp.UpdateOffsetAndRotation();
p.SetNewBlueprint(list); for (int i = 0; i < 360; i++) yield return null;
Console.WriteLine("G6 offset " + mp.ProjectionOffset + " rot " + mp.ProjectionRotation + " projecting " + mp.IsProjecting);
Console.WriteLine("G6 WS.Hash " + wh() + " PbM_Hash " + ph()); Console.WriteLine("G6 expect joined no wheel " + hx(noWheel)); Console.WriteLine("G6 all stored " + hx(list));
Console.WriteLine("G6 " + ws()); Console.WriteLine("G6 " + v1());
((Sandbox.ModAPI.IMyFunctionalBlock)p).Enabled = false; for (int i = 0; i < 240; i++) yield return null;
Console.WriteLine("G6 OFF projecting " + mp.IsProjecting + " WS.Hash " + wh() + " PbM_Hash " + ph());
((Sandbox.ModAPI.IMyFunctionalBlock)p).Enabled = true; mp.ProjectionOffset = VRageMath.Vector3I.Zero; mp.ProjectionRotation = VRageMath.Vector3I.Zero; mp.UpdateOffsetAndRotation();
for (int i = 0; i < 240; i++) yield return null;
Console.WriteLine("G6 BACK WS.Hash " + wh() + " PbM_Hash " + ph());
