# (1741) 合流の読み手：c220tp の反証役の〈中〉を、腕の前に決めた数え方で記録する（採否に使わない）。read_tp.py は直さず別の台本にした。
#   python -X utf8 -I tpextra.py <腕の生> <種の起点> [種の数=10]
#   v の中 (1)：遠い属国化 farVassalN＝peaceva_s の path=peace・crushing=1・winLoseKm>6000・vassalMade=1 の講和の数。
#   v の中 (2)：farNewOverOld を 2 つの母集合で並べる＝(全) crushing=1・winLoseKm>6000 の講和の portShareGain÷0.5 の中央値（read_tp.py と同じ）・
#               (入) そのうち vEntered=1 の講和だけの中央値。
#   v2 の中：持分を得た講和（portShareGain>0）を、敗者の rule_s の portForeignShare（本国格の港だけを読む国の値＝Politics.ForeignPortShare）が
#            講和の前の四半期（q−1）から後の四半期（q+1）で増えたか（本国格に立った〈推〉）・増えないか（植民地格に立った〈推〉か、人口の重みで 0 に丸まった）で分ける。q＝monthAbs÷3。
#   表か列が無い種は数えず、数えた種の数を印字する。
import csv, os, sys, statistics
csv.field_size_limit(1 << 30)


def fnum(s):
    try:
        v = float(s)
        return v if v == v else None
    except (ValueError, TypeError):
        return None


def main():
    d = sys.argv[1]; sb = int(sys.argv[2]); n = int(sys.argv[3]) if len(sys.argv) > 3 else 10
    tot = dict(seeds=0, crushing=0, farCrush=0, farVassalN=0, farEntered=0, gainN=0, gainHome=0, gainNoHome=0, gainUnread=0)
    far_all = []; far_in = []
    for s in range(sb, sb + n):
        p = os.path.join(d, f"peaceva_s{s}.tsv")
        if not os.path.isfile(p):
            continue
        with open(p, encoding="utf-8", newline="") as f:
            r = csv.reader(f, delimiter="\t"); h = next(r, None)
            if h is None or "winLoseKm" not in h or "portShareGain" not in h:
                continue
            ix = {k: i for i, k in enumerate(h)}
            rows = [x for x in r if x[ix["path"]] == "peace"]
        tot["seeds"] += 1
        gains = []
        for x in rows:
            c = x[ix["crushing"]] == "1"
            km = fnum(x[ix["winLoseKm"]]); g = fnum(x[ix["portShareGain"]]) or 0.0
            tot["crushing"] += c
            if c and km is not None and km > 6000:
                tot["farCrush"] += 1; far_all.append(g / 0.5)
                if x[ix["vassalMade"]] == "1":
                    tot["farVassalN"] += 1
                if x[ix["vEntered"]] == "1":
                    tot["farEntered"] += 1; far_in.append(g / 0.5)
            if g > 0:
                tot["gainN"] += 1
                gains.append((x[ix["loser"]], int(fnum(x[ix["monthAbs"]]) or 0) // 3))
        if not gains:
            continue
        want = {}
        for lo, q in gains:
            want.setdefault(lo, set()).update((q - 1, q + 1))
        val = {}
        rp = os.path.join(d, f"rule_s{s}.tsv")
        if os.path.isfile(rp):
            with open(rp, encoding="utf-8", newline="") as f:
                r = csv.reader(f, delimiter="\t"); h = next(r)
                jx = {k: i for i, k in enumerate(h)}
                iq, ina, ip = jx["quarter"], jx["nation"], jx["portForeignShare"]
                for x in r:
                    na = x[ina]
                    if na in want:
                        q = int(x[iq])
                        if q in want[na] and (na, q) not in val:
                            val[(na, q)] = fnum(x[ip])
        for lo, q in gains:
            a = val.get((lo, q - 1)); b = val.get((lo, q + 1))
            if a is None or b is None:
                tot["gainUnread"] += 1
            elif b > a + 1e-12:
                tot["gainHome"] += 1
            else:
                tot["gainNoHome"] += 1
    med = lambda v: (round(statistics.median(v), 4) if v else None)
    print(f"tpextra 生={d} 種の起点={sb} 数えた種={tot['seeds']}")
    print(f"[v 中1] 圧勝 {tot['crushing']}・遠い圧勝（winLoseKm>6000）{tot['farCrush']}・遠い属国化 farVassalN {tot['farVassalN']}")
    print(f"[v 中2] farNewOverOld（全）{med(far_all)}（n={len(far_all)}）・（vEntered=1 だけ）{med(far_in)}（n={len(far_in)}）")
    print(f"[v2 中] 持分を得た講和 {tot['gainN']}＝敗者の本国格の港の持分が増えた {tot['gainHome']}・増えない {tot['gainNoHome']}・読めない {tot['gainUnread']}")


if __name__ == "__main__":
    main()
