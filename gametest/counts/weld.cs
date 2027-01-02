foreach (var e in Sandbox.Game.Entities.MyEntities.GetEntities()) { var g = e as Sandbox.Game.Entities.MyCubeGrid; if (g != null && g.DisplayName == "WS Welder NAME") g.Close(); }
var m = rig.WorldMatrix; var wpos = rig.GridIntegerToWorld(new VRageMath.Vector3I(CX, CY, CZ));
var grid = new VRage.Game.MyObjectBuilder_CubeGrid { GridSizeEnum = VRage.Game.MyCubeSize.Large, IsStatic = true, DisplayName = "WS Welder NAME",
  PersistentFlags = VRage.ObjectBuilders.MyPersistentEntityFlags2.InScene | VRage.ObjectBuilders.MyPersistentEntityFlags2.CastShadows,
  PositionAndOrientation = new VRage.MyPositionAndOrientation(wpos, (VRageMath.Vector3)m.Forward, (VRageMath.Vector3)m.Up) };
var w = mk("MyObjectBuilder_ShipWelder", "LargeShipWelder", new VRageMath.Vector3I(0, 0, 0)); var bat = mk("MyObjectBuilder_BatteryBlock", "LargeBlockBatteryBlock", new VRageMath.Vector3I(1, 0, 0));
{ var fi = bat.GetType().GetField("CurrentStoredPower"); if (fi != null) fi.SetValue(bat, 3f); }
((VRage.Game.MyObjectBuilder_FunctionalBlock)w).Enabled = true;
grid.CubeBlocks = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeBlock> { w, bat };
Sandbox.ModAPI.MyAPIGateway.Entities.RemapObjectBuilder(grid);
var ent = Sandbox.ModAPI.MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(grid) as Sandbox.Game.Entities.MyCubeGrid;
for (int i = 0; i < 30; i++) yield return null;
Sandbox.Game.Weapons.MyShipToolBase tool = null; foreach (var f in ent.GetFatBlocks()) if (f is Sandbox.Game.Weapons.MyShipToolBase) tool = (Sandbox.Game.Weapons.MyShipToolBase)f;
var sph = tool.DetectorSphere; var wc = VRageMath.Vector3D.Transform((VRageMath.Vector3D)sph.Center, ent.WorldMatrix);
var act = typeof(Sandbox.Game.Weapons.MyShipToolBase).GetField("m_isActivated", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
Console.WriteLine("WELDER min " + tool.Min + " max " + tool.Max + " working=" + tool.IsWorking + " enabled=" + tool.Enabled + " functional=" + tool.IsFunctional + " activated=" + (act == null ? "?" : act.GetValue(tool).ToString()) + " powered=" + tool.ResourceSink.IsPoweredByType(Sandbox.Game.EntityComponents.MyResourceDistributorComponent.ElectricityId));
Console.WriteLine("SPHERE local " + sph.Center + " r=" + sph.Radius + " world->rig cell " + rig.WorldToGridInteger(wc) + " rig-local m " + VRageMath.Vector3D.Transform(wc, rig.PositionComp.WorldMatrixNormalizedInv));
var bs = new VRageMath.BoundingSphereD(wc, sph.Radius); var found = Sandbox.Game.Entities.MyEntities.GetEntitiesInSphere(ref bs);
foreach (var e in found) { var g = e as Sandbox.Game.Entities.MyCubeGrid; if (g == null) continue; string s = "IN SPHERE grid " + g.EntityId + " preview=" + g.IsPreview + " projector=" + (g.Projector != null) + " blocks=" + g.BlocksCount;
  if (g.Projector != null) { var hs = new System.Collections.Generic.HashSet<Sandbox.Game.Entities.Cube.MySlimBlock>(); g.GetBlocksInsideSphere(ref bs, hs); foreach (var b in hs) s += " | " + b.BlockDefinition.Id.SubtypeName + b.Position + ":" + g.Projector.CanBuild(b, true); }
  Console.WriteLine(s); }
found.Clear();
for (int s = 0; s < SECS; s++) { for (int i = 0; i < 120; i++) yield return null; int real = 0; var grp = Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(rig); foreach (var n in grp.Nodes) real += n.NodeData.BlocksCount;
  Console.WriteLine("T+" + (s + 1) * 2 + "s real=" + real + " expect r=" + (22 - real) + " | " + ws() + " | " + v1()); }
