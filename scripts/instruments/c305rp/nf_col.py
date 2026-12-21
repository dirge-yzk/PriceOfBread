import sys, csv, re
pat = re.compile(r'^-?(nan|inf|infinity|∞)$', re.I)
col = sys.argv[1]
for p in sys.argv[2:]:
    n = 0; tot = 0; ex = None
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); i = h.index(col)
        for row in r:
            tot += 1
            if i < len(row) and pat.match(row[i].strip()):
                n += 1
                if ex is None: ex = row[:4]
    print(p.split('/')[-2], p.split('/')[-1], col, n, tot, ex)
