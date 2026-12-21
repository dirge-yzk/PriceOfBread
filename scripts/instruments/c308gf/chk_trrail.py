# (2083) c308gf：trrail_s の検算の台本（ident.sh の --rewritten-tables trrail_s@scripts/instruments/c308gf/chk_trrail.py）。
#   python chk_trrail.py <基準の trrail_s<種>.tsv> <腕の trrail_s<種>.tsv>      0＝宣言どおり・1＝宣言の外の違い・2＝読めない
# 宣言（事前登録 measurements/m2083_20261219_prereg_gf.txt の [4]）：
#   (1) 鍵（year・nation・region）の集まりが同じ。 (2) railFreightInsGoldPerYear 以外の列が文字で同じ。
#   (3) 腕の全ての陸の行（waterFlag=0）で railFreightInsGoldPerYear が同じ行の railFreightPaidGoldPerYear と
#       〈大きい方の値の 10 桁目の 1 つ分〉以内で一致（両方 0 も一致・変わった行かどうかを問わない＝(2090) c309zg）。
#   (4) 水運の行は記録だけ（変わった行の数と、計器と払いが合わない行の数を基準・腕で出す）。
# 標準ライブラリだけ。
import sys, math


def read(p):
    with open(p, 'rb') as f:
        ls = f.read().split(b'\n')
    if ls and ls[-1] == b'':
        ls.pop()
    return [x.rstrip(b'\r').split(b'\t') for x in ls]


def ulp10(v):
    v = abs(v)
    return 0.0 if v == 0 else 10.0 ** (math.floor(math.log10(v)) - 9)


def agree(vi, vp):
    # 10 桁の印字の丸めは大きい方の 1e-10〜1e-9 倍・double の引き算の丸めは 1e-16 倍＝ちょうど 1 つ分の差は (1+1e-6) の余裕で通す
    return abs(vi - vp) <= ulp10(max(abs(vi), abs(vp))) * (1 + 1e-6)


def mism(rows, ci, cp, cw):
    n = [0, 0]  # 陸・水運の、計器と払いが合わない行の数
    for r in rows:
        if not agree(float(r[ci]), float(r[cp])):
            n[1 if r[cw] != b'0' else 0] += 1
    return n


def main(a, b):
    try:
        A, B = read(a), read(b)
    except OSError as e:
        print('読めない', e)
        return 2
    if not A or not B:
        print('空')
        return 2
    if A[0] != B[0]:
        print('見出しが違う')
        return 1
    h = A[0]
    try:
        ki = [h.index(n) for n in (b'year', b'nation', b'region')]
        c_ins, c_paid, c_w = h.index(b'railFreightInsGoldPerYear'), h.index(b'railFreightPaidGoldPerYear'), h.index(b'waterFlag')
        c_out = h.index(b'g1FormulaOutViol')
    except ValueError as e:
        print('列が無い', e)
        return 2
    key = lambda r: tuple(r[i] for i in ki)
    try:
        da = {key(r): r for r in A[1:]}
        db = {key(r): r for r in B[1:]}
    except IndexError:
        print('列数が足りない行')
        return 1
    if len(da) != len(A) - 1 or len(db) != len(B) - 1 or set(da) != set(db):
        print('鍵の集まりが違う', len(A) - 1, len(B) - 1)
        return 1
    chg = {0: 0, 1: 0}
    worst = 0.0
    sa = sb = 0.0
    for k, ra in da.items():
        rb = db[k]
        if len(ra) != len(rb) or len(ra) != len(h):
            print('列数', k)
            return 1
        for j in range(len(h)):
            if j != c_ins and ra[j] != rb[j]:
                print('railFreightInsGoldPerYear 以外の列の違い', k, h[j].decode())
                return 1
        sa += float(ra[c_out]); sb += float(rb[c_out])
        if ra[c_ins] != rb[c_ins]:
            w = 1 if ra[c_w] != b'0' else 0
            chg[w] += 1
        if rb[c_w] == b'0':
            vi, vp = float(rb[c_ins]), float(rb[c_paid])
            if not agree(vi, vp):
                print('陸の行が払いと合わない', k, vi, vp)
                return 1
            worst = max(worst, abs(vi - vp))
    ma, mb = mism(A[1:], c_ins, c_paid, c_w), mism(B[1:], c_ins, c_paid, c_w)
    print('行', len(da), '変わった行 陸', chg[0], '水運', chg[1], '陸の差の最大', worst,
          '陸の合わない行 基準', ma[0], '腕', mb[0], '水運の合わない行 基準', ma[1], '腕', mb[1],
          'g1FormulaOutViol 和', sa, sb)
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1], sys.argv[2]))
