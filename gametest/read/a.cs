MySession.Static.Settings.AutoSaveInMinutes = 0;
Console.WriteLine("A projecting " + mp.IsProjecting + " " + ws() + " hash " + wh() + " PbM " + ph());
Console.WriteLine("A " + v1());
Console.WriteLine("A PB info: " + ((Sandbox.ModAPI.IMyTerminalBlock)pb).DetailedInfo.Replace("\n", " // "));
Console.WriteLine("A PB:\n" + (pb == null ? "none" : pb.CustomData));
