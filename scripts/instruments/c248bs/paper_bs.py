#!/usr/bin/env python3
# (1833) c248bs 紙の台本：守る海の振れ（海盆の居場所）。基線の生で、港の半分の居場所を旧の式と新の式（凍った港しか無い海盆を保つ・全て凍れば飛ばす）で
# 同じ盤面に掛けて、凍る海盆の居場所の年の最小÷最大を数える。合わせて fm_s の needSeaFleetIndex（相手の艦の項）の年の最小÷最大を数える。
# 使い方: python -I -X utf8 paper_bs.py <基線の生> [<腕の生> ...] [--seeds 1-10] [--repo <リポジトリの根>]
# 近似（紙の台本だけ）：
#  - 港の取扱高は port_s（四半期の末＝3 か月目の清算の後）を使う。エンジンの同期（外交の歩）は 2 か月目の清算の後に読むので、凍った港は 0 と置く。
#  - 凍ったかは Climate.PortFrozen と同じ式を places.json の座標に掛ける（同期の時点の四半期＝行の quarter % 4）。
#  - 港の海盆は sea_nodes.json の最も近い節（陸を跨ぐかの確かめは省く）。
#  - 植民地の半分は数えない（港の半分だけ）。port_s は主要 9 国だけ＝スウェーデンとデンマークはこの台本では測れない。
import sys, os, json, math, glob

def frozen_quarters(lat, lon):
    if lat >= 63 and 36 <= lon <= 70: return 2
    if 59 <= lat <= 66 and lon >= 12.5 and lon <= 31: return 2
    if 54 <= lat <= 66 and lon >= 12.5 and lon <= 31: return 1
    if lat >= 42 and 128 <= lon <= 165: return 1
    if lat >= 45 and -75 <= lon <= -60: return 1
    return 0

def port_frozen(lat, lon, qoy):
    n = frozen_quarters(lat, lon)
    return qoy in (0, 3) if n >= 2 else (n == 1 and qoy == 0)

def km(a, b, c, d):
    p = math.pi / 180
    x = math.sin((c - a) * p / 2) ** 2 + math.cos(a * p) * math.cos(c * p) * math.sin((d - b) * p / 2) ** 2
    return 2 * 6371 * math.asin(math.sqrt(min(1.0, x)))

def args():
    raws, seeds, repo = [], list(range(1, 11)), os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..')
    a = sys.argv[1:]; i = 0
    while i < len(a):
        if a[i] == '--seeds': lo, hi = a[i + 1].split('-'); seeds = list(range(int(lo), int(hi) + 1)); i += 2
        elif a[i] == '--repo': repo = a[i + 1]; i += 2
        else: raws.append(a[i]); i += 1
    return raws, seeds, repo

def load_geo(repo):
    sc = os.path.join(repo, 'PriceOfBread.SimCore')
    places = {x['name']: (x['lat'], x['lon']) for x in json.load(open(os.path.join(sc, 'places.json'), encoding='utf-8-sig'))}
    nodes = json.load(open(os.path.join(sc, 'sea_nodes.json'), encoding='utf-8-sig'))
    nodes = [(x.get('Lat', x.get('lat')), x.get('Lon', x.get('lon')), x.get('Basin', x.get('basin', 'Atlantic'))) for x in nodes]
    basin = {}
    def basin_of(name):
        if name not in basin:
            la, lo = places.get(name, (0, 0))
            basin[name] = min(nodes, key=lambda n: km(la, lo, n[0], n[1]))[2] if (la or lo) else None
        return basin[name]
    return places, basin_of

