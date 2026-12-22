"""(2193) c337we 戦争の入口の記録の読み手（止める線は無い＝全て記録。版 5・台帳 A042・A113）。
呼び方: python -I -X utf8 gate_we.py <基線の生> <腕の生> <種の起点> <種の数> [基線の成績表] [腕の成績表]
  例（M）: gate_we.py D:/PoB_work/keep_2192/base_ins <腕の ins> 1 10 measurements/b10_20261222_m2192_ins <腕の成績表>
  例（S11）: 種の起点 11。表の名簿に warentry_s と score_s を足して腕を回す（基準の生は m2178 の軌道）。
読む表: invade_s（侵略・右端の 5 列＝余り・投射・抵抗・緊張・脅威を除いた緊張）・warentry_s（国×四半期の門の理由と陸の余り）・peaceva_s（講和の属国化）・dep_s（従属の出来事）・warband_s（開戦の種別）・score_s・region_s。
基線の生には新しい列が無い＝その欄は - と書く。エンジンの関数は呼ばない。
"""
import sys, os, statistics as st

PERIODS = [(1783, 1792), (1793, 1812), (1813, 1852), (1853, 1914), (1915, 1950)]

def rows(path):
    if not os.path.exists(path):
        return
    with open(path, 'rb') as f:
        head = f.readline().decode('utf-8').rstrip('\r\n').split('\t')
        for ln in f:
            ln = ln.decode('utf-8').rstrip('\r\n')
            if ln:
                yield dict(zip(head, ln.split('\t')))

def num(x):
    try:
        return float(x)
    except Exception:
        return float('nan')

def period(y):
    for i, (a, b) in enumerate(PERIODS):
        if a <= y <= b:
            return i
    return None

PRE = ('r_noDip', 'r_self', 'r_weak', 'r_dependent', 'r_suzerainOf', 'r_noLand', 'r_atWar', 'r_ally', 'r_maxDep')

STARTS = ('start_subjugate', 'start_ally', 'start_mediation')

