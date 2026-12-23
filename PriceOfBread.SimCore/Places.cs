using System;
using System.Collections.Generic;
using System.IO;

namespace PriceOfBread.SimCore;

public static class Places
{
    public sealed record Place(string Name, double Lat, double Lon, string Kind, string Terrain, double[]? Rule = null, string? Culture = null, string? Religion = null, double Hydro = 0, double? Arable = null);

    public const double MaxSpacingKm = 850.0;

    private static readonly Dictionary<string, Place> ByName = Load();
    public static IReadOnlyCollection<Place> All => ByName.Values;

    private static Dictionary<string, Place> Load()
    {
        var asm = typeof(Places).Assembly;
        string? res = Array.Find(asm.GetManifestResourceNames(), n => n.EndsWith("places.json", StringComparison.Ordinal));
        if (res is null) throw new InvalidOperationException("places.json が埋め込まれていない。SimCore.csproj の EmbeddedResource を確認");
        using var st = asm.GetManifestResourceStream(res)!;
        using var rd = new StreamReader(st);
        var rows = System.Text.Json.JsonSerializer.Deserialize<Row[]>(rd.ReadToEnd(), WorldData.Options)
                   ?? throw new InvalidOperationException("places.json の読込に失敗");
        var d = new Dictionary<string, Place>(rows.Length);
        foreach (var r in rows)
            if (!d.TryAdd(r.Name, new Place(r.Name, r.Lat, r.Lon, r.Kind, r.Terrain, r.Rule, r.Culture, r.Religion, r.Hydro, r.Arable)))
                throw new InvalidOperationException($"places.json の重複: {r.Name}");
        return d;
    }

    private sealed class Row
    {
        public string Name { get; set; } = "";
        public double Lat { get; set; }
        public double Lon { get; set; }
        public string Kind { get; set; } = "";
        public string Terrain { get; set; } = "";
        public double[]? Rule { get; set; }
        public string? Culture { get; set; }
        public string? Religion { get; set; }
        public double Hydro { get; set; }   // (1789) c235el 州の水力の素の量（MW）。無い行は 0
        public double? Arable { get; set; }   // (2224) 州の耕地（千 ha・HYDE 3.3・窓 1950 年・州ごとの年の和の最大）。欄なしは 7 行だけ（州と重なる標的の行）。書かれた 0 は 0
    }

    public static Terrain TerrainOf(string name)
        => ByName.TryGetValue(name, out var p) ? p.Terrain switch
        {
            "water_major" => SimCore.Terrain.WaterMajor,
            "water_minor" => SimCore.Terrain.WaterMinor,
            "hill" => SimCore.Terrain.Hill,
            "forest" => SimCore.Terrain.Forest,
            "mountain" => SimCore.Terrain.Mountain,
            "barren" => SimCore.Terrain.Barren,
            _ => SimCore.Terrain.Plain,
        } : SimCore.Terrain.Plain;

    public static double[]? RuleOf(string name)
        => ByName.TryGetValue(name, out var p) && p.Rule is { Length: 4 } r && r[0] >= 0 && r[1] >= 0 && r[2] >= 0 && r[3] >= 0 && System.Math.Abs(r[0] + r[1] + r[2] + r[3] - 1.0) < 1e-9
            ? (double[])r.Clone() : null;

    /// <summary>(1278) 植民地の名の土地の文化の札（places.json の culture）。無い名・空は null（呼び手が首都の札へ逃がさない）。</summary>
    public static string? CultureOf(string name)
        => ByName.TryGetValue(name, out var p) && !string.IsNullOrEmpty(p.Culture) ? p.Culture : null;

    /// <summary>(1278) 植民地の名の土地の宗教の札（places.json の religion）。無い名・空は null。</summary>
    public static string? ReligionOf(string name)
        => ByName.TryGetValue(name, out var p) && !string.IsNullOrEmpty(p.Religion) ? p.Religion : null;

    /// <summary>(1789) c235el 州の水力の素の量（メガワット・places.json の hydro・有効数字 1 桁）。無い名・無い欄は 0（H＝0＝水車と水力発電の能力 0）。</summary>
    public static double HydroOf(string name)
        => ByName.TryGetValue(name, out var p) && p.Hydro > 0 ? p.Hydro : 0.0;

    /// <summary>(2224) 州の耕地（ha・places.json の arable は千 ha）。places.json に名が無い（試験の盤の）時だけ 1e9＝土地の限り無し。名があって欄が無い時は例外（空を 0 にしない）。書かれた 0 は 0。読み手は計器 farmslot_s と試験だけ。</summary>
    public static double ArableHaOf(string name)
    {
        if (!ByName.TryGetValue(name, out var p)) return 1e9;
        if (p.Arable is not { } a) throw new InvalidOperationException($"places.json の {name} に arable が無い（州と重なる標的の行は欄なし）");
        return a * 1000.0;
    }

    public static (double Lat, double Lon) Coord(string name)
        => ByName.TryGetValue(name, out var p) ? (p.Lat, p.Lon) : (0, 0);
}
