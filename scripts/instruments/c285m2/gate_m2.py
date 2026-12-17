# (1984) c285m2 闘争度の線 2 の止める線と予言の読み手（紙の台本・読むだけ・エンジンの関数を呼ばない）
# 使い方: python -I -X utf8 gate_m2.py <基線の生> <腕の生> <種の起点> [種の数=10] [--group 国,国,...] [--pool <基線の生2>,<腕の生2>,<種の起点2>]
#   (追記 14:30・腕の前の反証役の高) S1 は M と S11 の 20 種の和で判定する（--pool で 2 組目を渡す・線は 1 種あたり 0.5 のまま＝20 種で 10 件未満）。--pool が無い時の S1 は記録。
#   種が欠けたら判定の行を出さずに終了コード 2 で終える。
#   止める線（数は事前登録 measurements/m1984_20261217_prereg_m2.txt で固定）:
#     S1 1820 年より後（startYear>1820）の内戦の始まり（warpolity の civilWarFlag）が 1 種あたり 0.5 未満
#     S2 政体の入れ替わり（nation_s の polityCode が前の四半期と違う国×四半期）が基線の 7 割未満
#     S3 隔たりの割合が 30% を超える国（--group・既定は事前登録の固定の名簿）の政体の入れ替わりの和が基線の半分未満
#   予言（記録・止める線にしない）: 内戦の数・政体の入れ替わり・属国の外し（dep の kindCode 3）・国ごとの闘争度の平均（dcont）・越境移民（region の crossBorderOutKPerQuarter の和）
import csv, sys, os, collections
csv.field_size_limit(10**9)
args, opt, it = [], {}, iter(sys.argv[1:])
for a in it:
    if a.startswith('--'): opt[a[2:]] = next(it)
    else: args.append(a)
B, A, S0 = args[0], args[1], int(args[2]); N = int(args[3]) if len(args) > 3 else 10
GROUP = opt.get('group', 'ハイデラバード,マラータ同盟,西山朝,カンボジア,フランス,ビルマ,シャム,阮氏,ヒヴァ,マダガスカル,アラビア').split(',')
SEEDS = range(S0, S0 + N)

def rows(d, t, s):
    f = os.path.join(d, f"{t}_s{s}.tsv")
    if not os.path.exists(f): return None
    with open(f, encoding="utf-8", newline="") as fh:
        return list(csv.DictReader(fh, delimiter="\t"))

def count(d, seeds=SEEDS):
    out = dict(seeds=0, hot=collections.Counter(), cs=collections.defaultdict(lambda: [0.0, 0.0]), cw=0, cw1820=0, pc=0, pcg=collections.Counter(), dep3=collections.Counter(), mil=collections.defaultdict(lambda: [0.0, 0.0]), xb=0.0, missing=[])
    for s in seeds:
        wp = rows(d, "warpolity", s); na = rows(d, "nation", s)
        if wp is None or na is None: out["missing"].append(s); continue
        out["seeds"] += 1
        for r in wp:
            if r.get("civilWarFlag") in ("1", "True", "true"):
                out["cw"] += 1
                if int(float(r["startYear"])) > 1820: out["cw1820"] += 1
        last = {}
        for r in na:
            n = r["nation"]; p = r.get("polityCode")
            if p is None or p == "": continue
            if n in last and last[n] != p:
                out["pc"] += 1; out["pcg"][n] += 1
            last[n] = p
        dp = rows(d, "dep", s) or []
        for r in dp:
            if r.get("kindCode") == "3": out["dep3"][r.get("callerMember", "")] += 1
        dc = rows(d, "dcont", s) or []
        for r in dc:
            try: w = float(r["massPopK"]); m = float(r["militancyMeanShare"])
            except Exception: continue
            a = out["mil"][r["nation"]]; a[0] += w; a[1] += w * m
            try:
                parts = float(r["milLossMeanShare"]) + float(r["milFamineMeanShare"]) if "milLossMeanShare" in r else float(r["milVoiceMeanShare"]) + float(r["milNationMeanShare"]) + float(r["milFamineMeanShare"])
                if parts > 0.5: out["hot"][r["nation"]] += 1
                if "conscriptMassShare" in r: c = out["cs"][r["nation"]]; c[0] += w; c[1] += w * float(r["conscriptMassShare"])
            except Exception: pass
        rg = rows(d, "region", s) or []
        for r in rg:
            try: out["xb"] += float(r["crossBorderOutKPerQuarter"])
            except Exception: pass
    return out

