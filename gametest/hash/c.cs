var grp = Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(rig);
var list = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid> { (VRage.Game.MyObjectBuilder_CubeGrid)rig.GetObjectBuilder(true) };
foreach (var n in grp.Nodes) if (n.NodeData != rig) list.Add((VRage.Game.MyObjectBuilder_CubeGrid)n.NodeData.GetObjectBuilder(true));
var joined = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>(list);
var free = new VRage.Game.MyObjectBuilder_CubeGrid { GridSizeEnum = VRage.Game.MyCubeSize.Large, IsStatic = false, DisplayName = "Docked",
  PersistentFlags = VRage.ObjectBuilders.MyPersistentEntityFlags2.InScene | VRage.ObjectBuilders.MyPersistentEntityFlags2.CastShadows,
  PositionAndOrientation = new VRage.MyPositionAndOrientation(rig.GridIntegerToWorld(new VRageMath.Vector3I(9, 0, 0)), (VRageMath.Vector3)rig.WorldMatrix.Forward, (VRageMath.Vector3)rig.WorldMatrix.Up) };
free.CubeBlocks = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeBlock> { mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", new VRageMath.Vector3I(0, 0, 0)), mk("MyObjectBuilder_Reactor", "LargeBlockSmallGenerator", new VRageMath.Vector3I(1, 0, 0)), mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", new VRageMath.Vector3I(2, 0, 0)) };
list.Add(free);
string c = ""; foreach (var g in list) c += g.CubeBlocks.Count + "+"; Console.WriteLine("C BP grids " + c + " old hash " + wh());
mp.SetProjectedGrid(null); for (int i = 0; i < 60; i++) yield return null;
Console.WriteLine("C removed: hash stays " + wh() + " projecting " + mp.IsProjecting);
p.SetNewBlueprint(list);
for (int i = 0; i < 2; i++) yield return null; Console.WriteLine("C 2 frames after: " + wh());
for (int i = 0; i < 300; i++) yield return null;
Console.WriteLine("C WS.Hash " + wh()); Console.WriteLine("C expect joined " + hx(joined)); Console.WriteLine("C with docked would be " + hx(list));
Console.WriteLine("C " + ws()); Console.WriteLine("C " + v1());
