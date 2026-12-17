# (1917) c269mt の前読み（シミュ不要）：基線の nationgood の最初の年で、畜産と漁獲の産出と需要・そのうち肉と干物の分を読み、
# 案ロ（肉←畜産 0.6→2.2・干物←漁獲 0.7→2.2）で増える原料の需要が産出の 2 倍を超える国を数える。パンの上乗せの根も読む（線 F の材料）。
# 使い方: python -I -X utf8 preread.py <基線の ins のフォルダ> [種の起点=1] [種の数=10]
import csv, os, sys

def rows(path):
    with open(path, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        head = next(r)
        ix = {h: i for i, h in enumerate(head)}
        for row in r:
            yield ix, row

def fnum(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except ValueError:
        return 0.0

def main():
    d = sys.argv[1]
    s0 = int(sys.argv[2]) if len(sys.argv) > 2 else 1
    ns = int(sys.argv[3]) if len(sys.argv) > 3 else 10
    dL, dF = 2.2 - 0.6, 2.2 - 0.7
    tot_n = over_L = over_F = 0
    share_L = []; share_F = []
    bread = []
    for s in range(s0, s0 + ns):
        p = os.path.join(d, f'nationgood_s{s}.tsv')
        t = {}
        y0 = None
        for ix, row in rows(p):
            y = int(row[ix['year']])
            if y0 is None: y0 = y
            if y not in (y0, 1900): continue
            t[(y, row[ix['nation']], row[ix['good']])] = (fnum(row[ix['producedQty']]), fnum(row[ix['demandQty']]), fnum(row[ix['priceMeanGold']]), fnum(row[ix['shortageQty']]))
        nations = sorted({k[1] for k in t if k[0] == y0})
        for n in nations:
            g = lambda name: t.get((y0, n, name), (0.0, 0.0, 0.0, 0.0))
            L, F, M, DF = g('畜産'), g('漁獲'), g('肉'), g('干物')
            if L[0] <= 0 and F[0] <= 0: continue
            tot_n += 1
            addL = M[1] * dL; addF = DF[1] * dF
            rL = addL / L[0] if L[0] > 0 else (float('inf') if addL > 0 else 0.0)
            rF = addF / F[0] if F[0] > 0 else (float('inf') if addF > 0 else 0.0)
            if rL > 2: over_L += 1
            if rF > 2: over_F += 1
            if L[1] > 0: share_L.append(M[1] * 0.6 / L[1])
            if F[1] > 0: share_F.append(DF[1] * 0.7 / F[1])
        for y in (y0, 1900):
            for n in ('イギリス', 'フランス', 'ロシア', '清'):
                keys = [k for k in t if k[0] == y and (k[1] == n or k[1].endswith(n)) and k[2] == 'パン']
                if not keys: continue
                nm = keys[0][1]
                b = t[(y, nm, 'パン')]; fl = t.get((y, nm, '小麦粉'), (0, 0, 0, 0))
                if fl[2] > 0 and b[2] > 0:
                    bread.append((s, y, n, b[2], fl[2], b[2] / (fl[2] + 0.201), b[2] / fl[2], b[0], b[1], b[3]))
    med = lambda a: sorted(a)[len(a) // 2] if a else float('nan')
    print(f'# 前読み：{d} 種 {s0}〜{s0+ns-1}・最初の年の国×種 {tot_n}')
    print(f'畜産：増える需要（肉の需要×1.6）÷産出 ＞2 の国×種\t{over_L}\t/ {tot_n}')
    print(f'漁獲：増える需要（干物の需要×1.5）÷産出 ＞2 の国×種\t{over_F}\t/ {tot_n}')
    print(f'畜産の需要のうち肉の分（中央）\t{med(share_L):.3f}\t（n={len(share_L)}）')
    print(f'漁獲の需要のうち干物の分（中央）\t{med(share_F):.3f}\t（n={len(share_F)}）')
    print('# パンの上乗せ（線 F の材料）：種\t年\t国\tパンの値\t小麦粉の値\tパン÷(小麦粉＋0.201)\tパン÷小麦粉\tパンの産出\tパンの需要\tパンの不足')
    for b in bread:
        print('\t'.join(str(x) if not isinstance(x, float) else f'{x:.4g}' for x in b))
    for y in sorted({b[1] for b in bread}):
        for n in ('イギリス', 'フランス', 'ロシア', '清'):
            v = [b[5] for b in bread if b[1] == y and b[2] == n]
            if v: print(f'中央\t{y}\t{n}\tパン÷(小麦粉＋0.201)\t{med(v):.3f}\t（種 {len(v)}）')

if __name__ == '__main__':
    main()
