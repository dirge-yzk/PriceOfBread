# (2002) c288cq 闘争度の徴兵の項を徴兵の法と外国との戦争に絞る線の止める線と予言の読み手（紙の台本・読むだけ・エンジンの関数を呼ばない）
# 使い方: python -I -X utf8 gate_cq.py <基線の生> <腕の生> <種の起点> [種の数=10] [--group 国,国,...]
#   種が欠けたら判定の行を出さずに終了コード 2 で終える。
#   止める線（数は事前登録 measurements/m2002_20261217_prereg_cq.txt で固定・結果を見た後に変えない）:
#     LK 上へ向かう錠：大衆の闘争度の目標の内訳の和（dcont の milLossMeanShare＋milFamineMeanShare）が 0.5 を超える四半期が
#        8 四半期以上続く国の塊に入る国×四半期（全ての国の和／種）が、腕で〈基線×1.5＋5〉を超える
#     S2 政体の入れ替わり（nation の polityCode が前の四半期と違う国×四半期／種）が基線の 0.7 倍未満
#     S3 隔たりの多い国（--group・既定は c285m2 の固定の名簿）の政体の入れ替わり／種が基線の 0.5 倍未満
#   記録（止める線にしない）: ロシアほかの内訳 0.5 超の国×四半期／種・大衆の闘争度の平均・戦時の州の兵の割合（旧の読み conscriptMassShare と
#     新の読み conscriptNewMassShare＝腕の計器の列があれば同じ盤面の新÷旧）・内戦の四半期で旧の項が立つ割合・徴兵の法ごとの戦時の四半期・
#     紙の予言（基線の盤面で新の規則なら項が消える分を目標から引いた静的な数え＝動きは追わない）
import csv, sys, os, collections
csv.field_size_limit(10**9)
args, opt, it = [], {}, iter(sys.argv[1:])
for a in it:
    if a.startswith('--'): opt[a[2:]] = next(it)
    else: args.append(a)
B, A, S0 = args[0], args[1], int(args[2]); N = int(args[3]) if len(args) > 3 else 10
GROUP = opt.get('group', 'ハイデラバード,マラータ同盟,西山朝,カンボジア,フランス,ビルマ,シャム,阮氏,ヒヴァ,マダガスカル,アラビア').split(',')
SEEDS = range(S0, S0 + N)
W = 4.0   # ConscriptLossWeight の既定（テストの側の写し・係数は読まない）
LOCK_RUN = 8
TOPS = ["ロシア", "オスマン", "フランス", "イギリス", "清", "プロイセン", "オーストリア", "日本", "アメリカ"]

def rows(d, t, s):
    f = os.path.join(d, f"{t}_s{s}.tsv")
    if not os.path.exists(f): return None
    with open(f, encoding="utf-8", newline="") as fh:
        return list(csv.DictReader(fh, delimiter="\t"))

def fl(r, k, dflt=None):
    try: return float(r[k])
    except Exception: return dflt

def runs_locked(series):
    # series: 四半期の順の真偽の列 → 長さ LOCK_RUN 以上の塊に入る四半期の数と塊の数
    n = blk = cur = 0
    for v in series + [False]:
        if v: cur += 1
        else:
            if cur >= LOCK_RUN: n += cur; blk += 1
            cur = 0
    return n, blk

