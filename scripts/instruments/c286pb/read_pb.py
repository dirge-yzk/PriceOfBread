#!/usr/bin/env python3
"""(1990) c286pb の紙の台本（門の集計）。事前登録 measurements/m1990_20261217_prereg_pb.txt の §門 をそのまま数える。
使い方：read_pb.py --pair <基線の生> <腕の生> <種 例 1-10> [--pair ...] [--out <出力>]
  生は計器つきの表のフォルダ（region_s<種>.tsv・mintreg_s・nation_s）。--pair を 2 つ（M と S11）渡すと和で判定する。
  旗 0 の確かめ：腕に基線と同じフォルダを渡す（何もしない実装）＝狙いの門 A1 と A2 が落ちることを見る。
数えるもの（種ごと）：
  hol  人の居る州の産出 0 が 20 四半期以上（hollow_regions.py と同じ数え・--min 20 --pop 1）の件の数
  peruHol  そのうち州の名が ペルー の件の数
  peruX  ペルー州の採掘の産出（extractionOutputRefValuePerMonth）の 1799〜1803 年の平均
  peruAg ペルー州の造幣の表の prodAg の 1799〜1803 年の平均
  sec   ペルー王国（分離の国）が 1783〜1810 年の nation の表に出るか（1／0）
  pl    スペインの priceLevel の 1795〜1803 年の平均
  auag  マドリードの priceAu÷priceAg の 1795〜1803 年の平均
門（両側・数は事前登録で固定）：
  S1 空洞の件（全ての pair の和）が基線の和を超えない（止める線・計画の指示）
  S2 スペインの物価と金銀の比の、種ごとの腕÷基線が 0.1〜10（桁の線＝発散）
  A1 ペルー州の空洞の件（全ての pair の和）が基線の和より少ない（狙い）
  A2 種 13（S11）のペルー州の採掘の産出 1799〜1803 年の平均が正（狙い・種 13 が pair に無ければ判定しない）
  R  物価と金銀の比が基線の種の幅（最小〜最大）の中か＝記録（作者 2026-11-16 ① に従い門にしない）"""
import csv, statistics, sys

csv.field_size_limit(10 ** 9)


