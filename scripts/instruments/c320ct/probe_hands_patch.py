import sys
p=sys.argv[1]+'/PriceOfBread.SimCore/EconomyStep.cs'
raw=open(p,'rb').read()
bom=raw.startswith(b'\xef\xbb\xbf')
b=raw.decode('utf-8-sig')
crlf='\r\n' in b
b=b.replace('\r\n','\n')
def rep(old,new,cnt=1):
    global b
    assert b.count(old)==cnt,(old[:60],b.count(old))
    b=b.replace(old,new)
# Scratch.Mode
rep("        public Good[] ClearOrder = [];\n","        public Good[] ClearOrder = [];\n        public int Mode;\n")
# rename old
s=b.index("    private static Good[] BuildClearOrder(")
e=b.index("    /// <summary>(2061) 財 <paramref name=\"gi\"/> の清算の直前")
old=b[s:e]
oldname=old.replace("BuildClearOrder(","BuildClearOrderOld(",1)
# N1: CycProd clear by range
n1=old.replace("BuildClearOrder(","BuildClearOrderN1(",1).replace("else System.Array.Clear(sc.CycProd);","else System.Array.Clear(sc.CycProd, 0, np);")
assert n1!=old
n2='''    private static Good[] BuildClearOrderN2(Region region, Good[] consumeOrder, int ngoods, byte[] zz, int ng, Scratch sc, out int f2Ins, ref long cntOrder, ref long cntCyc)
    {
        var prods = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(region.Producers);
        int np = prods.Length, L = Catalog.LaborId;
        cntOrder += ngoods; cntCyc += np;
        if (sc.Start.Length < ng + 1) { sc.Start = new int[ng + 1]; sc.IdxFill = new int[ng]; sc.Cyc = new bool[ng]; sc.MarkA = new bool[ng]; sc.MarkB = new bool[ng]; sc.InReg = new Good?[ng]; sc.VState = new byte[ng]; sc.Queue = new int[ng]; }
        else { System.Array.Clear(sc.Start); System.Array.Clear(sc.Cyc); System.Array.Clear(sc.InReg); System.Array.Clear(sc.VState); }
        if (sc.Idx.Length < np) { sc.Idx = new int[np + 16]; sc.CycProd = new bool[np + 16]; } else System.Array.Clear(sc.CycProd, 0, np);
        if (sc.ClearOrder.Length < ngoods) sc.ClearOrder = new Good[ngoods + 16];
        var start = sc.Start; var idx = sc.Idx; var inReg = sc.InReg; var cyc = sc.Cyc; var state = sc.VState; var idxFill = sc.IdxFill;
        for (int pi = 0; pi < prods.Length; pi++) { if (zz[pi] == 1) continue; int g = prods[pi].GoodId; if (g < ng) start[g + 1]++; }
        for (int g = 0; g < ng; g++) start[g + 1] += start[g];
        System.Array.Copy(start, idxFill, ng);
        for (int pi = 0; pi < prods.Length; pi++) { if (zz[pi] == 1) continue; int g = prods[pi].GoodId; if (g < ng) idx[idxFill[g]++] = pi; }
        for (int i = 0; i < ngoods; i++) inReg[consumeOrder[i].Id] = consumeOrder[i];
        if (L < ng && inReg[L] is not null)
        {
            var A = sc.MarkA; var B = sc.MarkB; System.Array.Clear(A); System.Array.Clear(B);
            var q = sc.Queue; int qh = 0, qt = 0; A[L] = true; q[qt++] = L;
            while (qh < qt)
            {
                int g = q[qh++];
                for (int ai = start[g]; ai < start[g + 1]; ai++)
                    foreach (var inp in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(prods[idx[ai]].Inputs)) { int j = inp.GoodId; if (j < ng && inReg[j] is not null && !A[j]) { A[j] = true; q[qt++] = j; } }
            }
            B[L] = true; bool ch = true;
            while (ch)
            {
                ch = false; cntCyc += np;
                for (int pi = 0; pi < prods.Length; pi++)
                {
                    if (zz[pi] == 1) continue;
                    var s = prods[pi]; int g = s.GoodId;
                    if (g >= ng || B[g]) continue;
                    foreach (var inp in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(s.Inputs)) if (inp.GoodId < ng && B[inp.GoodId]) { B[g] = true; ch = true; break; }
                }
            }
            for (int g = 0; g < ng; g++) cyc[g] = g != L && A[g] && B[g];
            for (int pi = 0; pi < prods.Length; pi++)
            {
                if (zz[pi] == 1) continue;
                var s = prods[pi];
                if (s.GoodId >= ng || !cyc[s.GoodId]) continue;
                foreach (var inp in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(s.Inputs)) if (inp.GoodId == L) { sc.CycProd[pi] = true; break; }
            }
        }
        var order = sc.ClearOrder; int k = 0;
        for (int i = 0; i < ngoods; i++) VisitN2(consumeOrder[i].Id, ng, L, prods, start, idx, inReg, cyc, state, order, ref k);
        f2Ins = 0;
        for (int i = 0; i < ngoods; i++) if (order[i].Nutrition > 0) f2Ins = i + 1;
        return order;
    }

    private static void VisitN2(int g, int ng, int L, System.ReadOnlySpan<Producer> prods, int[] start, int[] idx, Good?[] inReg, bool[] cyc, byte[] state, Good[] order, ref int k)
    {
        if (state[g] != 0) return;
        state[g] = 1;
        for (int ai = start[g]; ai < start[g + 1]; ai++)
            foreach (var inp in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(prods[idx[ai]].Inputs))
            {
                int j = inp.GoodId;
                if (j >= ng || inReg[j] is null) continue;
                if (j == L && cyc[g]) continue;
                VisitN2(j, ng, L, prods, start, idx, inReg, cyc, state, order, ref k);
            }
        state[g] = 2; order[k++] = inReg[g]!;
    }

    private static class ProbeCt
    {
        internal sealed class Acc { public long[] T = new long[3], N = new long[3], PT = new long[3], PN = new long[3]; public long Mism, Cmp; } static readonly System.Collections.Concurrent.ConcurrentBag<Acc> All = new(); [System.ThreadStatic] static Acc? acc; internal static Acc A => acc ??= Mk(); static Acc Mk() { var x = new Acc(); All.Add(x); return x; } static int reg;
        [System.ThreadStatic] static int c; [System.ThreadStatic] static Scratch? shadow;
        static void Reg() { if (System.Threading.Interlocked.Exchange(ref reg, 1) == 0) System.AppDomain.CurrentDomain.ProcessExit += (_, _) => { double f = 1.0 / System.Diagnostics.Stopwatch.Frequency; var o = ""; var T = new long[3]; var N = new long[3]; var PT = new long[3]; var PN = new long[3]; long Cmp = 0, Mism = 0; foreach (var x in All) { for (int i = 0; i < 3; i++) { T[i] += x.T[i]; N[i] += x.N[i]; PT[i] += x.PT[i]; PN[i] += x.PN[i]; } Cmp += x.Cmp; Mism += x.Mism; } for (int m = 0; m < 3; m++) o += $"mode{m} build_s={T[m] * f:F3} np_sum={N[m]} ns_per_np={T[m] * f * 1e9 / System.Math.Max(1, N[m]):F3}  prod_s={PT[m] * f:F3} scans={PN[m]} ns_per_scan={PT[m] * f * 1e9 / System.Math.Max(1, PN[m]):F3}\\n"; o += $"cmp={Cmp} mismatch={Mism}\\n"; System.IO.File.WriteAllText(System.Environment.GetEnvironmentVariable("PROBE_CT_OUT") ?? "probe_ct2.txt", o); }; }
        internal static Good[] Build(Region region, Good[] consumeOrder, int ngoods, byte[] zz, int ng, Scratch sc, out int f2Ins, ref long cntOrder, ref long cntCyc)
        {
            Reg(); int m = c++ % 3; sc.Mode = m; long a = cntCyc, a2 = cntOrder; Good[] r; int f;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            r = m == 0 ? BuildClearOrderOld(region, consumeOrder, ngoods, zz, ng, sc, out f, ref cntOrder, ref cntCyc) : m == 1 ? BuildClearOrderN1(region, consumeOrder, ngoods, zz, ng, sc, out f, ref cntOrder, ref cntCyc) : BuildClearOrderN2(region, consumeOrder, ngoods, zz, ng, sc, out f, ref cntOrder, ref cntCyc);
            long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
            var ac = A; ac.T[m] += t1 - t0; ac.N[m] += region.Producers.Count;
            if ((c & 63) == 0)
            {
                shadow ??= new Scratch(); long x = 0, y = 0; var r2 = BuildClearOrderOld(region, consumeOrder, ngoods, zz, ng, shadow, out int f2, ref x, ref y);
                bool bad = f2 != f; for (int i = 0; i < ngoods; i++) if (!ReferenceEquals(r2[i], r[i])) bad = true;
                for (int i = 0; i < region.Producers.Count; i++) if (shadow.CycProd[i] != sc.CycProd[i]) bad = true;
                ac.Cmp++; if (bad) ac.Mism++;
            }
            f2Ins = f; return r;
        }
    }

'''
b=b[:s]+oldname+n1+n2+b[e:]
rep("var clearOrder = BuildClearOrder(","var clearOrder = ProbeCt.Build(")
# ProduceAtClearing: rename old, add N2, wrapper
s=b.index("    private static void ProduceAtClearing(")
e=b.index("    /// <summary>(2061) 家計の順の取り置き")
pold=b[s:e]
pn=pold.replace("ProduceAtClearing(","ProduceAtClearingN(",1)
pn=pn.replace("var s = region.Producers[pi];","var s = prods[pi];").replace("foreach (var inp in s.Inputs)","foreach (var inp in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(s.Inputs))").replace("        int L = Catalog.LaborId;\n","        int L = Catalog.LaborId; var prods = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(region.Producers);\n",1)
assert pn.count("prods[pi]")==1
wrap='''    private static void ProduceAtClearing(Region region, int gi, byte[] zz, double[] ration, Scratch sc, World? world, bool insOn, ref long lagN, ref long cnt)
    {
        long c0 = cnt; long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); int m = sc.Mode;
        if (m == 2) ProduceAtClearingN(region, gi, zz, ration, sc, world, insOn, ref lagN, ref cnt); else ProduceAtClearingOld(region, gi, zz, ration, sc, world, insOn, ref lagN, ref cnt);
        var ac = ProbeCt.A; ac.PT[m] += System.Diagnostics.Stopwatch.GetTimestamp() - t0; ac.PN[m] += cnt - c0;
    }

'''
b=b[:s]+wrap+pold.replace("ProduceAtClearing(","ProduceAtClearingOld(",1)+pn+b[e:]
if crlf: b=b.replace('\n','\r\n')
open(p,'wb').write((b'\xef\xbb\xbf' if bom else b'')+b.encode('utf-8'))
