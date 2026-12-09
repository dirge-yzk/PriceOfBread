# (1740) c220tp 紙の台本：条約港と不平等条約を州の外国の持分へ（予言の列を数える・合流の読み手の末の行）。
# 使い方: python -X utf8 -I read_tp.py <基準の生> <腕の生> <種の起点> [種の数=10]
# 出す物は全て記録（採否は合流の M と S11 の止める線が決める）。基準と腕を同じ台本で数える（同じ数え方の 2 本）。
# 表か列が無い種は数えず、数えた種の数を印字する（a11 には peaceva_s・warentry_s・cpeace_s が無い）。
#   [A] 講和（peaceva_s の path=peace）：講和の数・圧勝・旧の条約港の型（列 treatyPortLike・基準だけ）・属国の席に入った数・属国にした数・
#       割譲の州の和・賠償の和。腕の列 winLoseKm・portShareGain があれば、港の外国の持分を得た講和の数と和・平均、
#       同じ盤面の新÷旧の読み＝圧勝で winLoseKm＞6000 の講和（旧なら持分 0.5×戦勝点 1・賠償 ×2.5）の新の持分÷旧の持分。
#   [B] 支配の 4 区分（rule_s）：港の外国の持分 portForeignShare（本国格の港の人口重み）が 0 より大きい国×四半期の数・0.25 以上の数・
#       その平均と、関税の倍（1−portForeignShare）の平均（持分のある国×四半期）。外国の区分 ruleForeignShare が 0.01 以上の州×四半期の数。
#   [C] 旧の真偽（tport_s の treatyEngineFlag・基準だけ。腕では表ごと消した）。
#   [D] 移民の法（monlaw_s の ImmigrationRestriction・0＝開放）：開放の国×四半期の割合を、[B] の持分あり／なしで分けて。
#   [E] 戦争熱（warentry_s の feverNow）：平均を持分あり／なしで分けて。
#   [F] 賠償の因子（cpeace_s の repFactors の 2 つ目＝旧の条約港の倍率）：2.5 の講和の数（基準だけ・腕は 2 つ組）。
#   [G] 戦争（wars_s の行の数）。
#   [H] 腕の前の反証役の点検への記録（腕の列 winLoseKm・portShareGain がある時だけ）：近い圧勝（winLoseKm≦6000）で持分を得た講和の数 nearGainN、
#       属国と持分が同じ講和で両方立った数 bothVassalGain、近い圧勝で持分を得た敗者の持分のある国×四半期の関税の倍と戦争熱の平均、
#       最後の四半期に港の持分が 0.25 以上で残る国の数 lastGe025 とその関税の倍の平均（基準の側も同じ数え方で数える）。
import sys, os, csv, statistics

csv.field_size_limit(1 << 30)


def rows(path):
    with open(path, encoding="utf-8", newline="") as f:
        r = csv.reader(f, delimiter="\t")
        h = next(r, None)
        if h is None:
            return
        ix = {k: i for i, k in enumerate(h)}
        for row in r:
            yield ix, row


def fnum(s):
    try:
        v = float(s)
        return v if v == v and v not in (float("inf"), float("-inf")) else None
    except (ValueError, TypeError):
        return None


def tab(d, name, seed):
    p = os.path.join(d, f"{name}_s{seed}.tsv")
    return p if os.path.isfile(p) else None


