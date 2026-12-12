#!/usr/bin/env python3
# (1833) c248bs 読み手：守る海の振れ。合流が M と S11 の生にそのまま掛ける（read の末）。
# 使い方: python -I -X utf8 read_bs.py --m <M の生> [--s11 <S11 の生>] [--base <基線の生（fm_s）>] [--seeds 1-10] [--s11seeds 11-20]
# 数え方（事前登録 measurements/m1833_20261213_prereg_bs.txt のとおり・記録＝門にしない）：
#  P1 nation_s の presenceFreezeBasinShare（新）と presenceOldRuleFreezeBasinShare（旧の式を同じ盤面に掛けた値）の年の最小÷最大の平均（1820〜25・1884〜89・種の中央値）
#  P2 presenceMaxBasin の年の最小÷最大の平均（凍る港の無い国の対照）
#  P3 fm_s needSeaFleetIndex の年の最小÷最大の平均（M だけ・基線と並べる）
#  計器の働き：presenceAllPortsFrozenFlag の四半期の数・basinHeldCount の和（座標の物理の凍結で数えた件数＝エンジンの分岐そのものではない）
#  末に P1〜P3 の当たり外れを 1 行ずつ出す（数え方は事前登録の文のまま・記録＝門にしない）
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
    acc = {}; skip = {}; held = {}; seen = 0; out = {}
    for s in range(seeds[0], seeds[1] + 1):
        p = os.path.join(raw, f'nation_s{s}.tsv')
        if not os.path.exists(p): continue
        seen += 1; ser = {}
        for ix, r in rows(p):
            if 'presenceMaxBasin' not in ix: print(f'{tag}: nation_s に新しい列が無い（{p}）'); return None
            n = r[ix['nation']]
            if n not in NAT: continue
            q = int(r[ix['quarter']])
            for c in cols:
                v = fl(r[ix[c]])
                if v is not None: ser.setdefault((n, c), {})[q] = v
            skip[n] = skip.get(n, 0) + (r[ix['presenceAllPortsFrozenFlag']] == '1')
            held[n] = held.get(n, 0) + int(r[ix['basinHeldCount']])
        for (n, c), sr in ser.items():
            for w in WIN: acc.setdefault((n, c, w), []).append(ratio(sr, w))
    print(f'## {tag}：nation_s の年の最小÷最大の平均（種の中央値・種 {seeds[0]}〜{seeds[1]}・読めた種 {seen}）')
    print('国\t窓\t凍る海盆の和 新\t同 旧の式\t最大の海盆\t全ての港が凍った四半期（全種の和）\t保った海盆（全種の和）')
    for n in NAT:
        for w in WIN:
            v = [med(acc.get((n, c, w), [])) for c in cols]
            out[(n, w)] = v
            if any(x is not None for x in v):
                print(f'{n}\t{w[0]}-{w[1]}\t' + '\t'.join(f3(x) for x in v) + f'\t{skip.get(n, 0)}\t{held.get(n, 0)}')
    return out, skip, held

def judge(tag, nb):
    # P1・P2 の当たり外れ（事前登録の文のまま）
    if nb is None: print(f'{tag} P1・P2：数えられない（新しい列が無い）'); return
    out, skip, held = nb
    ok = True; cells = []
    for n in ['ロシア', 'スウェーデン']:
        for w in WIN:
            v = out.get((n, w))
            if not v or v[0] is None or v[1] is None: cells.append(f'{n} {w[0]}: nan'); ok = False; continue
            d = v[0] - v[1]; ok &= d >= 0.1; cells.append(f'{n} {w[0]}: 新−旧 {d:+.3f}')
    print(f'{tag} P1（露・スウェーデンの新が旧より 0.1 以上高い）：' + ('当たり' if ok else '外れ') + '　' + '・'.join(cells))
    ok = True; cells = []
    for n in ['清', '日本', 'デンマーク']:
        z = skip.get(n, 0) == 0 and held.get(n, 0) == 0; ok &= z; cells.append(f'{n} 凍結 {skip.get(n, 0)}・保った {held.get(n, 0)}')
    for w in WIN:
        v = out.get(('イギリス', w)); r = v[2] if v else None
        ok &= r is not None and r >= 0.9; cells.append(f'英 {w[0]}: 最大の海盆 {f3(r)}')
    print(f'{tag} P2（凍らない国の列が 0・英の最大の海盆の振れが 0.9 以上）：' + ('当たり' if ok else '外れ') + '　' + '・'.join(cells))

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
    nm = nation_block(o['m'], o['seeds'], 'M') if o['m'] else None
    ns = nation_block(o['s11'], o['s11seeds'], 'S11（fm_s は名簿に無い＝新の値だけ）') if o['s11'] else None
    if o['m']:
        after = fm_block(o['m'], o['seeds']); before = fm_block(o['base'], o['seeds']) if o['base'] else {}
        print(f'## M：fm_s needSeaFleetIndex の年の最小÷最大の平均（種の中央値）　基線→M')
        for n in NAT:
            cells = [f'{w[0]}-{w[1]}: {f3(med(before.get((n, w), [])))}→{f3(med(after.get((n, w), [])))}' for w in WIN if (n, w) in after]
            if cells: print(f'{n}\t' + '\t'.join(cells))
    print('## 予言の当たり外れ（記録＝門にしない）')
    if o['m']: judge('M', nm)
    if o['s11']: judge('S11', ns)
    if o['m'] and o['base']:
        ok = True; cells = []
        for n, rule in [('ロシア', 'ge05'), ('プロイセン', 'up01'), ('イギリス', 'in005'), ('フランス', 'in005'), ('アメリカ', 'in005'), ('日本', 'in005'), ('清', 'in005')]:
            for w in WIN:
                b = med(before.get((n, w), [])); a = med(after.get((n, w), []))
                if a is None or (rule != 'ge05' and b is None): cells.append(f'{n} {w[0]}: nan'); ok = False; continue
                hit = a >= 0.5 if rule == 'ge05' else (a - b >= 0.1 if rule == 'up01' else abs(a - b) <= 0.05)
                ok &= hit; cells.append(f'{n} {w[0]}: {f3(b)}→{f3(a)}{"" if hit else "（外れ）"}')
        print('M P3（露 0.5 以上・普 +0.1 以上・英仏米日清 ±0.05 の内）：' + ('当たり' if ok else '外れ') + '　' + '・'.join(cells))
    elif o['s11']: print('S11 P3：fm_s が名簿に無い＝数えない')

if __name__ == '__main__':
    main()
