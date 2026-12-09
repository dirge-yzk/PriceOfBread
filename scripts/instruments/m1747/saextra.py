# (1747) 合流の読み手（記録だけ・採否の門にしない）：c222sa の反証役 v・v2 の〈中〉が合流の記録の先頭に求めた数を、基線の生と腕の生に同じ数え方で掛ける。
#   1. ブルジョア独裁（polityCode 5）・軍事独裁（7）への転換の数（scalars_s の同じ国の前の行から変わった数・国ごと）
#   2. 基線で一党支配の満足度の門が閉じていた行（dcont_s の satMeanShare≥0.43）が多い国の上位 5 国（基線の生だけで選ぶ・腕を見る前に決まる）
#      ＝その国の正統性の平均（scalars_s）の腕÷基線と、その国の政体の転換の数
#   3. 犯罪の盗みの和（region_s の theftPoolPerMonth の和）の国ごとの腕÷基線（基線の上位 10 国と全体）・region_s が無い種は飛ばす（S11 の名簿に無い）
#   4. 倒産の数（region_s の factoryBankruptCount＋extractionBankruptCount の和）の腕÷基線
#   5. 接触の内訳の表 disccontact_s が無いか空の種の数
#   python -I -X utf8 saextra.py <基線の生> <腕の生> <種の起点> <種の数>
import sys, os

def read(path):
    if not os.path.exists(path): return None, []
    with open(path, encoding='utf-8') as f:
        L = f.read().splitlines()
    if not L: return [], []
    return L[0].split('\t'), [l.split('\t') for l in L[1:]]

def fl(x):
    try: return float(x)
    except: return float('nan')

def scal(d, seeds):
    trans = {}; legit = {}
    for s in seeds:
        h, rows = read(os.path.join(d, f'scalars_s{s}.tsv'))
        if not h: continue
        ni, pi, li = h.index('nation'), h.index('polityCode'), h.index('legitimacy')
        prev = {}
        for r in rows:
            n = r[ni]; p = r[pi]
            if n in prev and prev[n] != p:
                trans.setdefault(n, {}).setdefault(p, 0); trans[n][p] += 1
            prev[n] = p
            v = fl(r[li])
            if v == v: legit.setdefault(n, []).append(v)
    return trans, legit

def gate_closed(d, seeds):
    c = {}; t = {}
    for s in seeds:
        h, rows = read(os.path.join(d, f'dcont_s{s}.tsv'))
        if not h: continue
        ni, si = h.index('nation'), h.index('satMeanShare')
        for r in rows:
            n = r[ni]; t[n] = t.get(n, 0) + 1
            if fl(r[si]) >= 0.43: c[n] = c.get(n, 0) + 1
    return c, t

def region(d, seeds):
    theft = {}; bk = 0.0; nseed = 0
    for s in seeds:
        h, rows = read(os.path.join(d, f'region_s{s}.tsv'))
        if not h: continue
        nseed += 1
        ni, ti = h.index('nation'), h.index('theftPoolPerMonth')
        f1, f2 = h.index('factoryBankruptCount'), h.index('extractionBankruptCount')
        for r in rows:
            v = fl(r[ti])
            if v == v: theft[r[ni]] = theft.get(r[ni], 0.0) + v
            for i in (f1, f2):
                b = fl(r[i])
                if b == b: bk += b
    return theft, bk, nseed

def contact_missing(d, seeds):
    m = 0
    for s in seeds:
        p = os.path.join(d, f'disccontact_s{s}.tsv')
        if not os.path.exists(p): m += 1; continue
        with open(p, 'rb') as f:
            if f.read().count(b'\n') <= 1: m += 1
    return m

def ratio(a, b): return f'{a / b:.4g}' if b else ('-' if not a else 'inf')

def main(a):
    base, arm, sb, n = a[0], a[1], int(a[2]), int(a[3])
    seeds = list(range(sb, sb + n))
    print(f'# saextra（記録だけ）seeds {seeds[0]}-{seeds[-1]} base {base} arm {arm}')
    tb, lb = scal(base, seeds); ta, la = scal(arm, seeds)
    for code, name in (('5', 'bourgeois'), ('7', 'military')):
        cb = {k: v.get(code, 0) for k, v in tb.items() if v.get(code, 0)}
        ca = {k: v.get(code, 0) for k, v in ta.items() if v.get(code, 0)}
        print(f'to_{name}\tbase={sum(cb.values())}\tarm={sum(ca.values())}')
        for k in sorted(set(cb) | set(ca), key=lambda k: -(ca.get(k, 0) + cb.get(k, 0)))[:12]:
            print(f'  to_{name}\t{k}\tbase={cb.get(k, 0)}\tarm={ca.get(k, 0)}')
    print(f'polity_trans_all\tbase={sum(sum(v.values()) for v in tb.values())}\tarm={sum(sum(v.values()) for v in ta.values())}')
    c, t = gate_closed(base, seeds)
    top = sorted([k for k in c if t.get(k, 0) >= 400], key=lambda k: -c[k] / t[k])[:5]
    for k in top:
        mb = sum(lb.get(k, [])) / max(1, len(lb.get(k, []))); ma = sum(la.get(k, [])) / max(1, len(la.get(k, [])))
        trb = sum(tb.get(k, {}).values()); tra = sum(ta.get(k, {}).values())
        print(f'gate_closed_top\t{k}\tclosedShare={c[k] / t[k]:.4f}\tlegit_base={mb:.5f}\tlegit_arm={ma:.5f}\tratio={ratio(ma, mb)}\ttrans_base={trb}\ttrans_arm={tra}')
    thb, bkb, nb = region(base, seeds); tha, bka, na = region(arm, seeds)
    if nb and na:
        print(f'theft_total\tbase={sum(thb.values()):.6g}\tarm={sum(tha.values()):.6g}\tratio={ratio(sum(tha.values()), sum(thb.values()))}\tseeds={nb}/{na}')
        for k in sorted(thb, key=lambda k: -thb[k])[:10]:
            print(f'  theft\t{k}\tbase={thb[k]:.6g}\tarm={tha.get(k, 0.0):.6g}\tratio={ratio(tha.get(k, 0.0), thb[k])}')
        print(f'bankrupt_sum\tbase={bkb:.6g}\tarm={bka:.6g}\tratio={ratio(bka, bkb)}')
    else:
        print(f'theft_total\tregion_s 無し（base {nb} 種・arm {na} 種）')
    print(f'contact_missing_seeds\tbase={contact_missing(base, seeds)}\tarm={contact_missing(arm, seeds)}')

if __name__ == '__main__':
    main(sys.argv[1:])
