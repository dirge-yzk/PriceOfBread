# (2297) c358dep の世界の門の読み。使い方：python -I -X utf8 read_dep.py <基線の生> <線の生> [種の始め-終わり]
# 門：①原油の品位 1890・1913（清・残り・種の中央 0.9 以上）②石炭と鉄鉱石の 1913 年の品位（基線の種の中央−0.1 以上）③金と銀の世界の産出 1850・1900・1913（線の種の中央÷基線の種の中央 0.7〜1.4。同じ番号の種の比の中央は記録だけ＝事前登録 [9] の 1）
# 品位＝minecap_s の gradeOutW を outputSum で重みづけ・産出＝mintreg_s の prodAg・prodAu（月率）×3 の年の和。財は名で引く（番号が 1 つ詰まるため）。
import sys, collections, statistics as st, os, random
def grades(d, s):
    A = collections.defaultdict(lambda: [0.0, 0.0])
    p = f'{d}/minecap_s{s}.tsv'
    if not os.path.exists(p): return None
    with open(p, encoding='utf-8-sig') as h:
        H = h.readline().rstrip('\n').split('\t'); I = {n: i for i, n in enumerate(H)}
        for l in h:
            c = l.rstrip('\n').split('\t'); y = int(c[0])
            if y not in (1850, 1890, 1913): continue
            o, g = float(c[I['outputSum']]), float(c[I['gradeOutW']])
            if o > 0 and g == g:
                k = A[y, '清' if c[1] == '清' else '残', c[2]]; k[0] += o; k[1] += o * g
    return {k: v[1] / v[0] for k, v in A.items()}, {k: v[0] for k, v in A.items()}
def frac(d, s):   # 原油の残りの割合（depFracOutW を産出で重みづけ）
    A = collections.defaultdict(lambda: [0.0, 0.0]); p = f'{d}/minecap_s{s}.tsv'
    if not os.path.exists(p): return {}
    with open(p, encoding='utf-8-sig') as h:
        H = h.readline().rstrip('\n').split('\t'); I = {n: i for i, n in enumerate(H)}
        for l in h:
            c = l.rstrip('\n').split('\t')
            if c[2] != '原油' or c[0] not in ('1890', '1913', '1949'): continue
            o, g = float(c[I['outputSum']]), float(c[I['depFracOutW']])
            if o > 0 and g == g: k = A[int(c[0]), '清' if c[1] == '清' else '残']; k[0] += o; k[1] += o * g
    return {k: v[1] / v[0] for k, v in A.items()}
def oil(d, s):    # 原油の産出・需要・他国からの買い（nationgood_s・国の行の和）
    A = collections.defaultdict(float); p = f'{d}/nationgood_s{s}.tsv'
    if not os.path.exists(p): return {}
    with open(p, encoding='utf-8-sig') as h:
        H = h.readline().rstrip('\n').split('\t'); I = {n: i for i, n in enumerate(H)}
        for l in h:
            c = l.rstrip('\n').split('\t')
            if c[2] != '原油' or c[0] not in ('1890', '1913'): continue
            z = '清' if c[1] == '清' else '残'
            for n in ('producedQty', 'demandQty', 'crossImportQty'): A[int(c[0]), z, n] += float(c[I[n]])
    return A
def swing(v, n=20000):   # 同じ基線から 2 組を引き直した時の〈中央÷中央〉の両側 5%
    q = random.Random(1); k = len(v); m = sorted(st.median(q.choices(v, k=k)) / st.median(q.choices(v, k=k)) for _ in range(n))
    return m[int(n * .025)], m[int(n * .975)]
def mint(d, s):
    A = collections.defaultdict(float); p = f'{d}/mintreg_s{s}.tsv'
    if not os.path.exists(p): return None
    with open(p, encoding='utf-8-sig') as h:
        H = h.readline().rstrip('\n').split('\t'); I = {n: i for i, n in enumerate(H)}
        a, b = I['prodAg'], I['prodAu']; seen = set()
        for l in h:
            c = l.rstrip('\n').split('\t'); y = int(c[0])
            if not (1800 <= y < 1820 or y in (1850, 1900, 1913)): continue
            k = (c[0], c[1], c[3])
            if k in seen: continue            # 1 州 1 四半期 1 行（二重に足さない）
            seen.add(k); z = '清' if c[2] == '清' else '残'
            for m, i in (('銀', a), ('金', b)):
                v = float(c[i]) if c[i] not in ('', 'nan', 'NaN') else 0.0
                for zz in (z, '計'):
                    A[m, zz, y] += 3 * v
                    if y < 1820: A[m, zz, '1800年代' if y < 1810 else '1810年代'] += 3 * v
    return A
