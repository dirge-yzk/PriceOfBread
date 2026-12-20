p='PriceOfBread.SimCore/EconomyStep.cs'
b=open(p,'rb').read().decode('utf-8')
nl='\r\n' if '\r\n' in b else '\n'
def rep(old,new):
    global b
    old=old.replace('\n',nl); new=new.replace('\n',nl)
    assert b.count(old)==1, old[:50]
    b=b.replace(old,new)
# new BFS timed after old B computed (before cyc loop)
rep("            for (int g = 0; g < ng; g++) cyc[g] = g != L && A[g] && B[g];\n",
"""            long n0 = System.Diagnostics.Stopwatch.GetTimestamp();
            {
                var tl = ProbeCt.Tl ??= new ProbeCt.W();
                if (tl.Head.Length < ng) { tl.Head = new int[ng]; tl.B2 = new bool[ng]; tl.Q = new int[ng]; }
                int ne = 0; for (int i = 0; i < np; i++) ne += region.Producers[i].Inputs.Count;
                if (tl.Nx.Length < ne) { tl.Nx = new int[ne + 64]; tl.Eg = new int[ne + 64]; }
                System.Array.Fill(tl.Head, -1, 0, ng); System.Array.Clear(tl.B2, 0, ng);
                int e = 0;
                for (int pi = 0; pi < np; pi++)
                {
                    if (zz[pi] == 1) continue;
                    var s = region.Producers[pi]; int g = s.GoodId; if (g >= ng) continue;
                    foreach (var inp in s.Inputs) { int j = inp.GoodId; if (j < ng) { tl.Nx[e] = tl.Head[j]; tl.Eg[e] = g; tl.Head[j] = e++; } }
                }
                int h = 0, t = 0; tl.B2[L] = true; tl.Q[t++] = L;
                while (h < t) { int j = tl.Q[h++]; for (int ee = tl.Head[j]; ee >= 0; ee = tl.Nx[ee]) { int g = tl.Eg[ee]; if (!tl.B2[g]) { tl.B2[g] = true; tl.Q[t++] = g; } } }
                long n1 = System.Diagnostics.Stopwatch.GetTimestamp();
                int mis = 0; for (int g = 0; g < ng; g++) if (tl.B2[g] != B[g]) mis++;
                ProbeCt.AddNew(n1 - n0, mis, ne);
            }
            for (int g = 0; g < ng; g++) cyc[g] = g != L && A[g] && B[g];
""")
rep("    public static class ProbeCt { static long s1,","    public static class ProbeCt { public sealed class W { public int[] Head = [], Nx = [], Eg = [], Q = []; public bool[] B2 = []; } [System.ThreadStatic] public static W? Tl; static long sn, mism, edges; public static void AddNew(long t, int m, int ne) { System.Threading.Interlocked.Add(ref sn, t); System.Threading.Interlocked.Add(ref mism, m); System.Threading.Interlocked.Add(ref edges, ne); } public static string NewStr() => $\" new_bfs={sn * 1.0 / System.Diagnostics.Stopwatch.Frequency:F3} mismatches={mism} edges={edges}\"; static long s1,")
rep("{s4 * f:F3}\\n\")","{s4 * f:F3}{NewStr()}\\n\")")
open(p,'wb').write(b.encode('utf-8'))
