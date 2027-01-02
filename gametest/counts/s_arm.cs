var p = Sandbox.Game.Entities.MyEntities.GetEntityById(106042921242971339L) as Sandbox.Game.Entities.Blocks.MyProjectorBase;
var pb = Sandbox.Game.Entities.MyEntities.GetEntityById(78601808433636956L) as Sandbox.Game.Entities.Cube.MyTerminalBlock;
var mp = (Sandbox.ModAPI.IMyProjector)p; var me = MySession.Static.LocalPlayerId; var rig = p.CubeGrid;
System.Func<string, string, VRageMath.Vector3I, VRage.Game.MyObjectBuilder_CubeBlock> mk = (type, sub, at) => {
  var ob = (VRage.Game.MyObjectBuilder_CubeBlock)VRage.ObjectBuilders.MyObjectBuilderSerializer.CreateNewObject(new VRage.Game.MyDefinitionId(VRage.ObjectBuilders.MyObjectBuilderType.Parse(type), sub));
  ob.Min = at; ob.BlockOrientation = new VRage.Game.SerializableBlockOrientation(VRageMath.Base6Directions.Direction.Forward, VRageMath.Base6Directions.Direction.Up);
  ob.Owner = me; ob.BuiltBy = me; ob.BuildPercent = 1f; ob.IntegrityPercent = 1f; ob.EntityId = 0; return ob; };
var sb = ((VRage.Game.ModAPI.IMyCubeGrid)rig).AddBlock(mk("MyObjectBuilder_MotorStator", "LargeStator", new VRageMath.Vector3I(3, 1, 0)), false);
Console.WriteLine("STATOR added=" + (sb != null));
if (sb == null) yield break;
for (int i = 0; i < 20; i++) yield return null;
var st = sb.FatBlock as Sandbox.Game.Entities.Blocks.MyMechanicalConnectionBlockBase;
if (st.TopGrid == null) { st.RecreateTop(me, 0, true); for (int i = 0; i < 60; i++) yield return null; }
Console.WriteLine("HEAD grid=" + (st.TopGrid == null ? "none" : st.TopGrid.EntityId.ToString()));
if (st.TopGrid == null) yield break;
var hg = (VRage.Game.ModAPI.IMyCubeGrid)st.TopGrid; var hb = st.TopBlock; var up = VRageMath.Base6Directions.GetIntVector(hb.Orientation.Up);
for (int k = 1; k <= 3; k++) { var a = hg.AddBlock(mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", hb.Position + up * k), false); Console.WriteLine("ARM " + k + " " + (a != null)); }
var a4 = hg.AddBlock(mk("MyObjectBuilder_Reactor", "LargeBlockSmallGenerator", hb.Position + up * 4), false); Console.WriteLine("ARM 4 " + (a4 != null));
for (int i = 0; i < 20; i++) yield return null;
var list = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid> { (VRage.Game.MyObjectBuilder_CubeGrid)rig.GetObjectBuilder(true), (VRage.Game.MyObjectBuilder_CubeGrid)st.TopGrid.GetObjectBuilder(true) };
Console.WriteLine("BP grids " + list[0].CubeBlocks.Count + " + " + list[1].CubeBlocks.Count);
Sandbox.ModAPI.Interfaces.TerminalPropertyExtensions.SetValueBool((Sandbox.ModAPI.Ingame.IMyTerminalBlock)p, "KeepProjection", true);
p.SetNewBlueprint(list);
for (int i = 0; i < 60; i++) yield return null;
mp.ProjectionOffset = new VRageMath.Vector3I(2, 0, 0); mp.UpdateOffsetAndRotation();
for (int i = 0; i < 240; i++) yield return null;
Console.WriteLine("PROJECTING " + mp.IsProjecting + " offset " + mp.ProjectionOffset);
if (mp.ProjectedGrid != null) { var bl = new System.Collections.Generic.List<VRage.Game.ModAPI.IMySlimBlock>(); mp.ProjectedGrid.GetBlocks(bl);
  foreach (var b in bl) Console.WriteLine("HOLO " + b.BlockDefinition.Id.SubtypeName + " bp " + b.Position + " at rig cell " + rig.WorldToGridInteger(mp.ProjectedGrid.GridIntegerToWorld(b.Position))); }
int previews = 0; foreach (var e in Sandbox.Game.Entities.MyEntities.GetEntities()) { var g = e as Sandbox.Game.Entities.MyCubeGrid; if (g != null && g.IsPreview) { previews++; Console.WriteLine("PREVIEW " + g.EntityId + " blocks=" + g.BlocksCount + " projector=" + (g.Projector != null)); } }
var tb = (Sandbox.ModAPI.Ingame.IMyTerminalBlock)p;
Console.WriteLine("V1 total=" + tb.GetValue<int>("WeldableSubgrids.TotalBlocks") + " rem=" + tb.GetValue<int>("WeldableSubgrids.RemainingBlocks") + " build=" + tb.GetValue<int>("WeldableSubgrids.BuildableBlocks") + " subgrids=" + tb.GetValue<int>("WeldableSubgrids.Subgrids") + " complete=" + tb.GetValue<bool>("WeldableSubgrids.IsComplete"));
Console.WriteLine("LOG " + pb.CustomData.Split('\n')[1]);
