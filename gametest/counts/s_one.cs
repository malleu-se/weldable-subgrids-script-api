var p = Sandbox.Game.Entities.MyEntities.GetEntityById(106042921242971339L) as Sandbox.Game.Entities.Blocks.MyProjectorBase;
var grid = new VRage.Game.MyObjectBuilder_CubeGrid { GridSizeEnum = VRage.Game.MyCubeSize.Large, IsStatic = true, DisplayName = "One",
  PersistentFlags = VRage.ObjectBuilders.MyPersistentEntityFlags2.InScene | VRage.ObjectBuilders.MyPersistentEntityFlags2.CastShadows,
  PositionAndOrientation = new VRage.MyPositionAndOrientation(VRageMath.Vector3D.Zero, VRageMath.Vector3.Forward, VRageMath.Vector3.Up) };
grid.CubeBlocks = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeBlock>();
System.Action<string, string, int> mk = (type, sub, x) => {
  var ob = (VRage.Game.MyObjectBuilder_CubeBlock)VRage.ObjectBuilders.MyObjectBuilderSerializer.CreateNewObject(new VRage.Game.MyDefinitionId(VRage.ObjectBuilders.MyObjectBuilderType.Parse(type), sub));
  ob.Min = new VRageMath.Vector3I(x, 0, 0); ob.BlockOrientation = new VRage.Game.SerializableBlockOrientation(VRageMath.Base6Directions.Direction.Forward, VRageMath.Base6Directions.Direction.Up);
  ob.BuildPercent = 1f; ob.IntegrityPercent = 1f; grid.CubeBlocks.Add(ob); };
mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", 0); mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", 1);
mk("MyObjectBuilder_BatteryBlock", "LargeBlockBatteryBlock", 2); mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", 3); mk("MyObjectBuilder_Reactor", "LargeBlockSmallGenerator", 4);
p.SetNewBlueprint(new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid> { grid });
for (int i = 0; i < 30; i++) yield return null;
var mp = (Sandbox.ModAPI.IMyProjector)p;
Console.WriteLine("PROJECTING " + mp.IsProjecting + " holo=" + (mp.ProjectedGrid != null));
if (mp.ProjectedGrid != null) { var bl = new System.Collections.Generic.List<VRage.Game.ModAPI.IMySlimBlock>(); mp.ProjectedGrid.GetBlocks(bl);
  foreach (var b in bl) Console.WriteLine("HOLO " + b.BlockDefinition.Id.SubtypeName + " at rig cell " + p.CubeGrid.WorldToGridInteger(mp.ProjectedGrid.GridIntegerToWorld(b.Position)) + " canbuild=" + mp.CanBuild(b, true)); }
Console.WriteLine("OFFSET " + mp.ProjectionOffset + " rot " + mp.ProjectionRotation);
