# (2093) c310pq 突然変異μ5＝家内工業の紙の行の生産性を 0（バイトで読み書き・1 か所だけ）。
# 呼び方：python -I -X utf8 scripts/instruments/c310pq/mutate_pq.py <木の根> mu5
import sys
SIM = "PriceOfBread.SimCore/Simulation.cs"
old = "Productivity = d.Productivity * FullChainProductivityScale * HandcraftProductivityRatio,\n                Output = 30,"
new = "Productivity = gid == Catalog.PaperId ? 0.0 : d.Productivity * FullChainProductivityScale * HandcraftProductivityRatio,\n                Output = 30,"
root = sys.argv[1]
p = f"{root}/{SIM}"
b = open(p, "rb").read()
o, n = old.encode(), new.encode()
if b.count(o) != 1: sys.exit(f"置き換える字が {b.count(o)} か所")
open(p, "wb").write(b.replace(o, n)); print("mu5 当てた")
