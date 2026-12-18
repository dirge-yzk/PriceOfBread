# (2047) c299sr：prodcap_s の検算の台本（ident.sh の --rewritten-tables prodcap_s@scripts/instruments/c299sr/prodcap_check.py）。
#   python prodcap_check.py <基準の prodcap_s<種>.tsv> <腕の prodcap_s<種>.tsv>      0＝宣言どおり・1＝宣言の外の違い・2＝読めない
# 宣言（事前登録 measurements/m2047_20261218_prereg_sr.txt の [4]）：
#   (a) 見出し・行の数が同じ。
#   (b) siteRow 以外の全ての列がバイトで同じ。
#   (c) siteRow：基準が -1 または 0〜3 なら腕も同じ・基準が 5〜9 なら腕は基準−1・基準が 4 の行が出たら不一致。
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
    if b'siteRow' not in A[0]:
        print('siteRow の列が無い')
        return 2
    k = A[0].index(b'siteRow')
    moved = 0
    for i in range(1, len(A)):
        ra, rb = A[i], B[i]
        if len(ra) != len(rb):
            print('列数', i)
            return 1
        for j in range(len(ra)):
            if j != k and ra[j] != rb[j]:
                print('siteRow 以外の列の違い 行', i, '列', A[0][j].decode())
                return 1
        va, vb = int(ra[k]), int(rb[k])
        if va == 4:
            print('基準に旧の銀の行 4 が出た 行', i)
            return 1
        exp = va - 1 if va >= 5 else va
        if vb != exp:
            print('siteRow の読み替えが違う 行', i, va, vb)
            return 1
        if va != vb:
            moved += 1
    print('宣言どおり 行', len(A) - 1, '読み替えた行', moved)
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1], sys.argv[2]))
