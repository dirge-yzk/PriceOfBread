# (2129) c321cf 手 F1（投入の平らな配列）の測り。使い捨ての木へ当てる。旧と新を州×月の呼びごとに交互に回し区間の時計を取る。
import sys
p=sys.argv[1]+'/PriceOfBread.SimCore/EconomyStep.cs'
raw=open(p,'rb').read()
bom=raw.startswith(b'\xef\xbb\xbf')
b=raw.decode('utf-8-sig')
crlf='\r\n' in b
b=b.replace('\r\n','\n')
def rep(old,new,cnt=1):
    global b
    assert b.count(old)==cnt,(old[:70],b.count(old))
    b=b.replace(old,new)
rep("        public Good[] ClearOrder = [];\n","        public Good[] ClearOrder = [];\n        public int Mode; public bool Chk; public int[] InStart = [], InGood = []; public double[] InEq = []; public bool[] InNotSvc = [];\n")
# call site
rep("        var clearOrder = BuildClearOrder(region,","        scratch.Mode = ProbeF.NextMode(); scratch.Chk = false;\n        if (scratch.Mode == 1) ProbeF.Build(region, sleep, scratch);\n        var clearOrder = BuildClearOrder(region,")
# PAC call
rep("            if (!p2) ProduceAtClearing(region, gi, sleep, ration, scratch, world, insOn, ref lagN, ref cntProd);","            if (!p2) ProbeF.Pac(region, gi, sleep, ration, scratch, world, insOn, ref lagN, ref cntProd);")
# pay loop
h="\n            foreach (var inp in s.Inputs)\n            {\n                double eq = inp.QtyPerOutput;\n"
e="                revenue[inp.GoodId] += tb;\n            }\n"
assert b.count(h)==1 and b.count(e)==1
i=b.index(h)+1; j=b.index(e)+len(e)
old=b[i:j]
h=h[1:]
new=old.replace(h,"\n            for (int fk = scratch.InStart[pi]; fk < scratch.InStart[pi + 1]; fk++)\n            {\n                int ig = scratch.InGood[fk]; double eq = scratch.InEq[fk];\n").replace("inp.GoodId","ig")
b=b[:i]+"            if (scratch.Mode == 1) {\n"+new+"            } else {\n"+old+"            }\n"+b[j:]
# pay loop timing
ps="        for (int pi = 0; pi < np; pi++)\n        {\n            if (sleep[pi] == 1) continue;   // continue〔履歴 EconomyStep.cs#279〕"
rep(ps,"        if (scratch.Chk) ProbeF.Verify(region, sleep, scratch);\n        long probeT0 = System.Diagnostics.Stopwatch.GetTimestamp();\n"+ps)
pe="            inputCost[pi] = ic;\n        }\n"
rep(pe,pe+"        ProbeF.A.T[scratch.Mode, 2] += System.Diagnostics.Stopwatch.GetTimestamp() - probeT0; ProbeF.A.N[scratch.Mode, 2] += np;\n")
# fill loop
fs="        for (int pi = 0; pi < np; pi++)\n        {\n            if (sleep[pi] == 1) continue;   // continue〔履歴 EconomyStep.cs#320〕"
rep(fs,"        if (scratch.Chk) ProbeF.Verify(region, sleep, scratch);\n        long probeT1 = System.Diagnostics.Stopwatch.GetTimestamp();\n"+fs)
fe="            s.LastMaterialFill = mfill;\n        }\n"
rep(fe,fe+"        ProbeF.A.T[scratch.Mode, 3] += System.Diagnostics.Stopwatch.GetTimestamp() - probeT1; ProbeF.A.N[scratch.Mode, 3] += np;\n")
rep("            if (s.Inputs.Count == 0) { s.LastInputFill = 1.0; s.LastMaterialFill = 1.0; continue; }\n            bool madeAtClearing","            if (scratch.Mode == 1 ? scratch.InStart[pi] == scratch.InStart[pi + 1] : s.Inputs.Count == 0) { s.LastInputFill = 1.0; s.LastMaterialFill = 1.0; continue; }\n            bool madeAtClearing")
fh="            foreach (var inp in s.Inputs)\n            {\n                if (!madeAtClearing) fill = Math.Min(fill, RecvRatio(scratch, pi, inp.GoodId, ration));"
assert b.count(fh)==1
i=b.index(fh); j=b.index("            s.LastInputFill = fill;",i)
old=b[i:j]
new="""            if (scratch.Mode == 1)
            {
                for (int fk = scratch.InStart[pi]; fk < scratch.InStart[pi + 1]; fk++)
                {
                    int ig = scratch.InGood[fk];
                    if (!madeAtClearing) fill = Math.Min(fill, RecvRatio(scratch, pi, ig, ration));
                    if (scratch.InNotSvc[fk] && ration[ig] < mfill) mfill = ration[ig];
                }
            }
            else
            {
"""+old+"            }\n"
b=b[:i]+new+b[j:]
anchor="    /// <summary>(2061) 作り手 <paramref name=\"pi\"/> が投入"
cls='''    private static class ProbeF
    {
        internal sealed class Acc { public long[,] T = new long[2, 4], N = new long[2, 4]; public long Cmp, Mism, CmpP, MismP; }
        static readonly System.Collections.Concurrent.ConcurrentBag<Acc> All = new(); [System.ThreadStatic] static Acc? acc; internal static Acc A => acc ??= Mk(); static Acc Mk() { var x = new Acc(); All.Add(x); return x; } static int reg;
        [System.ThreadStatic] static int c;
        internal static int NextMode()
        {
            if (System.Threading.Interlocked.Exchange(ref reg, 1) == 0) System.AppDomain.CurrentDomain.ProcessExit += (_, _) =>
            {
                double f = 1.0 / System.Diagnostics.Stopwatch.Frequency; var T = new long[2, 4]; var N = new long[2, 4]; long cmp = 0, mm = 0, cp = 0, mp = 0;
                foreach (var x in All) { for (int m = 0; m < 2; m++) for (int k = 0; k < 4; k++) { T[m, k] += x.T[m, k]; N[m, k] += x.N[m, k]; } cmp += x.Cmp; mm += x.Mism; cp += x.CmpP; mp += x.MismP; }
                var o = ""; string[] nm = { "build", "pac", "payloop", "fillloop" };
                for (int m = 0; m < 2; m++) for (int k = 0; k < 4; k++) o += $"mode{m} {nm[k]}_s={T[m, k] * f:F3} n={N[m, k]} ns_per_n={T[m, k] * f * 1e9 / System.Math.Max(1, N[m, k]):F3}\\n";
                o += $"flatcheck cmp={cmp} mismatch={mm}\\npaccheck cmp={cp} mismatch={mp}\\n";
                System.IO.File.WriteAllText(System.Environment.GetEnvironmentVariable("PROBE_CF_OUT") ?? "probe_cf.txt", o);
            };
            return c++ & 1;
        }
        internal static void Build(Region region, byte[] zz, Scratch sc)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            int np = region.Producers.Count;
            if (sc.InStart.Length < np + 1) sc.InStart = new int[np + 16];
            int tot = 0;
            for (int pi = 0; pi < np; pi++)
            {
                sc.InStart[pi] = tot;
                if (zz[pi] == 1) continue;
                var ins = region.Producers[pi].Inputs; int n = ins.Count;
                if (sc.InGood.Length < tot + n) { int nl = System.Math.Max(sc.InGood.Length * 2, tot + n + 64); System.Array.Resize(ref sc.InGood, nl); System.Array.Resize(ref sc.InEq, nl); System.Array.Resize(ref sc.InNotSvc, nl); }
                for (int k = 0; k < n; k++) { var inp = ins[k]; sc.InGood[tot] = inp.GoodId; sc.InEq[tot] = inp.QtyPerOutput; sc.InNotSvc[tot] = Catalog.Goods[inp.GoodId].Tier != GoodTier.Service; tot++; }
            }
            sc.InStart[np] = tot;
            var ac = A; ac.T[1, 0] += System.Diagnostics.Stopwatch.GetTimestamp() - t0; ac.N[1, 0] += np;
            if ((c & 63) == 2) { sc.Chk = true; Verify(region, zz, sc); }
        }
        internal static void Verify(Region region, byte[] zz, Scratch sc)
        {
            var ac = A; int np = region.Producers.Count;
            {
                ac.Cmp++; bool bad = false;
                for (int pi = 0; pi < np; pi++)
                {
                    if (zz[pi] == 1) { if (sc.InStart[pi] != sc.InStart[pi + 1]) bad = true; continue; }
                    var ins = region.Producers[pi].Inputs; if (sc.InStart[pi + 1] - sc.InStart[pi] != ins.Count) { bad = true; continue; }
                    for (int k = 0; k < ins.Count; k++) { int q = sc.InStart[pi] + k; if (sc.InGood[q] != ins[k].GoodId || System.BitConverter.DoubleToInt64Bits(sc.InEq[q]) != System.BitConverter.DoubleToInt64Bits(ins[k].QtyPerOutput) || sc.InNotSvc[q] != (Catalog.Goods[ins[k].GoodId].Tier != GoodTier.Service)) bad = true; }
                }
                if (bad) ac.Mism++;
            }
        }
        internal static void Pac(Region region, int gi, byte[] zz, double[] ration, Scratch sc, World? world, bool insOn, ref long lagN, ref long cnt)
        {
            long c0 = cnt; int m = sc.Mode; long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            if (m == 1) PacNew(region, gi, ration, sc, ref lagN, ref cnt); else ProduceAtClearing(region, gi, zz, ration, sc, world, insOn, ref lagN, ref cnt);
            var ac = A; ac.T[m, 1] += System.Diagnostics.Stopwatch.GetTimestamp() - t0; ac.N[m, 1] += cnt - c0;
            if (m == 1 && sc.Chk)
            {
                ac.CmpP++; int L = Catalog.LaborId; bool bad = false;
                for (int ai = sc.Start[gi]; ai < sc.Start[gi + 1]; ai++)
                {
                    int pi = sc.Idx[ai]; var s = region.Producers[pi]; if (s.Inputs.Count == 0) continue;
                    double f = 1.0;
                    foreach (var inp in s.Inputs) { int j = inp.GoodId; bool r1 = sc.R1On && j == L && sc.CycProd[pi]; double r = r1 ? sc.R1 : sc.Cleared[j] ? ration[j] : region.Markets[j].LastRation.Value; f = System.Math.Min(f, r); }
                    if (System.BitConverter.DoubleToInt64Bits(f) != System.BitConverter.DoubleToInt64Bits(sc.FillP[pi]) || System.BitConverter.DoubleToInt64Bits(s.Output * f) != System.BitConverter.DoubleToInt64Bits(sc.ActOut[pi])) bad = true;
                }
                if (bad) ac.MismP++;
            }
        }
        static void PacNew(Region region, int gi, double[] ration, Scratch sc, ref long lagN, ref long cnt)
        {
            int L = Catalog.LaborId; var inStart = sc.InStart; var inGood = sc.InGood;
            for (int ai = sc.Start[gi]; ai < sc.Start[gi + 1]; ai++)
            {
                int pi = sc.Idx[ai];
                cnt++;
                int a = inStart[pi], e = inStart[pi + 1];
                if (a == e) continue;
                double f = 1.0; bool lag = false;
                for (int k = a; k < e; k++)
                {
                    int j = inGood[k];
                    bool r1 = sc.R1On && j == L && sc.CycProd[pi];
                    double r = r1 ? sc.R1 : sc.Cleared[j] ? ration[j] : region.Markets[j].LastRation.Value;
                    if (!r1 && !sc.Cleared[j]) lag = true;
                    f = Math.Min(f, r);
                }
                if (lag) lagN++;
                double act = region.Producers[pi].Output * f;
                sc.FillP[pi] = f; sc.ActOut[pi] = act; sc.ActSum[gi] += act; sc.Made[gi] += act;
            }
        }
    }

'''
rep(anchor,cls+anchor)
if crlf: b=b.replace('\n','\r\n')
open(p,'wb').write((b'\xef\xbb\xbf' if bom else b'')+b.encode('utf-8'))
