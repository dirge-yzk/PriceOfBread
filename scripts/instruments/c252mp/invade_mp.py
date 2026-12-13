# (1850) 検算の台本：財の番号を 1 つ詰めたので、invade_s の見出しの rationBuy_<財の番号> の 89 以上の番号が 1 減る。見出しの行だけがその形で違い、他の行はバイト一致。
# 使い方：invade_mp.py <基準の表> <腕の表>。基準の列だけから導く（腕のエンジンは呼ばない）。0＝宣言どおり・1＝違う。
import re, sys
def lines(p): return open(p, 'rb').read().split(b'\n')
def main(pa, pb):
    a, b = lines(pa), lines(pb)
    if len(a) != len(b): print('行数が違う'); return 1
    h = re.sub(rb'rationBuy_(\d+)', lambda m: b'rationBuy_' + str(int(m.group(1)) - (1 if int(m.group(1)) >= 89 else 0)).encode(), a[0])
    if h != b[0]: print('見出しが宣言の形と違う'); return 1
    for i, (x, y) in enumerate(zip(a[1:], b[1:]), 1):
        if x != y: print(f'{i} 行目が違う'); return 1
    print(f'宣言どおり：見出しの rationBuy_ の財の番号が 89 以上は 1 減り、他は全行一致（{len(b)} 行）')
    return 0
if __name__ == '__main__':
    sys.exit(main(sys.argv[1], sys.argv[2]))
