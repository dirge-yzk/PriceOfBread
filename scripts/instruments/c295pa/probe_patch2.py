import sys
s=open(sys.argv[1],'rb').read().decode('utf-8')
def rep(a,b):
    global s
    assert a in s,a
    s=s.replace(a,b,1)
rep("            foreach (int i in live)\n","            ProbeLog.Write($\"grp lp{lp} k{k} 置いた{live.Count} 外した{k - live.Count}\");\n            foreach (int i in live)\n")
rep("                if (double.IsFinite(prod) && prod > 0) { p.Productivity = prod; p.HeadsLastMonth = 0; }","                ProbeLog.D[p] = (A[i, i], 0.0, double.IsFinite(prod) && prod > 0, vNeed);\n                if (double.IsFinite(prod) && prod > 0) { p.Productivity = prod; p.HeadsLastMonth = 0; }")
rep("        SteerNonSeatSet(w, rg, set);   // (1980) c284nv 器の外の個体は同じ POP の相手と同時に置く（1 つずつ置くと後の置きが前の個体の率を動かす）","        ProbeLog.Write($\"== {ProbeLog.Caller()} 州 {rg.Name} 個体 {set.Count} 置きの組\");\n        SteerNonSeatSet(w, rg, set);   // (1980) c284nv 器の外の個体は同じ POP の相手と同時に置く（1 つずつ置くと後の置きが前の個体の率を動かす）\n        ProbeAfter(w, rg, set);")
rep("    private static (int A, int B) Decide(","""    internal static void ProbeAfter(World w, Region rg, List<(Producer, double)> set)
    {
        foreach (var (p, rate) in set)
        {
            double sig = UtilityAgent.FacilityBuildScore(w, rg, p).Signal;
            bool seat = FactoryEquipment.SeatUnits(p, w.Coef, rg.SlotsPlaced);
            ProbeLog.Write($"  {Catalog.Goods[p.GoodId].Name} seat{(seat?1:0)} 目標 {rate:G6} 信号 {sig:G6} 差 {sig - rate:G3} 生産性 {p.Productivity:G4} 頭数控え {p.HeadsLastMonth:G4} 対角 {(ProbeLog.D.TryGetValue(p, out var dd) ? dd.D0 : double.NaN):G4} 枢軸 0 置けた {(ProbeLog.D.TryGetValue(p, out var d3) ? d3.Placed : false)} v {(ProbeLog.D.TryGetValue(p, out var d4) ? d4.V : double.NaN):G4}");
            ProbeLog.D.Remove(p);
        }
    }

    private static (int A, int B) Decide(""")
s=s.rstrip('\n')+"\n\ninternal static class ProbeLog\n{\n    public static System.Collections.Generic.Dictionary<Producer, (double D0, double Piv, bool Placed, double V)> D = new();\n    public static void Write(string t) { var f = Environment.GetEnvironmentVariable(\"POB_PROBE\"); if (f != null) System.IO.File.AppendAllText(f, t + \"\\n\"); }\n    public static string Caller() { foreach (var fr in new System.Diagnostics.StackTrace().GetFrames()) { var m = fr.GetMethod(); if (m?.DeclaringType != null && m.DeclaringType.Name != \"StateBuildSignalTests\" && m.DeclaringType.Name.EndsWith(\"Tests\")) return m.DeclaringType.Name + \".\" + m.Name; } return \"?\"; }\n}\n"
open(sys.argv[2],'wb').write(s.encode('utf-8'))
