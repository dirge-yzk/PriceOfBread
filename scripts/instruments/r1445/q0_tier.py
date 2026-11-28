# (1445) 1900 年の最初の四半期の州の tier と人口（region_s）→ <out>/tier1900.tsv（r1437 の q1b・q1c が読む形）
import sys
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
with open(f"{out}/tier1900.tsv", 'w', encoding='utf-8', newline='') as fo:
    for s in range(s0, s1 + 1):
        q0 = None
        with open(f"{raw}/region_s{s}.tsv", encoding='utf-8') as f:
            next(f)
            for ln in f:
                c = ln.split('\t')
                if c[1] != '1900': continue
                if q0 is None: q0 = c[0]
                if c[0] != q0: break
                fo.write(f"{s}\t{c[3]}\t{c[4]}\t{c[5]}\t{c[7]}\n")
