System.Func<string> wh = () => { var pr = tb.GetProperty("WS.Hash"); return pr == null ? "NOPROP" : "'" + tb.GetValue<string>("WS.Hash") + "'"; };
System.Func<System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>, string> hx = (grids) => {
  int total = 0; var cnt = new System.Collections.Generic.SortedDictionary<string,int>(System.StringComparer.Ordinal);
  foreach (var g in grids) foreach (var b in g.CubeBlocks) { total++; if (b.GetType() == typeof(VRage.Game.MyObjectBuilder_CubeBlock)) continue;
    var def = Sandbox.Definitions.MyDefinitionManager.Static.GetCubeBlockDefinition(b.GetId()); string k = def.ToString(); int c; cnt.TryGetValue(k, out c); cnt[k] = c + 1; }
  string text = rig.GridSizeEnum + "|" + total; foreach (var kv in cnt) text += "|" + kv.Key + "=" + kv.Value;
  uint hsh = 2166136261; unchecked { foreach (char ch in text) { hsh ^= ch; hsh *= 16777619; } } return "'" + hsh.ToString("x8") + "' (" + text + ")"; };
System.Func<System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>> stored = () => { var ob = p.GetObjectBuilderCubeBlock(false); return (System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>)ob.GetType().GetField("ProjectedGrids").GetValue(ob); };
System.Func<VRage.Game.MyObjectBuilder_CubeGrid, bool> isWheel = (g) => { foreach (var b in g.CubeBlocks) if (b is Sandbox.Common.ObjectBuilders.MyObjectBuilder_Wheel) return true; return false; };
System.Func<string> ph = () => { var pr = tb.GetProperty("PbM_Hash"); if (pr == null) return "NOPROP"; var a = tb.GetValue<string[]>("PbM_Hash"); return a == null ? "null" : "[" + string.Join(", ", a) + "]"; };
System.Func<System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>> real = () => { var grp0 = Sandbox.Game.Entities.MyCubeGridGroups.Static.Mechanical.GetGroup(rig);
  var l0 = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid> { (VRage.Game.MyObjectBuilder_CubeGrid)rig.GetObjectBuilder(true) };
  foreach (var n0 in grp0.Nodes) if (n0.NodeData != rig) l0.Add((VRage.Game.MyObjectBuilder_CubeGrid)n0.NodeData.GetObjectBuilder(true)); return l0; };
System.Func<System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid>, string> cnt = (l0) => { string c0 = ""; foreach (var g0b in l0) c0 += g0b.CubeBlocks.Count + (isWheel(g0b) ? "w+" : "+"); return c0; };
