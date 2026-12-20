# -*- coding: utf-8 -*-
"""(2143) c324sw 突然変異の台本：使い捨ての木で 1 つずつ書き換え、試験を組んで門の試験を走らせ、元に戻す。

使い方: python -I -X utf8 mutate.py <使い捨ての木> <成果物のフォルダ> <出力の txt>
門の試験＝SlotWeightOnceTests の G1〜G5 と FactorySlotTests.T2（書き換えた番人）。結果は試験ごとの合格と失敗の名を並べる。
"""
import os, subprocess, sys

FE = "PriceOfBread.SimCore/FactoryEquipment.cs"
SW = "PriceOfBread.SimCore/Instruments/InstrumentsSlotw.cs"
FT = "PriceOfBread.Tests/FactorySlotTests.cs"
MUT = [
    ("M1 旧の式に戻す（席が正にも比を掛け直す）", FE,
     "        double g = !(s.Scale > 0) ? s.LastInputFill : FillOf(s);\n        return m > 0 && g > 0 ? m * g : 0.0;",
     "        double f = s.LastInputFill;\n        double w = m > 0 && f > 0 ? m * f : 0.0;\n        return w * FillOf(s);"),
    ("M2 席 0 の工場も埋まりだけ（比を読まない）", FE,
     "        double g = !(s.Scale > 0) ? s.LastInputFill : FillOf(s);",
     "        double g = FillOf(s);"),
    ("M3 席が正の工場に埋まりも比も掛けない", FE,
     "        double g = !(s.Scale > 0) ? s.LastInputFill : FillOf(s);",
     "        double g = !(s.Scale > 0) ? s.LastInputFill : 1.0;"),
    ("M4 計器の旧の式から埋まりを外す（計器だけ）", SW,
     "            o *= fill;",
     "            o *= 1.0;"),
    ("M5 T2 の書き換え（埋まり 1 を置く行）を外す", FT,
     "        ps[1].Capacity = 2.0; ps[1].Output = 2.0;",
     "        // (M5)"),
]
FILTER = "FullyQualifiedName~SlotWeightOnceTests|FullyQualifiedName~FactorySlotTests.T2_"


def run(cmd, cwd):
    p = subprocess.run(cmd, cwd=cwd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    return p.returncode, p.stdout + p.stderr


def main():
    tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
    lines = []
    for name, path, a, b in [("M0 突然変異なし（対照）", FE, None, None)] + MUT:
        fp = os.path.join(tree, path)
        orig = open(fp, "rb").read()
        if a is not None:
            src = orig.decode("utf-8")
            assert src.count(a) == 1, (name, a)
            open(fp, "wb").write(src.replace(a, b).encode("utf-8"))
        try:
            rc, log = run(["dotnet", "build", "PriceOfBread.Tests", "-c", "Release", "--artifacts-path", art], tree)
            if rc != 0:
                lines.append("%s：ビルド失敗" % name)
                continue
            rc, log = run(["dotnet", "test", "PriceOfBread.Tests", "-c", "Release", "--no-build", "--artifacts-path", art, "--filter", FILTER], tree)
            fails = sorted(set(l.strip().split()[1].split(".")[-1] for l in log.splitlines() if l.strip().startswith("失敗 PriceOfBread")))
            summ = [l.strip() for l in log.splitlines() if "合計:" in l]
            lines.append("%s：rc=%d・%s・赤=%s" % (name, rc, summ[-1] if summ else "(要約なし)", ",".join(fails) if fails else "なし"))
        finally:
            open(fp, "wb").write(orig)
        print(lines[-1], flush=True)
    open(out, "wb").write(("(2143) c324sw 突然変異（使い捨ての木 %s・門の試験 %s）\n" % (tree, FILTER) + "\n".join(lines) + "\n").encode("utf-8"))


if __name__ == "__main__":
    main()
