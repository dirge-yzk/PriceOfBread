# (1850) 検算の台本：兵力を財ごと消したので（c250he の写し）、州ごとの市場の数が 1 つ減る。osolve_s の列 marketsCount と zeroTargetMarketsCount は、
# 基準より ちょうど regionsCount（その行の州の数）だけ小さく、他の列は全てバイト一致。
# 使い方：osolve_mp.py <基準の表> <腕の表>。基準の列だけから導く（腕のエンジンは呼ばない）。0＝宣言どおり・1＝違う。
import sys


def load(p):
    return open(p, 'rb').read().decode('utf-8').replace('\r\n', '\n').split('\n')


def main(pa, pb):
    a, b = load(pa), load(pb)
    if a[0] != b[0] or len(a) != len(b):
        print('見出しか行数が違う'); return 1
    h = a[0].split('\t')
    ir, im, iz = h.index('regionsCount'), h.index('marketsCount'), h.index('zeroTargetMarketsCount')
    n = 0
    for i, (x, y) in enumerate(zip(a[1:], b[1:]), 1):
        if not x and not y:
            continue
        xs, ys = x.split('\t'), y.split('\t')
        if len(xs) != len(ys):
            print(f'{i} 行目の列の数が違う'); return 1
        r = int(xs[ir])
        if int(xs[im]) - int(ys[im]) != r or int(xs[iz]) - int(ys[iz]) != r:
            print(f'{i} 行目：減りが州の数 {r} と違う'); return 1
        for j, (p, q) in enumerate(zip(xs, ys)):
            if j not in (im, iz) and p != q:
                print(f'{i} 行目の列 {h[j]} が違う'); return 1
        n += 1
    print(f'宣言どおり：marketsCount と zeroTargetMarketsCount が各行で州の数だけ減り、他の列は全行一致（{n} 行）')
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1], sys.argv[2]))
