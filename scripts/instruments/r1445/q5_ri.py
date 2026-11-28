# (1445) 問い4：線 ri（EconomyStep の鉄道インフラを消す）が先に取る量。型 K の国×種で railspend_s（使い道 1 の量と金）を 1870〜1950 で足し、
# 同じ国×種の型 K の州の trrail の調達（want・got の量）と並べる。単価は使い道 1 の金÷量（線路＋機関車）。
# 引数：<raw> <out> <種の始め> <種の終わり>。出力：<out>/q5_ri.tsv・標準出力
import sys, csv, collections
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
K = collections.defaultdict(set)
with open(f"{out}/q2_trrail.tsv", encoding='utf-8') as f:
    rd = csv.DictReader(f, delimiter='\t')
    W = collections.defaultdict(lambda: [0.0, 0.0])
    for r in rd:
        K[(int(r['seed']), r['nation'])].add(r['region']); w = W[(int(r['seed']), r['nation'])]; w[0] += float(r['want']); w[1] += float(r['got'])
def fl(x):
    try: v = float(x); return v if v == v else 0.0
    except Exception: return 0.0
with open(f"{out}/q5_ri.tsv", 'w', encoding='utf-8', newline='') as fo:
    fo.write("seed\tnation\tkRegions\tuse1Qty\tuse1Gold\tunitGold\tkWantQty\tkGotQty\tkGapQty\tkGapGoldAtUse1Unit\tuse1GoldOverGap\n")
    for s in range(s0, s1 + 1):
        S = collections.defaultdict(lambda: [0.0, 0.0])
        with open(f"{raw}/railspend_s{s}.tsv", encoding='utf-8') as f:
            h = next(f).rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            for ln in f:
                c = ln.rstrip('\n').split('\t')
                if (s, c[ix['nation']]) not in K or not 1870 <= int(c[ix['year']]) <= 1950: continue
                a = S[c[ix['nation']]]
                for p in ('pre', 'post'):
                    for k in ('BuildRail', 'BuildLoco', 'MaintRail', 'MaintLoco'):
                        a[0] += fl(c[ix[f"{p}{k}Qty"]]); a[1] += fl(c[ix[f"{p}{k}AmtGold"]])
        for (ss, n), regs in K.items():
            if ss != s: continue
            q, g = S[n]; w, got = W[(s, n)]; u = g / q if q else 0; gap = max(0, w - got)
            fo.write(f"{s}\t{n}\t{len(regs)}\t{q:.4g}\t{g:.4g}\t{u:.4g}\t{w:.4g}\t{got:.4g}\t{gap:.4g}\t{gap*u:.4g}\t{(g/(gap*u) if gap*u else 0):.4g}\n")
print(open(f"{out}/q5_ri.tsv", encoding='utf-8').read())