def count(d, seed):
    o = {}
    # [A] 講和
    p = tab(d, "peaceva", seed)
    if p:
        n = cr = tpl = ve = vm = rl = 0; rep = 0.0; has_tpl = has_new = False
        gain_n = 0; gain_sum = 0.0; far_n = 0; far_ratio = []; near_n = 0; both_n = 0; near_losers = set()
        for ix, r in rows(p):
            if r[ix["path"]] != "peace":
                continue
            n += 1
            c = r[ix["crushing"]] == "1"
            cr += c
            ve += r[ix["vEntered"]] == "1"
            vm += r[ix["vassalMade"]] == "1"
            v = fnum(r[ix["regionsLost"]]); rl += int(v) if v else 0
            v = fnum(r[ix["repAmount"]]); rep += v if v else 0.0
            if "treatyPortLike" in ix:
                has_tpl = True; tpl += r[ix["treatyPortLike"]] == "1"
            if "portShareGain" in ix and "winLoseKm" in ix:
                has_new = True
                g = fnum(r[ix["portShareGain"]]) or 0.0
                if g > 0:
                    gain_n += 1; gain_sum += g
                km = fnum(r[ix["winLoseKm"]])
                if c and km is not None and km > 6000:
                    far_n += 1; far_ratio.append(g / 0.5)
                if g > 0 and c and km is not None and km <= 6000:
                    near_n += 1; near_losers.add(r[ix["loser"]])
                if g > 0 and r[ix["vassalMade"]] == "1":
                    both_n += 1
        o["A"] = dict(peace=n, crushing=cr, treatyPortLike=(tpl if has_tpl else None), vEntered=ve, vassalMade=vm,
                      regionsLost=rl, repSum=rep,
                      gainN=(gain_n if has_new else None), gainSum=(gain_sum if has_new else None),
                      farCrushN=(far_n if has_new else None),
                      farNewOverOld=(statistics.median(far_ratio) if far_ratio else None))
        if has_new:
            o["H"] = dict(nearGainN=near_n, bothVassalGain=both_n)
            o["_near"] = near_losers
    # [B] 支配の 4 区分
    share = {}
    p = tab(d, "rule", seed)
    if p:
        reg = 0
        for ix, r in rows(p):
            k = (r[ix["quarter"]], r[ix["nation"]])
            if k not in share:
                v = fnum(r[ix["portForeignShare"]])
                share[k] = v if v is not None else 0.0
            v = fnum(r[ix["ruleForeignShare"]])
            if v is not None and v >= 0.01:
                reg += 1
        pos = [v for v in share.values() if v > 0]
        o["B"] = dict(nq=len(share), pos=len(pos), ge025=sum(1 for v in pos if v >= 0.25),
                      meanPos=(statistics.fmean(pos) if pos else None),
                      tariffScalePos=(statistics.fmean([1.0 - v for v in pos]) if pos else None), regForeign=reg)
    # [C] 旧の真偽
    p = tab(d, "tport", seed)
    if p:
        o["C"] = dict(engineFlag=sum(1 for ix, r in rows(p) if r[ix["treatyEngineFlag"]] == "1"))
    # [D] 移民の法
    p = tab(d, "monlaw", seed)
    if p and share:
        a = [0, 0]; b = [0, 0]
        for ix, r in rows(p):
            k = (r[ix["quarter"]], r[ix["nation"]])
            op = r[ix["ImmigrationRestriction"]] == "0"
            t = a if share.get(k, 0.0) > 0 else b
            t[0] += op; t[1] += 1
        o["D"] = dict(openPos=a[0], nPos=a[1], openNeg=b[0], nNeg=b[1])
    # [E] 戦争熱
    p = tab(d, "warentry", seed)
    if p and share:
        a = []; b = []
        for ix, r in rows(p):
            v = fnum(r[ix["feverNow"]])
            if v is None:
                continue
            (a if share.get((r[ix["quarter"]], r[ix["nation"]]), 0.0) > 0 else b).append(v)
        o["E"] = dict(feverPos=(statistics.fmean(a) if a else None), nPos=len(a), feverNeg=(statistics.fmean(b) if b else None), nNeg=len(b))
    # [H] 近い圧勝の敗者の関税と戦争熱・最後の四半期に残る持分
    if share:
        h = o.setdefault("H", {})
        near = o.get("_near", set())
        nq = [k for k, v in share.items() if v > 0 and k[1] in near]
        if "_near" in o:
            h["nearTariffScale"] = statistics.fmean([1.0 - share[k] for k in nq]) if nq else None
            h["nearNQ"] = len(nq)
            p2 = tab(d, "warentry", seed)
            fv = []
            if p2:
                for ix, r in rows(p2):
                    k = (r[ix["quarter"]], r[ix["nation"]])
                    v = fnum(r[ix["feverNow"]])
                    if v is not None and k[1] in near and share.get(k, 0.0) > 0:
                        fv.append(v)
            h["nearFever"] = statistics.fmean(fv) if fv else None
        lastq = max((k[0] for k in share), key=lambda s: fnum(s) or 0.0)
        lv = [v for k, v in share.items() if k[0] == lastq and v >= 0.25]
        h["lastGe025"] = len(lv)
        h["lastGe025TariffScale"] = statistics.fmean([1.0 - v for v in lv]) if lv else None
    o.pop("_near", None)
    # [F] 賠償の因子
    p = tab(d, "cpeace", seed)
    if p:
        m25 = tot = 0; three = 0
        for ix, r in rows(p):
            for f in r[ix["repFactors"]].split("/"):
                q = f.split(":")
                tot += 1
                if len(q) == 3:
                    three += 1
                    if fnum(q[1]) == 2.5:
                        m25 += 1
        o["F"] = dict(factors=tot, threeField=three, mult25=m25)
    # [G] 戦争
    p = tab(d, "wars", seed)
    if p:
        o["G"] = dict(wars=sum(1 for _ in rows(p)))
    return o


def fmt(v):
    if v is None:
        return "無い"
    if isinstance(v, float):
        return f"{v:.6g}"
    return str(v)


def main():
    if len(sys.argv) < 4:
        print(__doc__ or "usage: read_tp.py <base> <arm> <seed0> [n]"); sys.exit(2)
    sys.stdout.reconfigure(newline="\n")   # 出力は LF（Windows の文字モードで CRLF にしない）
    base, arm, s0 = sys.argv[1], sys.argv[2], int(sys.argv[3])
    nseed = int(sys.argv[4]) if len(sys.argv) > 4 and not sys.argv[4].startswith("--") else 10
    seeds = list(range(s0, s0 + nseed))
    res = {"基準": {}, "腕": {}}
    for tag, d in (("基準", base), ("腕", arm)):
        for s in seeds:
            res[tag][s] = count(d, s)
    print(f"# read_tp 基準={base} 腕={arm} 種={seeds[0]}..{seeds[-1]}")
    for sec in "ABCDEFGH":
        keys = []
        for tag in res:
            for s in seeds:
                for k in res[tag][s].get(sec, {}):
                    if k not in keys:
                        keys.append(k)
        if not keys:
            print(f"[{sec}] 表が無い（両方）"); continue
        print(f"[{sec}] 列  基準の和（種の数）  腕の和（種の数）  腕÷基準")
        for k in keys:
            out = []
            for tag in res:
                vals = [res[tag][s][sec][k] for s in seeds if sec in res[tag][s] and res[tag][s][sec].get(k) is not None]
                if not vals:
                    out.append((None, 0)); continue
                agg = sum(vals) if all(isinstance(v, int) for v in vals) or k in ("repSum", "gainSum") else statistics.median(vals)
                out.append((agg, len(vals)))
            ratio = out[1][0] / out[0][0] if out[0][0] not in (None, 0) and out[1][0] is not None else None
            print(f"  {k}  {fmt(out[0][0])} ({out[0][1]})  {fmt(out[1][0])} ({out[1][1]})  {fmt(ratio)}")
    print("# 割合と平均は種の中央値・数は種の和。全て記録（採否に使わない）。")


if __name__ == "__main__":
    main()
