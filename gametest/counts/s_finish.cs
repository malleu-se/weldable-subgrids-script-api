var p = Sandbox.Game.Entities.MyEntities.GetEntityById(106042921242971339L) as Sandbox.Game.Entities.Blocks.MyProjectorBase;
var pb = Sandbox.Game.Entities.MyEntities.GetEntityById(78601808433636956L) as Sandbox.Game.Entities.Cube.MyTerminalBlock;
var mp = (Sandbox.ModAPI.IMyProjector)p; var me = MySession.Static.LocalPlayerId;
mp.ProjectionOffset = new VRageMath.Vector3I(-4, 0, 0); mp.UpdateOffsetAndRotation();
for (int i = 0; i < 200; i++) yield return null;
Console.WriteLine("MOVED " + pb.CustomData.Split('\n')[1]);
for (int step = 0; step < 7; step++) {
  if (mp.ProjectedGrid == null) { Console.WriteLine("NO HOLO at step " + step); break; }
  var bl = new System.Collections.Generic.List<VRage.Game.ModAPI.IMySlimBlock>(); mp.ProjectedGrid.GetBlocks(bl);
  int can = 0; VRage.Game.ModAPI.IMySlimBlock pick = null;
  foreach (var b in bl) if (mp.CanBuild(b, true).ToString() == "OK") { can++; if (pick == null) pick = b; }
  Console.WriteLine("STEP " + step + " truth buildable=" + can + (pick == null ? "" : " building " + pick.BlockDefinition.Id.SubtypeName));
  if (pick == null) break;
  mp.Build(pick, me, me, true, me);
  for (int i = 0; i < 200; i++) yield return null;
  Console.WriteLine("  AFTER " + pb.CustomData.Split('\n')[1]);
}
for (int i = 0; i < 200; i++) yield return null;
Console.WriteLine("END projecting=" + mp.IsProjecting + " " + pb.CustomData.Split('\n')[1]);