def count(d):
    o = dict(seeds=0, missing=[], hot=collections.Counter(), hotP=collections.Counter(), lockQ=0, lockB=0, lockQP=0, lockBP=0, lockN=collections.Counter(),
             pc=0, pcg=collections.Counter(), mil=collections.defaultdict(lambda: [0.0, 0.0]), milP=collections.defaultdict(lambda: [0.0, 0.0]),
             csOld=collections.defaultdict(lambda: [0.0, 0.0]), csNew=collections.defaultdict(lambda: [0.0, 0.0]), hasNew=False,
             cwQ=0, cwQterm=0, warQlaw=collections.Counter(), warQ=0, volWarTerm=0, volWarQ=0)
    for s in SEEDS:
        dc = rows(d, "dcont", s); na = rows(d, "nation", s)
        if dc is None or na is None: o["missing"].append(s); continue
        o["seeds"] += 1
        nat = {}
        last = {}
        for r in na:
            n = r["nation"]; nat[(r["quarter"], n)] = r
            p = r.get("polityCode")
            if p not in (None, ""):
                if n in last and last[n] != p: o["pc"] += 1; o["pcg"][n] += 1
                last[n] = p
        ser, serP = collections.defaultdict(list), collections.defaultdict(list)
        for r in dc:
            n = r["nation"]; w = fl(r, "massPopK", 0.0); m = fl(r, "militancyMeanShare")
            lo = fl(r, "milLossMeanShare"); fa = fl(r, "milFamineMeanShare")
            if lo is None or fa is None:
                lo = (fl(r, "milVoiceMeanShare", 0.0) or 0.0) + (fl(r, "milNationMeanShare", 0.0) or 0.0) + (fl(r, "milWarMeanShare", 0.0) or 0.0); fa = fl(r, "milFamineMeanShare", 0.0) or 0.0
            cs = fl(r, "conscriptMassShare", 0.0) or 0.0
            csn = fl(r, "conscriptNewMassShare")
            if csn is not None: o["hasNew"] = True
            nr = nat.get((r["quarter"], n))
            law = int(fl(nr, "conscriptionLaw", -1)) if nr else -1
            wm = fl(nr, "atWarMonths", 0.0) if nr else 0.0; cm = fl(nr, "civilWarMonths", 0.0) if nr else 0.0
            foreignApprox = wm > cm   # 近似：内戦でない交戦の月がある（内戦と外国の戦争が重なった月は内戦に数える）
            gate = 1.0 if (law >= 1 and foreignApprox) else 0.0
            hot = lo + fa > 0.5
            # 紙の予言：基線の盤面で、新の規則なら消える項（W×旧の割合×(1−門)）を目標から引く
            loP = lo - W * cs * (1.0 - gate)
            hotP = loP + fa > 0.5
            o["hot"][n] += hot; o["hotP"][n] += hotP
            ser[n].append(hot); serP[n].append(hotP)
            if m is not None and w > 0:
                a = o["mil"][n]; a[0] += w; a[1] += w * m
                b = o["milP"][n]; b[0] += w; b[1] += w * max(0.0, m - W * cs * (1.0 - gate))
                c = o["csOld"][n]; c[0] += w; c[1] += w * cs
                if csn is not None: e = o["csNew"][n]; e[0] += w; e[1] += w * csn
            if cm > 0:
                o["cwQ"] += 1; o["cwQterm"] += cs > 0
            if wm > 0:
                o["warQ"] += 1; o["warQlaw"][law] += 1
                if law == 0: o["volWarQ"] += 1; o["volWarTerm"] += cs > 0
        for n, sr in ser.items():
            q, b = runs_locked(sr); o["lockQ"] += q; o["lockB"] += b; o["lockN"][n] += q
            q, b = runs_locked(serP[n]); o["lockQP"] += q; o["lockBP"] += b
    return o

b, a = count(B), count(A)
S = lambda o, v: v / max(1, o["seeds"])
print(f"基線 {B}（種 {b['seeds']}・欠け {b['missing']}）／腕 {A}（種 {a['seeds']}・欠け {a['missing']}）・種の起点 {S0}")
if a["seeds"] < N or b["seeds"] < N: print("!! 種が欠けている＝判定しない"); sys.exit(2)
lkA, lkB = S(a, a["lockQ"]), S(b, b["lockQ"]); lkLine = 1.5 * lkB + 5
s2a, s2b = S(a, a["pc"]), S(b, b["pc"])
ga = S(a, sum(a["pcg"][n] for n in GROUP)); gb = S(b, sum(b["pcg"][n] for n in GROUP))
rk = "赤" if lkA > lkLine else "緑"
r2 = "赤" if s2a < 0.7 * s2b else "緑"
r3 = "赤" if gb > 0 and ga < 0.5 * gb else "緑"
print(f"LK 上へ向かう錠（内訳 0.5 超が {LOCK_RUN} 四半期以上続く塊の国×四半期／種）：腕 {lkA:.1f}（塊 {S(a, a['lockB']):.2f}）・基線 {lkB:.1f}（塊 {S(b, b['lockB']):.2f}）・線 {lkLine:.1f} を超えたら止める → {rk}")
print(f"S2 政体の入れ替わり／種：腕 {s2a:.1f}・基線 {s2b:.1f}・比 {s2a / max(1e-9, s2b):.3f}・線 0.7 未満で止める → {r2}")
print(f"S3 隔たりの多い国の入れ替わり／種：腕 {ga:.2f}・基線 {gb:.2f}・比 {ga / max(1e-9, gb):.3f}・線 0.5 未満で止める → {r3}")
print(f"止める線: {'当たった' if '赤' in (rk, r2, r3) else '当たらない'}")
print("--- 記録（止める線にしない）")
print("錠の塊の国×四半期／種（腕／基線・上位）: " + "・".join(f"{n} {S(a, a['lockN'][n]):.1f}／{S(b, b['lockN'][n]):.1f}" for n, _ in (b["lockN"] + a["lockN"]).most_common(6)))
print("内訳 0.5 超の国×四半期／種（腕／基線）: " + "・".join(f"{n} {S(a, a['hot'][n]):.1f}／{S(b, b['hot'][n]):.1f}" for n in TOPS[:5]) + f"・全ての国 {S(a, sum(a['hot'].values())):.1f}／{S(b, sum(b['hot'].values())):.1f}")
def mm(d, n):
    v = d.get(n); return v[1] / v[0] if v and v[0] > 0 else float('nan')
