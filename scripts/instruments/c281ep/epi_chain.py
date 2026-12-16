# (1965) 線 c281ep の紙の台本：国をまたぐ疫病の飛び火（epi_s の origin=1）を種ごとに数える。
# 使い方: python -I -X utf8 epi_chain.py <基線の生> [<腕の生>] [種の起点=1] [種の数=10]
#   基線だけ: 種ごとに 飛び火の件数・同じ年に 2 国以上が飛び火で発症した年の数（差の出どころの上限）・10 年ごとの件数（記録）
#   腕も渡す: 加えて 年ごとの〈飛び火で発症した国の集まり〉が基線と違う年の数と最初の年、腕の 10 年ごとの件数
# origin の符号は World.TriggerEpidemic の transmitted（1＝伝わった発症・0＝国内の発生・2＝国内の二次の州）。
import sys, os, collections

def load(d, s):
    p = os.path.join(d, f"epi_s{s}.tsv")
    if not os.path.exists(p): return None
    by = collections.defaultdict(list)
    with open(p, encoding="utf-8") as f:
        hdr = f.readline().rstrip("\n").split("\t")
        iy, inat, io = hdr.index("year"), hdr.index("nation"), hdr.index("origin")
        for ln in f:
            c = ln.rstrip("\n").split("\t")
            if c[io] == "1": by[int(c[iy])].append(c[inat])
    return by

def dec(by):
    d = collections.Counter()
    for y, ns in by.items(): d[y // 10 * 10] += len(ns)
    return d

base = sys.argv[1]
arm = sys.argv[2] if len(sys.argv) > 2 and sys.argv[2] != "-" else None
s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
k = int(sys.argv[4]) if len(sys.argv) > 4 else 10
tot = collections.Counter(); totA = collections.Counter()
print("seed\ttransmitted\tyears_ge2\tmax_in_year" + ("\tarm_transmitted\tdiff_years\tfirst_diff_year" if arm else ""))
for s in range(s0, s0 + k):
    b = load(base, s)
    if b is None: print(f"{s}\tMISSING"); continue
    n = sum(len(v) for v in b.values()); ge2 = sum(1 for v in b.values() if len(v) >= 2)
    mx = max((len(v) for v in b.values()), default=0)
    tot += dec(b)
    row = f"{s}\t{n}\t{ge2}\t{mx}"
    if arm:
        a = load(arm, s)
        if a is None: row += "\tMISSING"
        else:
            ys = sorted(set(b) | set(a))
            diff = [y for y in ys if sorted(b.get(y, [])) != sorted(a.get(y, []))]
            totA += dec(a)
            row += f"\t{sum(len(v) for v in a.values())}\t{len(diff)}\t{diff[0] if diff else '-'}"
    print(row)
print("decade\tbase_total" + ("\tarm_total" if arm else ""))
for d in sorted(set(tot) | set(totA)):
    print(f"{d}\t{tot[d]}" + (f"\t{totA[d]}" if arm else ""))
