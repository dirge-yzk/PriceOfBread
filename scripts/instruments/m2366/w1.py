# (2366) 線 c372sv（教育と医療の専売の上乗せ）の見張り W1：md だけの下見 arms46 の med と、合流の M・S11（同じ台本 post.py で畳んだ物）を比べ、違う種の集まりと違いの始まりを、専売の段 5 に届いた種・四半期と並べる。読むだけ・腕の前に固定。
#   python -I -X utf8 w1.py <下見の置き場 out_arms46> <手元の畳み（med_a〜d）> <M の生> <S11 の生>
# 読み方（腕の前に固定）：届いた四半期の中の違いは破れでない（段は四半期の頭で決まり、その四半期の月から効く）。年の札は表で違う（arty は四半期 647 を 1944・nation_s と wld は 1945）＝年の表では、届いた四半期÷4＋1783 の年から後なら〈届いた後〉と読む。
#   破れ＝段 5 に届かない種が違う、か、届いた年より前に違う。届いたのに差が出ない種は破れと読まない。違う種 0 は〈働いた証し〉でない（それは単体の門）。
#   破れたら、先に木の差（下見の木との差は波371 の恒等の線の 7 ファイルと、この波の pu・sm）を確かめてから訳を読む。
import csv, sys
L, D, M, S = sys.argv[1:5]; diff = {}
for t in ('wld', 'nat', 'cls', 'doc', 'mat', 'close', 'hol'):
    for g in 'abcd':
        A, B = ({}, {})
        for d, o in ((L, A), (D, B)):
            with open(f'{d}/med_{g}_{t}.tsv', encoding='utf-8') as h:
                k = h.readline().rstrip('\r\n')
                for l in h: o.setdefault(l.split('\t', 1)[0], []).append(l.rstrip('\r\n'))
            o['k'] = k
        if A.pop('k') != B.pop('k'): print('見出しが違う', t, g)
        for s in sorted(set(A) | set(B), key=int):
            a, b = A.get(s, []), B.get(s, []); w = [(x, y) for x, y in zip(a, b) if x != y]; n = len(w) + abs(len(a) - len(b))
            if n: diff.setdefault(int(s), []).append((t, n, len(a), w[0][0].split('\t')[1] if w else '行の数', w[0] if w else ''))
up = {}
for d, r in ((M, range(1, 11)), (S, range(11, 21))):
    for s in r:
        with open(f'{d}/nation_s{s}.tsv', encoding='utf-8-sig') as h:
            k = h.readline().rstrip('\r\n').split('\t'); iq, inn, ie = (k.index(c) for c in ('quarter', 'nation', 'monopolyTierEndStage'))
            for l in h:
                c = l.rstrip('\r\n').split('\t')
                if c[ie] not in ('', 'nan') and float(c[ie]) >= 5: z = up.setdefault(s, {}).setdefault(c[inn], [int(c[iq]), int(c[iq]), 0]); z[1] = int(c[iq]); z[2] += 1
print('段 5 に届いた種（国：初めの四半期〔年〕〜終わりの四半期・行の数）')
for s in sorted(up): print(' ', s, '・'.join(f'{n} {a}〔{1783 + a // 4}〕〜{b}・{c}' for n, (a, b, c) in sorted(up[s].items(), key=lambda z: z[1])))
print('下見と違う種（表・違う行の数/行・初めの鍵）'); bad = []
for s in sorted(diff):
    print(' ', s, '・'.join(f'{t} {n}/{m} {y}' for t, n, m, y, w in diff[s])); print('     例', *[x[:220] for x in diff[s][0][4]], sep='\n       ')
    q0 = min((v[0] for v in up[s].values()), default=None) if s in up else None
    ys = [int(y) for t, n, m, y, w in diff[s] if t in ('wld', 'nat') and y.isdigit()]
    if q0 is None: bad.append(f'種 {s}：段 5 に届かないのに違う')
    elif ys and min(ys) < 1783 + q0 // 4: bad.append(f'種 {s}：届いた年 {1783 + q0 // 4} より前の {min(ys)} 年から違う')
print('違う種', sorted(diff), '・届いた種', sorted(up), '・届いたのに差が無い種（破れでない）', sorted(set(up) - set(diff)))
print('W1：' + ('破れ ' + '／'.join(bad) if bad else '通る')); sys.exit(1 if bad else 0)
