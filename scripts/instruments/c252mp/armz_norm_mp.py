# (1850) c252mp 腕 Z の読みの台本（予言 measurements/m1850_20261213_prereg_mp.txt [4] の読みの規則・結果の前に置く）。
# 基準の成績表の〈下流の無い財〉の行の 89 以上の番号を 1 減らし、改行（CR）と SOURCE-HASH の行を除いて、腕の成績表と本文が同じかを数える。
# 呼び方：python -I -X utf8 armz_norm_mp.py <腕の成績表> <基準の成績表>   返り値 0＝本文が一致・1＝違う
import re, sys
_seg = re.compile(r'実測(\d+)＝([^（　]*)')
def norm(l):
    s = l.decode('utf-8', 'replace')
    if '下流の無い財' not in s: return l
    def f(m):
        keep = []
        for it in m.group(2).split('・'):
            k, _, nm = it.partition(':')
            if k.isdigit() and int(k) >= 89: it = f'{int(k)-1}:{nm}'
            keep.append(it)
        return f'実測{m.group(1)}＝' + '・'.join(keep)
    return _seg.sub(f, s).encode('utf-8')
def lines(p): return [l.rstrip(b'\r') for l in open(p, 'rb').read().split(b'\n') if b'SOURCE-HASH' not in l]
a, b = lines(sys.argv[1]), [norm(l) for l in lines(sys.argv[2])]
d = [i for i, (x, y) in enumerate(zip(a, b)) if x != y]
print(f'本文の違う行 {len(d)}（行数 {len(a)} 対 {len(b)}）')
for i in d[:5]: print(i, a[i][:120].decode('utf-8', 'replace'), '｜基', b[i][:120].decode('utf-8', 'replace'))
sys.exit(0 if not d and len(a) == len(b) else 1)
