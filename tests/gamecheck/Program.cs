// Compiles with the game's own script compiler (VRage.Scripting.MyScriptCompiler) and its own whitelist, off line.
//   WSAPI.GameCheck <Bin64> mod <folder>      all .cs files below the folder, as a mod
//   WSAPI.GameCheck <Bin64> script <file>     one programmable block script
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

static class Program
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static string bin;

    static Assembly Load(string name) => Assembly.LoadFrom(Path.Combine(bin, name + ".dll"));

    static int Main(string[] args)
    {
        bin = args[0];
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            string file = Path.Combine(bin, new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(file) ? Assembly.LoadFrom(file) : null;
        };
        return Task.Run(() => Run(args[1], args[2])).GetAwaiter().GetResult();
    }

    static int Run(string kind, string path)
    {
        var game = Load("SpaceEngineers.Game");
        int version = (int)game.GetType("SpaceEngineers.Game.SpaceEngineersGame").GetField("SE_VERSION", Any).GetRawConstantValue();
        var compilerType = Load("VRage.Scripting").GetType("VRage.Scripting.MyScriptCompiler", true);
        object compiler = compilerType.GetField("Static", Any).GetValue(null);

        // As MySpaceGameDefaultIlCompiler and MySpaceGameDefaultIlChecker do at the start of the game.
        var references = new List<string> { Assembly.Load("netstandard, Version=2.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51").Location };
        foreach (string name in new[] { "Sandbox.Game", "Sandbox.Common", "Sandbox.Graphics", "VRage", "VRage.Library", "VRage.Math", "VRage.Game",
            "VRage.Render", "VRage.Input", "SpaceEngineers.ObjectBuilders", "SpaceEngineers.Game", "System.Collections.Immutable", "ProtoBuf.Net.Core" })
            references.Add(Path.Combine(bin, name + ".dll"));
        foreach (string name in new[] { "System.Runtime", "System.Collections" })
            references.Add(Assembly.Load(name + ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a").Location);
        compilerType.GetMethod("AddReferencedAssemblies", Any).Invoke(compiler, new object[] { references.ToArray() });
        Type T(string a, string t) => Load(a).GetType(t, true);
        compilerType.GetMethod("AddImplicitInGameNamespacesFromTypes", Any).Invoke(compiler, new object[] { new[] {
            T("VRage.Library", "VRage.MyTuple"), T("VRage.Math", "VRageMath.Vector2"), T("VRage.Game", "VRage.Game.Game"),
            T("Sandbox.Common", "Sandbox.ModAPI.Interfaces.ITerminalAction"), T("Sandbox.Common", "Sandbox.ModAPI.Ingame.IMyGridTerminalSystem"),
            T("Sandbox.Game", "Sandbox.Game.EntityComponents.MyModelComponent"), T("VRage.Game", "VRage.Game.Components.IMyComponentAggregate"),
            T("VRage.Library", "VRage.Collections.ListReader`1"), T("VRage.Game", "VRage.Game.ModAPI.Ingame.IMyCubeBlock"),
            T("SpaceEngineers.Game", "SpaceEngineers.Game.ModAPI.Ingame.IMyAirVent") } });
        object whitelist = compilerType.GetProperty("Whitelist", Any).GetValue(compiler);
        var checker = game.GetType("SpaceEngineers.Game.MySpaceGameDefaultIlChecker", true);
        using (var batch = (IDisposable)whitelist.GetType().GetMethod("OpenBatch", Any).Invoke(whitelist, null))
            foreach (string step in new[] { "AllowDefaultNamespaces", "AllowSandboxNamespaces", "AllowSpaceEngineersNamespaces" })
                checker.GetMethod(step, Any).Invoke(null, new object[] { batch });

        var compile = compilerType.GetMethod("Compile", Any);
        var scriptType = compilerType.GetMethod("GetInGameScript", Any).ReturnType;
        object[] scripts;
        if (kind == "mod")
            scripts = Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories)
                .Select(f => Activator.CreateInstance(scriptType, f, File.ReadAllText(f))).ToArray();
        else
            scripts = new[] { compilerType.GetMethod("GetInGameScript", Any).Invoke(compiler, new object[] { File.ReadAllText(path), "Program", "MyGridProgram", "sealed" }) };
        Array typed = Array.CreateInstance(scriptType, scripts.Length);
        Array.Copy(scripts, typed, scripts.Length);
        var messageType = compile.GetParameters()[3].ParameterType.GetGenericArguments()[0];
        var messages = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(messageType));
        object target = Enum.Parse(compile.GetParameters()[0].ParameterType, kind == "mod" ? "Mod" : "Ingame");
        var result = ((Task<Assembly>)compile.Invoke(compiler, new object[] { target, "check.dll", typed, messages, "check", false, kind != "mod" })).Result;
        Console.WriteLine($"game {version}, {kind} {path}: {(result != null ? "COMPILED" : "FAILED")}, {scripts.Length} file(s), {messages.Count} message(s)");
        foreach (object m in messages) Console.WriteLine("  " + (messageType.GetField("Text", Any)?.GetValue(m) ?? messageType.GetProperty("Text", Any)?.GetValue(m)));
        if (result != null && kind == "mod")
        {
            // How the game finds the parts of a mod.
            foreach (Type t in result.GetTypes().Where(t => t.IsPublic))
                Console.WriteLine("  " + t.FullName + " : " + t.BaseType.Name + "  [" + string.Join(", ", t.GetCustomAttributesData().Select(a => a.AttributeType.Name)) + "]");
        }
        return result != null ? 0 : 1;
    }
}
