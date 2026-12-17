# (1927) c271sm 突然変異（c270sm の mut_sm.py の写しに M9＝追記 4 の盤面の直しを外す を足した）。元の注：(1923) c270sm 突然変異：使い捨ての木 <木> で 1 つずつ変異を入れ、名指した試験を回して赤か緑かを表に書く。
# 呼び方：python -I -X utf8 mut_sm.py <使い捨ての木> <出力の表> <ビルドの置き場> [回す変異の名をコンマで（既定は全て）]
import subprocess, sys, os
T, OUT, ART = sys.argv[1], sys.argv[2], sys.argv[3]
ONLY = set(sys.argv[4].split(",")) if len(sys.argv) > 4 else None
UB = "PriceOfBread.SimCore/UnionBargaining.cs"; ES = "PriceOfBread.SimCore/EconomyStep.cs"
PH = "PriceOfBread.Runner/PlayHarness.cs"; VM = "PriceOfBread.App/ViewModels/GameViewModel.Production.cs"
T1 = ("PriceOfBread.Tests", "FullyQualifiedName~SubsidyCleanupTests|FullyQualifiedName~SubsidyMarkupTests|FullyQualifiedName~StateFactoryTests.補助金は国営持分の採算を底上げしない")
T2 = ("PriceOfBread.Tests.Ui", "FullyQualifiedName~SubsidyVerbTests|FullyQualifiedName~PlayHarnessRpTests.T4")
MUT = [
 ("M1", "Prepare の付加価値から上乗せを外す", [(UB, "            if (mk > 0) rev += mk;\n", "")], T1),
 ("M2", "黒字の枝の国の取り分を地代×sf へ戻す", [(ES, "double stShare = markup > 0 ? stateFrac * (va0 / valueAdded) : stateFrac;", "double stShare = stateFrac;")], T1),   # 追記 3 で行が変わった
 ("M3", "動詞が率 1.0 を書く", [(PH, "w.SetSubsidy(ri, gi, on);", "w.SetSubsidyRate(ri, gi, on ? 1.0 : 0.0);")], T2),
 ("M4", "画面の口が率 1.0 を書く", [(VM, "w.SetSubsidy(ri, gid, on);", "w.SetSubsidyRate(ri, gid, on ? 1.0 : 0.0);")], T2),
 ("M5", "上乗せから (1−sf) を外す（案 A）", [(UB, " * (1.0 - World.StateProfitShare(s)) * revenue;", " * revenue;")], T1),
 ("M6", "赤字の枝を今の形へ戻す", [(ES, "+= -(valueAdded - markup) * stateFrac;", "+= -valueAdded * stateFrac;"), (ES, "rent = valueAdded * privFrac + markup * stateFrac;", "rent = valueAdded * privFrac;")], T1),
 ("M7", "SubsidyOn の読みを率≧0.5 へ戻す", [(VM, "public bool SubsidyOn { get => SubsidyRate > 0;", "public bool SubsidyOn { get => SubsidyRate >= 0.5;")], T2),
 ("M8", "中間の帯の枝を外す（比の形へ戻す・追記 3）", [(ES, "if (stateFrac > 0 && markup > 0 && va0 < 0) {", "if (stateFrac > 0 && markup > 0 && va0 < -1e300) {")], T1),
 ("M9", "StateFactoryTests の盤面の直し（SlotCapitalYears 正の無限大）を 1e12 へ戻す（追記 4-7）", [("PriceOfBread.Tests/StateFactoryTests.cs", "s.World.Coef.SlotCapitalYears = double.PositiveInfinity;", "s.World.Coef.SlotCapitalYears = 1e12;")], T1),
]
rows = []
for name, desc, edits, (proj, filt) in MUT:
    if ONLY is not None and name not in ONLY: continue
    subprocess.run(["git", "-C", T, "checkout", "--", "."], check=True)
    ok = True
    for f, o, n in edits:
        p = os.path.join(T, f); b = open(p, "rb").read()
        if b.count(o.encode()) != 1: ok = False; break
        open(p, "wb").write(b.replace(o.encode(), n.encode()))
    if not ok:
        rows.append(f"{name}\t{desc}\t変異が当たらない"); continue
    log = os.path.join(os.path.dirname(OUT), f"mut_{name}.log")
    with open(log, "wb") as lf:
        subprocess.run(["dotnet", "test", os.path.join(T, proj), "-c", "Release", "--artifacts-path", ART, "--filter", filt], stdout=lf, stderr=subprocess.STDOUT)
    txt = open(log, "rb").read().decode("utf-8", "replace")
    fails = sorted(set(l.split("失敗 ")[1].split(" [")[0].split(".")[-1] for l in txt.splitlines() if l.strip().startswith("失敗 PriceOfBread")))
    summ = [l.strip() for l in txt.splitlines() if "合計:" in l]
    rows.append(f"{name}\t{desc}\t{'赤' if fails else '緑'}\t{','.join(fails)}\t{summ[-1] if summ else 'ビルド失敗？'}")
subprocess.run(["git", "-C", T, "checkout", "--", "."], check=True)
open(OUT, "wb").write(("変異\t中身\t結果\t赤の試験\t要約\n" + "\n".join(rows) + "\n").encode("utf-8"))
open(OUT + ".done", "wb").write(b"done\n")