def num(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return float('nan')


def seeds(spec):
    a, _, b = spec.partition('-')
    return list(range(int(a), int(b or a) + 1))


def rows(path, need=None):
    """TSV を見出しの名で読む（速さのため csv.DictReader を使わない・need があればその字を含む行だけ）。"""
    with open(path, encoding='utf-8', newline='') as f:
        head = f.readline().rstrip('\r\n').split('\t')
        ix = {k: i for i, k in enumerate(head)}
        for line in f:
            if need is not None and not any(n in line for n in need):
                continue
            c = line.rstrip('\r\n').split('\t')
            yield lambda k, c=c: c[ix[k]]


def hollow(path):
    by = {}
    for r in rows(path):
        q = int(r('quarter'))
        out = num(r('factoryOutputRefValuePerMonth')) + num(r('extractionOutputRefValuePerMonth'))
        by.setdefault(r('region'), {})[q] = (out, num(r('populationK')), int(r('year')), num(r('extractionOutputRefValuePerMonth')))
    n = peru = 0
    for reg, qs in by.items():
        run = 0
        last = None
        for q in sorted(qs) + [None]:
            v = qs.get(q) if q is not None else None
            h = v is not None and v[1] >= 1.0 and v[0] == 0
            if h and (run == 0 or q == last + 1):
                run += 1; last = q; continue
            if run >= 20:
                n += 1; peru += reg == 'ペルー'
            run = 1 if h else 0
            last = q
    px = [v[3] for q, v in by.get('ペルー', {}).items() if 1799 <= v[2] <= 1803]
    return n, peru, (statistics.fmean(px) if px else float('nan'))


_cache = {}


def seed_row(d, s):
    key = (d, s)
    if key in _cache:
        return _cache[key]
    hol, ph, px = hollow(f'{d}/region_s{s}.tsv')
    ag, au_ag = [], []
    for r in rows(f'{d}/mintreg_s{s}.tsv', need=('\tペルー\t', '\tマドリード\t')):
        y = int(r('year'))
        if r('region') == 'ペルー' and 1799 <= y <= 1803:
            ag.append(num(r('prodAg')))
        if r('region') == 'マドリード' and 1795 <= y <= 1803:
            pa, pu = num(r('priceAg')), num(r('priceAu'))
            if pa > 0:
                au_ag.append(pu / pa)
    pl, sec = [], 0
    for r in rows(f'{d}/nation_s{s}.tsv', need=('\tスペイン\t', '\tペルー王国\t')):
        y = int(r('year'))
        if r('nation') == 'ペルー王国' and y <= 1810:
            sec = 1
        if r('nation') == 'スペイン' and 1795 <= y <= 1803:
            pl.append(num(r('priceLevel')))
    m = lambda xs: statistics.fmean(xs) if xs else float('nan')
    _cache[key] = dict(hol=hol, peruHol=ph, peruX=px, peruAg=m(ag), sec=sec, pl=m(pl), auag=m(au_ag))
    return _cache[key]


args = sys.argv[1:]
pairs, out = [], None
i = 0
while i < len(args):
    if args[i] == '--pair':
        pairs.append((args[i + 1], args[i + 2], seeds(args[i + 3]))); i += 4; continue
    if args[i] == '--out':
        out = args[i + 1]; i += 2; continue
    raise SystemExit(f'知らない引数 {args[i]}')
lines = []
P = lambda s: lines.append(s)
keys = ['hol', 'peruHol', 'peruX', 'peruAg', 'sec', 'pl', 'auag']
P('側\t種\t' + '\t'.join(keys))
tot = {'b': {'hol': 0, 'peruHol': 0}, 'a': {'hol': 0, 'peruHol': 0}}
s2_bad, rec, a2 = [], [], None
for bdir, adir, ss in pairs:
    bs = {s: seed_row(bdir, s) for s in ss}
    as_ = {s: seed_row(adir, s) for s in ss}
    for s in ss:
        for side, row in (('基線', bs[s]), ('腕', as_[s])):
            P(f'{side}\t{s}\t' + '\t'.join(f'{row[k]:.6g}' for k in keys))
        for k in ('hol', 'peruHol'):
            tot['b'][k] += bs[s][k]; tot['a'][k] += as_[s][k]
        for k in ('pl', 'auag'):
            r = as_[s][k] / bs[s][k] if bs[s][k] > 0 else float('nan')
            if not (0.1 <= r <= 10):
                s2_bad.append(f'種{s} {k} 腕÷基線={r:.4g}')
        if s == 13:
            a2 = as_[s]['peruX']
    for k in ('pl', 'auag'):
        lo, hi = min(bs[s][k] for s in ss), max(bs[s][k] for s in ss)
        med = statistics.median(as_[s][k] for s in ss)
        rec.append(f'{k} 種{ss[0]}〜{ss[-1]}：基線の幅 {lo:.4g}〜{hi:.4g}・腕の中央 {med:.4g}・{"中" if lo <= med <= hi else "外"}')
P('')
P(f'S1 空洞の件の和：基線 {tot["b"]["hol"]}・腕 {tot["a"]["hol"]} → {"緑" if tot["a"]["hol"] <= tot["b"]["hol"] else "赤"}')
P(f'S2 物価と金銀の比の桁（0.1〜10）：' + ('緑' if not s2_bad else '赤 ' + '・'.join(s2_bad)))
P(f'A1 ペルー州の空洞の件の和：基線 {tot["b"]["peruHol"]}・腕 {tot["a"]["peruHol"]} → {"緑" if tot["a"]["peruHol"] < tot["b"]["peruHol"] else "赤"}')
P('A2 種 13 のペルー州の採掘 1799〜1803 年：' + ('判定しない（種 13 が無い）' if a2 is None else f'{a2:.6g} → {"緑" if a2 > 0 else "赤"}'))
for x in rec:
    P('R（記録）' + x)
txt = '\n'.join(lines) + '\n'
sys.stdout.write(txt)
if out:
    open(out, 'wb').write(txt.encode('utf-8'))
