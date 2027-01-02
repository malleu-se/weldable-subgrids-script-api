using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;

static class Program
{
    static int Main(string[] args)
    {
        string bin = args[0];
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            string file = Path.Combine(bin, new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(file) ? Assembly.LoadFrom(file) : null;
        };
        return Run();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Run()
    {
        int failed = 0, passed = 0;
        foreach (var test in typeof(Tests).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m.Name != "SetUp"))
        {
            Exception error = null;
            var tests = new Tests();
            try { tests.SetUp(); test.Invoke(tests, null); }
            catch (Exception e) { error = (e as TargetInvocationException)?.InnerException ?? e; }
            if (error == null) passed++; else failed++;
            Console.WriteLine((error == null ? "ok      " : "FAILED  ") + test.Name + (error == null ? "" : "\n" + string.Join("\n", error.ToString().Split('\n').Take(9))));
        }
        Console.WriteLine(passed + " passed, " + failed + " failed");
        return failed;
    }
}
