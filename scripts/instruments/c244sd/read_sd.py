# (1820) c244sd 補助への依存の倍率を消す線の紙の台本（記録だけ・門ではない）。
# 呼び方: python -I -X utf8 read_sd.py <基線の生> <腕の生> <種の起点> <種の終点> [<基線の生 2> <種の起点 2> <種の終点 2>]
#   例（M）  : read_sd.py D:/PoB_work/keep_1819/base_ins <M の生> 1 10
#   例（S11）: read_sd.py E:/PoB_work/keep_1819/a11 <S11 の生> 11 20
# 読む表（計器つきの帯の生・世界の和）:
#   ① 支えられた作り手の数＝計器の列が無い（未確認）。代わりに landshare_s の crownProppedRgoMonths（王の持ち分の RGO が赤字の肩代わりで支えられた月の和）を部分の目安として記録する。
#   ② treasledger_s の Subsidy（国庫の補助の払い・負＝払い）と StateFactory（国営工場の損益の純＝利潤の受け取り−赤字の肩代わり・肩代わりだけの列は無い＝未確認）。
#   ③ 国営工場の産出＝列が無い（未確認）。代わりに factory_s の outputRefValuePerMonth（全ての工場の産出の参照値）を記録する。
# 出力: 十年ごと（1783〜1949）に 基線・腕・腕÷基線。同じ生を 2 度渡すと全て 1.000000（旗 0 の盤面の確かめ＝何もしない実装はどの行も 1）。
import sys, os, csv

def dec(y):
    return (int(float(y)) // 10) * 10

def read_ledger(d, seeds):
    sub, sf = {}, {}
    for n in seeds:
        p = os.path.join(d, f"treasledger_s{n}.tsv")
        with open(p, encoding="utf-8", newline="") as f:
            r = csv.reader(f, delimiter="\t"); h = next(r)
            iy, it, iv = h.index("year"), h.index("item"), h.index("value")
            for row in r:
                if len(row) <= iv: continue
                k = dec(row[iy])
                if row[it] == "Subsidy": sub[k] = sub.get(k, 0.0) + float(row[iv])
                elif row[it] == "StateFactory": sf[k] = sf.get(k, 0.0) + float(row[iv])
    return sub, sf

def read_col(d, seeds, table, col):
    out = {}
    for n in seeds:
        p = os.path.join(d, f"{table}_s{n}.tsv")
        if not os.path.exists(p): return None
        with open(p, encoding="utf-8", newline="") as f:
            r = csv.reader(f, delimiter="\t"); h = next(r)
            if col not in h: return None
            iy, ic = h.index("year"), h.index(col)
            for row in r:
                if len(row) <= ic or row[ic] in ("", "NaN"): continue
                k = dec(row[iy]); out[k] = out.get(k, 0.0) + float(row[ic])
    return out

def table(name, b, a):
    print(f"## {name}")
    if b is None or a is None: print("  列が無い（未確認）"); return
    tb = ta = 0.0
    for k in sorted(set(b) | set(a)):
        vb, va = b.get(k, 0.0), a.get(k, 0.0); tb += vb; ta += va
        rr = f"{va / vb:.6f}" if vb != 0 else "nan"
        print(f"  {k}s\t基線 {vb:.6g}\t腕 {va:.6g}\t腕÷基線 {rr}")
    rr = f"{ta / tb:.6f}" if tb != 0 else "nan"
    print(f"  合計\t基線 {tb:.6g}\t腕 {ta:.6g}\t腕÷基線 {rr}")

def main():
    base, arm, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    seeds = range(s0, s1 + 1)
    print(f"基線 {base}・腕 {arm}・種 {s0}〜{s1}")
    bs, bf = read_ledger(base, seeds); as_, af = read_ledger(arm, seeds)
    table("② 国庫の補助の払い（treasledger Subsidy・負＝払い）", bs, as_)
    table("② 国営工場の損益の純（treasledger StateFactory・正＝国庫の受け取り）", bf, af)
    table("① 部分の目安：王の持ち分の RGO が支えられた月（landshare crownProppedRgoMonths）",
          read_col(base, seeds, "landshare", "crownProppedRgoMonths"), read_col(arm, seeds, "landshare", "crownProppedRgoMonths"))
    table("③ 代わりの記録：全ての工場の産出（factory outputRefValuePerMonth・国営だけの列は無い）",
          read_col(base, seeds, "factory", "outputRefValuePerMonth"), read_col(arm, seeds, "factory", "outputRefValuePerMonth"))

if __name__ == "__main__":
    main()
