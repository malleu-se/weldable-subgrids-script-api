Console.WriteLine("ELAPSED " + MySession.Static.ElapsedPlayTime + " autosave " + MySession.Static.Settings.AutoSaveInMinutes);
Console.WriteLine("PB working=" + (pb != null && pb.IsWorking) + " data: " + (pb == null ? "none" : pb.CustomData.Replace("\n", " // ")));
Console.WriteLine(ws()); Console.WriteLine(v1());
for (int i = 0; i < 600; i++) yield return null;
Console.WriteLine("LATER data: " + (pb == null ? "none" : pb.CustomData.Replace("\n", " // ")));
Console.WriteLine(ws()); Console.WriteLine(v1());
foreach (var e in Sandbox.Game.Entities.MyEntities.GetEntities()) { var g = e as Sandbox.Game.Entities.MyCubeGrid; if (g != null && g.IsPreview) Console.WriteLine("PREVIEW blocks=" + g.BlocksCount + " projector=" + (g.Projector != null) + " '" + g.DisplayName + "'"); }
