# (2068) c305rp G2 の非有限の比べ：表×列ごとに非有限の行があるかを腕と基線（同じ種）で並べ、腕にだけある表×列を書く（記録）。
import sys, os, re, csv
arm, base, out = sys.argv[1], sys.argv[2], sys.argv[3]
pat = re.compile(r'^-?(nan|inf|infinity|∞)$', re.I)
def scan(root, fn):
    s = set()
    p = os.path.join(root, fn)
    if not os.path.exists(p): return None
    with open(p, encoding='utf-8', errors='replace', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r, [])
        for row in r:
            for i, v in enumerate(row):
                if pat.match(v.strip()): s.add(h[i] if i < len(h) else str(i))
    return s
lines = []; only = 0; files = 0
for fn in sorted(os.listdir(arm)):
    if not re.search(r'_s[12]\.tsv$', fn): continue
    files += 1
    a = scan(arm, fn); b = scan(base, fn)
    if b is None: lines.append(f'{fn}\t基線に無い表'); continue
    d = a - b
    if d: only += 1; lines.append(f'{fn}\t腕にだけ非有限の列\t' + ','.join(sorted(d)))
open(out, 'wb').write((f'# 比べた表 {files}・腕にだけ非有限の列がある表 {only}\n' + '\n'.join(lines) + '\n').encode('utf-8'))
print(files, only)
