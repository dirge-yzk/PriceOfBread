# (2119) c318md（(2113) c317md の写し） 突然変異を使い捨ての木に当てる・戻す（バイトで読み書き＝goods.json の CRLF を保つ）。
# 呼び方：python -I -X utf8 mutate.py <木> <μ0|μ1|μ2|μ3|μ4|reset>   reset は git checkout で戻す（木は使い捨て）。
import sys, subprocess
t, m = sys.argv[1], sys.argv[2]
cat = f'{t}/PriceOfBread.SimCore/Catalog.cs'; gj = f'{t}/PriceOfBread.SimCore/goods.json'; sa = f'{t}/PriceOfBread.Tests/SulfuricAcidSodaAshTests.cs'
Q = '1.3740814814814817'
def sub(p, old, new):
    b = open(p, 'rb').read(); o = old.encode(); n = new.encode()
    assert b.count(o) == 1, (p, old[:40], b.count(o)); open(p, 'wb').write(b.replace(o, n))
J1 = f'      {{\r\n        "goodId": 16,\r\n        "qtyPerOutput": {Q}\r\n      }}\r\n'
if m == 'reset':
    subprocess.run(['git', '-C', t, 'checkout', '--', 'PriceOfBread.SimCore/Catalog.cs', 'PriceOfBread.SimCore/goods.json', 'PriceOfBread.Tests/SulfuricAcidSodaAshTests.cs'], check=True)
elif m == 'μ0':   # 旧の行そのもの（旗 0＝何もしない実装・今の main の医薬品の行）
    sub(cat, f'[I(FruitId,{Q})], WearRatePerMonth: 0.03, BaseRecipeName: "生薬")', '[I(SulfuricAcidId,0.25), I(SodaAshId,0.2028), I(FruitId,0.3)], WearRatePerMonth: 0.03, BaseRecipeName: "製薬")')
    sub(gj, J1, '      {\r\n        "goodId": 33,\r\n        "qtyPerOutput": 0.25\r\n      },\r\n      {\r\n        "goodId": 88,\r\n        "qtyPerOutput": 0.2028\r\n      },\r\n      {\r\n        "goodId": 16,\r\n        "qtyPerOutput": 0.3\r\n      }\r\n')
    sub(gj, '"baseRecipeName": "生薬"', '"baseRecipeName": "製薬"')
elif m == 'μ1':   # 硫酸 0.25 を戻す（果実 q は残す）
    sub(cat, f'[I(FruitId,{Q})]', f'[I(SulfuricAcidId,0.25), I(FruitId,{Q})]')
    sub(gj, J1, '      {\r\n        "goodId": 33,\r\n        "qtyPerOutput": 0.25\r\n      },\r\n' + J1)
elif m == 'μ2':   # ソーダ灰 0.2028 を戻す
    sub(cat, f'[I(FruitId,{Q})]', f'[I(SodaAshId,0.2028), I(FruitId,{Q})]')
    sub(gj, J1, '      {\r\n        "goodId": 88,\r\n        "qtyPerOutput": 0.2028\r\n      },\r\n' + J1)
elif m == 'μ3':   # q を 0.3 にする
    sub(cat, f'[I(FruitId,{Q})]', '[I(FruitId,0.3)]')
    sub(gj, f'"qtyPerOutput": {Q}', '"qtyPerOutput": 0.3')
elif m == 'μ4':   # ㉜ の書き換えを外す：使い手の表（酸）に医薬品を戻す
    sub(sa, 'string[] acid = ["火薬〈ダイナマイト〉", "キニーネ", "紙",', 'string[] acid = ["火薬〈ダイナマイト〉", "キニーネ", "医薬品", "紙",')
else:
    sys.exit('不明な突然変異 ' + m)
print('applied', m)
