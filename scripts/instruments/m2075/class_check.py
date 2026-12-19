# (2075) 合流（波306）：class_s の検算の台本（ident.sh の --rewritten-tables class_s@scripts/instruments/m2075/class_check.py）。
#   python class_check.py <基準の class_s<種>.tsv> <腕の class_s<種>.tsv>      0＝宣言どおり・1＝宣言の外の違い・2＝読めない
# なぜ：c306sc (2072) は不在地主の産地の再点火の請求を階級の支出の積算器 ClsPaid に足す。ClsPaid を読む口は spend_s（Instruments.cs:555）の他に
#   class_s の paidPerMonth（Instruments.cs:2456）がある＝sc の反証役 v の高（宣言が spend_s だけ）。合流の予言 measurements/m2075_20261219/prediction.txt [3] で腕 Z の前に宣言した。
# 宣言：
#   (a) 見出し・行の数が同じ。
#   (b) 違ってよいのは paidPerMonth の 1 列だけ（他の列はバイトで同じ）。
#   (c) 違う行は腕が基準より大きい（差＞0）。同じ（time・nation）で違う行は 1 本まで（請求を受ける階級は首都の投資家の階級 1 つ）。
#   (d) 腕の生と同じフォルダに absrent_s<種>.tsv があれば、差はその四半期（time＝q<quarter>）の billAbs の全ての行の和以下（相対 1e-6）。
#       absrent_s が無い時は (d) を飛ばしたと書く。
# 標準ライブラリだけ。
import os
import re
import sys


def read(p):
    with open(p, 'rb') as f:
        ls = f.read().split(b'\n')
    if ls and ls[-1] == b'':
        ls.pop()
    return [x.rstrip(b'\r').split(b'\t') for x in ls]


def bills(armp):
    m = re.search(r'class_s(\d+)\.tsv$', armp.replace('\\', '/'))
    if not m:
        return None
    p = os.path.join(os.path.dirname(armp), 'absrent_s%s.tsv' % m.group(1))
    if not os.path.exists(p):
        return None
    R = read(p)
    h = [x.decode('utf-8') for x in R[0]]
    iq, ib = h.index('quarter'), h.index('billAbs')
    s = {}
    for r in R[1:]:
        k = b'q' + r[iq]
        s[k] = s.get(k, 0.0) + float(r[ib])
    return s


def main(a, b):
    try:
        A, B = read(a), read(b)
    except OSError as e:
        print('読めない', e)
        return 2
    if not A or not B:
        print('空')
        return 2
    if A[0] != B[0] or len(A) != len(B):
        print('見出しか行数が違う', len(A), len(B))
        return 1
    h = [x.decode('utf-8') for x in A[0]]
    try:
        iT, iN, iP = h.index('time'), h.index('nation'), h.index('paidPerMonth')
    except ValueError:
        print('列が無い')
        return 2
    bs = bills(b)
    seen = set()
    changed = 0
    for i in range(1, len(A)):
        ra, rb = A[i], B[i]
        if len(ra) != len(rb):
            print('列数', i)
            return 1
        if ra == rb:
            continue
        for j in range(len(ra)):
            if j != iP and ra[j] != rb[j]:
                print('paidPerMonth 以外の列が違う', i, h[j])
                return 1
        try:
            d = float(rb[iP]) - float(ra[iP])
        except ValueError:
            print('数でない', i)
            return 1
        if not d > 0:
            print('差が正でない', i, d)
            return 1
        k = (rb[iT], rb[iN])
        if k in seen:
            print('同じ time・nation で 2 本目の違う行', i)
            return 1
        seen.add(k)
        if bs is not None:
            up = bs.get(rb[iT], 0.0)
            if d > up * (1 + 1e-6) + 1e-9 * abs(float(ra[iP])):
                print('差がその四半期の billAbs の和を超える', i, d, up)
                return 1
        changed += 1
    print('宣言どおり paidPerMonth の違い', changed, '(d) 飛ばした' if bs is None else '(d) 確かめた')
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1], sys.argv[2]))
