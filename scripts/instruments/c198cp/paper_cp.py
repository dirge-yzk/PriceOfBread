"""(1663) c198cp の紙の台本：信用の恐慌の倍率 7 本を消す線の予言と記録を、計器つきの生（ins）から数える。

使い方: python -I -X utf8 paper_cp.py <生のフォルダ（*_sN.tsv）> [--seeds 1-10] [--report <成績表の本文>]
  合流は M と S11 の <出力>/ins をそのまま渡す（S11 は --seeds 11-20）。

数える物（どれも記録・門ではない）
  1. 与信の残高（mintcap.loans）が前の四半期から 10% 超・25% 超減った国×四半期の数（信用の収縮）
  2. 与信の使用率＝loans÷min(creditReserveCapMeanStock, creditRepayableCapMeanStock)（nation）の分布（Heat の代わりの観測量）
  3. 大衆の不満度の平均 D̄（dcont.discontentMeanShare）の分布と、旧の式なら掛かっていた
     不安の項 2.5×D̄（PanicSensitivity）・取り付け min(0.5, 1.16×D̄)（BankRunSensitivity・BankRunMax）
     ＝新の形では 0（同じ盤面で旧と新を並べる＝旧の数は係数のリテラルをこの台本が自分で持つ）
  4. 国債の不履行の累計（nation.sovereignDefaultCumulativeCount の最後）＝英と、1 回以上の国の数
  5. 成績表の本文を渡したら 恐慌統計 の 3 行をそのまま写す
エンジンの関数は呼ばない（生の表だけを読む）。
"""
import csv
import os
import statistics
import sys

OLD_PANIC = 2.5      # 旧 PanicSensitivity
OLD_RUN_SENS = 1.16  # 旧 BankRunSensitivity
OLD_RUN_MAX = 0.5    # 旧 BankRunMax


def rows(path):
    with open(path, encoding="utf-8", newline="") as f:
        r = csv.reader(f, delimiter="\t")
        head = next(r)
        ix = {h: i for i, h in enumerate(head)}
        for row in r:
            yield ix, row


def fnum(s):
    try:
        v = float(s)
    except ValueError:
        return None
    return v if v == v and abs(v) != float("inf") else None


