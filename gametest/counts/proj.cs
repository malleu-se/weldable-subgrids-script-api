var grp = Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(rig);
var list = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid> { (VRage.Game.MyObjectBuilder_CubeGrid)rig.GetObjectBuilder(true) };
foreach (var n in grp.Nodes) if (n.NodeData != rig) list.Add((VRage.Game.MyObjectBuilder_CubeGrid)n.NodeData.GetObjectBuilder(true));
var free = new VRage.Game.MyObjectBuilder_CubeGrid { GridSizeEnum = VRage.Game.MyCubeSize.Large, IsStatic = false, DisplayName = "Docked",
  PersistentFlags = VRage.ObjectBuilders.MyPersistentEntityFlags2.InScene | VRage.ObjectBuilders.MyPersistentEntityFlags2.CastShadows,
  PositionAndOrientation = new VRage.MyPositionAndOrientation(rig.GridIntegerToWorld(new VRageMath.Vector3I(9, 0, 0)), (VRageMath.Vector3)rig.WorldMatrix.Forward, (VRageMath.Vector3)rig.WorldMatrix.Up) };
free.CubeBlocks = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeBlock> { mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", new VRageMath.Vector3I(0, 0, 0)), mk("MyObjectBuilder_Reactor", "LargeBlockSmallGenerator", new VRageMath.Vector3I(1, 0, 0)), mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", new VRageMath.Vector3I(2, 0, 0)) };
if (WITHFREE) list.Add(free);
string c = ""; foreach (var g in list) c += g.CubeBlocks.Count + "+"; Console.WriteLine("BP grids " + c);
Sandbox.ModAPI.Interfaces.TerminalPropertyExtensions.SetValueBool(tb, "KeepProjection", true);
mp.ProjectionOffset = new VRageMath.Vector3I(2, 0, 0); mp.UpdateOffsetAndRotation();
p.SetNewBlueprint(list);
for (int i = 0; i < 300; i++) yield return null;
Console.WriteLine("PROJECTING " + mp.IsProjecting + " offset " + mp.ProjectionOffset);
if (mp.ProjectedGrid != null) { var bl = new System.Collections.Generic.List<VRage.Game.ModAPI.IMySlimBlock>(); mp.ProjectedGrid.GetBlocks(bl); int off = 0;
  foreach (var b in bl) if (rig.WorldToGridInteger(mp.ProjectedGrid.GridIntegerToWorld(b.Position)) != b.Position) off++; Console.WriteLine("HOLO main blocks " + bl.Count + " misaligned " + off); }
foreach (var e in Sandbox.Game.Entities.MyEntities.GetEntities()) { var g = e as Sandbox.Game.Entities.MyCubeGrid; if (g != null && g.IsPreview) Console.WriteLine("PREVIEW " + g.EntityId + " blocks=" + g.BlocksCount + " projector=" + (g.Projector != null) + " first at rig cell " + rig.WorldToGridInteger(g.GridIntegerToWorld(System.Linq.Enumerable.First(g.GetBlocks()).Position))); }
Console.WriteLine(ws()); Console.WriteLine(v1());
