# (1774) c230lc：labor_s の検算の台本（ident.sh の --rewritten-tables labor_s@scripts/instruments/c230lc/labor_check.py）。
#   python labor_check.py <基準の labor_s<種>.tsv> <腕の labor_s<種>.tsv>      0＝宣言どおり・1＝宣言の外の違い・2＝読めない
# 宣言（事前登録 measurements/m1774_20261210_prereg_lc.txt の [4]）：
#   (a) 見出し・行の数が同じ。(b) plainWorkerCapPerMonth・plainDemandOverWorkerCap 以外の全ての列がバイトで同じ。
#   (c) 2 列が違う行は、腕と同じフォルダの lwk_s<種>.tsv に同じ四半期×国で militiaShare＞0 の行があるときだけ。
#       lwk_s が無い・その四半期×国の行が無い時は検証できない行として数を出す（0 でなければ記録に書く）。
#   (d) 違う行では 腕の plainWorkerCapPerMonth ≦ 基準（民兵を引くだけ＝小さくならない方向は無い）。
# 記録（判定に使わない）：違う行の数・検証できない行の数。標準ライブラリだけ。
import os, re, sys, math

TWO = ('plainWorkerCapPerMonth', 'plainDemandOverWorkerCap')

def read(p):
    with open(p, 'rb') as f:
        ls = f.read().split(b'\n')
    if ls and ls[-1] == b'':
        ls.pop()
    return [x.rstrip(b'\r').split(b'\t') for x in ls]

def num(b):
    s = b.decode('ascii', 'replace')
    try:
        return float(s)
    except ValueError:
        return math.nan

def main():
    if len(sys.argv) < 3:
        return 2
    try:
        a, b = read(sys.argv[1]), read(sys.argv[2])
    except OSError:
        return 2
    if not a or not b:
        return 2
    if a[0] != b[0] or len(a) != len(b):
        print('見出しか行の数が違う'); return 1
    h = [x.decode('utf-8') for x in a[0]]
    if any(t not in h for t in TWO):
        return 2
    ci = [h.index(t) for t in TWO]
    qi, ni = h.index('quarter'), h.index('nation')
    mil = None
    m = re.search(r'labor_s(\d+)\.tsv$', sys.argv[2].replace(chr(92), '/'))
    lp = os.path.join(os.path.dirname(sys.argv[2]), 'lwk_s%s.tsv' % m.group(1)) if m else None
    if lp and os.path.exists(lp):
        L = read(lp); lh = [x.decode('utf-8') for x in L[0]]
        mq, mn, mm = lh.index('quarter'), lh.index('nation'), lh.index('militiaShare')
        mil = {}
        for r in L[1:]:
            k = (r[mq], r[mn]); mil[k] = mil.get(k, False) or num(r[mm]) > 0
    diff = unver = 0
    for ra, rb in zip(a[1:], b[1:]):
        if len(ra) != len(rb):
            print('列の数が違う'); return 1
        if any(ra[i] != rb[i] for i in range(len(ra)) if i not in ci):
            print('2 列以外が違う', ra[qi], ra[ni]); return 1
        if any(ra[i] != rb[i] for i in ci):
            diff += 1
            if num(rb[ci[0]]) > num(ra[ci[0]]):
                print('能力が増えた', ra[qi], ra[ni]); return 1
            if mil is None or (rb[qi], rb[ni]) not in mil:
                unver += 1
            elif not mil[(rb[qi], rb[ni])]:
                print('民兵 0 の行が違う', ra[qi], ra[ni]); return 1
    print('違う行 %d・検証できない行 %d・全 %d 行' % (diff, unver, len(a) - 1))
    return 0

if __name__ == '__main__':
    sys.exit(main())
