"""(2198) c338md 門 1 と記録の読み手。
使い方：python -I -X utf8 read_md.py gate|rec <計器の生のフォルダ> [種の番号,…]
gate＝門 1（狙いの量）：人口 20 千人以上の行で v＝opportunityIndex÷(wageFactor×landFactor×housingFactor) が、州ごとに全ての四半期で同じ値か。
      比べる相手＝その州の v の中央の行。相対 1e-6 を超えて外れた行を数える。0 行で合格・1 行でもあれば不合格（終了コード 1）。
      生に列 pushFactor が在れば（着手前の木の生）、押しも割った時の外れも出す＝物差しの確かめ（0 になるはず）。
rec ＝記録する世界の数（種ごと）。不満の項 D：新しい生は regionDiscontentShare・旧の生は 1−pushFactor（犯罪の項を含む＝平均 0.005 以下だけ大きい）。
計器の列だけから作る（エンジンの関数を呼ばない）。"""
import sys, os, re
mode, d = sys.argv[1], sys.argv[2]
def rows(t, s):
    p = os.path.join(d, f'{t}_s{s}.tsv')
    if not os.path.exists(p): return None
    def g():
        with open(p, encoding='utf-8') as f:
            h = f.readline().rstrip('\r\n').split('\t')
            yield h
            for l in f: yield l.rstrip('\r\n').split('\t')
    return g()
seeds = sorted(int(m[1]) for m in (re.fullmatch(r'region_s(\d+)\.tsv', f) for f in os.listdir(d)) if m)
if len(sys.argv) > 3: seeds = [s for s in seeds if s in {int(x) for x in sys.argv[3].split(',')}]
if not seeds: print('region の生が無い'); sys.exit(2)

def off(by):
    n = 0; worst = 0.0; w = None
    for reg, v in by.items():
        ref = sorted(x for x, _ in v)[len(v) // 2]
        for x, q in v:
            e = abs(x / ref - 1)
            if not e <= 1e-6: n += 1
            if not e <= worst: worst = e; w = (reg, q)
    return n, worst, w

if mode == 'gate':
    bad = total = 0
    print('種\t行\t州\t外れの行（押しを割らない）\t最大の相対の外れ\tその州と四半期\t外れの行（押しも割る・旧の生だけ）\t最大の相対の外れ')
    for s in seeds:
        g = rows('region', s); h = {c: i for i, c in enumerate(next(g))}
        io, iw, il, ih, ip, ir, iq = (h[c] for c in ('opportunityIndex', 'wageFactor', 'landFactor', 'housingFactor', 'populationK', 'region', 'quarter'))
        ipu = h.get('pushFactor')
        A, B, n = {}, {}, 0
        for r in g:
            if not float(r[ip]) >= 20: continue
            n += 1; v = float(r[io]) / (float(r[iw]) * float(r[il]) * float(r[ih]))
            A.setdefault(r[ir], []).append((v, r[iq]))
            if ipu is not None: B.setdefault(r[ir], []).append((v / float(r[ipu]), r[iq]))
        a = off(A); b = off(B) if ipu is not None else None
        bad += a[0]; total += n
        print(f'{s}\t{n}\t{len(A)}\t{a[0]}\t{a[1]:.3g}\t{a[2]}\t{b[0] if b else "-"}\t{f"{b[1]:.3g}" if b else "-"}', flush=True)
    ok = total > 0 and bad == 0
    print(f'門 1：外れ {bad}／{total} 行 → {"合格" if ok else "不合格"}')
    sys.exit(0 if ok else 1)

print('種\t内戦\t分離の印\t勢力の蜂起\t国内の移住(百万人)\t国外の移住(百万人)\t飢え死に(百万人)\t空の州の最大\t州の闘争度の平均\tD上位1割の州の正味の流出(四半期%)\tD>0.05の州の正味の流出(四半期%)\t食の充足0.9未満の州の流出(四半期%)\tDの人口平均')
for s in seeds:
    o = [str(s)]
    g = rows('wars', s); h = next(g); i = h.index('civilWarFlag'); o.append(str(sum(r[i] == '1' for r in g)))
    g = rows('secession', s)
    if g is None: seci = milm = None
    else:
        h = next(g); i = h.index('goFlag'); im = h.index('militancyMeanIndex'); ip = h.index('popK'); seci = 0; a = b = 0.0
        for r in g:
            seci += r[i] == '1'; p = float(r[ip]); m = float(r[im])
            if p > 0 and m == m: a += p * m; b += p
        milm = a / b if b else float('nan')
    o.append('-' if seci is None else str(seci))
    g = rows('dcont', s); h = next(g); i = h.index('factionRevoltsCum'); k = h.index('nation'); last = {}
    for r in g: last[r[k]] = float(r[i])
    o.append(f'{sum(last.values()):.0f}')
    g = rows('popyear', s); h = next(g); ix = [h.index(c) for c in ('domesticMoveOutK', 'crossBorderOutK', 'deathsFamineK', 'emptyRegions')]; t = [0.0] * 3; em = 0; yr = {}
    for r in g:
        for j in range(3): t[j] += float(r[ix[j]])
        yr[r[0]] = yr.get(r[0], 0) + float(r[ix[3]])
    o += [f'{t[0] / 1e3:.1f}', f'{t[1] / 1e3:.3f}', f'{t[2] / 1e3:.1f}', f'{max(yr.values()):.0f}', '-' if milm is None else f'{milm:.4f}']
    g = rows('region', s); h = {c: i for i, c in enumerate(next(g))}
    ip, mo, mi, xo, xi, fo = (h[c] for c in ('populationK', 'migrationOutKPerQuarter', 'migrationInKPerQuarter', 'crossBorderOutKPerQuarter', 'crossBorderInKPerQuarter', 'foodFillShare'))
    idc = h.get('regionDiscontentShare'); ipu = h.get('pushFactor'); L = []; f0 = f1 = 0.0
    for r in g:
        p = float(r[ip])
        if not p >= 1: continue
        D = float(r[idc]) if idc is not None else 1 - float(r[ipu])
        out = float(r[mo]) + float(r[xo]); L.append((D, p, out - float(r[mi]) - float(r[xi])))
        if float(r[fo]) < 0.9: f0 += out; f1 += p
    L.sort(key=lambda z: -z[0]); top = L[:len(L) // 10]; hi = [z for z in L if z[0] > 0.05]
    pc = lambda q: f'{100 * sum(z[2] for z in q) / max(1e-9, sum(z[1] for z in q)):.4f}'
    o += [pc(top), pc(hi), f'{100 * f0 / max(1e-9, f1):.4f}', f'{sum(z[0] * z[1] for z in L) / sum(z[1] for z in L):.4f}']
    print('\t'.join(o), flush=True)
