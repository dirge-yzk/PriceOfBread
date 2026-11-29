# (1460) c157ed 問い 3 の入口の切り分け：昇格と転落の門を cpop（州×階級×四半期）で写して数える（読むだけ・近似）
# 使い方: python q3b_replay.py <生のフォルダ> <種の最初> <種の最後> <出力ファイル>
# 写す規則（Meritocracy.cs:167-190・:204-221・:232-241・:446-459 を読んだ値・計器の側の写し＝エンジンは呼ばない）：
#   錨＝0.7×州の平均の資産（Σmax(0,貯蓄)÷Σ人数）＋0.3×1 人あたりの年の稼ぎ
#   昇格＝1 人あたりの資産 ＞ 8×錨 なら 四半期 1% が資本家へ（技師・教師・官僚・医者・商人・職人）
#   資本家の転落＝1 人あたりの資産 ＜ 0.8×錨 なら 四半期 2%（0.10×錨 未満は 15%）×深さ
#   中流の転落＝1 人あたりの資産 ＜ 0.4×錨 なら 四半期 3%×深さ
# 近似：資産は四半期の終わりの貯蓄・年の稼ぎは四半期の入り（市場＋輸出＋国＋他の POP＋その他）×4・債務の破産は見ない。
#       写しの当たり具合は、商人→資本家の実測（merch の merchCapRiseOut）と同じ州で並べて確かめる。
import sys, os, collections, statistics as st

base, s0, s1, outp = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]
seeds = list(range(s0, s1 + 1))
F, RISE, UF, INS, MF = 0.3, 8.0, 0.8, 0.10, 0.4
R_RISE, R_UF, R_BK, R_MF = 0.01, 0.02, 0.15, 0.03
CAP, MERCH, ART = '資本家', '商人', '職人'
MID = ('技師', '教師', '官僚', '医者')
PER = [(1784, 1850), (1851, 1870), (1871, 1890), (1891, 1910)]
MAJ = ['イギリス', 'フランス', 'プロイセン', 'アメリカ', '日本', 'ロシア', 'オーストリア', '清']
def per_of(y):
    for a, b in PER:
        if a <= y <= b: return (a, b)
    return None
def fl(x):
    try:
        v = float(x); return v if v == v else 0.0
    except Exception:
        return 0.0
def med(v): return st.median(v) if v else float('nan')

acc = collections.defaultdict(collections.Counter)   # (s,nation,period) -> counters
regs = set()
def flush(s, pr, grp):
    for (nation, region), rows in grp.items():
        tot = sum(r[1] for r in rows);
        if tot <= 0: continue
        avg = sum(max(0.0, r[2]) for r in rows) / tot
        c = acc[(s, nation, pr)]
        for name, sz, sav, earnQ in rows:
            if sz <= 1e-9: continue
            pc = sav / sz
            anchor = (1 - F) * avg + F * max(0.0, earnQ) * 4.0 / sz
            if anchor <= 0: continue
            if name in MID or name in (MERCH, ART):
                k = 'mid' if name in MID else 'merch' if name == MERCH else 'art'
                c[k + '_rq'] += 1
                if pc > RISE * anchor: c[k + '_rise'] += R_RISE * sz; c[k + '_riseRq'] += 1
            if name in MID:
                thr = MF * anchor
                if pc < thr:
                    depth = (1 - F) + F * min(1.0, max(0.0, (thr - pc) / thr))
                    c['mid_fall'] += R_MF * depth * sz; c['mid_fallRq'] += 1
            if name == CAP:
                c['cap_rq'] += 1; thr = UF * anchor
                if pc < thr:
                    depth = (1 - F) + F * min(1.0, max(0.0, (thr - pc) / thr))
                    c['cap_fall'] += (R_BK if pc < INS * anchor else R_UF) * depth * sz; c['cap_fallRq'] += 1
                    if pc < INS * anchor: c['cap_bkRq'] += 1

mer = collections.defaultdict(float)
for s in seeds:
    p = os.path.join(base, f'cpop_s{s}.tsv')
    cur = None; grp = collections.defaultdict(list); pr = None
    with open(p, encoding='utf-8') as f:
        f.readline()
        for line in f:
            r = line.split('\t', 18)
            if r[0] != cur:
                if pr is not None: flush(s, pr, grp)
                grp = collections.defaultdict(list); cur = r[0]; pr = per_of(int(r[1]))
            if pr is None: continue
            regs.add((s, r[2], r[3]))
            earn = fl(r[11]) + fl(r[12]) + fl(r[13]) + fl(r[15]) + fl(r[17])
            grp[(r[2], r[3])].append((r[6], fl(r[8]), fl(r[10]), earn))
        if pr is not None: flush(s, pr, grp)
    p = os.path.join(base, f'merch_s{s}.tsv')
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); i = h.index('merchCapRiseOut')
        for line in f:
            r = line.rstrip('\n').split('\t')
            pr = per_of(int(r[1]))
            if pr is None or (s, r[2], r[3]) not in regs: continue
            mer[(s, r[2], pr)] += fl(r[i])

out = open(outp, 'w', encoding='utf-8', newline='\n')
def P(*a): out.write(' '.join(str(x) for x in a) + '\n')
P('# (1460) q3b_replay 生:', base, '種', s0, '〜', s1, '（千人・期の和・種の中央／門が開いた州×四半期の割合）')
for n in MAJ:
    P(' ', n)
    for pr in PER:
        v = [acc[(s, n, pr)] for s in seeds if (s, n, pr) in acc]
        if not v: continue
        def m(k): return med([c[k] for c in v])
        def sh(k, d): return med([c[k] / c[d] if c[d] else float('nan') for c in v])
        P(f"   {pr[0]}〜{pr[1]}: 昇格の写し 中流 {m('mid_rise'):.0f}（門 {sh('mid_riseRq','mid_rq'):.3f}） 職人 {m('art_rise'):.0f}（門 {sh('art_riseRq','art_rq'):.3f}）"
          f" 商人 {m('merch_rise'):.0f}（門 {sh('merch_riseRq','merch_rq'):.3f}）・商人の実測 {med([mer[(s,n,pr)] for s in seeds if (s,n,pr) in acc]):.0f}"
          f" ｜転落の写し 資本家 {m('cap_fall'):.0f}（門 {sh('cap_fallRq','cap_rq'):.3f}・破産 {sh('cap_bkRq','cap_rq'):.3f}） 中流 {m('mid_fall'):.0f}（門 {sh('mid_fallRq','mid_rq'):.3f}）")
out.close()