b, a = count(B), count(A)
def ps(o, k): return o[k] / max(1, o["seeds"])
print(f"基線 {B}（種 {b['seeds']}・欠け {b['missing']}）／腕 {A}（種 {a['seeds']}・欠け {a['missing']}）・種の起点 {S0}・群 {','.join(GROUP)}")
if a["seeds"] < N or b["seeds"] < N: print(f"!! 種が欠けている＝判定しない"); sys.exit(2)
pool = None
if "pool" in opt:
    pB, pA, pS = opt["pool"].split(","); pS = int(pS); pseeds = range(pS, pS + N)
    pb, pa = count(pB, pseeds), count(pA, pseeds)
    if pa["seeds"] < N or pb["seeds"] < N: print(f"!! --pool の種が欠けている（基線 {pb['missing']}・腕 {pa['missing']}）＝判定しない"); sys.exit(2)
    pool = (a["cw1820"] + pa["cw1820"], b["cw1820"] + pb["cw1820"], a["seeds"] + pa["seeds"])
s1 = ps(a, "cw1820"); s1b = ps(b, "cw1820")
s2a, s2b = ps(a, "pc"), ps(b, "pc")
ga = sum(a["pcg"][n] for n in GROUP) / max(1, a["seeds"]); gb = sum(b["pcg"][n] for n in GROUP) / max(1, b["seeds"])
r1 = ("赤" if pool[0] < 0.5 * pool[2] else "緑") if pool else "記録"
r2 = "赤" if s2a < 0.7 * s2b else "緑"
r3 = "赤" if gb > 0 and ga < 0.5 * gb else "緑"
print(f"S1 1820 年より後の内戦の始まり／種（この組）：腕 {s1:.2f}（基線 {s1b:.2f}）" + (f"・2 組 {pool[2]} 種の和：腕 {pool[0]} 件・基線 {pool[1]} 件・線 {0.5 * pool[2]:.0f} 件未満で止める → {r1}" if pool else "・判定は --pool の 20 種の和（この行は記録）"))
print(f"S2 政体の入れ替わり／種：腕 {s2a:.1f}・基線 {s2b:.1f}・比 {s2a / max(1e-9, s2b):.3f}・線 0.7 未満で止める → {r2}")
print(f"S3 隔たりの多い国の入れ替わり／種：腕 {ga:.2f}・基線 {gb:.2f}・比 {ga / max(1e-9, gb):.3f}・線 0.5 未満で止める → {r3}")
print("  国ごと（腕／基線・種あたり）: " + "・".join(f"{n} {a['pcg'][n] / max(1, a['seeds']):.1f}／{b['pcg'][n] / max(1, b['seeds']):.1f}" for n in GROUP))
print(f"止める線: {'当たった' if '赤' in (r1, r2, r3) else '当たらない'}")
print("--- 記録（止める線にしない）")
print(f"内戦の始まり（全期間）／種：腕 {ps(a, 'cw'):.2f}・基線 {ps(b, 'cw'):.2f}")
print(f"属国の外し（dep の kindCode 3）／種：腕 {sum(a['dep3'].values()) / max(1, a['seeds']):.1f}・基線 {sum(b['dep3'].values()) / max(1, b['seeds']):.1f}・呼び手 腕 {dict(a['dep3'].most_common(4))}・基線 {dict(b['dep3'].most_common(4))}")
print(f"越境移民（州の越境の出の和・千人）／種：腕 {a['xb'] / max(1, a['seeds']):.0f}・基線 {b['xb'] / max(1, b['seeds']):.0f}・比 {a['xb'] / max(1e-9, b['xb']):.3f}")
def mm(o, n):
    v = o["mil"].get(n); return v[1] / v[0] if v and v[0] > 0 else float('nan')
tops = ["フランス", "イギリス", "ロシア", "オスマン", "清", "プロイセン", "オーストリア", "日本", "アメリカ"]
print("大衆の闘争度の平均（dcont・大衆の人口で重み）腕／基線: " + "・".join(f"{n} {mm(a, n):.3f}／{mm(b, n):.3f}" for n in tops))
ta = sum(v[1] for v in a["mil"].values()) / max(1e-9, sum(v[0] for v in a["mil"].values())); tb = sum(v[1] for v in b["mil"].values()) / max(1e-9, sum(v[0] for v in b["mil"].values()))
print(f"全体の平均 腕 {ta:.4f}・基線 {tb:.4f}")
print("大衆の闘争度の内訳の和が 0.5 を超える国×四半期／種（腕／基線）: " + "・".join(f"{n} {a['hot'][n] / max(1, a['seeds']):.1f}／{b['hot'][n] / max(1, b['seeds']):.1f}" for n in ("ロシア", "オスマン", "フランス", "清")))
def cm(o, n):
    v = o["cs"].get(n); return v[1] / v[0] if v and v[0] > 0 else float('nan')
print("戦時の州の兵の割合（大衆の人口で重み・conscriptMassShare・腕だけ）: " + "・".join(f"{n} {cm(a, n):.4f}" for n in ("ロシア", "オスマン", "イギリス", "フランス")))
