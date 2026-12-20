# (2145) c324cu 生産：生産者×月の単価の取り直しの測り。使い捨ての木へ当てる（コミットしない木）。
# 今の平らな配列（新）と cf の前の読み方（旧＝s.Inputs を読む）を同じ木に置き、清算の順の呼びごとに交互に回して区間の時計を取る。
# 環境変数 PROBE_CU_OUT＝出力・PROBE_CU_MODE＝real（旧と新）／aa（旧と旧＝対照）／dup（旧と旧・ラベル 1 の充足の周を 2 回＝突然変異）
import sys, re
p = sys.argv[1] + '/PriceOfBread.SimCore/EconomyStep.cs'
raw = open(p, 'rb').read()
bom = raw.startswith(b'\xef\xbb\xbf')
b = raw.decode('utf-8-sig')
crlf = '\r\n' in b
b = b.replace('\r\n', '\n')

def rep(old, new, cnt=1):
    global b
    assert b.count(old) == cnt, (old[:80], b.count(old))
    b = b.replace(old, new)

# 1 Scratch に Mode
rep("        public bool[] InNotSvc = [];\n", "        public bool[] InNotSvc = [];\n        public int Mode;\n")
# 2 清算の順の呼びの前
rep("        var clearOrder = BuildClearOrder(region, consumeOrder,", "        scratch.Mode = ProbeC.Next();\n        var clearOrder = BuildClearOrder(region, consumeOrder,")
# 3 平らな配列を作る（新だけ・時計つき）
rep("        BuildInputFlat(region, zz, sc, np);\n",
    "        if (ProbeC.Flat(sc.Mode)) { long pt0 = System.Diagnostics.Stopwatch.GetTimestamp(); BuildInputFlat(region, zz, sc, np); ProbeC.Add(sc.Mode, 0, System.Diagnostics.Stopwatch.GetTimestamp() - pt0, np); }\n")
# 4 PAC 呼び
rep("            if (!p2) ProduceAtClearing(region, gi, sleep, ration, scratch, world, insOn, ref lagN, ref cntProd);",
    "            if (!p2) { long pc0 = cntProd; long pt0 = System.Diagnostics.Stopwatch.GetTimestamp(); ProduceAtClearing(region, gi, sleep, ration, scratch, world, insOn, ref lagN, ref cntProd); ProbeC.Add(scratch.Mode, 1, System.Diagnostics.Stopwatch.GetTimestamp() - pt0, cntProd - pc0); }")
