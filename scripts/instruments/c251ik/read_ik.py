# (1845) c251ik の読み手の台本（記録だけ＝採否の門にしない）：休眠の探しの順番の札の鍵を財の名へ替えた線の観測量。
# 呼び方：python -I -X utf8 scripts/instruments/c251ik/read_ik.py <ラベル>=<生のフォルダ> [<ラベル>=<生のフォルダ> ...]
#   最初のラベルを基準に、2 つ目より後を〈新÷基準〉で並べる（同じ種どうし・種は各フォルダの nation_s<種>.tsv から拾う）。
# 数える物（種ごと）：
#   idleShare  = tradeskip_s の rowIdle の和 ÷ rows の和（休眠で飛ばした買い手行の割合・M にだけある表＝S11 は空欄）
#   xImpQty    = nationgood_s の crossImportQty の全年・全国・全財の和（越境の輸入の量）
#   gdpLast    = nation_s の最後の四半期の nominalGdpPerYear の全国の和
#   popLastK   = nation_s の最後の四半期の totalPopulationK の全国の和
import sys, os, re, statistics
sys.stdout.reconfigure(newline='\n')   # LF

def cols(h): return {c: i for i, c in enumerate(h.rstrip('\r\n').split('\t'))}

def sum_cols(path, names):
    if not os.path.exists(path): return None
    out = [0.0] * len(names)
    with open(path, 'rb') as f:
        h = cols(f.readline().decode('utf-8'))
        if any(n not in h for n in names): return None
        ix = [h[n] for n in names]
        for ln in f:
            p = ln.decode('utf-8').rstrip('\r\n').split('\t')
            for k, i in enumerate(ix):
                try: out[k] += float(p[i])
                except (ValueError, IndexError): pass
    return out

def last_quarter(path):
    with open(path, 'rb') as f:
        h = cols(f.readline().decode('utf-8'))
        rows = [ln.decode('utf-8').rstrip('\r\n').split('\t') for ln in f]
    qi = h['quarter']; qmax = max(int(r[qi]) for r in rows if r[qi].lstrip('-').isdigit())
    g = p = 0.0
    for r in rows:
        if r[qi] == str(qmax):
            g += float(r[h['nominalGdpPerYear']]); p += float(r[h['totalPopulationK']])
    return g, p

def seed_stats(d, s):
    ts = sum_cols(os.path.join(d, f'tradeskip_s{s}.tsv'), ['rows', 'rowIdle'])
    ng = sum_cols(os.path.join(d, f'nationgood_s{s}.tsv'), ['crossImportQty'])
    g, p = last_quarter(os.path.join(d, f'nation_s{s}.tsv'))
    return {'idleShare': (ts[1] / ts[0] if ts and ts[0] > 0 else None), 'xImpQty': (ng[0] if ng else None), 'gdpLast': g, 'popLastK': p}

KEYS = ['idleShare', 'xImpQty', 'gdpLast', 'popLastK']
def fmt(x): return '' if x is None else (f'{x:.6f}' if abs(x) < 10 else f'{x:.6g}')

arms = [a.split('=', 1) for a in sys.argv[1:]]
res = {}
for lab, d in arms:
    seeds = sorted(int(m.group(1)) for m in (re.match(r'nation_s(\d+)\.tsv$', n) for n in os.listdir(d)) if m)
    res[lab] = {s: seed_stats(d, s) for s in seeds}
print('label\tseed\t' + '\t'.join(KEYS))
for lab, _ in arms:
    for s, st in res[lab].items(): print(f'{lab}\t{s}\t' + '\t'.join(fmt(st[k]) for k in KEYS))
print('# 平均（種の平均）と〈新÷基準〉（同じ種の比の平均・基準は最初のラベル）')
base = arms[0][0]
for lab, _ in arms:
    mean = [statistics.mean([st[k] for st in res[lab].values() if st[k] is not None]) if any(st[k] is not None for st in res[lab].values()) else None for k in KEYS]
    line = f'{lab}\tmean\t' + '\t'.join(fmt(x) for x in mean)
    if lab != base:
        rr = []
        for k in KEYS:
            v = [res[lab][s][k] / res[base][s][k] for s in res[lab] if s in res[base] and res[lab][s][k] is not None and res[base][s][k]]
            rr.append(statistics.mean(v) if v else None)
        line += '\tratio\t' + '\t'.join(fmt(x) for x in rr)
    print(line)
