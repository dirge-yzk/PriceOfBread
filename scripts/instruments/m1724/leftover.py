# (1724) 合流の読み（記録だけ）：反証役 v2 の中（2 回目の配りの分母に予算の縛られた層が入り、予算のある層が在庫を前に買い残す）の数え。
#   f2_s の国×四半期の行で、2 回目の後の売れ残り＝Σ_j (rest2Good<j>Qty − got2Good<j>Qty) を、予算≧在庫で詰めた安い食の費用の POP の締めの後の不足
#   （unmetAboveMinStockQty）が正の行に限って数える。売れ残りは予算の縛られた層の分も含む＝上界の読み（v2 の向きの確かめではない・記録）。
#   使い方: python -X utf8 -I leftover.py <生のフォルダ> <種の起点> [種の数=10]
import sys, os

raw = sys.argv[1]; sb = int(sys.argv[2]); n = int(sys.argv[3]) if len(sys.argv) > 3 else 10
tot = rows = pos = both = 0
s_rest = s_left = s_left_both = s_unmet_both = 0.0
seeds = 0
for s in range(sb, sb + n):
    p = os.path.join(raw, f"f2_s{s}.tsv")
    if not os.path.exists(p):
        continue
    seeds += 1
    L = [l.rstrip("\r") for l in open(p, "rb").read().decode("utf-8").split("\n") if l.strip()]
    h = L[0].split("\t")
    if "rest2Good0Qty" not in h:
        print(f"種 {s}：列なし"); continue
    ix = {c: i for i, c in enumerate(h)}
    for l in L[1:]:
        v = l.split("\t"); rows += 1
        rest = sum(float(v[ix[f"rest2Good{j}Qty"]]) for j in range(5))
        got = sum(float(v[ix[f"got2Good{j}Qty"]]) for j in range(5))
        left = max(rest - got, 0.0)
        u = float(v[ix["unmetAboveMinStockQty"]])
        s_rest += rest; s_left += left
        if u > 0:
            pos += 1
            if left > 1e-9 * max(rest, 1e-300):
                both += 1; s_left_both += left; s_unmet_both += u
print(f"種 {seeds}・国×四半期の行 {rows}")
print(f"予算≧費用の POP の締めの後の不足が正の行 {pos}（{pos / max(rows, 1):.4f}）")
print(f"  そのうち 2 回目の後に売れ残りがある行 {both}（不足が正の行の {both / max(pos, 1):.4f}）")
print(f"  その行の売れ残りの和 {s_left_both:.6g}・同じ行の不足の和 {s_unmet_both:.6g}・比 {s_left_both / max(s_unmet_both, 1e-300):.4f}")
print(f"全ての行：2 回目の初めの残りの和 {s_rest:.6g}・売れ残りの和 {s_left:.6g}・比 {s_left / max(s_rest, 1e-300):.4f}")
