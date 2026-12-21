# (2072) c306sc：spend_s の検算の台本（ident.sh の --rewritten-tables spend_s@scripts/instruments/c306sc/spend_check.py）。
#   python spend_check.py <基準の spend_s<種>.tsv> <腕の spend_s<種>.tsv>      0＝宣言どおり・1＝宣言の外の違い・2＝読めない
# 宣言（事前登録 measurements/m2072_20261219_prereg_sc.txt の [1]）：
#   (a) 見出し・行の数が同じ。
#   (b) 違ってよいのは kind=class の行の payPerMonth の 1 列だけ（他の行・他の列はバイトで同じ）。
#   (c) 違う行は腕が基準より大きく（差＞0）、差は同じ（区切り・国・階級）の内訳の行の payPerMonth の和以下（請求を足しただけ）。
# 標準ライブラリだけ。
import sys


def read(p):
    with open(p, 'rb') as f:
        ls = f.read().split(b'\n')
    if ls and ls[-1] == b'':
        ls.pop()
    return [x.rstrip(b'\r').split(b'\t') for x in ls]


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
        iK, iP = h.index('kind'), h.index('payPerMonth')
        iG = [h.index(n) for n in ('bucket', 'nationUid', 'classId')]
    except ValueError:
        print('列が無い')
        return 2
    parts = {}
    for r in B[1:]:
        if r[iK] != b'class':
            g = tuple(r[i] for i in iG)
            parts[g] = parts.get(g, 0.0) + float(r[iP])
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
                print('payPerMonth 以外の列が違う', i, h[j])
                return 1
        if ra[iK] != b'class':
            print('class 以外の行が違う', i)
            return 1
        d = float(rb[iP]) - float(ra[iP])
        g = tuple(rb[k] for k in iG)
        if not d > 0 or d > parts.get(g, 0.0) * (1 + 1e-9) + 1e-12:
            print('差が宣言の外', i, d, parts.get(g))
            return 1
        changed += 1
    print('宣言どおり class 行の違い', changed)
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1], sys.argv[2]))
