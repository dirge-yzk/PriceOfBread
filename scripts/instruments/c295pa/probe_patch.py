import sys
p='PriceOfBread.Tests/StateBuildSignalTests.cs'
b=open(p,'rb').read().decode('utf-8')
crlf='\r\n' in b
s=b.replace('\r\n','\n')
# 1: diag after A built (before elimination)
a1="            for (int col = 0; col < k; col++)   // 部分ピボットの消去\n"
assert a1 in s
s=s.replace(a1,"            double[] diag0 = new double[k]; for (int i = 0; i < k; i++) diag0[i] = A[i, i];\n            double[,] Acopy = (double[,])A.Clone();\n"+a1,1)
a2="            for (int i = 0; i < k; i++)\n            {\n                var p = S[i].P;\n                double vNeed"
assert a2 in s
s=s.replace(a2,"            { double mn = double.MaxValue, mnp = double.MaxValue; for (int i = 0; i < k; i++) { mn = Math.Min(mn, Math.Abs(diag0[i])); mnp = Math.Min(mnp, Math.Abs(A[i, i])); } ProbeLog.Last = $\"grp lp{lp} k{k} mindiag0 {mn:G4} minpivot {mnp:G4}\"; ProbeLog.Write(ProbeLog.Last); }\n"+a2,1)
a3="        SteerNonSeatSet(w, rg, set);   // (1980) c284nv 器の外の個体は同じ POP"
assert a3 in s
s=s.replace(a3,"        ProbeLog.Write($\"== {ProbeLog.Caller()} 州 {rg.Name} 個体 {set.Count} 置きの組\");\n"+a3,1)
a4="    private static (int A, int B) Decide("
s=s.replace(a4,"""    internal static void ProbeAfter(World w, Region rg, List<(Producer, double)> set)
    {
        foreach (var (p, rate) in set)
        {
            double sig = UtilityAgent.FacilityBuildScore(w, rg, p).Signal;
            bool seat = FactoryEquipment.SeatUnits(p, w.Coef, rg.SlotsPlaced);
            ProbeLog.Write($"  {Catalog.Goods[p.GoodId].Name} seat{(seat?1:0)} 目標 {rate:G6} 信号 {sig:G6} 差 {sig - rate:G3} 生産性 {p.Productivity:G4} 頭数控え {p.HeadsLastMonth:G4}");
        }
    }

"""+a4,1)
a5="        SteerNonSeatSet(w, rg, set);   // (1980) c284nv 器の外の個体は同じ POP"
s=s.replace(a5,a5+"\n        ProbeAfter(w, rg, set);",1)
s=s.replace("\n}\n","\n}\ninternal static class ProbeLog\n{\n    public static string Last = \"\";\n    public static void Write(string t) { var f = Environment.GetEnvironmentVariable(\"POB_PROBE\"); if (f != null) System.IO.File.AppendAllText(f, t + \"\\n\"); }\n    public static string Caller() { foreach (var fr in new System.Diagnostics.StackTrace().GetFrames()) { var m = fr.GetMethod(); if (m?.DeclaringType != null && m.DeclaringType.Name != \"StateBuildSignalTests\" && m.DeclaringType.Name.EndsWith(\"Tests\")) return m.DeclaringType.Name + \".\" + m.Name; } return \"?\"; }\n}\n",1) if False else s
if not s.rstrip().endswith('}'): raise SystemExit('x')
s=s.rstrip('\n')+"\n\ninternal static class ProbeLog\n{\n    public static string Last = \"\";\n    public static void Write(string t) { var f = Environment.GetEnvironmentVariable(\"POB_PROBE\"); if (f != null) System.IO.File.AppendAllText(f, t + \"\\n\"); }\n    public static string Caller() { foreach (var fr in new System.Diagnostics.StackTrace().GetFrames()) { var m = fr.GetMethod(); if (m?.DeclaringType != null && m.DeclaringType.Name != \"StateBuildSignalTests\" && m.DeclaringType.Name.EndsWith(\"Tests\")) return m.DeclaringType.Name + \".\" + m.Name; } return \"?\"; }\n}\n"
if crlf: s=s.replace('\n','\r\n')
open(p,'wb').write(s.encode('utf-8'))
