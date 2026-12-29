using System;
using System.Collections.Generic;
using System.Reflection;

/// <summary>Runs every public static method of the *Tests classes. Usage: dotnet run -- [part of the class name]</summary>
static class Program
{
    static int Main(string[] args)
    {
        int failed = 0, run = 0;
        foreach (var type in Assembly.GetExecutingAssembly().GetTypes())
        {
            if (!type.Name.EndsWith("Tests")) continue;
            if (args.Length > 0 && type.Name.IndexOf(args[0], StringComparison.OrdinalIgnoreCase) < 0) continue;
            foreach (var test in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                run++;
                try { test.Invoke(null, null); }
                catch (TargetInvocationException e) { failed++; Console.WriteLine($"FAIL {type.Name}.{test.Name}: {e.InnerException.Message}"); }
            }
        }
        Console.WriteLine($"{run} tests, {failed} failed");
        if (failed == 0 && run > 0) Console.WriteLine("OK");
        return failed == 0 && run > 0 ? 0 : 1;
    }
}

static class Check
{
    public static void That(bool ok, string what) { if (!ok) throw new Exception(what); }
    public static void Equal<T>(T expected, T actual, string what = "")
    { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"{what} expected {expected}, got {actual}"); }
    public static void Near(double expected, double actual, double tolerance, string what = "")
    { if (!(Math.Abs(expected - actual) <= tolerance)) throw new Exception($"{what} expected {expected} +- {tolerance}, got {actual}"); }
}
