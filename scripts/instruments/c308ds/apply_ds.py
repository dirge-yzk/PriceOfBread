# (2081) c308ds 塵の桁の境界 4 か所を木へ当てる（バイトで読み書き＝CR と BOM を保つ）。
#   呼び方：python -I -X utf8 apply_ds.py <木> <形>
#   形：old＝元に戻す・new＝4 か所を〈0 以下〉へ・mu131／mu189／mu123＝その 1 か所だけ 1e-9 に戻す・mu119＝:119 の在庫の 1e-9 だけ戻す
#   注の行（Transport.cs:151）は試験の結果に触れないので、この台本は触れない（線の木では Edit で直す）。
import sys, os
tree, form = sys.argv[1], sys.argv[2]
T = os.path.join(tree, 'PriceOfBread.SimCore', 'Transport.cs')
I = os.path.join(tree, 'PriceOfBread.SimCore', 'InternationalMarket.cs')
SITES = {
    '131': (T, b'if (gapUnits <= 1e-9) return 0;', b'if (gapUnits <= 0) return 0;'),
    '189': (T, b'if (buy <= 1e-9) continue;', b'if (buy <= 0) continue;'),
    '119': (I, b'if (m.Stock <= 1e-9 || m.Price <= 1e-9) return 0;', b'if (m.Price <= 0) return 0;'),
    '123': (I, b'if (buy <= 1e-9) return 0;', b'if (buy <= 0) return 0;'),
}
MU119 = b'if (m.Stock <= 1e-9 || m.Price <= 0) return 0;'
want = {}
for k, (p, old, new) in SITES.items():
    if form == 'old': want[k] = old
    elif form == 'new': want[k] = new
    elif form == 'mu' + k: want[k] = MU119 if k == '119' else old
    elif form.startswith('mu'): want[k] = new
    else: sys.exit('形が不明：' + form)
for k, (p, old, new) in SITES.items():
    b = open(p, 'rb').read()
    cands = [old, new] + ([MU119] if k == '119' else [])
    hits = [c for c in cands if b.count(c) == 1]
    if len(hits) != 1: sys.exit(f'{k}: 当たりが 1 つでない {[(c, b.count(c)) for c in cands]}')
    b = b.replace(hits[0], want[k])
    open(p, 'wb').write(b)
    print(k, want[k].decode())
