# (1445) 問い3 の内訳（植民地格の州だけ＝cpop_s が書く州）：投資家の POP（popIndex 3）の四半期の行を 1870〜1950 で数える。
# 人数の段（<1 人・<1000 人・それ以上）×〈所得の精算 earnedSettle が負〉×〈工業レント industrialRentSettle が負〉×〈月初の貯蓄 0 以下〉×〈債務 debt>0〉×〈信用の入り inCredit>0〉。
# 引数：<raw> <out> <種の始め> <種の終わり>。出力：<out>/q4_cpop_s<種>.tsv（段ごとの数と和）
import sys, collections
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
for s in range(s0, s1 + 1):
    A = collections.defaultdict(lambda: [0] * 8 + [0.0] * 6)
    with open(f"{raw}/cpop_s{s}.tsv", encoding='utf-8') as f:
        h = next(f).rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        iy, ipi, ik, iss, isv, iin, iea, iir, ipd, idb, iorv, iol = (ix[k] for k in ('year', 'popIndex', 'popK', 'savingsStart', 'savings', 'inCreditPerQuarter', 'earnedSettlePerQuarter', 'industrialRentSettlePerQuarter', 'paidSettlePerQuarter', 'debt', 'ownerRevenuePerMonth', 'ownerLines'))
        for ln in f:
            c = ln.split('\t')
            if c[ipi] != '3': continue
            y = int(c[iy])
            if y < 1870: continue
            def g(i):
                try: v = float(c[i]); return v if v == v else 0.0
                except Exception: return 0.0
            k = g(ik); band = 0 if k < 1e-3 else 1 if k < 1 else 2
            a = A[band]; e = g(iea); ir = g(iir); pd = g(ipd)
            a[0] += 1; a[1] += e < 0; a[2] += ir < 0; a[3] += g(iss) <= 0; a[4] += g(idb) > 0; a[5] += g(iin) > 0; a[6] += g(iol) > 0; a[7] += (e < 0 and ir < 0)
            a[8] += e; a[9] += ir; a[10] += pd; a[11] += g(iin); a[12] += g(isv); a[13] += k
    with open(f"{out}/q4_cpop_s{s}.tsv", 'w', encoding='utf-8', newline='') as fo:
        fo.write("band\trows\tearnNeg\tindRentNeg\tsavStartLe0\tdebtPos\tinCreditPos\townerLinesPos\tearnNegAndIndRentNeg\tearnSum\tindRentSum\tpaidSum\tinCreditSum\tsavSum\tpopKSum\n")
        for b in sorted(A): fo.write(f"{['lt1person','lt1000','ge1000'][b]}\t" + '\t'.join(f"{v:.6g}" if isinstance(v, float) else str(v) for v in A[b]) + '\n')
    print('seed', s, 'done', flush=True)
