# (1845) c251ik：WriterRatchetTests の計算量の宣言の表（+2%／−10%）に、使い捨ての木の 40 四半期の実測（IkProbe の cost40_*.tsv）を当てる紙の台本。
# 呼び方：python -I -X utf8 scripts/instruments/c251ik/ratchet_pred.py <MultiNationSim.cs> <WriterRatchetTests.cs> <cost40_*.tsv>...
import re, sys
sys.stdout.reconfigure(newline='\n')   # LF
ms = open(sys.argv[1], encoding='utf-8-sig').read()
blk = ms[ms.index('public static class CostLedger'):]
blk = blk[:blk.index('public static readonly string[] Names')]
idx = {m.group(1): int(m.group(2)) for m in re.finditer(r'(\w+)\s*=\s*(\d+)', blk)}
decl = {}
for ln in open(sys.argv[2], encoding='utf-8-sig'):
    m = re.match(r'\s*\[InlineData\(CostLedger\.(\w+),\s*(\d+)L\)', ln)
    if m: decl[m.group(1)] = int(m.group(2))
runs = []
for p in sys.argv[3:]:
    rows = [l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8')][1:]
    runs.append((p.rsplit('/', 1)[-1], [int(r[1]) for r in rows[1:]]))   # rows[0] は CntIdleSkips
print('item\tdeclared\t' + '\t'.join(f'{n}\tratio\tverdict' for n, _ in runs))
for name, d in sorted(decl.items(), key=lambda kv: idx[kv[0]]):
    out = [name, str(d)]
    for _, v in runs:
        x = v[idx[name]]; r = x / d
        out += [str(x), f'{r:.4f}', 'UP' if r > 1.02 else ('DOWN' if r < 0.90 else 'ok')]
    print('\t'.join(out))
