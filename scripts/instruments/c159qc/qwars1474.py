# (1474) c159qc 記録：清が加わった戦争の数（wars_s の sideA・sideB に清の名を含む行）と、清の側の戦争の月の和を種ごとに。門ではない。
# 使い方: python qwars1474.py <名>=<生のフォルダ> ...
import csv, sys, os, statistics
csv.field_size_limit(10**9)
for a in sys.argv[1:]:
    nm, d = a.split("=", 1); cnt = []; mon = []
    for s in range(1, 11):
        p = os.path.join(d, f"wars_s{s}.tsv")
        if not os.path.exists(p): continue
        with open(p, encoding="utf-8", newline="") as f:
            r = csv.DictReader(f, delimiter="\t"); c = 0; m = 0.0
            for row in r:
                if "清" in row["sideA"] or "清" in row["sideB"]:
                    c += 1; m += float(row["months"] or 0)
        cnt.append(c); mon.append(m)
    print(f"{nm}\t種 {len(cnt)}\t清の戦争の数 {cnt}\t中央 {statistics.median(cnt)}\t月の和の中央 {statistics.median(mon):.0f}")
