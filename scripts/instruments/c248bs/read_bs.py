#!/usr/bin/env python3
# (1833) c248bs 読み手：守る海の振れ。合流が M と S11 の生にそのまま掛ける（read の末）。
# 使い方: python -I -X utf8 read_bs.py --m <M の生> [--s11 <S11 の生>] [--base <基線の生（fm_s）>] [--seeds 1-10] [--s11seeds 11-20]
# 数え方（事前登録 measurements/m1833_20261213_prereg_bs.txt のとおり・記録＝門にしない）：
#  P1 nation_s の presenceFreezeBasinShare（新）と presenceOldRuleFreezeBasinShare（旧の式を同じ盤面に掛けた値）の年の最小÷最大の平均（1820〜25・1884〜89・種の中央値）
#  P2 presenceMaxBasin の年の最小÷最大の平均（凍る港の無い国の対照）
#  P3 fm_s needSeaFleetIndex の年の最小÷最大の平均（M だけ・基線と並べる）
#  計器の働き：presenceSyncSkippedFlag の四半期の数・basinHeldCount の和
import sys, os, math

NAT = ['ロシア', 'プロイセン', 'スウェーデン', 'デンマーク', 'イギリス', 'フランス', 'アメリカ', '日本', '清', 'オスマン']
WIN = [(1820, 1825), (1884, 1889)]

def args():
    o = {'m': None, 's11': None, 'base': None, 'seeds': (1, 10), 's11seeds': (11, 20)}
    a = sys.argv[1:]
    for i in range(0, len(a), 2):
        k = a[i].lstrip('-'); v = a[i + 1]
        o[k] = tuple(int(x) for x in v.split('-')) if 'seeds' in k else v
    return o

def rows(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for line in f:
            yield ix, line.rstrip('\n').split('\t')

def fl(x):
    try:
        v = float(x); return v if math.isfinite(v) else None
    except ValueError:
        return None

def ratio(series, win):
    byy = {}
    for q, v in series.items():
        y = 1783 + q // 4
        if win[0] <= y <= win[1]: byy.setdefault(y, []).append(v)
    rs = [min(v) / max(v) for v in byy.values() if len(v) == 4 and max(v) > 1e-12]
    return sum(rs) / len(rs) if rs else None

def med(xs):
    xs = sorted(x for x in xs if x is not None)
    return xs[len(xs) // 2] if xs else None

def f3(x): return 'nan' if x is None else f'{x:.3f}'

def nation_block(raw, seeds, tag):
    cols = ['presenceFreezeBasinShare', 'presenceOldRuleFreezeBasinShare', 'presenceMaxBasin']
    acc = {}; skip = {}; held = {}; seen = 0
    for s in range(seeds[0], seeds[1] + 1):
        p = os.path.join(raw, f'nation_s{s}.tsv')
        if not os.path.exists(p): continue
        seen += 1; ser = {}
        for ix, r in rows(p):
            if 'presenceMaxBasin' not in ix: print(f'{tag}: nation_s に新しい列が無い（{p}）'); return
            n = r[ix['nation']]
            if n not in NAT: continue
            q = int(r[ix['quarter']])
            for c in cols:
                v = fl(r[ix[c]])
                if v is not None: ser.setdefault((n, c), {})[q] = v
            skip[n] = skip.get(n, 0) + (r[ix['presenceSyncSkippedFlag']] == '1')
            held[n] = held.get(n, 0) + int(r[ix['basinHeldCount']])
        for (n, c), sr in ser.items():
            for w in WIN: acc.setdefault((n, c, w), []).append(ratio(sr, w))
    print(f'## {tag}：nation_s の年の最小÷最大の平均（種の中央値・種 {seeds[0]}〜{seeds[1]}・読めた種 {seen}）')
    print('国\t窓\t凍る海盆の和 新\t同 旧の式\t最大の海盆\t飛ばした四半期（全種の和）\t保った海盆（全種の和）')
    for n in NAT:
        for w in WIN:
            v = [med(acc.get((n, c, w), [])) for c in cols]
            if any(x is not None for x in v):
                print(f'{n}\t{w[0]}-{w[1]}\t' + '\t'.join(f3(x) for x in v) + f'\t{skip.get(n, 0)}\t{held.get(n, 0)}')

def fm_block(raw, seeds):
    acc = {}
    for s in range(seeds[0], seeds[1] + 1):
        p = os.path.join(raw, f'fm_s{s}.tsv')
        if not os.path.exists(p): continue
        ser = {}
        for ix, r in rows(p):
            n = r[ix['nation']]
            if n not in NAT: continue
            v = fl(r[ix['needSeaFleetIndex']])
            if v is not None: ser.setdefault(n, {})[int(r[ix['quarter']])] = v
        for n, sr in ser.items():
            for w in WIN: acc.setdefault((n, w), []).append(ratio(sr, w))
    return acc

def main():
    o = args()
    if o['m']: nation_block(o['m'], o['seeds'], 'M')
    if o['s11']: nation_block(o['s11'], o['s11seeds'], 'S11（fm_s は名簿に無い＝新の値だけ）')
    if o['m']:
        after = fm_block(o['m'], o['seeds']); before = fm_block(o['base'], o['seeds']) if o['base'] else {}
        print(f'## M：fm_s needSeaFleetIndex の年の最小÷最大の平均（種の中央値）　基線→M')
        for n in NAT:
            cells = [f'{w[0]}-{w[1]}: {f3(med(before.get((n, w), [])))}→{f3(med(after.get((n, w), [])))}' for w in WIN if (n, w) in after]
            if cells: print(f'{n}\t' + '\t'.join(cells))

if __name__ == '__main__':
    main()
