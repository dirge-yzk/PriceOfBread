"""(2267) c352lv の読み手：止める線 2・3・4 と世界の数（事前登録 [6][7]）。種ごとの値を 1 枚に出す。
使い方：python -I -X utf8 read_lv.py <生の置き場> <最初の種> <本数> <出力の表>        … 種ごとの数え
        python -I -X utf8 read_lv.py cmp <基線の表> <新しい表>                          … 平均と両側 5% の幅・止める線 3 と 4 の読み
読む表：nation_s・lawstep_s・dep_s（どれも M と S11 に在る。国が消えた後の行は無いので、続きの四半期だけを数える）。
議会のある国＝polityCode 3（立憲王政）・4（共和国）。期待や式はエンジンの関数を呼ばず、表の列だけから作る。"""
import collections, csv, math, os, statistics as st, sys
F = lambda x: float(x) if x not in ('', 'nan') else float('nan')
COLS = ('行', '議会の行', '恒等の破れ', '恒等の破れ_議会', '替わり', '替わり大', '開け閉め', '替わり_開け閉めの時', '比', '比_開け閉めの時', '税4続_大_議会', '税4続_大_他', '税4続_議会', '税4続_他',
        '抵抗の中央', '速さの中央', '速さの紙', '他の抵抗の中央', '他の速さの中央', '離反', '組合', '時短', '児童', '危機の法')
def rows(d, t, s):
    with open(os.path.join(d, f'{t}_s{s}.tsv'), encoding='utf-8-sig', newline='') as f: yield from csv.DictReader(f, delimiter='\t')
def one(d, s):
    c = collections.Counter(); by = collections.defaultdict(list); R = {True: [], False: []}; V = {True: [], False: []}; paper = []
    for r in rows(d, 'nation', s):
        g = r['polityCode'] in ('3', '4'); c['行'] += 1; c['議会の行'] += g
        res, inner, step = F(r['militaryMoveResistIndex']), sum(F(r[f'militaryMoveResist{k}Index']) for k in ('Trad', 'Modern', 'Mass')), F(r['militaryMoveStepFraction'])
        if res + 1e-8 * max(1, abs(res)) < inner: c['恒等の破れ'] += 1; c['恒等の破れ_議会'] += g
        if r['militaryMoveOutcomeCode'] in ('3', '4') and step == step and res == res:
            R[g].append(res); V[g].append(step)
            if g: paper.append(step * (1 + 4 * res) / (1 + 4 * (res - .5 * inner)))   # 街頭の反対だけ半分にした紙の速さ（抵抗の重み 4）
        by[r['nationUid']].append((int(r['quarter']), g, r['warStageOpenAfterGovFlag'], F(r['militarySpendingEndShare']), F(r['pollTaxEndShare']), F(r['landTaxEndShare'])))
    for v in by.values():
        v.sort()
        for a, b, e in zip(v, v[1:], v[2:]):
            if e[0] - a[0] != 2 or not e[1]: continue
            x, y = b[3] - a[3], e[3] - b[3]; fl = x * y < 0; tg = b[2] != e[2]
            c['開け閉め'] += tg; c['替わり'] += fl; c['替わり大'] += fl and min(abs(x), abs(y)) > .01; c['替わり_開け閉めの時'] += fl and tg
        for k in (4, 5):
            run = 0
            for i in range(2, len(v)):
                if v[i][0] - v[i - 2][0] != 2: run = 0; continue
                run = run + 1 if (v[i][k] - v[i - 1][k]) * (v[i - 1][k] - v[i - 2][k]) < 0 else 0
                if run == 4:
                    w = '議会' if v[i][1] else '他'; c['税4続_' + w] += 1
                    c['税4続_大_' + w] += max(abs(v[j][k] - v[j - 1][k]) for j in range(i - 4, i + 1)) > .01
    for r in rows(d, 'lawstep', s):
        n = {'LaborUnion': '組合', 'ShorterHours': '時短', 'ChildLabor': '児童'}.get(r['axis'])
        if n: c[n] += 1
        c['危機の法'] += r['writerCode'] == '3'
    for r in rows(d, 'dep', s): c['離反'] += r['kindCode'] == '3' and r['callerMember'] == 'StepDependency'
    o = dict(c); m = lambda x: st.median(x) if x else float('nan')
    o['比'] = c['替わり'] / max(1, c['開け閉め']); o['比_開け閉めの時'] = c['替わり_開け閉めの時'] / max(1, c['開け閉め'])
    o['抵抗の中央'], o['速さの中央'], o['速さの紙'] = m(R[True]), m(V[True]), m(paper); o['他の抵抗の中央'], o['他の速さの中央'] = m(R[False]), m(V[False])
    return [o.get(k, 0) for k in COLS]
def load(p):
    L = [l.rstrip('\n').split('\t') for l in open(p, encoding='utf-8')]; return {k: [float(r[i]) for r in L[1:] if r[0].isdigit()] for i, k in enumerate(L[0])}
if sys.argv[1] == 'cmp':
    A, B = load(sys.argv[2]), load(sys.argv[3])
    print('列\t基線の平均\t標準偏差\t新の平均\t標準偏差\t比\t両側5%の幅(±)\t幅の外')
    for k in COLS:
        a, b = A[k], B[k]; w = 2.101 * math.sqrt((st.variance(a) * (len(a) - 1) + st.variance(b) * (len(b) - 1)) / (len(a) + len(b) - 2) * (1 / len(a) + 1 / len(b)))
        print(f"{k}\t{st.mean(a):.5g}\t{st.stdev(a):.3g}\t{st.mean(b):.5g}\t{st.stdev(b):.3g}\t{st.mean(b) / st.mean(a) if st.mean(a) else float('nan'):.3f}\t{w:.3g}\t{'はい' if abs(st.mean(b) - st.mean(a)) > w else 'いいえ'}")
    for k in ('比', '比_開け閉めの時'):
        o = [y / x > 1.5 for x in A[k] for y in B[k]]
        print(f"止める線 3（{k}）：同じ番号の種の対で 1.5 倍を超える {sum(y / x > 1.5 for x, y in zip(A[k], B[k]))}/{len(A[k])}・全ての組 {sum(o)}/{len(o)}・平均の比 {st.mean(B[k]) / st.mean(A[k]):.3f}")
    k = '税4続_大_議会'; print(f"止める線 4：和 {sum(A[k]):.0f}→{sum(B[k]):.0f}・新が多い組 {sum(y > x for x in A[k] for y in B[k])}/{len(A[k]) * len(B[k])}")
else:
    d, s0, n, out = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]
    with open(out, 'w', encoding='utf-8', newline='\n') as f:
        f.write('種\t' + '\t'.join(COLS) + '\n')
        for s in range(s0, s0 + n): f.write(f'{s}\t' + '\t'.join(f'{x:.6g}' for x in one(d, s)) + '\n')
    print(open(out, encoding='utf-8').read())
