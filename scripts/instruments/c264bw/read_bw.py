"""(1898) c264bw 出生の州の中の配りの記録の台本（読むだけ）。

呼び方:
  python -I -X utf8 read_bw.py <基線の生> [<腕の生>] [--seed0 1] [--n 10]
  - 生のフォルダの clsflow_s<種>.tsv（階級ごとの四半期の sizeK・birthsK・deathsFamineK）と
    pop_s<種>.tsv（scope=N の国の行の popK＝英の人口）を読む。
  - clsflow_s が無い生（ヌル腕 keep_1711/n1 など）は、P31 と CL だけを pop_s の階級の行（scope=C の popK）で数える
    （出生の率は pop_s の階級の行に無い＝R は出さない）。
  - 種は seed0 .. seed0+n-1（合流の M は 1・S11 は 11）。
  - 腕の生を省くと基線の数だけを出す（事前登録の旗 0 の確かめ）。

数える物（定義は事前登録 measurements/m1898_*_prereg_bw.txt と同じ）:
  R   = 資本家の出生の率 ÷ 資本家と兵士を除く全ての階級の出生の率（1825 年以降・人数あたり年‰）
        率＝Σ birthsK ÷ Σ(sizeK × 3 ÷ 12) × 1000（四半期の行）
  P31 = 種×国で、資本家の割合（資本家の sizeK ÷ その国の兵士を除く階級の sizeK の和）の山が 31% を超えた件数
  CL  = 崩れの件数＝前の四半期の割合が 20% 超で、1 四半期に 3 ポイント超減った（種×国×四半期）
  階級ごとの出生の率（1825 年以降）・飢えの死の率（全階級・1825 年以降）
  層ごとの人数（1850・1900・1950 の各年の最後の四半期の sizeK の全ての国の和）
  英の人口（pop_s の scope=N のイギリスの popK・1900・1950 の最後の四半期）
門（上書き 23 (c) ①・腕の側）:
  G1: R(腕) < 1.15
  G2: P31(腕) < 0.5 × P31(基線・同じ種)、かつ P31(基線) > 0
"""
import csv
import os
import sys

CAP = 3
SOLDIER = 5
CLASSES = {0: '貴族', 1: '農民', 2: '工場労働者', 3: '資本家', 4: '技師', 6: '聖職者', 7: '教師',
           8: '官僚', 9: '医者', 10: '商人', 11: '職人', 12: '使用人'}
YEARS = (1850, 1900, 1950)
FROM_YEAR = 1825


