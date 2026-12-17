# (1997) c287hc：keep_1994/base_ins の fiscal_s の govBondRatePerYear から、外国の利回り比 0.04÷max(1e-9, 金利) の最大を数える（読むだけ）
import sys, glob, os
d = sys.argv[1]; best = (0.0, None); n = 0; over = 0
for f in sorted(glob.glob(os.path.join(d, 'fiscal_s*.tsv'))):
    with open(f, encoding='utf-8') as fh:
        hdr = fh.readline().rstrip('\n').split('\t'); i = hdr.index('govBondRatePerYear')
        for line in fh:
            c = line.rstrip('\n').split('\t')
            try: r = float(c[i])
            except (ValueError, IndexError): continue
            n += 1; x = 0.04 / max(1e-9, r)
            if x > 3.0: over += 1
            if x > best[0]: best = (x, (os.path.basename(f), c[:4], r))
print(f'rows={n} max_ratio={best[0]:.6f} over3={over} at={best[1]}')
