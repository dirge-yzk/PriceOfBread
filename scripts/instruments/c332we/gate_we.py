"""(2168) c332we 戦争の入口の止める線の紙の台本。
呼び方: python -I -X utf8 gate_we.py <基線の生> <腕の生> <種の起点> <種の数> [基線の成績表] [腕の成績表]
  例（M）: gate_we.py D:/PoB_work/keep_2167/base_ins <腕の ins> 1 10 measurements/b10_20261221_m2167_ins <腕の成績表>
  例（S11）: 種の起点 11
読む表: invade_s*.tsv（侵略の件数）・warentry_s*.tsv（国×四半期の r_ok＝門が開いた標的の数・evals）・
        score_s*.tsv（rankShare・isGreatShare）・region_s*.tsv（州の populationK）。
年は 1914 年まで（設計 root1221_warentry.md 4 節の区切り）。エンジンの関数は呼ばない。
"""
import sys, os, statistics

def rows(path):
    with open(path, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    head = lines[0].split('\t')
    for ln in lines[1:]:
        if ln:
            yield dict(zip(head, ln.split('\t')))

def num(x):
    try:
        return float(x)
    except Exception:
        return float('nan')

def per_seed(d, s):
    inv = os.path.join(d, f'invade_s{s}.tsv')
    tot = early = 0
    for r in rows(inv):
        y = int(num(r['year']))
        if y <= 1914:
            tot += 1
            if y <= 1792:
                early += 1
    # 国ごとの開いた四半期（r_ok>0）と評価の数
    opn, ok, qs, ev = {}, {}, {}, {}
    for r in rows(os.path.join(d, f'warentry_s{s}.tsv')):
        if int(num(r['year'])) > 1914:
            continue
        n = r['nation']
        qs[n] = qs.get(n, 0) + 1
        ev[n] = ev.get(n, 0) + num(r['evals'])
        # 力の門（基線＝膨張の意欲 r_will と兵力の比 r_mil・腕＝陸の余り r_surplus）が 1 標的でも通った四半期。
        # 力の門より前で落ちた数（弱小でない・従属・交戦中・同盟・属国の上限など）を評価から引く。
        pre = sum(num(r.get(k, '0')) for k in ('r_noDip', 'r_self', 'r_weak', 'r_dependent', 'r_suzerainOf', 'r_noLand', 'r_atWar', 'r_ally', 'r_maxDep'))
        pw = sum(num(r[k]) for k in ('r_will', 'r_mil', 'r_surplus') if k in r)
        if num(r['evals']) - pre - pw > 0:
            opn[n] = opn.get(n, 0) + 1
        if num(r['r_ok']) > 0:
            ok[n] = ok.get(n, 0) + 1
    # 列強の順位（1914 年の最後の四半期）
    sc = [r for r in rows(os.path.join(d, f'score_s{s}.tsv')) if int(num(r['year'])) <= 1914]
    lastq = max(int(num(r['quarter'])) for r in sc)
    rank = {r['nation']: num(r['rankShare']) for r in sc if int(num(r['quarter'])) == lastq}
    great = {r['nation'] for r in sc if num(r['isGreatShare']) == 1}
    # 州の人口が開幕の半分を割る数（1914 年の最後の四半期・州の名で突き合わせる）
    first, last, lq = {}, {}, -1
    for r in rows(os.path.join(d, f'region_s{s}.tsv')):
        q, y = int(num(r['quarter'])), int(num(r['year']))
        if y > 1914:
            continue
        if q == 0:
            first[r['region']] = num(r['populationK'])
        if q > lq:
            lq, last = q, {}
        if q == lq:
            last[r['region']] = num(r['populationK'])
    half = sum(1 for k, v in first.items() if v > 0 and not (last.get(k, 0.0) >= 0.5 * v))
    return dict(tot=tot, early=early, opn=opn, ok=ok, qs=qs, ev=ev, rank=rank, great=great, half=half)

def mediation(path):
    if not path or not os.path.exists(path):
        return None
    with open(path, 'rb') as f:
        t = f.read().decode('utf-8')
    i = t.find('調停の提案 ')
    if i < 0:
        return None
    j = t.find('回', i)
    return num(t[i + len('調停の提案 '):j])

def main():
    base, arm, s0, ns = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    rb = sys.argv[5] if len(sys.argv) > 5 else None
    ra = sys.argv[6] if len(sys.argv) > 6 else None
    seeds = list(range(s0, s0 + ns))
    B = {s: per_seed(base, s) for s in seeds}
    A = {s: per_seed(arm, s) for s in seeds}
    print('種\t基線の侵略\t腕の侵略\t基線1783-92\t腕1783-92\t基線の半減州\t腕の半減州')
    for s in seeds:
        print(f"{s}\t{B[s]['tot']}\t{A[s]['tot']}\t{B[s]['early']}\t{A[s]['early']}\t{B[s]['half']}\t{A[s]['half']}")
    fails = []
    bmax = max(B[s]['tot'] for s in seeds); amean = statistics.mean(A[s]['tot'] for s in seeds)
    print(f"L1 侵略の1種平均 腕={amean:.1f} 上限(基線の最大)={bmax} 基線の平均={statistics.mean(B[s]['tot'] for s in seeds):.1f}")
    if amean > bmax: fails.append('L1')
    emax = max(B[s]['early'] for s in seeds); emean = statistics.mean(A[s]['early'] for s in seeds)
    print(f"L2 1783-1792 の侵略の1種平均 腕={emean:.1f} 上限(基線の最大)={emax} 基線の平均={statistics.mean(B[s]['early'] for s in seeds):.1f}")
    if emean > emax: fails.append('L2')
    # 錠：基線の評価の多い順の上の 20 国
    evs = {}
    for s in seeds:
        for n, v in B[s]['ev'].items():
            evs[n] = evs.get(n, 0) + v
    top = sorted(evs, key=lambda n: (-evs[n], n))[:20]
    print('国\t基線の力の門が開く割合\t腕の力の門が開く割合\t記録:基線の全ての門\t記録:腕の全ての門')
    zero_one = near_lo = near_hi = 0
    for n in top:
        def frac(X, key='opn'):
            q = sum(X[s]['qs'].get(n, 0) for s in seeds)
            o = sum(X[s][key].get(n, 0) for s in seeds)
            return o / q if q else float('nan')
        fb, fa = frac(B), frac(A)
        print(f"{n}\t{fb:.3f}\t{fa:.3f}\t{frac(B, 'ok'):.3f}\t{frac(A, 'ok'):.3f}")
        if not (0 < fa < 1): zero_one += 1
        if fa < 0.05: near_lo += 1
        if fa > 0.95: near_hi += 1
    print(f"L3 開く割合が 0 か 1 の国={zero_one}（0.05 未満={near_lo}・0.95 超={near_hi}）")
    if zero_one > 0: fails.append('L3')
    # 列強の順位（種の中央）
    gs = set().union(*[B[s]['great'] for s in seeds])
    moved = []
    for n in sorted(gs):
        rb_ = [B[s]['rank'][n] for s in seeds if n in B[s]['rank']]
        ra_ = [A[s]['rank'][n] for s in seeds if n in A[s]['rank']]
        if rb_ and ra_:
            d = statistics.median(ra_) - statistics.median(rb_)
            if abs(d) >= 2: moved.append(f"{n}:{statistics.median(rb_):g}→{statistics.median(ra_):g}")
    print(f"L4 列強の順位が 2 つ以上動いた国={len(moved)}（上限 3）{' '.join(moved)}")
    if len(moved) > 3: fails.append('L4(反証へ戻す)')
    hb = statistics.mean(B[s]['half'] for s in seeds); ha = statistics.mean(A[s]['half'] for s in seeds)
    print(f"L5 人口が開幕の半分を割る州の1種平均 腕={ha:.1f} 基線={hb:.1f}")
    if ha > hb: fails.append('L5')
    mb, ma = mediation(rb), mediation(ra)
    print(f"記録 調停の提案（成績表・1種平均） 基線={mb} 腕={ma}（向きは不明＝門にしない）")
    print('判定: ' + ('通る' if not fails else '止める ' + ','.join(fails)))

if __name__ == '__main__':
    main()
