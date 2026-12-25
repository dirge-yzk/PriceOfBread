# (2297) c358dep の世界の門の読み。使い方：python -I -X utf8 read_dep.py <基線の生> <線の生> [種の始め-終わり]
# 門：①原油の品位 1890・1913（清・残り・種の中央 0.9 以上）②石炭と鉄鉱石の 1913 年の品位（基線の種の中央−0.1 以上）③金と銀の世界の産出 1850・1900・1913（同じ種どうしの比の中央 0.7〜1.4）
# 品位＝minecap_s の gradeOutW を outputSum で重みづけ・産出＝mintreg_s の prodAg・prodAu（月率）×3 の年の和。財は名で引く（番号が 1 つ詰まるため）。
import sys, collections, statistics as st, os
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
