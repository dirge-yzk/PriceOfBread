# (1467) c158is 読むだけ：0 になった四半期の貯蓄が、直前に積まれた外資（流入）と同じ大きさか。引数 <raw（使わない）> <out> <種の始め> <種の終わり>
import sys, csv, os, collections
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
K = {('ペルシャ', 4), ('ペルシャ', 5), ('ペルシャ', 7), ('オヨ帝国', 3), ('オヨ帝国', 4), ('オヨ帝国', 8), ('ボルヌ帝国', 1), ('朝鮮', 3), ('マイソール', 4), ('ネパール', 7), ('モロッコ', 8)}
def f(x):
    try: return float(x)
    except Exception: return float('nan')
allr = []; kr = collections.defaultdict(list)
for s in range(s0, s1 + 1):
    prev = {}
    for x in csv.DictReader(open(os.path.join(out, f'join_s{s}.tsv'), encoding='utf-8', newline=''), delimiter='\t'):
        n = x['nation']; q = int(x['quarter'])
        fci0, fr, wd, inv, aft = f(x['fci0']), f(x['flightReq']), f(x['writeDown']), f(x['invSav']), f(x['invSavAfter'])
        fr = fr if fr == fr else 0.0; wd = wd if wd == wd else 0.0
        if fci0 != fci0: fci0 = f(x['fci'])
        pv = prev.get(n)
        if pv and pv[0] == q - 1 and int(x['year']) >= 1870 and inv > 0 and aft <= 1e-9 * inv:
            r = max(0.0, fci0 - pv[1]) / (inv + fr)      # 流入÷（配当の時点の貯蓄＋逃避の請求）
            allr.append(r)
            if (n, s) in K: kr[(n, s)].append(r)
        prev[n] = (q, fci0 - fr - wd)
qq = lambda v, p: sorted(v)[int(p * len(v))]
with open(os.path.join(out, 'q5_loop_check.txt'), 'w', encoding='utf-8') as o:
    o.write('空になった国×四半期（1870〜1950）で、前の四半期の後に積まれた外資（流入）÷（配当の時点の貯蓄＋逃避の請求）\n')
    o.write(f'  全ての国 n={len(allr)} p10={qq(allr, .1):.3f} 中央={qq(allr, .5):.3f} p90={qq(allr, .9):.3f} 0.5 以上の割合={sum(1 for v in allr if v >= 0.5) / len(allr):.3f}\n')
    for k in sorted(kr): v = kr[k]; o.write(f'  {k[0]}#s{k[1]} n={len(v)} 中央={qq(v, .5):.3f} 0.5 以上={sum(1 for z in v if z >= 0.5) / len(v):.3f}\n')
