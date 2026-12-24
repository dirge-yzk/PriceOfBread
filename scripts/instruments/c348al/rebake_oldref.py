# (2247) c348al SulfuricAcidSodaAshTests.OldRefPrices の焼き直し（★(764) 派生の表）：紙の台本の出力（refprice_paper_al.py の〈財ごとの参照価格〉の節）から、
# 旧の値と 5e-4 より離れる行だけを al の値（小数 6 桁）へ書き換える。行の数・順・名は変えない。バイトで読み書き（CR を保つ）。
# 使い方: python -I -X utf8 rebake_oldref.py <refprice の出力> <SulfuricAcidSodaAshTests.cs>
import re, sys
txt = open(sys.argv[1], encoding='utf-8').read().split('--- 財ごと')[1].split('--- FullChain')[0].strip().split('\n')[1:]
mv = {l.split('\t')[0]: float(l.split('\t')[2]) for l in txt}
p = sys.argv[2]; s = open(p, 'rb').read().decode('utf-8')
a = s.index('OldRefPrices =\n') if 'OldRefPrices =\n' in s else s.index('OldRefPrices =\r\n'); e = s.index('];', a)
n = 0
def sub(m):
    global n
    name, v = m.group(1), m.group(2)
    if name in mv and abs(mv[name] - float(v)) > 5e-4:
        n += 1
        return f'("{name}", {mv[name]:.6f})'
    return m.group(0)
body = re.sub(r'\("([^"]+)", ([\d.]+)\)', sub, s[a:e])
open(p, 'wb').write((s[:a] + body + s[e:]).encode('utf-8'))
print('書き換えた行', n)
