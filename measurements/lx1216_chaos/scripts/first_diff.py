#!/usr/bin/env python3
"""短い走り（全ての計器の表）で、2 つの腕の表が初めて違った時を表ごとに探す。
使い方：first_diff.py <腕 A のフォルダ ins> <腕 B のフォルダ ins> <種>
時の軸（月の通し番号 m）：助走の月 wm k → k、助走の四半期 w k → 3k+2、open → -1、warm → 60（助走 20 四半期の後）、
開いた後の月 qm k → 60+k、開いた後の四半期 q k（または quarter 列）→ 60+3k+2。
離散＝行の有る無しが違う、または整数・文字の列が違う。連続＝小数の値だけが違う（その時の相対の差の最大も出す）。"""
import csv, glob, math, os, re, sys

A, B, S = sys.argv[1], sys.argv[2], sys.argv[3]
csv.field_size_limit(10 ** 9)
WARMQ = 20


def tkey(row, hdr):
    if 'time' in hdr:
        t = row[hdr.index('time')]
        m = re.fullmatch(r'(wm|qm|w|q)(\d+)', t)
        if t == 'open':
            return -1
        if t == 'warm':
            return 3 * WARMQ
        if m:
            k = int(m.group(2))
            return {'wm': k, 'qm': 3 * WARMQ + k, 'w': 3 * k + 2, 'q': 3 * WARMQ + 3 * k + 2}[m.group(1)]
        return None
    for c in ('quarter', 'q'):
        if c in hdr:
            try:
                return 3 * WARMQ + 3 * int(row[hdr.index(c)]) + 2
            except ValueError:
                return None
    return None


def isint(s):
    return re.fullmatch(r'-?\d+', s) is not None


def isnum(s):
    try:
        float(s)
        return True
    except ValueError:
        return s in ('nan', 'inf', '-inf')


def load(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        hdr = next(r, None)
        if hdr is None:
            return None, {}
        by = {}
        for x in r:
            k = tkey(x, hdr)
            if k is None:
                continue
            by.setdefault(k, []).append(x)
        return hdr, by


def keypart(row, numcols):
    return tuple(v for i, v in enumerate(row) if i not in numcols)


res = []
for pa in sorted(glob.glob(os.path.join(A, f'*_s{S}.tsv'))):
    name = os.path.basename(pa)[:-len(f'_s{S}.tsv')]
    pb = os.path.join(B, os.path.basename(pa))
    if not os.path.exists(pb):
        res.append((name, '', '', '', 'B に無い', ''))
        continue
    ha, ba = load(pa)
    hb, bb = load(pb)
    if ha is None or ha != hb:
        continue
    # 小数の列：A のどこかで整数でない数が出る列
    numcols = set()
    for rows in ba.values():
        for x in rows:
            for i, v in enumerate(x):
                if i < len(ha) and isnum(v) and not isint(v):
                    numcols.add(i)
    timecols = {ha.index(c) for c in ('time', 'quarter', 'q', 'year') if c in ha}
    first = None; fc = None
    for t in sorted(set(ba) | set(bb)):
        ra, rb = ba.get(t, []), bb.get(t, [])
        if ra == rb:
            continue
        ka = sorted(keypart(x, numcols) for x in ra)
        kb = sorted(keypart(x, numcols) for x in rb)
        if ka != kb or len(ra) != len(rb):
            # 離散：どの列が違うか
            cols = set()
            if len(ra) == len(rb):
                for x, y in zip(sorted(ra, key=lambda r: keypart(r, numcols)), sorted(rb, key=lambda r: keypart(r, numcols))):
                    for i, (u, v) in enumerate(zip(x, y)):
                        if u != v and i not in numcols:
                            cols.add(ha[i])
            else:
                cols.add(f'行の数 {len(ra)}→{len(rb)}')
            first = (t, '離散', ','.join(sorted(cols))[:200], '')
            break
        # 連続：相対の差の最大
        mx = 0.0; mcol = ''
        for x, y in zip(sorted(ra, key=lambda r: keypart(r, numcols)), sorted(rb, key=lambda r: keypart(r, numcols))):
            for i in numcols:
                if i in timecols or i >= len(x):
                    continue
                try:
                    u, v = float(x[i]), float(y[i])
                except ValueError:
                    continue
                if u == v or math.isnan(u) or math.isnan(v):
                    continue
                d = abs(u - v) / max(abs(u), abs(v))
                if d > mx:
                    mx, mcol = d, ha[i]
        if fc is None:
            fc = (t, mcol, f'{mx:.2e}')
    if first or fc:
        res.append((name, fc[0] if fc else '', fc[1] if fc else '', fc[2] if fc else '', first[0] if first else '', first[2] if first else ''))
print('表\t連続の差が初めて出た月\t列\t相対の差\t離散の分かれが初めて出た月\t列')
res.sort(key=lambda r: (r[4] if isinstance(r[4], int) else 10 ** 9, r[1] if isinstance(r[1], int) else 10 ** 9))
for r in res:
    print('\t'.join(str(x) for x in r))