print("大衆の闘争度の平均（腕／基線）: " + "・".join(f"{n} {mm(a['mil'], n):.3f}／{mm(b['mil'], n):.3f}" for n in TOPS))
ta = sum(v[1] for v in a["mil"].values()) / max(1e-9, sum(v[0] for v in a["mil"].values())); tb = sum(v[1] for v in b["mil"].values()) / max(1e-9, sum(v[0] for v in b["mil"].values()))
print(f"全体の平均 腕 {ta:.4f}・基線 {tb:.4f}")
print("戦時の州の兵の割合 旧の読み（腕／基線）: " + "・".join(f"{n} {mm(a['csOld'], n):.4f}／{mm(b['csOld'], n):.4f}" for n in TOPS[:4]))
if a["hasNew"]:
    print("同じ盤面の新の読み÷旧の読み（腕の計器 conscriptNewMassShare）: " + "・".join(f"{n} {mm(a['csNew'], n):.4f}÷{mm(a['csOld'], n):.4f}" for n in TOPS[:4]))
    sN = sum(v[1] for v in a["csNew"].values()); sO = sum(v[1] for v in a["csOld"].values())
    print(f"同じ盤面の新÷旧 全体（全ての国の大衆の人口で重みをかけた和の比・腕）: {sN / max(1e-12, sO):.4f}")
print(f"内戦の四半期（civilWarMonths>0）のうち旧の項が立つ割合：腕 {a['cwQterm'] / max(1, a['cwQ']):.3f}（{a['cwQ']}）・基線 {b['cwQterm'] / max(1, b['cwQ']):.3f}（{b['cwQ']}）")
print(f"交戦の四半期の徴兵の法（0 志願・1 選抜・2 皆兵）基線: {dict(sorted(b['warQlaw'].items()))}・志願兵の国の交戦の四半期で旧の項が立つ割合 {b['volWarTerm'] / max(1, b['volWarQ']):.3f}（{b['volWarQ']}）")
print("--- 紙の予言（基線の盤面に新の規則を静的に当てた数え・動きは追わない・外国の戦争は nation の atWarMonths＞civilWarMonths の近似）")
print("内訳 0.5 超の国×四半期／種（予言／基線）: " + "・".join(f"{n} {S(b, b['hotP'][n]):.1f}／{S(b, b['hot'][n]):.1f}" for n in TOPS[:5]) + f"・全ての国 {S(b, sum(b['hotP'].values())):.1f}／{S(b, sum(b['hot'].values())):.1f}")
print(f"LK（予言／基線）: {S(b, b['lockQP']):.1f}／{lkB:.1f}")
tp = sum(v[1] for v in b["milP"].values()) / max(1e-9, sum(v[0] for v in b["milP"].values()))
print("大衆の闘争度の平均（予言の上界＝項の分を全て引いた値／基線）: " + "・".join(f"{n} {mm(b['milP'], n):.3f}／{mm(b['mil'], n):.3f}" for n in TOPS[:5]) + f"・全体 {tp:.4f}／{tb:.4f}")
