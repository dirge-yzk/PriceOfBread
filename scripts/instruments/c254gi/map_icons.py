# 財のアイコンの付け替え表：各ファイルの最後に触れたコミットの goods.json の名で、元の番号→名を決める。
# 使い方: python -I -X utf8 map_icons.py <リポジトリの根> [apply]
import json, subprocess, sys, os, hashlib
root = sys.argv[1]; apply = len(sys.argv) > 2 and sys.argv[2] == "apply"
def git(*a, raw=False):
    r = subprocess.run(["git", "-C", root, *a], capture_output=True, check=True).stdout
    return r if raw else r.decode("utf-8")
GJ = "PriceOfBread.SimCore/goods.json"
_c = {}
def names_at(c):
    if c not in _c:
        _c[c] = {g["id"]: g["name"] for g in json.loads(git("show", c + ":" + GJ).lstrip("﻿"))}
    return _c[c]
cur = {g["id"]: g["name"] for g in json.loads(open(os.path.join(root, GJ), encoding="utf-8-sig").read())}
curset = set(cur.values()); assert len(curset) == len(cur)
rows = []; used = set()
for n in range(130):
    f = f"PriceOfBread.App/Assets/Goods/{n}.png"
    c = git("log", "-1", "--format=%h", "--", f).strip()
    nm = names_at(c).get(n)
    h = hashlib.sha1(open(os.path.join(root, f), "rb").read()).hexdigest()[:10]
    rows.append((nm, f"{n}.png", c, (nm + ".png") if nm in curset else "(削除)", h))
dups = [r[0] for r in rows if r[0] in used or used.add(r[0])]
assert not dups, dups
missing = curset - {r[0] for r in rows if r[3] != "(削除)"}
print("icons without good:", [r[:2] for r in rows if r[3] == "(削除)"]); print("goods without icon:", missing)
out = "名\t元のファイル\t元のコミット\t新しいファイル\thashの一致\n"
if apply:
    d = os.path.join(root, "PriceOfBread.App/Assets/Goods")
    for nm, old, c, new, h in rows:
        if new == "(削除)": subprocess.run(["git", "-C", root, "rm", "-q", "Assets/Goods/".join(["PriceOfBread.App/", old])], check=True)
    for nm, old, c, new, h in rows:
        if new != "(削除)":
            os.rename(os.path.join(d, old), os.path.join(d, "_t_" + new))
    for nm, old, c, new, h in rows:
        if new != "(削除)": os.rename(os.path.join(d, "_t_" + new), os.path.join(d, new))
for nm, old, c, new, h in rows:
    ok = "-"
    if apply and new != "(削除)":
        ok = "一致" if hashlib.sha1(open(os.path.join(root, "PriceOfBread.App/Assets/Goods", new), "rb").read()).hexdigest()[:10] == h else "不一致"
    out += f"{nm}\t{old}\t{c}\t{new}\t{ok}\n"
open(os.path.join(root, "measurements", sys.argv[3] if len(sys.argv) > 3 else "map_dry.tsv"), "wb").write(out.encode("utf-8"))
