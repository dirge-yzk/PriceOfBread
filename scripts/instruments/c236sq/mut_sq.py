# (1793) c236sq 突然変異：使い捨ての木で 1 本ずつ当て、名指しの --filter で回し、赤と緑を表に書く。
# 呼び方：python -I -X utf8 mut_sq.py <使い捨ての木> <出力のフォルダ> <ビルドの置き場>
# 当てる物はバイトで置き換えて、回した後に元へ戻す（CR と BOM を保つ）。
import os, subprocess, sys

TREE, OUT, ART = sys.argv[1], sys.argv[2], sys.argv[3]
MF = "PriceOfBread.SimCore/MarketFlow.cs"
PC = "PriceOfBread.SimCore/Instruments/InstrumentsPricecost.cs"
NEW = "(m.TargetStock + System.Math.Sqrt(m.TargetStock * System.Math.Max(m.Stock, 0)) + Eps)"
FILTER = ("FullyQualifiedName~StockGapSqrtTests|FullyQualifiedName~InstrumentsPricecostTests.T05"
          "|FullyQualifiedName~PriceSupplyImportOnceImTests")
MUTS = [
    ("mu1", MF, NEW, "(m.TargetStock + m.Stock + Eps)", "gap を旧の形 (T−S)÷(T＋S) に戻す（旗 0 の代わり）"),
    ("mu2", MF, NEW, "(m.TargetStock + Eps)", "√ を外して線形 1−S÷T"),
    ("mu3", PC, "return h * h;", "return (1 - g) / (1 + g) + 0 * h;", "PcRestF を旧の (1−g)÷(1＋g) に戻す"),
    ("mu4", MF, "System.Math.Max(m.Stock, 0)", "m.Stock", "√ の中の max(在庫,0) を外す"),
    ("mu6", PC, "double h = System.Math.Max(0, 1 - g);", "double h = 1 - g;", "PcRestF の max(0, 1−g) を外す（追記 3・G6 の番人）"),
    ("mu5", MF, "stockSide += m.LastExport;", "stockSide += m.LastExport + m.LastImport;", "輸入を 2 度数える（T8 の取り直した定数の番人）"),
]


def sub(path, a, b):
    p = os.path.join(TREE, path)
    with open(p, "rb") as f:
        s = f.read()
    ab, bb = a.encode("utf-8"), b.encode("utf-8")
    assert s.count(ab) == 1, (path, a, s.count(ab))
    with open(p, "wb") as f:
        f.write(s.replace(ab, bb))


ONLY = set(sys.argv[4].split(",")) if len(sys.argv) > 4 else None   # 4 番目：当てる鍵の名簿（mu5 など）
rows = []
for key, path, a, b, what in MUTS:
    if ONLY and key not in ONLY:
        continue
    sub(path, a, b)
    try:
        log = os.path.join(OUT, f"mut_{key}.txt")
        r = subprocess.run(["dotnet", "test", "PriceOfBread.Tests", "-c", "Release", "--artifacts-path", ART, "--filter", FILTER],
                           cwd=TREE, capture_output=True, text=True, encoding="utf-8", errors="replace")
        text = r.stdout + r.stderr
        with open(log, "w", encoding="utf-8", newline="\n") as f:
            f.write(f"# {key}：{what}\n# 置き換え {path}：{a} → {b}\n")
            f.write("\n".join(l for l in text.splitlines() if "失敗" in l or "合格" in l or "error" in l.lower()) + "\n")
        reds = sorted({l.split("PriceOfBread.Tests.")[1].split(" ")[0] for l in text.splitlines() if l.strip().startswith("失敗 PriceOfBread.Tests.")})
        rows.append((key, what, "赤 " + str(len(reds)) + "：" + "・".join(reds) if reds else "緑（全て合格）"))
    finally:
        subprocess.run(["git", "checkout", "--", path], cwd=TREE, check=True)   # 元へ戻す（逆の置き換えは字が重なると失敗する＝ mu4）
with open(os.path.join(OUT, "mut_table.txt"), "a", encoding="utf-8", newline="\n") as f:
    f.write("突然変異\t中身\t結果（名指しの --filter：StockGapSqrtTests・InstrumentsPricecostTests.T05・PriceSupplyImportOnceImTests）\n")
    for r in rows:
        f.write("\t".join(r) + "\n")
with open(os.path.join(OUT, "mut.done"), "w") as f:
    f.write("rc=0 done\n")
