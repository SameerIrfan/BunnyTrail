using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BunnyTrail.Core;

// Bunny Trail level tool (runs the same Core code as the game).
//   validate <dir|file> [--write]   validate levels, print optimal/par, optionally write them back
//   solve <file>                    print the optimal solution
static class Program
{
    static int Main(string[] args)
    {
        if (args.Length < 2) { Console.WriteLine("usage: validate <dir|file> [--write] | solve <file>"); return 2; }
        switch (args[0])
        {
            case "validate": return Validate(args[1], args.Contains("--write"));
            case "solve": return SolveOne(args[1]);
            case "gen": return Generator.Run(args.Skip(1).ToArray());
            case "batch": return AutoGen.Run(args.Skip(1).ToArray());
        }
        Console.WriteLine("unknown command");
        return 2;
    }

    static IEnumerable<string> Files(string path) =>
        Directory.Exists(path) ? Directory.GetFiles(path, "*.txt", SearchOption.AllDirectories).OrderBy(f => f) : new[] { path };

    static int Validate(string path, bool write)
    {
        int bad = 0;
        foreach (var f in Files(path))
        {
            var text = File.ReadAllText(f);
            LevelDef lvl;
            try { lvl = LevelParser.Parse(text); }
            catch (Exception e) { Console.WriteLine($"FAIL {Path.GetFileName(f)}: parse: {e.Message}"); bad++; continue; }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var rep = LevelValidator.Validate(lvl, 2_000_000);
            var tag = rep.Ok ? "ok  " : "FAIL";
            Console.WriteLine($"{tag} {Path.GetFileName(f),-12} {lvl.Width}x{lvl.Height} optimal={rep.Solve?.Optimal,-3} par={rep.SuggestedPar,-3} states={rep.Solve?.Explored,-8} {sw.ElapsedMilliseconds}ms  {lvl.Name}");
            foreach (var e in rep.Errors) Console.WriteLine("     error: " + e);
            foreach (var w in rep.Warnings) Console.WriteLine("     warn: " + w);
            if (!rep.Ok) { bad++; continue; }
            if (write)
            {
                text = SetKey(text, "optimal", rep.Solve.Optimal.ToString());
                text = SetKey(text, "par", rep.SuggestedPar.ToString());
                File.WriteAllText(f, text);
            }
        }
        Console.WriteLine(bad == 0 ? "ALL LEVELS VALID" : bad + " level(s) failed");
        return bad == 0 ? 0 : 1;
    }

    static string SetKey(string text, string key, string value)
    {
        var rx = new Regex("^" + key + @":.*$", RegexOptions.Multiline);
        if (rx.IsMatch(text)) return rx.Replace(text, key + ": " + value, 1);
        int g = text.IndexOf("grid:", StringComparison.Ordinal);
        return text.Insert(g, key + ": " + value + "\n");
    }

    static int SolveOne(string f)
    {
        var lvl = LevelParser.Parse(File.ReadAllText(f));
        var res = Solver.Solve(new BoardState(lvl), 3_000_000);
        Console.WriteLine(res);
        var s = new BoardState(lvl);
        foreach (var a in res.Solution)
        {
            var d = lvl.Objects[a.Obj];
            Console.WriteLine($"  {a.Kind} {d.Kind}@{s.PosOf(a.Obj)} {(a.Kind == ActionKind.Move ? a.Dir.ToString() : "")}");
            Rules.Apply(s, a);
        }
        return res.Solved ? 0 : 1;
    }
}
