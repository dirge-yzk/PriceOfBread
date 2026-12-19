# (2100) c313ds 塵の桁の境界 6 か所と根の側 3 か所を木へ当てる（バイトで読み書き＝CR と BOM を保つ）。(2086) c309ds の apply_ds.py に根の側 3 行（設計 root1220_dust.md 2-3 の末尾）を足した。
#   呼び方：python -I -X utf8 apply_ds.py <木> <形>
#   形：old＝6 か所とも元に戻す・new＝6 か所を〈0 以下〉へ・mu131／mu189／mu123／mu270／mu322＝その 1 か所だけ 1e-9 に戻す・mu119＝:119 の在庫の 1e-9 だけ戻す
#       mu549／mu203／mu174＝6 か所は new のまま、(2098) dr の行（World.cs:549・Model.cs:203・Model.cs:174）を旧の 1e-9 に戻す
#   行の後ろの注は比べに含めない（行の頭から `;` までを置き換える）。注の行（Transport.cs:126・:151）は試験の結果に触れないので触れない。
import sys, os
tree, form = sys.argv[1], sys.argv[2]
T = os.path.join(tree, 'PriceOfBread.SimCore', 'Transport.cs')
I = os.path.join(tree, 'PriceOfBread.SimCore', 'InternationalMarket.cs')
Wd = os.path.join(tree, 'PriceOfBread.SimCore', 'World.cs')
Md = os.path.join(tree, 'PriceOfBread.SimCore', 'Model.cs')
SITES = {
    '131': (T, b'if (gapUnits <= 1e-9) return 0;', b'if (gapUnits <= 0) return 0;'),
    '189': (T, b'if (buy <= 1e-9) continue;', b'if (buy <= 0) continue;'),
    '270': (T, b'if (!(got[k] > 1e-9)) continue;', b'if (!(got[k] > 0)) continue;'),
    '322': (T, b'if (!(got > 1e-9)) return 0;', b'if (!(got > 0)) return 0;'),
    '119': (I, b'if (m.Stock <= 1e-9 || m.Price <= 1e-9) return 0;', b'if (m.Price <= 0) return 0;'),
    '123': (I, b'if (buy <= 1e-9) return 0;', b'if (buy <= 0) return 0;'),
}
# 根の側（main は〈0 より大〉＝new の側・旧は 1e-9）。main の行を old・new の対で持ち、mu の時だけ old へ戻す。
ROOT = {
    '549': (Wd, b'if (tp.Count == 0 || !(tw > 1e-9)) return 0;', b'if (tp.Count == 0 || !(tw > 0)) return 0;'),
    '203': (Md, b'if (!(take > 0) || !(held > 1e-9)) return 0;', b'if (!(take > 0)) return 0;'),
    '174': (Md, b'if (!(total > 1e-9)) return amount;', b'if (!(total > 0)) return amount;'),
}
MU119 = b'if (m.Stock <= 1e-9 || m.Price <= 0) return 0;'
MU119P = b'if (m.Price <= 1e-9) return 0;'   # (2100) 追記4：値段の側だけ戻す（mu119p）
want = {}
key = form[2:] if form.startswith('mu') else None
if form not in ('old', 'new') and key not in SITES and key not in ROOT and key != '119p': sys.exit('形が不明：' + form)
for k, (p, old, new) in SITES.items():
    if form == 'old': want[k] = old
    elif key == k: want[k] = MU119 if k == '119' else old
    elif key == '119p' and k == '119': want[k] = MU119P
    else: want[k] = new
for k, (p, old, new) in ROOT.items():
    want[k] = old if key == k else new
for k, (p, old, new) in list(SITES.items()) + list(ROOT.items()):
    b = open(p, 'rb').read()
    cands = [old, new] + ([MU119, MU119P] if k == '119' else [])
    hits = [c for c in cands if b.count(c) == 1]
    if len(hits) != 1: sys.exit(f'{k}: 当たりが 1 つでない {[(c, b.count(c)) for c in cands]}')
    b = b.replace(hits[0], want[k])
    open(p, 'wb').write(b)
    print(k, want[k].decode())
