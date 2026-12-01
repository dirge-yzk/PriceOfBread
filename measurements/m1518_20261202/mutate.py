# 使い捨て（(1518) c168zk の突然変異の写し）：台帳の写しに 1 か所だけ傷を付ける。木は変えない。
#   python -X utf8 mutate.py <台帳 md> <出力 md> <mu1|mu2|mu3>
import sys
src, dst, k = sys.argv[1:4]
b = open(src, 'rb').read()
if k == 'mu1': old, new = '—（HeldSince は消した＝(956) c85hs・82ff1811a）', '—（HeldSince は消した＝(956) c85hs・0000000）'
elif k == 'mu2': old, new = '—（HeldSince は消した＝(956) c85hs・82ff1811a）', 'HeldSince は消した＝(956) c85hs・82ff1811a）'
elif k == 'mu3': old, new = '—（HeldSince は消した＝(956) c85hs・82ff1811a）', '—（HeldSince は消した＝(956) c85hs）'
ob = old.encode('utf-8'); assert b.count(ob) == 1
open(dst, 'wb').write(b.replace(ob, new.encode('utf-8')))
