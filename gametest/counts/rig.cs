var me = MySession.Static.LocalPlayerId;
var cam = Sandbox.Game.World.MySector.MainCamera; var pos = cam.Position + (VRageMath.Vector3D)cam.ForwardVector * 45.0;
var grid = new VRage.Game.MyObjectBuilder_CubeGrid { GridSizeEnum = VRage.Game.MyCubeSize.Large, IsStatic = true, DisplayName = "WS Rig",
  PersistentFlags = VRage.ObjectBuilders.MyPersistentEntityFlags2.InScene | VRage.ObjectBuilders.MyPersistentEntityFlags2.CastShadows,
  PositionAndOrientation = new VRage.MyPositionAndOrientation(pos, VRageMath.Vector3.Forward, VRageMath.Vector3.Up) };
grid.CubeBlocks = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeBlock>();
System.Func<string, string, int, int, VRage.Game.MyObjectBuilder_CubeBlock> mk = (type, sub, x, z) => {
  var ob = (VRage.Game.MyObjectBuilder_CubeBlock)VRage.ObjectBuilders.MyObjectBuilderSerializer.CreateNewObject(new VRage.Game.MyDefinitionId(VRage.ObjectBuilders.MyObjectBuilderType.Parse(type), sub));
  ob.Min = new VRageMath.Vector3I(x, 0, z); ob.BlockOrientation = new VRage.Game.SerializableBlockOrientation(VRageMath.Base6Directions.Direction.Forward, VRageMath.Base6Directions.Direction.Up);
  ob.Owner = me; ob.BuiltBy = me; ob.BuildPercent = 1f; ob.IntegrityPercent = 1f; ob.EntityId = 0; grid.CubeBlocks.Add(ob); return ob; };
var bat = mk("MyObjectBuilder_BatteryBlock", "LargeBlockBatteryBlock", 0, 0);
{ var fi = bat.GetType().GetField("CurrentStoredPower"); if (fi != null) fi.SetValue(bat, 3f); }
var pbo = (Sandbox.Common.ObjectBuilders.MyObjectBuilder_MyProgrammableBlock)mk("MyObjectBuilder_MyProgrammableBlock", "LargeProgrammableBlock", 1, 0);
pbo.Program = System.IO.File.ReadAllText(@"GAMETEST_DIR\scripts\logger.cs"); pbo.CustomName = "WS Logger";
var pro = (VRage.Game.MyObjectBuilder_TerminalBlock)mk("MyObjectBuilder_Projector", "LargeProjector", 2, 0); pro.CustomName = "WS Projector";
mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", 3, 0); mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", 4, 0); mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", 5, 0); mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", 6, 0);
mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", 0, 1); mk("MyObjectBuilder_Reactor", "LargeBlockSmallGenerator", 1, 1); mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", 2, 1);
Sandbox.ModAPI.MyAPIGateway.Entities.RemapObjectBuilder(grid);
var ent = Sandbox.ModAPI.MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(grid) as Sandbox.Game.Entities.MyCubeGrid;
Console.WriteLine("RIG " + (ent == null ? "FAIL" : ent.EntityId + " blocks " + ent.BlocksCount + " at " + pos));
