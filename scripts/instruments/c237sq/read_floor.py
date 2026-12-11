# (1797) c237sq 3 の 42 の物差し（記録だけ・門にしない）：最後の年（nationgood_s の年末）に在庫÷需要＞(1＋0.48÷0.13)²≒21.9
# ＝止まる所の無い範囲の財×国（役務を除く・需要＞0）のうち、同じ年の pband_s で値段が帯の床に張り付く件数を数える。
# 張り付く＝bandHitMonths ≧ regionMonths×0.5（その年の州×月の半分以上で |ln 値段の偏り÷帯| ＞0.5）かつ lnPriceOverRefPlP50＜0（床の側）。
# 呼び方：python -I -X utf8 scripts/instruments/c237sq/read_floor.py <生> <種の起点> <種の数> [<腕の生>]
# 合流は M＝<腕の生> 1 10・S11＝<腕の生> 11 10 で、基線（keep_1796/base_ins・keep_1792/a11）と同じ数え方で 2 本を書く。
# エンジンの関数を呼ばない（表を読むだけ）。
# 注（追記 6・反証役の低 4）：比は国で足し合わせた Σ在庫÷Σ需要（gap は州ごとの値）・張り付くは帯に当たった月で数えた近似（床そのものに居ることではない）。
# 追記 6（反証役の中）：最初の年と最後の年を並べる＝開幕の一度きりの崩れ（最初の年）と、止まる所の無い範囲が続く効き（最後の年）を分けて読む。
import csv
import os
import sys

R_NOREST = (1 + 0.48 / 0.13) ** 2


def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, encoding="utf-8", newline="") as f:
        return list(csv.DictReader(f, delimiter="\t"))


def num(s):
    try:
        v = float(s)
    except (TypeError, ValueError):
        return None
    return v if v == v and abs(v) != float("inf") else None


def read(d, s0, n, pick=max):
    o = {"seeds": 0, "pairs": 0, "r219": 0, "stuck": 0, "anyHit": 0, "noBand": 0, "stuckAll": 0}
    for s in range(s0, s0 + n):
        ng = rows(os.path.join(d, f"nationgood_s{s}.tsv"))
        pb = rows(os.path.join(d, f"pband_s{s}.tsv"))
        if ng is None or pb is None:
            continue
        o["seeds"] += 1
        last = pick(int(r["year"]) for r in ng)
        band = {}
        for r in pb:
            if int(r["year"]) == last:
                band[(r["nation"], r["good"])] = r
        for r in ng:
            if int(r["year"]) != last or r["tier"] == "Service":
                continue
            dem, stock = num(r["demandQty"]), num(r["stockQty"])
            if dem is None or stock is None or not dem > 0:
                continue
            o["pairs"] += 1
            b = band.get((r["nation"], r["good"]))
            st = False
            if b is not None:
                rm, bh, l50 = num(b["regionMonths"]), num(b["bandHitMonths"]), num(b["lnPriceOverRefPlP50"])
                st = rm is not None and rm > 0 and bh is not None and bh >= 0.5 * rm and l50 is not None and l50 < 0
                o["stuckAll"] += st
            if stock / dem > R_NOREST:
                o["r219"] += 1
                if b is None:
                    o["noBand"] += 1
                    continue
                o["stuck"] += st
                o["anyHit"] += (num(b["bandHitMonths"]) or 0) > 0
    return o


def show(tag, o):
    print(tag, "種", o["seeds"], "財×国", o["pairs"], "r>21.9", o["r219"], "うち床に張り付く", o["stuck"],
          "うち帯に 1 か月でも当たる", o["anyHit"], "pband の行なし", o["noBand"], "全財×国で床に張り付く", o["stuckAll"], sep="\t")


def main():
    d, s0, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    for yname, pick in (("最初の年", min), ("最後の年", max)):
        show("基線\t" + yname, read(d, s0, n, pick))
        if len(sys.argv) > 4:
            show("腕\t" + yname, read(sys.argv[4], s0, n, pick))


if __name__ == "__main__":
    main()
