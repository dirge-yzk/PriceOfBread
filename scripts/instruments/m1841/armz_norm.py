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
for arm, base in (('b5_ia_5.txt', 'b5_20261213_m1836'), ('b10_ib_10.txt', 'b10_20261213_m1836_ins')):
    a = [l for l in lines(f'{W}/{arm}') if b'SOURCE-HASH' not in l]
    b = [l for l in lines(f'{R}/measurements/{base}') if b'SOURCE-HASH' not in l]
    raw = nd([l for l in open(f'{W}/{arm}', 'rb').read().split(b'\n') if b'SOURCE-HASH' not in l],
             [l for l in open(f'{R}/measurements/{base}', 'rb').read().split(b'\n') if b'SOURCE-HASH' not in l])
    print(f'成績表 {arm} 対 {base}：そのままの違う行 {raw}・CR を除いた本文の違う行 {nd(a, b)}（行数 {len(a)} 対 {len(b)}）')
rx = re.compile(rb'(\.cs):\d+')
tot = 0
for p in sorted(glob.glob(f'{W}/out_ib_10/ins/cearn_s*.tsv')):
    n = os.path.basename(p)
    a = [rx.sub(rb'\1:N', l) for l in lines(p)]; b = [rx.sub(rb'\1:N', l) for l in lines(f'{B}/{n}')]
    d = nd(a, b); tot += d
    print(f'{n}：行番号を伏せた後の違う行 {d}（行数 {len(a)}）')
print(f'cearn_s 10 本の和 {tot}')
a = lines(f'{W}/mon_ib_10.txt'); b = lines(f'{R}/measurements/mon_20261213_m1836.txt')
dl = [i for i, (x, y) in enumerate(zip(a, b)) if x != y and not x.startswith(b'#')]
print('注視の表の違う行（タグを除く）', len(dl), '・行数', len(a), len(b))
for i in dl: print('  ', a[i][:90].decode('utf-8', 'replace'), '｜基', b[i][:90].decode('utf-8', 'replace'))