def med(v):
    v = [x for x in v if x == x]
    return f'{st.median(v):.3f}〔{min(v):.3f}〜{max(v):.3f}・{len(v)} 種〕' if v else '-'
B, N = sys.argv[1], sys.argv[2]
a, b = (int(x) for x in (sys.argv[3] if len(sys.argv) > 3 else '1-10').split('-'))
S = range(a, b + 1)
GB, GN = {s: grades(B, s) for s in S}, {s: grades(N, s) for s in S}
for y in (1890, 1913):
    for g in ('原油', '石炭', '鉄鉱石', '銅鉱', '鉛鉱', '硫黄', '硝石', '金', '銀', '石灰石', '珪砂', '粘土'):
        for z in '清残':
            f = lambda G: [G[s][0].get((y, z, g), float('nan')) for s in S if G[s]]
            print(f'品位\t{y}\t{g}\t{z}\t基線 {med(f(GB))}\t線 {med(f(GN))}')
MB, MN = {s: mint(B, s) for s in S}, {s: mint(N, s) for s in S}
for m in '金銀':
    for z in ('計', '清', '残'):
        for y in ('1800年代', '1810年代', 1850, 1900, 1913):
            q = [MN[s][m, z, y] / MB[s][m, z, y] if MB[s][m, z, y] > 0 else float('nan') for s in S if MB[s] and MN[s]]
            r = [MB[s][m, z, y] for s in S if MB[s]]
            sd = st.stdev(r) / st.mean(r) if len(r) > 1 and st.mean(r) > 0 else float('nan')
            print(f'産出\t{y}\t{m}\t{z}\t比 {med(q)}\t基線の値 {med(r)}\t基線の散り {sd:.3f}')
print('# 門（10 種の中央で読む・内＝緑）')
def gate(name, v, lo, hi=9e9, note=''):
    print(f'門\t{name}\t{v:.3f}\t線 {lo}〜{hi if hi < 9e8 else ""}\t{"内" if lo <= v <= hi else "外"}\t{note}')   # 数でない値は外
gm = lambda G, *k: (lambda v: st.median(v) if v else float('nan'))([G[s][0][k] for s in S if G[s] and k in G[s][0]])
for y in (1890, 1913):
    for z in '清残': gate(f'W1 原油の品位 {y} {z}', gm(GN, y, z, '原油'), 0.9)
for g, z, lo in (('石炭', '清', .651), ('石炭', '残', .781), ('鉄鉱石', '清', .764), ('鉄鉱石', '残', .823)): gate(f'W2 {g} 1913 {z}', gm(GN, 1913, z, g), lo)
for m in '金銀':
    for y in (1850, 1900, 1913):
        r0 = [MB[s][m, '計', y] for s in S if MB[s]]; r1 = [MN[s][m, '計', y] for s in S if MN[s]]
        if not r0 or not r1: gate(f'W3 {m} {y}', float('nan'), .7, 1.4, '生が無い'); continue
        lo, hi = swing(r0); d = 2.963 * st.stdev(r0) * (2 / len(r0)) ** .5 / st.mean(r0) if len(r0) > 1 else float('nan')
        q = [MN[s][m, '計', y] / MB[s][m, '計', y] for s in S if MB[s] and MN[s] and MB[s][m, '計', y] > 0]
        gate(f'W3 {m} {y}', st.median(r1) / st.median(r0), .7, 1.4, f'揺れの幅 {lo:.2f}〜{hi:.2f}・見分けられる最小の変化 {d:.1%}（10 対 10）・記録だけ：同じ番号の種の比の中央 {st.median(q):.3f}')
print('# 記録：原油の残りの割合（1.000 ちょうどか nan なら足し込みを疑う）と、産出・需要・他国からの買い（産出が必要の 25% を越えた州の数はどの表にも無い＝読めない）')
FB, FN = {s: frac(B, s) for s in S}, {s: frac(N, s) for s in S}
OB, ON = {s: oil(B, s) for s in S}, {s: oil(N, s) for s in S}
for z in '清残':
    for y in (1890, 1913, 1949): print(f'残りの割合\t{y}\t原油\t{z}\t基線 {med([FB[s].get((y, z), float("nan")) for s in S])}\t線 {med([FN[s].get((y, z), float("nan")) for s in S])}')
    for y in (1890, 1913):
        for n in ('producedQty', 'demandQty', 'crossImportQty'): print(f'原油\t{y}\t{n}\t{z}\t基線 {med([OB[s][y, z, n] for s in S if OB[s]])}\t線 {med([ON[s][y, z, n] for s in S if ON[s]])}')
