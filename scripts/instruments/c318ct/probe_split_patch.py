p='PriceOfBread.SimCore/EconomyStep.cs'
b=open(p,'rb').read().decode('utf-8')
nl='\r\n' if '\r\n' in b else '\n'
def rep(old,new):
    global b
    old=old.replace('\n',nl); new=new.replace('\n',nl)
    assert b.count(old)==1, old[:50]
    b=b.replace(old,new)
rep("        int np = region.Producers.Count, L = Catalog.LaborId;\n        cntOrder += ngoods; cntCyc += np;\n",
"        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();\n        int np = region.Producers.Count, L = Catalog.LaborId;\n        cntOrder += ngoods; cntCyc += np;\n")
rep("        if (L < ng && inReg[L] is not null)\n        {\n            var A = sc.MarkA;","        long t1 = System.Diagnostics.Stopwatch.GetTimestamp(); long t2 = t1, t3 = t1;\n        if (L < ng && inReg[L] is not null)\n        {\n            var A = sc.MarkA;")
rep("            B[L] = true; bool ch = true;\n","            t2 = System.Diagnostics.Stopwatch.GetTimestamp();\n            B[L] = true; bool ch = true;\n")
rep("            for (int g = 0; g < ng; g++) cyc[g] = g != L && A[g] && B[g];\n","            for (int g = 0; g < ng; g++) cyc[g] = g != L && A[g] && B[g];\n")
rep("        var order = sc.ClearOrder; int k = 0;\n","        t3 = System.Diagnostics.Stopwatch.GetTimestamp();\n        var order = sc.ClearOrder; int k = 0;\n")
rep("        for (int i = 0; i < ngoods; i++) if (order[i].Nutrition > 0) f2Ins = i + 1;\n        return order;",
"        for (int i = 0; i < ngoods; i++) if (order[i].Nutrition > 0) f2Ins = i + 1;\n        long t4 = System.Diagnostics.Stopwatch.GetTimestamp();\n        ProbeCt.Add(t1 - t0, t2 - t1, t3 - t2, t4 - t3, np, ngoods);\n        return order;")
b=b.replace("    private static Good[] BuildClearOrder(","    public static class ProbeCt { static long s1, s2, s3, s4, calls, np, ng; static int reg; public static void Add(long a, long b, long c, long d, int n, int g) { System.Threading.Interlocked.Add(ref s1, a); System.Threading.Interlocked.Add(ref s2, b); System.Threading.Interlocked.Add(ref s3, c); System.Threading.Interlocked.Add(ref s4, d); System.Threading.Interlocked.Increment(ref calls); System.Threading.Interlocked.Add(ref np, n); System.Threading.Interlocked.Add(ref ng, g); if (System.Threading.Interlocked.Exchange(ref reg, 1) == 0) System.AppDomain.CurrentDomain.ProcessExit += (_, _) => { double f = 1.0 / System.Diagnostics.Stopwatch.Frequency; System.IO.File.WriteAllText(System.Environment.GetEnvironmentVariable(\"PROBE_CT_OUT\") ?? \"probe_ct.txt\", $\"calls={calls} np={np} ng={ng} s1_index={s1 * f:F3} s2_bfsA={s2 * f:F3} s3_fixB_cycprod={s3 * f:F3} s4_dfs_f2={s4 * f:F3}\\n\"); }; } }\n    private static Good[] BuildClearOrder(",1)
open(p,'wb').write(b.encode('utf-8'))
