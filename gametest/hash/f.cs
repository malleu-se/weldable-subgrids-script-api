var q = (Sandbox.Game.Entities.Blocks.MyProgrammableBlock)pb;
((Sandbox.ModAPI.IMyProgrammableBlock)q).ProgramData = System.IO.File.ReadAllText(@"GAMETEST_DIR\scripts\logger_hash.cs");
for (int i = 0; i < 180; i++) yield return null;
Console.WriteLine("F direct " + wh()); Console.WriteLine("F PB " + pb.CustomData.Replace("\n", " // ")); Console.WriteLine("F info " + q.DetailedInfo.ToString().Replace("\n", " // "));
