var list = new System.Collections.Generic.List<VRage.Game.MyObjectBuilder_CubeGrid> { (VRage.Game.MyObjectBuilder_CubeGrid)rig.GetObjectBuilder(true) };
Console.WriteLine("G4 BP grids " + cnt(list));
mp.SetProjectedGrid(null); for (int i = 0; i < 60; i++) yield return null;
p.SetNewBlueprint(list); for (int i = 0; i < 360; i++) yield return null;
Console.WriteLine("G4 WS.Hash " + wh() + " PbM_Hash " + ph()); Console.WriteLine("G4 expect " + hx(list));
Console.WriteLine("G4 " + ws() + " | game per-type hash input: t=" + mp.TotalBlocks);
