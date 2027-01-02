var p = Sandbox.Game.Entities.MyEntities.GetEntityById(106042921242971339L) as Sandbox.Game.Entities.Blocks.MyProjectorBase;
var tb = (Sandbox.ModAPI.Ingame.IMyTerminalBlock)p; var mp = (Sandbox.ModAPI.IMyProjector)p; var rig = p.CubeGrid; var me = MySession.Static.LocalPlayerId;
System.Func<string> v1 = () => "V1 r=" + tb.GetValue<int>("WeldableSubgrids.RemainingBlocks") + " b=" + tb.GetValue<int>("WeldableSubgrids.BuildableBlocks") + " unf=" + tb.GetValue<int>("WeldableSubgrids.UnfinishedBlocks") + " complete=" + tb.GetValue<bool>("WeldableSubgrids.IsComplete");
System.Func<string> ws = () => { var d = tb.GetValue<System.Collections.Generic.Dictionary<VRage.Game.MyDefinitionBase,int>>("WS.RemainingBlocksPerType"); int typed = 0; foreach (var kv in d) typed += kv.Value; return "WS r=" + tb.GetValue<int>("WS.RemainingBlocks") + " b=" + tb.GetValue<int>("WS.BuildableBlocksCount") + " a=" + tb.GetValue<int>("WS.RemainingArmorBlocks") + " typed=" + typed + " fin=" + tb.GetValue<bool>("WS.IsFinished") + " | game r=" + mp.RemainingBlocks + " b=" + mp.BuildableBlocksCount; };
{ var old = Sandbox.Game.Entities.MyEntities.GetEntityById(123990451195995894L); if (old != null) old.Close(); }
var m = rig.WorldMatrix; var pos = rig.GridIntegerToWorld(new VRageMath.Vector3I(3, 2, 1));
var grid = new VRage.Game.MyObjectBuilder_CubeGrid { GridSizeEnum = VRage.Game.MyCubeSize.Large, IsStatic = true, DisplayName = "WSAPI Welder",
  PersistentFlags = VRage.ObjectBuilders.MyPersistentEntityFlags2.InScene | VRage.ObjectBuilders.MyPersistentEntityFlags2.CastShadows,
  PositionAndOrientation = new VRage.MyPositionAndOrientation(pos, (VRageMath.Vector3)m.Forward, (VRageMath.Vector3)m.Up) };
grid.CubeBlocks = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeBlock>();
System.Func<string, string, int, VRage.Game.MyObjectBuilder_CubeBlock> mk = (type, sub, x) => {
  var ob = (VRage.Game.MyObjectBuilder_CubeBlock)VRage.ObjectBuilders.MyObjectBuilderSerializer.CreateNewObject(new VRage.Game.MyDefinitionId(VRage.ObjectBuilders.MyObjectBuilderType.Parse(type), sub));
  ob.Min = new VRageMath.Vector3I(x, 0, 0); ob.BlockOrientation = new VRage.Game.SerializableBlockOrientation(VRageMath.Base6Directions.Direction.Forward, VRageMath.Base6Directions.Direction.Up);
  ob.Owner = me; ob.BuiltBy = me; ob.ShareMode = VRage.Game.MyOwnershipShareModeEnum.Faction; ob.BuildPercent = 1f; ob.IntegrityPercent = 1f; ob.EntityId = 0; grid.CubeBlocks.Add(ob); return ob; };
var w = mk("MyObjectBuilder_ShipWelder", "LargeShipWelder", 0); var bat = mk("MyObjectBuilder_BatteryBlock", "LargeBlockBatteryBlock", 1);
{ var fi = bat.GetType().GetField("CurrentStoredPower"); if (fi != null) fi.SetValue(bat, 3f); else { var pi = bat.GetType().GetProperty("CurrentStoredPower"); if (pi != null) pi.SetValue(bat, 3f); } }
((VRage.Game.MyObjectBuilder_FunctionalBlock)w).Enabled = true;
Sandbox.ModAPI.MyAPIGateway.Entities.RemapObjectBuilder(grid);
var ent = Sandbox.ModAPI.MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(grid) as Sandbox.Game.Entities.MyCubeGrid;
Console.WriteLine("WELDER grid " + (ent == null ? "FAIL" : ent.EntityId.ToString()));
var stator = rig.GetCubeBlock(new VRageMath.Vector3I(3, 1, 0)).FatBlock as Sandbox.Game.Entities.Blocks.MyMechanicalConnectionBlockBase;
for (int s = 0; s < 14; s++) {
  for (int i = 0; i < 90; i++) yield return null;
  var hg = stator.TopGrid;
  Console.WriteLine("T+" + (s + 1) * 1.5 + "s head=" + (hg == null ? "none" : "blocks " + hg.BlocksCount) + " | " + ws() + " | " + v1());
}