def rows(path):
    with open(path, encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t')
        h = next(rd)
        ix = {k: i for i, k in enumerate(h)}
        for row in rd:
            if len(row) == len(h):
                yield ix, row


def shares_of(share):
    """share: nation -> {quarter: (capK, allK)} から P31・CL・山の上位を数える。"""
    p31 = 0
    cl = 0
    peaks = []
    for nat, d in share.items():
        peak = 0.0
        prev = None
        for q in sorted(d):
            capk, allk = d[q]
            s = capk / allk if allk > 0 else 0.0
            peak = max(peak, s)
            if prev is not None and prev > 0.20 and s - prev < -0.03:
                cl += 1
            prev = s
        if peak > 0.31:
            p31 += 1
            peaks.append((peak, nat))
    return p31, cl, sorted(peaks, reverse=True)[:3]


def read_seed(raw, s):
    cls_path = os.path.join(raw, 'clsflow_s%d.tsv' % s)
    pop_path = os.path.join(raw, 'pop_s%d.tsv' % s)
    births, expo = {}, {}
    famine = expo_all = 0.0
    share = {}
    size_year = {}
    uk = {}
    has_cls = os.path.exists(cls_path)
    if has_cls:
        for ix, row in rows(cls_path):
            cid = int(row[ix['classId']])
            if cid == SOLDIER:
                continue
            q = int(row[ix['quarter']]); y = int(row[ix['year']]); nat = row[ix['nation']]
            sz = float(row[ix['sizeK']])
            d = share.setdefault(nat, {})
            a = d.get(q, (0.0, 0.0))
            d[q] = (a[0] + (sz if cid == CAP else 0.0), a[1] + sz)
            if y in YEARS:
                key = (y, cid)
                old = size_year.get(key)
                if old is None or q > old[0]:
                    size_year[key] = (q, sz)
                elif q == old[0]:
                    size_year[key] = (q, old[1] + sz)
            if y >= FROM_YEAR:
                py = sz * 3.0 / 12.0
                births[cid] = births.get(cid, 0.0) + float(row[ix['birthsK']])
                expo[cid] = expo.get(cid, 0.0) + py
                famine += float(row[ix['deathsFamineK']])
                expo_all += py
    if os.path.exists(pop_path):
        for ix, row in rows(pop_path):
            sc = row[ix['scope']]
            q = int(row[ix['quarter']]); y = int(row[ix['year']]); nat = row[ix['nation']]
            if sc == 'N':
                if nat == 'イギリス' and y in YEARS:
                    old = uk.get(y)
                    if old is None or q >= old[0]:
                        uk[y] = (q, float(row[ix['popK']]))
            elif sc == 'C' and not has_cls:
                cid = int(row[ix['classId']])
                if cid == SOLDIER:
                    continue
                sz = float(row[ix['popK']])
                d = share.setdefault(nat, {})
                a = d.get(q, (0.0, 0.0))
                d[q] = (a[0] + (sz if cid == CAP else 0.0), a[1] + sz)
    if not has_cls and not share:
        return None
    p31, cl, peaks = shares_of(share)
    return dict(births=births, expo=expo, famine=famine, expo_all=expo_all, p31=p31, cl=cl, has_cls=has_cls,
                size_year={k: v[1] for k, v in size_year.items()}, uk={k: v[1] for k, v in uk.items()}, peaks=peaks)


def summarize(raw, seeds):
    tot_b, tot_e = {}, {}
    fam = ea = 0.0
    p31 = cl = 0
    size_year = {}
    uk = {}
    per_seed = []
    all_cls = True
    for s in seeds:
        r = read_seed(raw, s)
        if r is None:
            print('  欠け: 種 %d（%s に clsflow_s も pop_s も無い）' % (s, raw))
            continue
        all_cls = all_cls and r['has_cls']
        for k, v in r['births'].items():
            tot_b[k] = tot_b.get(k, 0.0) + v
        for k, v in r['expo'].items():
            tot_e[k] = tot_e.get(k, 0.0) + v
        fam += r['famine']; ea += r['expo_all']
        p31 += r['p31']; cl += r['cl']
        for k, v in r['size_year'].items():
            size_year[k] = size_year.get(k, 0.0) + v
        for k, v in r['uk'].items():
            uk.setdefault(k, []).append(v)
        per_seed.append((s, r['p31'], r['cl'], r['peaks'][:1]))
    rate = {k: 1000.0 * tot_b[k] / tot_e[k] for k in tot_b if tot_e.get(k, 0) > 0}
    ob = sum(v for k, v in tot_b.items() if k != CAP)
    oe = sum(v for k, v in tot_e.items() if k != CAP)
    other = 1000.0 * ob / oe if oe > 0 else float('nan')
    R = rate.get(CAP, float('nan')) / other if other > 0 else float('nan')
    return dict(rate=rate, other=other, R=R, p31=p31, cl=cl, famine=1000.0 * fam / ea if ea > 0 else float('nan'),
                size_year=size_year, uk=uk, per_seed=per_seed, nseeds=len(per_seed), all_cls=all_cls)


def show(name, s):
    print('[%s] 種の数 %d%s' % (name, s['nseeds'], '' if s['all_cls'] else '（clsflow_s の無い種あり＝P31・CL は pop_s の階級の行で数えた・R は出さない）'))
    print('  R（資本家の出生の率÷ほかの率・1825 年以降）= %.4f（資本家 %.2f‰・ほか %.2f‰）'
          % (s['R'], s['rate'].get(CAP, float('nan')), s['other']))
    print('  P31（種×国で割合の山が 31%% 超）= %d' % s['p31'])
    print('  CL（割合 20%% 超から 1 四半期に 3 ポイント超の減り）= %d' % s['cl'])
    print('  飢えの死（全階級・1825 年以降）= %.3f‰/年' % s['famine'])
    print('  階級ごとの出生の率（‰/年）: ' + '・'.join('%s %.2f' % (CLASSES[k], v) for k, v in sorted(s['rate'].items())))
    for y in YEARS:
        cap = s['size_year'].get((y, CAP)); eng = s['size_year'].get((y, 4))
        if cap is not None:
            print('  %d 年: 資本家 %.0f 千人・技師 %s 千人' % (y, cap, '%.0f' % eng if eng is not None else '-'))
    for sd, p, c, pk in s['per_seed']:
        top = ('%s %.3f' % (pk[0][1], pk[0][0])) if pk else '-'
        print('    種 %d: P31 %d・CL %d・山の最大 %s' % (sd, p, c, top))


def parse(argv):
    pos, opts = [], {}
    i = 0
    while i < len(argv):
        a = argv[i]
        if a.startswith('--'):
            opts[a[2:]] = argv[i + 1]; i += 2
        else:
            pos.append(a); i += 1
    return pos, opts


def main(argv):
    pos, opts = parse(argv)
    if not pos:
        print(__doc__); return 2
    seed0 = int(opts.get('seed0', 1)); n = int(opts.get('n', 10))
    seeds = list(range(seed0, seed0 + n))
    base = summarize(pos[0], seeds)
    show('基線 ' + pos[0], base)
    if len(pos) < 2:
        print('門を基線（旗 0＝今の形）に当てた値: G1 R %.4f < 1.15 → %s・G2 P31 %d < 0.5×%d → %s'
              % (base['R'], '緑' if base['R'] < 1.15 else '赤', base['p31'], base['p31'],
                 '緑' if base['p31'] < 0.5 * base['p31'] else '赤'))
        return 0
    arm = summarize(pos[1], seeds)
    show('腕 ' + pos[1], arm)
    # 反証役の低（腕の前）：腕と基線で数えた種の数が違う時・clsflow_s の無い種がある時は、甘く通さず両門を赤（読めない）にする。
    readable = arm['nseeds'] == base['nseeds'] == len(seeds) and arm['all_cls'] and base['all_cls']
    if not readable:
        print('読めない: 種の数 腕 %d・基線 %d・指定 %d・clsflow_s 腕 %s・基線 %s → G1 と G2 は赤（読めない）'
              % (arm['nseeds'], base['nseeds'], len(seeds), arm['all_cls'], base['all_cls']))
    g1 = readable and arm['R'] < 1.15
    g2 = readable and base['p31'] > 0 and arm['p31'] < 0.5 * base['p31']
    print('門 G1（機構）: R(腕) %.4f < 1.15 → %s' % (arm['R'], '緑' if g1 else '赤（R が出ない腕も赤）'))
    print('門 G2（読める条件）: P31(腕) %d < 0.5×P31(基線) %.1f かつ 基線>0 → %s'
          % (arm['p31'], 0.5 * base['p31'], '緑' if g2 else '赤'))
    print('記録: CL 腕/基線 = %d/%d・飢えの死 腕/基線 = %.3f/%.3f‰'
          % (arm['cl'], base['cl'], arm['famine'], base['famine']))
    print('記録: 階級ごとの出生の率 腕÷基線: ' + '・'.join(
        '%s %.3f' % (CLASSES[k], arm['rate'][k] / base['rate'][k]) for k in sorted(base['rate'])
        if k in arm['rate'] and base['rate'][k] > 0))
    for y in YEARS:
        print('記録: %d 年の層ごとの人数 腕÷基線: ' % y + '・'.join(
            '%s %.3f' % (CLASSES[k], arm['size_year'][(y, k)] / base['size_year'][(y, k)])
            for k in sorted(CLASSES) if base['size_year'].get((y, k), 0) > 0 and (y, k) in arm['size_year']))
    for y in YEARS:
        b = base['uk'].get(y, []); a = arm['uk'].get(y, [])
        if b and a:
            print('記録: 英の人口 %d 腕÷基線（種の平均の比）= %.3f（差し戻しの FertileAbsoluteBlend は 0.73 倍）'
                  % (y, (sum(a) / len(a)) / (sum(b) / len(b))))
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
