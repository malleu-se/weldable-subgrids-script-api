VRage.Game.Components.MySessionComponentBase comp = null;
var fld = typeof(MySession).GetField("m_sessionComponents", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
foreach (var o in (System.Collections.IEnumerable)fld.GetValue(MySession.Static)) { var val = o.GetType().GetProperty("Value") != null ? o.GetType().GetProperty("Value").GetValue(o) : o; var sc = val as VRage.Game.Components.MySessionComponentBase; if (sc != null && sc.GetType().Name == "CompanionSession") comp = sc; }
if (comp == null) { Console.WriteLine("NO COMPANION SESSION"); yield break; }
System.Func<int, string> time = frames => "";
var sw = new System.Diagnostics.Stopwatch();
for (int round = 0; round < 2; round++) {
  if (round == 1) {
    Sandbox.Game.Entities.MyCubeGrid big = null; foreach (var e in Sandbox.Game.Entities.MyEntities.GetEntities()) { var g = e as Sandbox.Game.Entities.MyCubeGrid; if (g != null && !g.IsPreview && (big == null || g.BlocksCount > big.BlocksCount)) big = g; }
    var list = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid> { (VRage.Game.MyObjectBuilder_CubeGrid)big.GetObjectBuilder(true) }; int tot = big.BlocksCount;
    foreach (var n in Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(big).Nodes) if (n.NodeData != big) { list.Add((VRage.Game.MyObjectBuilder_CubeGrid)n.NodeData.GetObjectBuilder(true)); tot += n.NodeData.BlocksCount; }
    Console.WriteLine("BIG blueprint '" + big.DisplayName + "' grids " + list.Count + " blocks " + tot);
    mp.SetProjectedGrid(null); for (int i = 0; i < 60; i++) yield return null;
    mp.ProjectionOffset = new VRageMath.Vector3I(0, 40, 0); mp.UpdateOffsetAndRotation();
    p.SetNewBlueprint(list); for (int i = 0; i < 600; i++) yield return null;
    Console.WriteLine("BIG " + ws()); Console.WriteLine("BIG " + v1());
  }
  double total = 0, worst = 0; int n2 = 0; bool has = false;
  for (int f = 0; f < 600; f++) {
    if (f % 90 == 45) { if (!has) { has = ((VRage.Game.ModAPI.IMyCubeGrid)rig).AddBlock(mk("MyObjectBuilder_CubeBlock", "LargeBlockArmorBlock", new VRageMath.Vector3I(6, 0, 1)), false) != null; } else { rig.RazeBlock(new VRageMath.Vector3I(6, 0, 1), 0UL); has = false; } }
    sw.Restart(); comp.UpdateBeforeSimulation(); comp.UpdateAfterSimulation(); sw.Stop();
    double ms = sw.Elapsed.TotalMilliseconds; total += ms; if (ms > worst) worst = ms; n2++;
    yield return null;
  }
  Console.WriteLine("ROUND " + round + " extra update pairs " + n2 + " mean " + (total / n2).ToString("0.0000") + " ms worst " + worst.ToString("0.000") + " ms | " + ws());
}
