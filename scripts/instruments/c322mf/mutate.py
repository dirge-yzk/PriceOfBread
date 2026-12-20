# (2132) c322mf 突然変異（事前登録 measurements/m2132_20261221_prereg_mf.txt §7）：使い捨ての木の SimCore を書き換える。
#   python -I -X utf8 scripts/instruments/c322mf/mutate.py <木> <μ1|μ2|μ3>
#   μ1 q を 1.3740814814814817 へ戻す（Catalog.cs と goods.json）／μ2 硫酸 0.25・ソーダ灰 0.2028 を投入に戻す（果実 0.25 のまま・両方のファイル）／
#   μ3 果実 0.25 のまま、費用の分を労働へ移す（LaborPerOutputOf に MedicineId => 1.66）。
import sys, os, json
t, m = sys.argv[1], sys.argv[2]
cat = os.path.join(t, 'PriceOfBread.SimCore', 'Catalog.cs'); gj = os.path.join(t, 'PriceOfBread.SimCore', 'goods.json')

def sub(p, old, new):
    b = open(p, 'rb').read(); o = old.encode(); n = new.encode()
    if b.count(o) != 1: sys.exit(f'{p} に {old!r} が {b.count(o)} 件')
    open(p, 'wb').write(b.replace(o, n))

def ids():
    gs = json.loads(open(gj, 'rb').read().decode('utf-8-sig')); return {g['name']: g['id'] for g in gs}

if m == 'μ1':
    sub(cat, '[I(FruitId,0.25)], WearRatePerMonth: 0.03, BaseRecipeName: "生薬")', '[I(FruitId,1.3740814814814817)], WearRatePerMonth: 0.03, BaseRecipeName: "生薬")')
    b = open(gj, 'rb').read(); nl = '\r\n' if b'\r\n' in b else '\n'
    sub(gj, f'"goodId": 16,{nl}        "qtyPerOutput": 0.25', f'"goodId": 16,{nl}        "qtyPerOutput": 1.3740814814814817')
elif m == 'μ2':
    sub(cat, '[I(FruitId,0.25)], WearRatePerMonth: 0.03, BaseRecipeName: "生薬")', '[I(SulfuricAcidId,0.25), I(SodaAshId,0.2028), I(FruitId,0.25)], WearRatePerMonth: 0.03, BaseRecipeName: "生薬")')
    d = ids(); b = open(gj, 'rb').read(); nl = '\r\n' if b'\r\n' in b else '\n'
    one = lambda g, q: f'      {{{nl}        "goodId": {g},{nl}        "qtyPerOutput": {q}{nl}      }}'
    sub(gj, one(16, 0.25), one(d['硫酸'], 0.25) + ',' + nl + one(d['ソーダ灰'], 0.2028) + ',' + nl + one(16, 0.25))
elif m == 'μ3':
    sub(cat, 'id switch { FlourId => 0.05, BreadId => 0.25, PreservedMeatId => 2.0, DriedFishId => 1.3, _ => 0.5 };',
        'id switch { FlourId => 0.05, BreadId => 0.25, PreservedMeatId => 2.0, DriedFishId => 1.3, MedicineId => 1.66, _ => 0.5 };')
else: sys.exit('μ1|μ2|μ3')
print('当てた', m)
