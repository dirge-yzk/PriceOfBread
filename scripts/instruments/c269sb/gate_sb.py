# (1918) c269sb 補助金の付け替えの門の台本（読むだけ・python -I -X utf8）
# 使い方: python -I -X utf8 gate_sb.py <基線の生> <腕の生> <種の起点> [種の数=10]
#   例: M  … gate_sb.py D:/PoB_work/keep_1916/base_ins <M の ins> 1 10
#       S11… gate_sb.py E:/PoB_work/keep_1916/a11 <S11 の ins> 11 10
# 数える量（全て国×年・戦時＝その年の nation 表の atWarMonths の和＞0）
#   G1 戦時の国×年の補助の支出の和÷税収（Tax＋Tariff）の和（treasledger の Subsidy は負＝支出）
#   G2 戦時の国×年の軍需（火砲・小銃・弾薬・帆船＝Catalog.FactorySpec の〈軍需〉）の産出の和（nationgood の producedQty）
#   G3 国庫の借越＝treasledger の _treasuryEnd＜0 の国×四半期の数（G3n）と深さの和（G3d＝負の値の絶対値の和）
# 記録（追記 3 で門から記録へ移した・作者 2026-11-16 の決まり①）: G1 は基線の 0.1〜2 倍・G2・G3n・G3d は 0.5〜2 倍。基線の和が 0 か戦時の国×年が 100 未満なら G1 は〈使えない〉。
import sys, os, csv
from collections import defaultdict

MUN = {"火砲", "小銃", "弾薬", "帆船"}
TAXI = {"Tax", "Tariff"}


def rows(path):
    with open(path, encoding="utf-8", newline="") as f:
        r = csv.reader(f, delimiter="\t")
        h = next(r)
        ix = {k: i for i, k in enumerate(h)}
        for row in r:
            if len(row) == len(h):
                yield ix, row


def seed(d, s):
    war = defaultdict(float)
    for ix, row in rows(os.path.join(d, f"nation_s{s}.tsv")):
        try:
            war[(row[ix["year"]], row[ix["nation"]])] += float(row[ix["atWarMonths"]])
        except ValueError:
            pass
    wy = {k for k, v in war.items() if v > 0}
    sub = tax = 0.0
    odn = 0
    odd = 0.0
    for ix, row in rows(os.path.join(d, f"treasledger_s{s}.tsv")):
        it = row[ix["item"]]
        key = (row[ix["year"]], row[ix["nation"]])
        v = float(row[ix["value"]])
        if it == "_treasuryEnd":
            if v < 0:
                odn += 1
                odd += -v
            continue
        if key not in wy:
            continue
        if it == "Subsidy":
            sub += -v
        elif it in TAXI:
            tax += v
    mun = 0.0
    for ix, row in rows(os.path.join(d, f"nationgood_s{s}.tsv")):
        if row[ix["good"]] in MUN and (row[ix["year"]], row[ix["nation"]]) in wy:
            mun += float(row[ix["producedQty"]])
    return dict(wy=len(wy), sub=sub, tax=tax, mun=mun, odn=odn, odd=odd)


def total(d, s0, n):
    t = defaultdict(float)
    per = []
    for s in range(s0, s0 + n):
        r = seed(d, s)
        per.append((s, r))
        for k, v in r.items():
            t[k] += v
    return t, per


def main():
    base, arm, s0 = sys.argv[1], sys.argv[2], int(sys.argv[3])
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    tb, pb = total(base, s0, n)
    ta, pa = total(arm, s0, n)
    print("seed\tside\twarNY\tsubsidy\ttax\tsubShare\tmunitions\todQuarters\todDepth")
    for (s, b), (_, a) in zip(pb, pa):
        for side, r in (("base", b), ("arm", a)):
            sh = r["sub"] / r["tax"] if r["tax"] > 0 else float("nan")
            print(f"{s}\t{side}\t{r['wy']}\t{r['sub']:.6g}\t{r['tax']:.6g}\t{sh:.6g}\t{r['mun']:.6g}\t{r['odn']}\t{r['odd']:.6g}")
    gb = tb["sub"] / tb["tax"] if tb["tax"] > 0 else 0.0
    ga = ta["sub"] / ta["tax"] if ta["tax"] > 0 else 0.0
    ok_all = True

    def gate(name, b, a, lo, hi, usable=True):
        nonlocal ok_all
        if not usable or b <= 0:
            print(f"RECORD\t{name}\tbase={b:.6g}\tarm={a:.6g}\tratio=NA\t使えない")
            return
        q = a / b
        ok = lo <= q <= hi
        ok_all &= ok
        # 追記 3：門ではなく記録（作者 2026-11-16 の決まり①）。幅は事前登録のまま、内外を書くだけ。
        print(f"RECORD\t{name}\tbase={b:.6g}\tarm={a:.6g}\tratio={q:.4f}\t[{lo},{hi}]\t{'IN' if ok else 'OUT'}")

    gate("G1_subsidyShareWar", gb, ga, 0.1, 2.0, tb["wy"] >= 100 and tb["sub"] > 0)
    gate("G2_munitionsWar", tb["mun"], ta["mun"], 0.5, 2.0)
    gate("G3n_overdraftQuarters", tb["odn"], ta["odn"], 0.5, 2.0)
    gate("G3d_overdraftDepth", tb["odd"], ta["odd"], 0.5, 2.0)
    print(f"TOTAL\twarNY base={tb['wy']:.0f} arm={ta['wy']:.0f}\tsubsidy base={tb['sub']:.6g} arm={ta['sub']:.6g}\ttax base={tb['tax']:.6g} arm={ta['tax']:.6g}")
    print("RECORD_SUMMARY\t" + ("ALL_IN" if ok_all else "SOME_OUT") + "\t記録だけ（採否の門ではない・追記 3）")


if __name__ == "__main__":
    main()
