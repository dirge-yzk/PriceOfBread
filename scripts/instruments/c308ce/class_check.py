# (2082) c308ce：ClsEarn に不在地主の請求を足した後の検算の台本（ident.sh の --rewritten-tables class_s@…,nation_s@…,spend_s@… に同じ台本を渡す）。
#   python class_check.py <基準の <表>_s<種>.tsv> <腕の <表>_s<種>.tsv>      0＝宣言どおり・1＝宣言の外の違い・2＝読めない
# 宣言（事前登録 measurements/m2082_20261219_prereg_ce.txt [1]）：
#   (a) 見出し・行の数が同じ。
#   (b) 違ってよい列：class_s＝earnedPerMonth と savingsToEarnedMonths／nation_s＝earnedTotalPerMonth／spend_s＝kind=class の行の receiptPerMonth だけ（他の列・他の行はバイトで同じ）。
#   (c) 違う行は、所得の列が腕で基準より大きい（差＞0）。
#   (d) 腕の生と同じフォルダに absrent_s<種>.tsv があれば、差はその（四半期・国）の billAbs の和以下（相対 1e-6）。
#       class_s・nation_s は 1 行の差（月平均）、spend_s は区切りの月平均なので (d) は飛ばす（差＞0 と (b) だけ）。
#       absrent_s が無い時は (d) を飛ばしたと書く。
#   (e) class_s で savingsToEarnedMonths が違う行は earnedPerMonth も違う（貯蓄÷所得の分母が動いた時だけ）。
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
    m = re.search(r'(?:class|nation)_s(\d+)\.tsv$', armp.replace('\\', '/'))
    if not m:
        return None
    p = os.path.join(os.path.dirname(armp), 'absrent_s%s.tsv' % m.group(1))
    if not os.path.exists(p):
        return None
    R = read(p)
    h = [x.decode('utf-8') for x in R[0]]
    iq, ib, inn = h.index('quarter'), h.index('billAbs'), h.index('nation')
    s = {}
    for r in R[1:]:
        k = (r[iq].lstrip(b'q'), r[inn])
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
    base = os.path.basename(b.replace('\\', '/'))
    if base.startswith('class_s'):
        kind = 'class'; earnc = h.index('earnedPerMonth'); allow = {earnc, h.index('savingsToEarnedMonths')}
        iT = h.index('time'); iN = h.index('nation')
    elif base.startswith('nation_s'):
        kind = 'nation'; earnc = h.index('earnedTotalPerMonth'); allow = {earnc}
        iT = h.index('quarter'); iN = h.index('nation')
    elif base.startswith('spend_s'):
        kind = 'spend'; earnc = h.index('receiptPerMonth'); allow = {earnc}
        iK = h.index('kind')
    else:
        print('表の名が読めない', base)
        return 2
    bs = bills(b) if kind != 'spend' else None
    changed = 0
    for i in range(1, len(A)):
        ra, rb = A[i], B[i]
        if len(ra) != len(rb):
            print('列数', i)
            return 1
        if ra == rb:
            continue
        for j in range(len(ra)):
            if j not in allow and ra[j] != rb[j]:
                print('許した列以外が違う', i, h[j])
                return 1
        if kind == 'spend' and rb[iK] != b'class':
            print('kind=class 以外の行が違う', i)
            return 1
        if ra[earnc] == rb[earnc]:
            print('所得の列が同じなのに他の列が違う', i)
            return 1
        try:
            d = float(rb[earnc]) - float(ra[earnc])
        except ValueError:
            print('数でない', i)
            return 1
        if not d > 0:
            print('差が正でない', i, d)
            return 1
        if bs is not None:
            up = bs.get((rb[iT].lstrip(b'q'), rb[iN]), 0.0)
            if d > up * (1 + 1e-6) + 1e-9 * abs(float(ra[earnc])):
                print('差がその四半期の billAbs の和を超える', i, d, up)
                return 1
        changed += 1
    print('宣言どおり', kind, '所得の列の違い', changed, '(d) 飛ばした' if bs is None else '(d) 確かめた')
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1], sys.argv[2]))
