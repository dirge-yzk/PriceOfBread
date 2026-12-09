# (1743) c221xp 突然変異の置き換え（バイトで読み書き＝CR と BOM を保つ）。引数：<木> <ファイル|@|旧|@|新[|@|ファイル|@|旧|@|新 ...]>
import sys, os
root, spec = sys.argv[1], sys.argv[2]
parts = spec.split("|@|")
assert len(parts) % 3 == 0, "3 つ組でない"
for i in range(0, len(parts), 3):
    p = os.path.join(root, parts[i]); a = parts[i + 1].encode("utf-8"); b = parts[i + 2].encode("utf-8")
    d = open(p, "rb").read()
    if d.count(a) != 1: sys.exit(f"旧の字が 1 か所でない：{parts[i]} {d.count(a)}")
    open(p, "wb").write(d.replace(a, b))
