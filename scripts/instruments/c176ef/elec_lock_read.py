# (1564) c176ef 電化の錠を外す（ElecFillIrreversibility 1→0）の紙の台本（記録・門ではない＝門は単体の機構の試験 ElecFillLockOffTests と合流の M・S11 の止める線）。
# 呼び方：python scripts/instruments/c176ef/elec_lock_read.py <基線の生> <腕の生> <種の起点> <種の数> <出力のフォルダ>
#   基線と腕に同じフォルダを渡すと、旗 0（何もしない実装）の盤面＝新÷旧が全て 1・一致の種が全て〈一致〉になる。
# 読む表：disc_s<種>.tsv（電力の財の解禁に当たる発見＝行の名に 火力・水力・タービン・発電）・factory_s<種>.tsv（elecFillMeanShare）・capinv_s<種>.tsv（elecWantSum・gridCapacitySum・無ければ飛ばす）。
# エンジンの関数を呼ばない（表を自分で読む）。
import csv, sys, os, hashlib, glob

KEYS = ('火力', '水力', 'タービン', '発電')


def first_disc(d, s):
    p = os.path.join(d, f'disc_s{s}.tsv')
    if not os.path.exists(p):
        return None, ''
    first, nat = None, ''
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); next(r)
        for x in r:
            if len(x) > 4 and any(k in x[4] for k in KEYS):
                y = int(x[2])
                if first is None or y < first:
                    first, nat = y, x[3]
    return first, nat


def fac(d, s):
    """国×四半期の電化率（elecFillMeanShare）。戻り：{(uid,q):(year,nation,fill)}"""
    p = os.path.join(d, f'factory_s{s}.tsv')
    out = {}
    if not os.path.exists(p):
        return None
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r)
        iq, iy, iu, inat, ie = h.index('quarter'), h.index('year'), h.index('nationUid'), h.index('nation'), h.index('elecFillMeanShare')
        for x in r:
            try:
                out[(x[iu], int(x[iq]))] = (int(x[iy]), x[inat], float(x[ie]))
            except (ValueError, IndexError):
                pass
    return out


def cap(d, s):
    p = os.path.join(d, f'capinv_s{s}.tsv')
    out = {}
    if not os.path.exists(p):
        return None
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r)
        iq, iu, iw, ic = h.index('quarter'), h.index('nationUid'), h.index('elecWantSum'), h.index('gridCapacitySum')
        for x in r:
            try:
                out[(x[iu], int(x[iq]))] = (float(x[iw]), float(x[ic]))
            except (ValueError, IndexError):
                pass
    return out


def stats(fc, cp):
    pos = drop = 0; dsum = 0.0; mx = 0.0; psum = 0.0; short = 0
    if fc is None:
        return None
    for (u, q), (y, n, e) in fc.items():
        if e > 0:
            pos += 1; psum += e; mx = max(mx, e)
        prev = fc.get((u, q - 1))
        if prev is not None and prev[2] > 0 and e < prev[2]:
            drop += 1; dsum += prev[2] - e
    if cp is not None:
        for (u, q), (w, c) in cp.items():
            if w > 0 and c < w:
                short += 1
    # (1564) 反証役の指摘（中）：上がり下がりを繰り返す国＝連続する四半期の歩みの向きが 4 回以上反転した国の数（picked の国だけが毎四半期の行を持つ・記録）
    seq = {}
    for (u, q), (y, n, e) in fc.items():
        prev = fc.get((u, q - 1))
        if prev is not None and (e > 0 or prev[2] > 0) and e != prev[2]:
            seq.setdefault(u, []).append((q, 1 if e > prev[2] else -1))
    osc = 0
    for u, v in seq.items():
        v.sort()
        if sum(1 for i in range(1, len(v)) if v[i][1] != v[i - 1][1]) >= 4:
            osc += 1
    return dict(pos=pos, drop=drop, dsum=dsum, mx=mx, mean=(psum / pos if pos else 0.0), short=(short if cp is not None else None), osc=osc)


def seed_hash(d, s):
    h = hashlib.sha256(); n = 0
    for p in sorted(glob.glob(os.path.join(d, f'*_s{s}.tsv'))):
        with open(p, 'rb') as f:
            h.update(os.path.basename(p).encode()); h.update(f.read())
        n += 1
    return h.hexdigest()[:16], n


def ny(fc, out, tag, s):
    acc = {}
    for (u, q), (y, n, e) in fc.items():
        a = acc.setdefault((u, n, y), [0.0, 0])
        a[0] += e; a[1] += 1
    for (u, n, y), (t, k) in sorted(acc.items(), key=lambda z: (z[0][2], z[0][1])):
        if t > 0:
            out.write(f'{tag}\t{s}\t{n}\t{y}\t{t / k:.6g}\n')


def main():
    sys.stdout.reconfigure(encoding='utf-8', newline='\n')
    base, arm, s0, n, od = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]), sys.argv[5]
    os.makedirs(od, exist_ok=True)
    nyf = open(os.path.join(od, f'elec_ny_s{s0}.tsv'), 'w', encoding='utf-8', newline='\n')
    nyf.write('側\t種\t国\t年\t電化率の年平均\n')
    print('種\t電力の最初の発見（旧｜新）\t電化率が正の国×四半期（旧｜新）\t前の四半期より下がった件（旧｜新）\t下がった量の和（旧｜新）\t正の平均（旧｜新）\t最大（旧｜新）\t望み＞容量の国×四半期（旧｜新）\t向きが4回以上反転した国（旧｜新）\t全表の一致')
    ndisc = [0, 0]
    for s in range(s0, s0 + n):
        fo, fa = fac(base, s), fac(arm, s)
        if fo is None or fa is None:
            print(f'{s}\t表なし'); continue
        so, sa = stats(fo, cap(base, s)), stats(fa, cap(arm, s))
        do, da = first_disc(base, s), first_disc(arm, s)
        if do[0] is not None: ndisc[0] += 1
        if da[0] is not None: ndisc[1] += 1
        ho, hn = seed_hash(base, s), seed_hash(arm, s)
        same = '一致' if ho == hn else '不一致'
        print(f'{s}\t{do[0]} {do[1]}｜{da[0]} {da[1]}\t{so["pos"]}｜{sa["pos"]}\t{so["drop"]}｜{sa["drop"]}\t{so["dsum"]:.4g}｜{sa["dsum"]:.4g}\t'
              f'{so["mean"]:.4g}｜{sa["mean"]:.4g}\t{so["mx"]:.4g}｜{sa["mx"]:.4g}\t{so["short"]}｜{sa["short"]}\t{so["osc"]}｜{sa["osc"]}\t{same}（{ho[1]} 表）')
        ny(fo, nyf, '旧', s); ny(fa, nyf, '新', s)
    nyf.close()
    print(f'電力の発見のあった種：旧 {ndisc[0]}/{n}・新 {ndisc[1]}/{n}')


main()