# 5 払いの周
i = b.index("            for (int fk = scratch.InStart[pi]; fk < scratch.InStart[pi + 1]; fk++)   // (2129) c321cf 投入は月の頭に写した")
endm = "                revenue[ig] += tb;\n            }\n"
j = b.index(endm, i) + len(endm)
new = b[i:j]
hd = re.match(r"            for \(int fk = scratch\.InStart\[pi\].*\n            \{\n                int ig = scratch\.InGood\[fk\]; double eq = scratch\.InEq\[fk\];\n", new)
assert hd
old = new.replace(hd.group(0), "            foreach (var inp in s.Inputs)\n            {\n                double eq = inp.QtyPerOutput;\n")
old = re.sub(r"\big\b", "inp.GoodId", old)
b = b[:i] + "            if (ProbeC.Flat(scratch.Mode)) {\n" + new + "            } else {\n" + old + "            }\n" + b[j:]
ps = "        for (int pi = 0; pi < np; pi++)\n        {\n            if (sleep[pi] == 1) continue;   // continue〔履歴 EconomyStep.cs#279〕"
rep(ps, "        long probeT0 = System.Diagnostics.Stopwatch.GetTimestamp();\n" + ps)
pe = "            inputCost[pi] = ic;\n        }\n"
rep(pe, pe + "        ProbeC.Add(scratch.Mode, 2, System.Diagnostics.Stopwatch.GetTimestamp() - probeT0, nRun);\n")
# 6 充足の周
fs = "        for (int pi = 0; pi < np; pi++)\n        {\n            if (sleep[pi] == 1) continue;   // continue〔履歴 EconomyStep.cs#320〕"
fi = b.index(fs)
fe_m = "            s.LastInputFill = fill;\n            s.LastMaterialFill = mfill;\n        }\n"
fj = b.index(fe_m, fi) + len(fe_m)
blk = b[fi:fj]
rep_empty = "            if (scratch.InStart[pi] == scratch.InStart[pi + 1]) {"
assert blk.count(rep_empty) == 1
blk = blk.replace(rep_empty, "            if (ProbeC.Flat(scratch.Mode) ? scratch.InStart[pi] == scratch.InStart[pi + 1] : s.Inputs.Count == 0) {")
a = blk.index("            for (int fk = scratch.InStart[pi]; fk < scratch.InStart[pi + 1]; fk++)\n            {\n                int ig = scratch.InGood[fk];\n")
z_m = "mfill = ration[ig];"
z = blk.index(z_m, a)
z = blk.index("            }\n", z) + len("            }\n")
nw = blk[a:z]
od = nw.replace("            for (int fk = scratch.InStart[pi]; fk < scratch.InStart[pi + 1]; fk++)\n            {\n                int ig = scratch.InGood[fk];\n", "            foreach (var inp in s.Inputs)\n            {\n")
od = od.replace("if (scratch.InNotSvc[fk] && ration[ig] < mfill)", "if (Catalog.Goods[inp.GoodId].Tier != GoodTier.Service && ration[ig] < mfill)")
od = re.sub(r"\big\b", "inp.GoodId", od)
blk = blk[:a] + "            if (ProbeC.Flat(scratch.Mode)) {\n" + nw + "            } else {\n" + od + "            }\n" + blk[z:]
blk = "        long probeT1 = System.Diagnostics.Stopwatch.GetTimestamp();\n        for (int probeRep = 0; probeRep < ProbeC.Reps(scratch.Mode); probeRep++)\n        {\n" + blk + "        }\n        ProbeC.Add(scratch.Mode, 3, (System.Diagnostics.Stopwatch.GetTimestamp() - probeT1) / ProbeC.Reps(scratch.Mode), nRun);\n"
b = b[:fi] + blk + b[fj:]
# 7 ProduceAtClearing
rep("            int fa = sc.InStart[pi], fe = sc.InStart[pi + 1];", "            bool flat = ProbeC.Flat(sc.Mode); int fa = flat ? sc.InStart[pi] : 0, fe = flat ? sc.InStart[pi + 1] : 0;")
rep("            if (fa == fe) continue;\n            double f = 1.0; bool lag = false;\n", "            if (flat ? fa == fe : s.Inputs.Count == 0) continue;\n            double f = 1.0; bool lag = false;\n")
pa = b.index("            for (int fk = fa; fk < fe; fk++)\n            {\n                int j = sc.InGood[fk];\n")
pz_m = "                f = Math.Min(f, r);\n            }\n"
pz = b.index(pz_m, pa) + len(pz_m)
nw = b[pa:pz]
od = nw.replace("            for (int fk = fa; fk < fe; fk++)\n            {\n                int j = sc.InGood[fk];\n", "            foreach (var inp in s.Inputs)\n            {\n                int j = inp.GoodId;\n")
b = b[:pa] + "            if (flat) {\n" + nw + "            } else {\n" + od + "            }\n" + b[pz:]
# 8 クラス
anchor = "    /// <summary>(2129) c321cf 州×月の頭に、眠りでない作り手の投入を平らな配列へ"
assert b.count(anchor) == 1
cls = '''    private static class ProbeC
    {
        internal sealed class Acc { public long[,] T = new long[2, 4], N = new long[2, 4]; }
        static readonly System.Collections.Concurrent.ConcurrentBag<Acc> All = new();
        [System.ThreadStatic] static Acc? acc; [System.ThreadStatic] static int c; static int reg;
        static readonly string Md = System.Environment.GetEnvironmentVariable("PROBE_CU_MODE") ?? "real";
        internal static bool Flat(int mode) => mode == 1 && Md == "real";
        internal static int Reps(int mode) => mode == 1 && Md == "dup" ? 2 : 1;
        internal static void Add(int mode, int k, long ticks, long n)
        {
            if (acc is null) { acc = new Acc(); All.Add(acc); }
            acc.T[mode, k] += ticks; acc.N[mode, k] += n;
        }
        internal static int Next()
        {
            if (System.Threading.Interlocked.Exchange(ref reg, 1) == 0) System.AppDomain.CurrentDomain.ProcessExit += (_, _) =>
            {
                double f = 1.0 / System.Diagnostics.Stopwatch.Frequency; var T = new long[2, 4]; var N = new long[2, 4];
                foreach (var x in All) for (int m = 0; m < 2; m++) for (int k = 0; k < 4; k++) { T[m, k] += x.T[m, k]; N[m, k] += x.N[m, k]; }
                var o = ""; string[] nm = { "build", "pac", "payloop", "fillloop" };
                for (int m = 0; m < 2; m++) for (int k = 0; k < 4; k++) o += $"mode{m} {nm[k]}_s={T[m, k] * f:F3} n={N[m, k]} ns_per_n={T[m, k] * f * 1e9 / System.Math.Max(1, N[m, k]):F3}\\n";
                System.IO.File.WriteAllText(System.Environment.GetEnvironmentVariable("PROBE_CU_OUT") ?? "probe_cu.txt", o);
            };
            return c++ & 1;
        }
    }

'''
b = b.replace(anchor, cls + anchor)
if crlf: b = b.replace('\n', '\r\n')
open(p, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + b.encode('utf-8'))
print('patched')