def read_tsv(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for line in f:
            yield ix, line.rstrip('\n').split('\t')

WIN = [(1820, 1825), (1884, 1889)]
NAT = ['ロシア', 'プロイセン', 'スウェーデン', 'デンマーク', 'イギリス', 'フランス', 'オーストリア', 'オスマン', 'アメリカ', '日本', '清']

def ratio_mean(series, win):
    # series: {q: value} → 年の min/max の平均（年＝1783 + q//4・4 四半期そろった年だけ）
    byy = {}
    for q, v in series.items():
        y = 1783 + q // 4
        if win[0] <= y <= win[1]: byy.setdefault(y, []).append(v)
    rs = []
    for y, vs in byy.items():
        if len(vs) == 4 and max(vs) > 1e-12: rs.append(min(vs) / max(vs))
    return (sum(rs) / len(rs), len(rs)) if rs else (float('nan'), 0)

def fm_block(raw, seeds):
    out = {}
    for s in seeds:
        p = os.path.join(raw, f'fm_s{s}.tsv')
        if not os.path.exists(p): continue
        ser = {}
        for ix, r in read_tsv(p):
            n = r[ix['nation']]
            if n not in NAT: continue
            try: v = float(r[ix['needSeaFleetIndex']])
            except ValueError: continue
            if math.isfinite(v): ser.setdefault(n, {})[int(r[ix['quarter']])] = v
        for n, sr in ser.items():
            for w in WIN:
                m, k = ratio_mean(sr, w)
                if k: out.setdefault((n, w), []).append(m)
    return out

def paper_block(raw, seeds, places, basin_of):
    res = {}; cnt = {}
    for s in seeds:
        p = os.path.join(raw, f'port_s{s}.tsv')
        if not os.path.exists(p): continue
        rows = {}
        for ix, r in read_tsv(p):
            rows.setdefault((r[ix['nation']], int(r[ix['quarter']])), []).append((r[ix['region']], float(r[ix['portThroughput']])))
        nations = sorted({k[0] for k in rows})
        for n in nations:
            prev = None; oldS = {}; newS = {}; skip = held = qs = 0
            qlist = sorted(q for (nn, q) in rows if nn == n)
            freezeB = set()
            for q in qlist:
                for reg, _ in rows[(n, q)]:
                    la, lo = places.get(reg, (0, 0))
                    if frozen_quarters(la, lo) > 0: freezeB.add(basin_of(reg))
            for q in qlist:
                qoy = q % 4
                tp = {}; fz = {}; allF = True; tps = 0.0
                for reg, v in rows[(n, q)]:
                    la, lo = places.get(reg, (0, 0)); b = basin_of(reg)
                    f = bool(la or lo) and port_frozen(la, lo, qoy)
                    v = 0.0 if f else v
                    tp[b] = tp.get(b, 0.0) + v; tps += v
                    fz.setdefault(b, []).append(f); allF = allF and f
                if tps > 1e-9: old = {b: tp[b] / tps for b in tp}
                else: old = {b: len(fz[b]) / sum(len(x) for x in fz.values()) for b in fz}
                new = dict(old)
                if prev is not None and sum(prev.values()) > 1e-9:
                    if allF and tps <= 1e-9: new = dict(prev); skip += 1
                    else:
                        H = [b for b in fz if all(fz[b])]
                        if H:
                            held += len(H)
                            hs = sum(prev.get(b, 0.0) for b in H)
                            S = sum(v for b, v in old.items() if b not in H)
                            new = {b: prev.get(b, 0.0) for b in H}
                            for b, v in old.items():
                                if b not in H: new[b] = (1 - hs) * v / S if S > 1e-9 else v
                prev = new; qs += 1
                oldS[q] = sum(old.get(b, 0.0) for b in freezeB); newS[q] = sum(new.get(b, 0.0) for b in freezeB)
            c = cnt.setdefault(n, [0, 0, 0]); c[0] += skip; c[1] += held; c[2] += qs
            for w in WIN:
                for tag, sr in (('old', oldS), ('new', newS)):
                    if not freezeB: continue
                    m, k = ratio_mean(sr, w)
                    if k: res.setdefault((n, w, tag), []).append(m)
    return res, cnt

def med(xs):
    xs = sorted(x for x in xs if x == x)
    return xs[len(xs) // 2] if xs else float('nan')

def main():
    raws, seeds, repo = args()
    places, basin_of = load_geo(repo)
    for raw in raws:
        print(f'# 生 {raw}（種 {seeds[0]}〜{seeds[-1]}）')
        fm = fm_block(raw, seeds)
        print('## fm_s needSeaFleetIndex の年の最小÷最大の平均（種の中央値・種の数）')
        for n in NAT:
            cells = [f'{w[0]}-{w[1]}: {med(fm[(n, w)]):.3f}（{len(fm[(n, w)])}）' for w in WIN if (n, w) in fm]
            if cells: print(f'{n}\t' + '\t'.join(cells))
        res, cnt = paper_block(raw, seeds, places, basin_of)
        print('## 紙：港の半分の〈凍る港のある海盆の居場所の和〉の年の最小÷最大の平均（旧の式／新の式・種の中央値）と、飛ばした四半期・保った海盆の数（全ての種の和）')
        for n in NAT:
            cells = []
            for w in WIN:
                o, nw = res.get((n, w, 'old')), res.get((n, w, 'new'))
                if o: cells.append(f'{w[0]}-{w[1]}: 旧 {med(o):.3f} 新 {med(nw):.3f}')
            if n in cnt: print(f'{n}\t' + '\t'.join(cells) + f'\t飛ばした {cnt[n][0]}・保った海盆 {cnt[n][1]}・四半期 {cnt[n][2]}')
        print()

if __name__ == '__main__':
    main()
