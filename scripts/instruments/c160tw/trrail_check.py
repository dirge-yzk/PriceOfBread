# (1477) c160tw：trrail_s の検算の台本（ident.sh の --rewritten-tables trrail_s@scripts/instruments/c160tw/trrail_check.py）。
#   python trrail_check.py <基準の trrail_s<種>.tsv> <腕の trrail_s<種>.tsv>      0＝宣言どおり・1＝宣言の外の違い・2＝読めない
# 宣言（事前登録 measurements/m1477_20261130_prereg_tw.txt の [4]）：
#   (a) 見出し・行の数・鍵（year・nation・region）の並びが同じ。
#   (b) 門を読む 3 列（needEnd・needUsedShareEnd・gnOutViol）以外の全ての列がバイトで同じ。
#   (c) needEnd が違う行は基準が 0。needUsedShareEnd が違う行は基準が nan。gnOutViol が違う行は腕＜基準。
#   (d) needEnd が違う行で、同じフォルダの trnation_s に同じ国×年の行があれば、基準の railGateFlag が 0 で腕の railGateWorldFlag が 1。
# 記録（判定に使わない・最初の出力の行に書く）：変わった行・国・腕の gnOutViol の和・前の年の基準の railGateFlag が 1 の国×年で変わった行。
# 標準ライブラリだけ（ident_check.py は -I で起こす）。
import os
import sys

GATE_COLS = ('needEnd', 'needUsedShareEnd', 'gnOutViol')


def read(p):
    with open(p, 'rb') as f:
        ls = f.read().split(b'\n')
    if ls and ls[-1] == b'':
        ls.pop()
    return [x.split(b'\t') for x in ls]


def natflags(p, col):
    """trnation_s の (year, nation) → 列 col の字。表か列が無ければ None。"""
    if not os.path.isfile(p):
        return None
    t = read(p)
    if not t or col.encode() not in t[0]:
        return None
    h = t[0]
    iy, inn, ic = h.index(b'year'), h.index(b'nation'), h.index(col.encode())
    return {(r[iy], r[inn]): r[ic] for r in t[1:] if len(r) == len(h)}


def main():
    if len(sys.argv) != 3:
        print('使い方: trrail_check.py <基準の表> <腕の表>'); return 2
    pa, pb = sys.argv[1], sys.argv[2]
    try:
        A, B = read(pa), read(pb)
    except OSError as e:
        print('読めない ' + str(e)[:80]); return 2
    if not A or not B:
        print('表が空'); return 2
    if A[0] != B[0]:
        print('NG (a) 見出しが違う'); return 1
    if len(A) != len(B):
        print(f'NG (a) 行の数 基準 {len(A) - 1}・腕 {len(B) - 1}'); return 1
    h = A[0]
    try:
        gi = [h.index(c.encode()) for c in GATE_COLS]
        iy, inn = h.index(b'year'), h.index(b'nation')
    except ValueError:
        print('NG (a) 見出しに門の列か鍵が無い'); return 1
    i_need, i_used, i_viol = gi
    gset = set(gi)
    fa = natflags(pa.replace('trrail_s', 'trnation_s'), 'railGateFlag')
    fb = natflags(pb.replace('trrail_s', 'trnation_s'), 'railGateWorldFlag')
    changed, nations, prev1, viol_new = 0, set(), 0, 0
    for k in range(1, len(A)):
        ra, rb = A[k], B[k]
        if len(ra) != len(h) or len(rb) != len(h):
            print(f'NG (a) 行 {k + 1} の列の数'); return 1
        try:
            viol_new += int(rb[i_viol])
        except ValueError:
            print(f'NG 行 {k + 1} の gnOutViol が整数でない'); return 1
        if ra == rb:
            continue
        for j in range(len(h)):
            if ra[j] != rb[j] and j not in gset:
                print(f'NG (b) 行 {k + 1} の列 {h[j].decode()} が違う（基準 {ra[j].decode()[:20]}・腕 {rb[j].decode()[:20]}）'); return 1
        if ra[i_need] != rb[i_need]:
            if ra[i_need] != b'0':
                print(f'NG (c) 行 {k + 1} needEnd の基準が 0 でない（{ra[i_need].decode()}→{rb[i_need].decode()}）'); return 1
            key = (ra[iy], ra[inn])
            if fa is not None and key in fa and fa[key] != b'0':
                print(f'NG (d) 行 {k + 1} 基準の railGateFlag が 0 でない国×年で needEnd が変わった'); return 1
            if fb is not None and key in fb and fb[key] != b'1':
                print(f'NG (d) 行 {k + 1} 腕の railGateWorldFlag が 1 でない国×年で needEnd が変わった'); return 1
        if ra[i_used] != rb[i_used] and ra[i_used] != b'nan':
            print(f'NG (c) 行 {k + 1} needUsedShareEnd の基準が nan でない（{ra[i_used].decode()}→{rb[i_used].decode()}）'); return 1
        if ra[i_viol] != rb[i_viol]:
            try:
                ok = int(rb[i_viol]) < int(ra[i_viol])
            except ValueError:
                ok = False
            if not ok:
                print(f'NG (c) 行 {k + 1} gnOutViol が腕＜基準でない（{ra[i_viol].decode()}→{rb[i_viol].decode()}）'); return 1
        changed += 1; nations.add(ra[inn])
        if fa is not None:
            try:
                py = str(int(ra[iy]) - 1).encode()
            except ValueError:
                py = None
            if py is not None and fa.get((py, ra[inn])) == b'1':
                prev1 += 1
    print(f'OK 門の 3 列だけが変わった：行 {changed}／{len(A) - 1}・国 {len(nations)}・腕の gnOutViol の和 {viol_new}・前の年に自国が発見済みの国×年の行 {prev1}（記録）'
          + ('' if fa is not None and fb is not None else '・trnation_s の突き合わせなし'))
    return 0


if __name__ == '__main__':
    sys.exit(main())