def q(xs, p):
    if not xs:
        return float("nan")
    xs = sorted(xs)
    k = min(len(xs) - 1, max(0, int(round(p * (len(xs) - 1)))))
    return xs[k]


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    d = argv[1]
    s0, s1 = 1, 10
    report = None
    i = 2
    while i < len(argv):
        if argv[i] == "--seeds":
            a, b = argv[i + 1].split("-")
            s0, s1 = int(a), int(b)
            i += 2
        elif argv[i] == "--report":
            report = argv[i + 1]
            i += 2
        else:
            raise SystemExit("知らない引数 " + argv[i])
    seeds = list(range(s0, s1 + 1))
    tot = {"nq": 0, "c10": 0, "c25": 0}
    util_all, dbar_all, loans_all = [], [], []
    uk_def, def_nations, missing = [], [], []
    per_seed = []
    for s in seeds:
        paths = {t: os.path.join(d, f"{t}_s{s}.tsv") for t in ("mintcap", "nation", "dcont")}
        if not all(os.path.exists(p) for p in paths.values()):
            missing.append(s)
            continue
        loans = {}
        for ix, r in rows(paths["mintcap"]):
            v = fnum(r[ix["loans"]])
            if v is None:
                continue
            key = (int(r[ix["q"]]), r[ix["nation"]])   # q は四半期の通し番号（nation.quarter と同じ）
            loans[key] = v
        loans_all.extend(v for v in loans.values() if v > 1.0)
        series = {}
        for (qq, n), v in sorted(loans.items()):
            series.setdefault(n, []).append(v)
        nq = c10 = c25 = 0
        for n, xs in series.items():
            for a, b in zip(xs, xs[1:]):
                if a > 1.0:
                    nq += 1
                    if b < 0.9 * a:
                        c10 += 1
                    if b < 0.75 * a:
                        c25 += 1
        tot["nq"] += nq
        tot["c10"] += c10
        tot["c25"] += c25
        last_def = {}
        for ix, r in rows(paths["nation"]):
            y = int(r[ix["year"]])
            qn = int(r[ix["quarter"]])
            n = r[ix["nation"]]
            v = fnum(r[ix["sovereignDefaultCumulativeCount"]])
            if v is not None:
                last_def[n] = v
            caps = [x for x in (fnum(r[ix["creditReserveCapMeanStock"]]), fnum(r[ix["creditRepayableCapMeanStock"]])) if x is not None and x > 0]
            cap = min(caps) if caps else None   # 与信の上限＝準備×乗数と返せる額の小さい方
            lv = loans.get((qn, n))
            if cap is not None and cap > 1.0 and lv is not None:
                util_all.append(lv / cap)
        uk = last_def.get("イギリス", 0.0)
        uk_def.append(uk)
        def_nations.append(sum(1 for v in last_def.values() if v > 0))
        db = []
        for ix, r in rows(paths["dcont"]):
            v = fnum(r[ix["discontentMeanShare"]])
            if v is not None:
                db.append(v)
        dbar_all.extend(db)
        per_seed.append((s, nq, c10, c25, uk, def_nations[-1], statistics.median(db) if db else float("nan")))
    print(f"# paper_cp {d} 種 {s0}-{s1}（欠け {missing}）")
    print("種\t国×四半期\t収縮10%超\t収縮25%超\t英の不履行\t不履行の国\tD̄中央")
    for t in per_seed:
        print("\t".join(str(round(x, 4)) if isinstance(x, float) else str(x) for x in t))
    print(f"合計\t{tot['nq']}\t{tot['c10']}\t{tot['c25']}\t英の不履行の種 {sum(1 for v in uk_def if v > 0)}/{len(uk_def)}\t不履行の国の中央 {statistics.median(def_nations) if def_nations else 'nan'}")
    if loans_all:
        print(f"与信の残高（国×四半期・1 超）の中央 {q(loans_all,0.5):.6g}・p90 {q(loans_all,0.9):.6g}（n={len(loans_all)}）")
    if util_all:
        print("与信の使用率 loans÷与信の上限 分位 p10/p50/p90: "
              f"{q(util_all,0.1):.4f} {q(util_all,0.5):.4f} {q(util_all,0.9):.4f}（n={len(util_all)}）")
        print(f"与信の使用率 0.9 超の国×四半期の割合 {sum(1 for x in util_all if x > 0.9) / len(util_all):.4f}（最後の貸し手が立ったまま降りない錠の見張り・記録）")
    if dbar_all:
        panic = [min(1.0, OLD_PANIC * x) for x in dbar_all]
        run = [min(OLD_RUN_MAX, max(0.0, OLD_RUN_SENS * x)) for x in dbar_all]
        print(f"D̄ 分位 p10/p50/p90: {q(dbar_all,0.1):.4f} {q(dbar_all,0.5):.4f} {q(dbar_all,0.9):.4f}（n={len(dbar_all)}）")
        print(f"旧の不安の項 2.5×D̄ 分位 p50/p90: {q(panic,0.5):.4f} {q(panic,0.9):.4f}＝新は 0")
        print(f"旧の取り付け min(0.5,1.16×D̄) 分位 p50/p90: {q(run,0.5):.4f} {q(run,0.9):.4f}・上限に張り付く割合 "
              f"{sum(1 for x in run if x >= OLD_RUN_MAX) / len(run):.4f}・0.05 超の割合 {sum(1 for x in run if x > 0.05) / len(run):.4f}＝新は 0")
    if report and os.path.exists(report):
        with open(report, encoding="utf-8") as f:
            for line in f:
                if line.startswith("恐慌"):
                    print("成績表: " + line.rstrip())
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
