# (1976) c283mg 紙の台本：越境移民と招聘（線⑥ 1 回目）の予言を、計器の生から 2 つの数え方で数える。
# 使い方：python -I -X utf8 paper_mg.py <生のフォルダ> [種の起点=1] [種の終わり=10]
#   合流は M（種 1〜10）と S11（種 11〜20）にそのまま掛ける。基線の生と腕の生を順に渡して並べる。
# 読む表（読むだけ）：popclose_s<k>.tsv（州×四半期の specialistInK・crossBorderInK・crossBorderOutK）
#                  fiscal_s<k>.tsv（国×月の claimRecruitAtQuarterEnd・payRateShare）
#                  clsflow_s<k>.tsv（国×階級×四半期の sizeK：医者 9・技師 4）
# エンジンの関数は呼ばない（計器の生の列だけを自分で数える）。
import sys, os, csv, statistics
from collections import defaultdict

def rows(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r)
        ix = {k: i for i, k in enumerate(h)}
        for x in r:
            yield ix, x

def seed(d, k):
    out = {}
    pc = os.path.join(d, f'popclose_s{k}.tsv')
    fs = os.path.join(d, f'fiscal_s{k}.tsv')
    cf = os.path.join(d, f'clsflow_s{k}.tsv')
    if not (os.path.exists(pc) and os.path.exists(fs) and os.path.exists(cf)):
        return None
    # 数え方 1：州の行の specialistInK を四半期ごとに世界で足す（招聘の流入）。国×四半期の和も取る。
    inq = defaultdict(float); innq = defaultdict(float)
    relay = defaultdict(int); relayIn = defaultdict(float); xin = defaultdict(float)
    for ix, x in rows(pc):
        q = int(x[ix['quarter']]); n = x[ix['nation']]
        si = float(x[ix['specialistInK']])
        inq[q] += si; innq[(n, q)] += si
        ci = float(x[ix['crossBorderInK']]); co = float(x[ix['crossBorderOutK']])
        xin[q] += ci
        if ci > 0 and co > 0:   # 同じ四半期に越境で受けて送った州（階級を足した上界＝(ア) が順を直す候補）
            relay[q] += 1; relayIn[q] += ci
    # 数え方 2：fiscal の締めの月（claimRecruitAtQuarterEnd が載る月＝monthIndex が 3 の倍数）の予約の請求の世界の和と、国×四半期の支払い率
    claimq = defaultdict(float); rate = {}
    for ix, x in rows(fs):
        m = int(x[ix['monthIndex']])
        if m % 3 != 0:
            continue
        q = m // 3 - 1
        claimq[q] += float(x[ix['claimRecruitAtQuarterEnd']])
        rate[(x[ix['nation']], q)] = float(x[ix['payRateShare']])
    # 医者と技師（開幕 10 年＝四半期 0〜39 の平均の比）
    doc = defaultdict(float); eng = defaultdict(float)
    for ix, x in rows(cf):
        q = int(x[ix['quarter']])
        if q >= 40:
            continue
        c = int(x[ix['classId']]); s = float(x[ix['sizeK']])
        if c == 9: doc[q] += s
        elif c == 4: eng[q] += s
    qs = sorted(inq)
    later = [inq[q] for q in qs if 1 <= q <= 8]
    out['Q0_in'] = inq.get(0, 0.0)
    out['Q1_8_median_in'] = statistics.median(later) if later else float('nan')
    out['claim_Q0'] = claimq.get(0, 0.0); out['claim_Q1'] = claimq.get(1, 0.0)
    out['claim_ratio_Q0_Q1'] = out['claim_Q0'] / out['claim_Q1'] if out['claim_Q1'] > 0 else float('nan')
    # (イ) の上界：予算で縛られた国なら人数×率になる＝減る量の上界 Σ in×(1−率)（四半期 1 以降・枠で縛られた国は減らない）
    tot = 0.0; cut = 0.0; nlt1 = 0; nrow = 0
    for (n, q), v in innq.items():
        if q < 1: continue
        r = rate.get((n, q), 1.0)
        tot += v; cut += v * (1.0 - r); nrow += 1
        if r < 1: nlt1 += 1
    out['in_Q1plus'] = tot; out['cut_upper'] = cut; out['cut_frac_upper'] = cut / tot if tot > 0 else float('nan')
    out['nation_quarters_rate_lt1'] = nlt1; out['nation_quarters'] = nrow
    # (ア)：受けて送った州×四半期の数と、その州の越境の流入の割合
    rq = sum(relay.values()); rin = sum(relayIn.values()); xall = sum(xin.values())
    out['relay_region_quarters'] = rq; out['relay_in_share'] = rin / xall if xall > 0 else float('nan')
    d10 = [doc[q] / eng[q] for q in range(40) if eng.get(q, 0) > 0]
    out['doc_eng_ratio_first10y_mean'] = sum(d10) / len(d10) if d10 else float('nan')
    out['doc_eng_ratio_Q0'] = doc[0] / eng[0] if eng.get(0, 0) > 0 else float('nan')
    out['doc_eng_ratio_Q39'] = doc[39] / eng[39] if eng.get(39, 0) > 0 else float('nan')
    return out

def main():
    d = sys.argv[1]; a = int(sys.argv[2]) if len(sys.argv) > 2 else 1; b = int(sys.argv[3]) if len(sys.argv) > 3 else 10
    keys = None; got = 0
    for k in range(a, b + 1):
        o = seed(d, k)
        if o is None:
            print(f'種{k}\t欠け'); continue
        got += 1
        if keys is None:
            keys = list(o); print('種\t' + '\t'.join(keys))
        print(f'{k}\t' + '\t'.join(f'{o[x]:.6g}' for x in keys))
    print(f'読めた種 {got}／{b - a + 1}')

if __name__ == '__main__':
    main()
