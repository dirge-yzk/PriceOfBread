# (1844) m1841/armz_norm.py の写し（基準を m1841 へ・cpop_s も同じ形で行番号を伏せて数える）。予言（merge の前）で〈この台本の読みで、改行・cearn_s／cpop_s の経路の行番号だけなら恒等と読む〉と先に書いた＝結果の後に物差しを足した物ではない。
# (1841) 腕 Z の〈不一致〉4 件の中身の確かめ（判定の台本の外・合流が結果の後に書いた読み＝門の物差しではない）。
# ① 成績表 2 枚：改行（CR）を除いた本文の差の行数。② cearn_s：〈ファイル名.cs:行番号〉の行番号を伏せた後の差の行数。
# ③ 注視の表：違う行が〈発見の偏り〉の段だけか。
# 呼び方：python -I -X utf8 armz_norm.py <腕 Z の作業フォルダ> <基準の生> <リポジトリの根>
import re, sys, glob, os
W, B, R = sys.argv[1], sys.argv[2], sys.argv[3]
def lines(p, cr=True):
    t = open(p, 'rb').read().split(b'\n')
    return [l.rstrip(b'\r') for l in t] if cr else t
def nd(a, b):
    return sum(1 for x, y in zip(a, b) if x != y) + abs(len(a) - len(b))
# (1844) 財 125〈高等教育〉を消した線（c250he）の写し：基準の成績表の〈下流の無い財〉の行から 125:高等教育 を除き、実測の数を除いた数だけ減らし、126→125・127→126 へ番号を詰める（予言に先に書いた読み）。
_seg = re.compile(r'実測(\d+)＝([^（　]*)')
def he_norm(l):
    s = l.decode('utf-8', 'replace')
    if '下流の無い財' not in s: return l
    def f(m):
        items = m.group(2).split('・'); keep = []; rm = 0
        for it in items:
            k, _, nm = it.partition(':')
            if k == '125': rm += 1; continue
            if k.isdigit() and int(k) > 125: it = f'{int(k)-1}:{nm}'
            keep.append(it)
        return f'実測{int(m.group(1))-rm}＝' + '・'.join(keep)
    return _seg.sub(f, s).encode('utf-8')
for arm, base in (('b5_ia_5.txt', 'b5_20261213_m1841'), ('b10_ib_10.txt', 'b10_20261213_m1841_ins')):
    a = [l for l in lines(f'{W}/{arm}') if b'SOURCE-HASH' not in l]
    b0 = [l for l in lines(f'{R}/measurements/{base}') if b'SOURCE-HASH' not in l]
    b = [he_norm(l) for l in b0]
    print(f'  （he の写しの前の違う行 {nd(a, b0)}・写しの後 {nd(a, b)}）')
    for i, (x, y) in enumerate(zip(a, b)):
        if x != y: print('   違う行', i, x[:140].decode('utf-8', 'replace'), '｜基', y[:140].decode('utf-8', 'replace'))
    raw = nd([l for l in open(f'{W}/{arm}', 'rb').read().split(b'\n') if b'SOURCE-HASH' not in l],
             [l for l in open(f'{R}/measurements/{base}', 'rb').read().split(b'\n') if b'SOURCE-HASH' not in l])
    print(f'成績表 {arm} 対 {base}：そのままの違う行 {raw}・CR を除いた本文の違う行 {nd(a, b)}（行数 {len(a)} 対 {len(b)}）')
rx = re.compile(rb'(\.cs):\d+')
tot = 0
for p in sorted(glob.glob(f'{W}/out_ib_10/ins/cearn_s*.tsv')+glob.glob(f'{W}/out_ib_10/ins/cpop_s*.tsv')):
    n = os.path.basename(p)
    a = [rx.sub(rb'\1:N', l) for l in lines(p)]; b = [rx.sub(rb'\1:N', l) for l in lines(f'{B}/{n}')]
    d = nd(a, b); tot += d
    print(f'{n}：行番号を伏せた後の違う行 {d}（行数 {len(a)}）')
print(f'cearn_s と cpop_s 20 本の和 {tot}')
a = lines(f'{W}/mon_ib_10.txt'); b = lines(f'{R}/measurements/mon_20261213_m1841.txt')
dl = [i for i, (x, y) in enumerate(zip(a, b)) if x != y and not x.startswith(b'#')]
print('注視の表の違う行（タグを除く）', len(dl), '・行数', len(a), len(b))
for i in dl: print('  ', a[i][:90].decode('utf-8', 'replace'), '｜基', b[i][:90].decode('utf-8', 'replace'))
