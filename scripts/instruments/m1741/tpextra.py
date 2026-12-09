# (1741) 合流の読み手：c220tp の反証役の〈中〉を、腕の前に決めた数え方で記録する（採否に使わない）。read_tp.py は直さず別の台本にした。
#   python -X utf8 -I tpextra.py <腕の生> <種の起点> [種の数=10]
#   v の中 (1)：遠い属国化 farVassalN＝peaceva_s の path=peace・crushing=1・winLoseKm>6000・vassalMade=1 の講和の数。
#   v の中 (2)：farNewOverOld を 2 つの母集合で並べる＝(全) crushing=1・winLoseKm>6000 の講和の portShareGain÷0.5 の中央値（read_tp.py と同じ）・
#               (入) そのうち vEntered=1 の講和だけの中央値。
#   v2 の中：持分を得た講和（portShareGain>0）を、敗者の州のうち rulepower_s の fForeignSumIndex が講和の前の四半期（q−1）から後（q+1）で一番増えた州の tier で分ける（Core＝本国格・他＝植民地格ほか）。q＝monthAbs÷3。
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
    far_all = []; far_in = []; tiers_col = []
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
        # (1741) 初めの版は rule_s の portForeignShare を読んだが、rule_s は主な 9 国だけを書く＝10 件とも〈読めない〉だった（結果の後の読み替え・記録だけ）。
        #   州ごとの rulepower_s（全ての国・州×四半期・tier と fForeignSumIndex〔外国の持分の和の項〕）へ替えた：敗者の州で fForeignSumIndex が q−1 から q+1 で一番増えた州の tier を数える。
        val = {}
        rp = os.path.join(d, f"rulepower_s{s}.tsv")
        if os.path.isfile(rp):
            with open(rp, encoding="utf-8", newline="") as f:
                r = csv.reader(f, delimiter="	"); h = next(r)
                jx = {k: i for i, k in enumerate(h)}
                iq, ina, ire, iti, iff = jx["quarter"], jx["nation"], jx["region"], jx["tier"], jx["fForeignSumIndex"]
                for x in r:
                    na = x[ina]
                    if na in want:
                        q = int(x[iq])
                        if q in want[na]:
                            val[(na, q, x[ire])] = (x[iti], fnum(x[iff]) or 0.0)
        for lo, q in gains:
            best = None
            for (na, qq, re), (ti, v) in val.items():
                if na == lo and qq == q + 1:
                    a = val.get((na, q - 1, re))
                    if a is None:
                        continue
                    dv = v - a[1]
                    if dv > 1e-12 and (best is None or dv > best[0]):
                        best = (dv, ti)
            if best is None:
                tot["gainUnread"] += 1
            elif best[1].lower() in ("core", "home", "homeland"):
                tot["gainHome"] += 1
            else:
                tot["gainNoHome"] += 1; tiers_col.append(best[1])
    med = lambda v: (round(statistics.median(v), 4) if v else None)
    print(f"tpextra 生={d} 種の起点={sb} 数えた種={tot['seeds']}")
    print(f"[v 中1] 圧勝 {tot['crushing']}・遠い圧勝（winLoseKm>6000）{tot['farCrush']}・遠い属国化 farVassalN {tot['farVassalN']}")
    print(f"[v 中2] farNewOverOld（全）{med(far_all)}（n={len(far_all)}）・（vEntered=1 だけ）{med(far_in)}（n={len(far_in)}）")
    print(f"[v2 中] 持分を得た講和 {tot['gainN']}＝外国の持分の和が一番増えた敗者の州が本国格（Core）{tot['gainHome']}・本国格の外 {tot['gainNoHome']}（tier {sorted(set(tiers_col))}）・増えた州が読めない {tot['gainUnread']}")


if __name__ == "__main__":
    main()