def per_seed(d, s):
    R = dict(dec={}, inv=[], pv={}, war={}, dep=[], rank={}, great=set(), half=0, fr={}, st={})
    for r in rows(os.path.join(d, f'invade_s{s}.tsv')):
        y = int(num(r['year'])); q = int(num(r['q']))
        R['dec'][(y - 1783) // 10] = R['dec'].get((y - 1783) // 10, 0) + 1
        R['inv'].append((y, q, r['invader'], r['target'], r['submitted'] == '1', num(r.get('landSurplus')), num(r.get('tension')), num(r.get('tensionNoThreat'))))
    for r in rows(os.path.join(d, f'peaceva_s{s}.tsv')):
        if r['path'] != 'peace':
            continue
        p = period(int(num(r['year'])))
        if p is None:
            continue
        a = R['pv'].setdefault(p, [0, 0])
        a[0] += num(r['vassalMade']) > 0; a[1] += r['swapTaken'] not in ('', '0', 'NaN', 'nan', '-1')
    for r in rows(os.path.join(d, f'warentry_s{s}.tsv')):
        if 'fronts' in r:   # 四半期の末の戦線の数（全ての国・列強だけに絞らない）
            R['fr'][(int(num(r['quarter'])), r['nation'])] = int(num(r['fronts']))
        if r['rank'] != 'Great':
            continue
        n, p = r['nation'], period(int(num(r['year'])))
        if p is None:
            continue
        a = R['war'].setdefault((n, p), [0, 0, 0, 0, 0])   # 四半期・上限で落ちた・力の門が開いた・余りが正・余りの列が在る
        a[0] += 1; a[1] += num(r['r_maxDep']) > 0
        pre = sum(num(r.get(k, '0')) for k in PRE)
        pw = sum(num(r[k]) for k in ('r_will', 'r_mil', 'r_surplus') if k in r)
        a[2] += num(r['evals']) - pre - pw > 0
        if 'landSurplus' in r:
            a[4] += 1; a[3] += num(r['landSurplus']) > 0
    for r in rows(os.path.join(d, f'warband_s{s}.tsv')):   # 開戦の種別（四半期ごとの件数）
        p = period(1783 + int(num(r['quarter'])) // 4)
        if p is None:
            continue
        for k in STARTS:
            R['st'][(p, k)] = R['st'].get((p, k), 0) + num(r[k])
    links = set()
    marks = {120: None, 600: None}
    ev = sorted(((int(num(r['month'])), i, r['kindCode'], r['suzerain'], r['dependent']) for i, r in enumerate(rows(os.path.join(d, f'dep_s{s}.tsv'))) if r['kindCode'] in ('1', '3')))
    for m in sorted(marks):
        links = set()
        for (mm, _, k, a, b) in ev:
            if mm > m:
                break
            if k == '1':
                links = {x for x in links if x[1] != b} | {(a, b)}
            else:
                links.discard((a, b))
        marks[m] = links if os.path.exists(os.path.join(d, f'dep_s{s}.tsv')) else None
    R['dep'] = marks
    sc = [(int(num(r['quarter'])), int(num(r['year'])), r['nation'], num(r['rankShare']), num(r['isGreatShare'])) for r in rows(os.path.join(d, f'score_s{s}.tsv'))]
    sc = [x for x in sc if x[1] <= 1914]
    if sc:
        lq = max(x[0] for x in sc)
        R['rank'] = {x[2]: x[3] for x in sc if x[0] == lq}
        R['great'] = {x[2] for x in sc if x[4] == 1}
    first, last, lq = {}, {}, -1
    for r in rows(os.path.join(d, f'region_s{s}.tsv')):
        q = int(num(r['quarter']))
        if int(num(r['year'])) > 1914:
            break
        if q == 0:
            first[r['region']] = num(r['populationK'])
        if q > lq:
            lq, last = q, {}
        last[r['region']] = num(r['populationK'])
    R['half'] = sum(1 for k, v in first.items() if v > 0 and not (last.get(k, 0.0) >= 0.5 * v))
    return R

def mediation(path):
    if not path or not os.path.exists(path):
        return '-'
    t = open(path, 'rb').read().decode('utf-8')
    i = t.find('列強の介入:')
    return t[i:t.find('\n', i)].strip() if i >= 0 else '-'

def share(a, b):
    return f'{a / b:.3f}' if b else '-'

def main():
    base, arm, s0, ns = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    rb = sys.argv[5] if len(sys.argv) > 5 else None
    ra = sys.argv[6] if len(sys.argv) > 6 else None
    seeds = list(range(s0, s0 + ns))
    B = {s: per_seed(base, s) for s in seeds}; A = {s: per_seed(arm, s) for s in seeds}
    print('== 1 10 年ごとの侵略（1 種平均・最小〜最大。史実は大戦の無い 10 年で 6〜46 組・1783〜92 年は 21〜42 組）')
    for k in range(17):
        def f(X):
            v = [X[s]['dec'].get(k, 0) for s in seeds]
            return st.mean(v), f'{st.mean(v):.1f}（{min(v)}〜{max(v)}）'
        mb, tb = f(B); ma, ta = f(A)
        mark = ' 桁が違う' if ma > 300 else ' 多すぎる' if ma > 100 else ''
        print(f'{1783 + 10 * k}〜{1792 + 10 * k}\t基線 {tb}\t腕 {ta}{mark}')
    print('== 2 列強だった四半期の力の門（基線＝意欲と兵力の比・腕＝陸の余り）と余りが正の割合')
    names = sorted({n for X in (A, B) for s in seeds for (n, _) in X[s]['war']})
    def tot(X, n, i, p=None):
        return sum(v[i] for s in seeds for (m, q), v in X[s]['war'].items() if m == n and (p is None or q == p))
    never, locked = [], []
    print('国\t列強の国四半期（基線/腕）\t門が開いた割合（基線/腕）\t余りが正の割合（腕）')
    for n in names:
        qb, qa = tot(B, n, 0), tot(A, n, 0); oa, pa, la = tot(A, n, 2), tot(A, n, 3), tot(A, n, 4)
        print(f'{n}\t{qb}/{qa}\t{share(tot(B, n, 2), qb)}/{share(oa, qa)}\t{share(pa, la)}')
        if qa and oa == 0: never.append(n)
        if la and pa in (0, la): locked.append(f'{n}={pa // la}')
    print('門が一度も開かなかった列強:', '・'.join(never) or 'なし'); print('余りが正の割合が 0 か 1 の列強:', '・'.join(locked) or 'なし')
    print('== 3 属国の上限 8 で落ちた国四半期の割合（列強の国四半期のうち）')
    for p, (a, b) in enumerate(PERIODS):
        def g(X):
            return share(sum(tot(X, n, 1, p) for n in names), sum(tot(X, n, 0, p) for n in names))
        by = [(tot(A, n, 1, p) / max(1, tot(A, n, 0, p)), n) for n in names]
        print(f'{a}〜{b}\t基線 {g(B)}\t腕 {g(A)}\t腕の国ごと ' + '・'.join(f'{n} {v:.2f}' for v, n in sorted(by, reverse=True) if v > 0))
    print('== 4 緊張 140 以上で開いた侵略（腕・全種の件数。緊張そのもの／脅威を除いた緊張）')
    I = [x for s in seeds for x in A[s]['inv']]
    print(f"緊張 140 以上：余り正 {sum(x[6] >= 140 and x[5] > 0 for x in I)}・余り 0 以下 {sum(x[6] >= 140 and x[5] <= 0 for x in I)} ／ 脅威を除いて 140 以上：余り正 {sum(x[7] >= 140 and x[5] > 0 for x in I)}・余り 0 以下 {sum(x[7] >= 140 and x[5] <= 0 for x in I)} ／ 全て {len(I)}・列の無い行 {sum(x[5] != x[5] for x in I)}")
    print('== 5 年代ごと（1 種平均）：侵略・拒否・屈服・講和の属国化・宗主の交代')
    for p, (a, b) in enumerate(PERIODS):
        def h(X):
            inv = [x for s in seeds for x in X[s]['inv'] if period(x[0]) == p]; sub = sum(x[4] for x in inv)
            pv = [X[s]['pv'].get(p, [0, 0]) for s in seeds]
            return f'{len(inv) / ns:.1f}・{(len(inv) - sub) / ns:.1f}・{sub / ns:.1f}・{sum(v[0] for v in pv) / ns:.1f}・{sum(v[1] for v in pv) / ns:.1f}'
        print(f'{a}〜{b}\t基線 {h(B)}\t腕 {h(A)}')
    print('調停 基線', mediation(rb)); print('調停 腕  ', mediation(ra))
    print('== 5b 開戦の種別（1 種平均・warband_s）：start_subjugate（侵略の拒否ほか）・start_ally（同盟の参戦）・start_mediation（調停の拒否）')
    for p, (a, b) in enumerate(PERIODS):
        def w(X):
            return '・'.join(f"{sum(X[s]['st'].get((p, k), 0) for s in seeds) / ns:.1f}" for k in STARTS) if any(X[s]['st'] for s in seeds) else '-'
        print(f'{a}〜{b}\t基線 {w(B)}\t腕 {w(A)}')
    print('== 5c 侵略した国の、前の四半期の末の戦線の数ごとの侵略（全種の件数：侵略/うち拒否。基線の生に列が無ければ -）')
    for lab, lo, hi in (('最初の 40 四半期', 0, 39), ('全部の年', 0, 10 ** 9)):
        def z(X):
            if not any(X[s]['fr'] for s in seeds):
                return '-'
            c = {k: [0, 0] for k in ('0', '1〜2', '3 以上', '前の行なし')}
            for s in seeds:
                for x in X[s]['inv']:
                    if lo <= x[1] <= hi:
                        f = X[s]['fr'].get((x[1] - 1, x[2]))
                        e = c['前の行なし' if f is None else '0' if f == 0 else '1〜2' if f <= 2 else '3 以上']
                        e[0] += 1; e[1] += not x[4]
            return '・'.join(f'{k}＝{v[0]}/{v[1]}' for k, v in c.items())
        print(f'{lab}\t基線 {z(B)}\t腕 {z(A)}')
    print('== 6 開幕 8 四半期の組（出た種の数・うち屈服）と従属の数')
    for tag, X in (('基線', B), ('腕', A)):
        c = {}
        for s in seeds:
            seen = {}
            for x in X[s]['inv']:
                if 0 <= x[1] < 8: seen[(x[2], x[3])] = seen.get((x[2], x[3]), False) or x[4]
            for k, v in seen.items():
                e = c.setdefault(k, [0, 0]); e[0] += 1; e[1] += v
        print(tag, '・'.join(f'{a}→{b} {n[0]}/{n[1]}' for (a, b), n in sorted(c.items(), key=lambda z: (-z[1][0], z[0]))) or 'なし')
        for m, lab in ((120, '10 年後'), (600, '50 年後')):
            v = [len(X[s]['dep'][m]) for s in seeds if X[s]['dep'][m] is not None]; print(f'  従属の数 {lab} 1 種平均 ' + (f'{st.mean(v):.1f}（{min(v)}〜{max(v)}）' if v else '-（dep_s が無い）'))
    print('== 7 列強の順位（1914 年・種の中央）が 2 つ以上動いた国と、人口が開幕の半分を割る州')
    mv = []
    for n in sorted(set().union(*[B[s]['great'] for s in seeds])):
        x = [B[s]['rank'][n] for s in seeds if n in B[s]['rank']]; y = [A[s]['rank'][n] for s in seeds if n in A[s]['rank']]
        if x and y and abs(st.median(y) - st.median(x)) >= 2: mv.append(f'{n} {st.median(x):g}→{st.median(y):g}')
    print('・'.join(mv) or 'なし'); print(f"半分を割る州の 1 種平均 基線 {st.mean(B[s]['half'] for s in seeds):.1f} 腕 {st.mean(A[s]['half'] for s in seeds):.1f}")

if __name__ == '__main__':
    main()
