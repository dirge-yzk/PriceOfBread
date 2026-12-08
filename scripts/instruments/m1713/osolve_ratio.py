# (1713) 合流：os の解いた貸し÷名目 GDP の分布（c210os の v2 の中の申し送り・記録だけ・門にしない）。
#   python -X utf8 -I osolve_ratio.py <腕の生 ins> <種の起点> [種の数=10]
#   osolve_s<種>.tsv の loansAfterStock÷nominalGdpPerYear を国ごとに読み、>1・>0.5 の国×種の数・種ごとの >1 の国の数・上位 5 国（種をまたぐ中央）を出す。
#   あわせて repayablePredStock÷nominalGdpPerYear の中央と最大、zeroTargetMarketsCount÷marketsCount の和の比を出す。
import sys, os, statistics as st
ins = sys.argv[1]; sb = int(sys.argv[2]); n = int(sys.argv[3]) if len(sys.argv) > 3 else 10
rows = []; zero = 0; mk = 0; read = 0
for s in range(sb, sb + n):
    p = os.path.join(ins, f'osolve_s{s}.tsv')
    if not os.path.exists(p):
        print(f'種 {s}: osolve_s が無い'); continue
    read += 1
    lines = open(p, 'rb').read().decode('utf-8').replace('\r', '').split('\n')
    h = lines[0].split('\t'); ix = {k: i for i, k in enumerate(h)}
    for l in lines[1:]:
        if not l: continue
        c = l.split('\t')
        if c[ix['solvedFlag']] not in ('1', '1.0', 'True'): continue
        g = float(c[ix['nominalGdpPerYear']]); la = float(c[ix['loansAfterStock']]); rp = float(c[ix['repayablePredStock']])
        zero += int(float(c[ix['zeroTargetMarketsCount']])); mk += int(float(c[ix['marketsCount']]))
        if g > 0: rows.append((s, c[ix['nation']], la / g, rp / g))
print(f'読めた種 {read}/{n}・国×種 {len(rows)}')
if rows:
    r = [x[2] for x in rows]
    print(f'貸し÷GDP：>1 の国×種 {sum(1 for v in r if v > 1)}・>0.5 {sum(1 for v in r if v > 0.5)}・中央 {st.median(r):.3f}・最大 {max(r):.3f}')
    for s in range(sb, sb + n):
        rs = [x[2] for x in rows if x[0] == s]
        if rs: print(f'  種 {s}: 国 {len(rs)}・>1 {sum(1 for v in rs if v > 1)}')
    by = {}
    for x in rows: by.setdefault(x[1], []).append(x[2])
    top = sorted(((st.median(v), k) for k, v in by.items()), reverse=True)[:5]
    print('上位 5 国（種をまたぐ中央）：' + '・'.join(f'{k} {m:.2f}' for m, k in top))
    rp = [x[3] for x in rows]
    print(f'返せる額÷GDP：中央 {st.median(rp):.3f}・最大 {max(rp):.3f}')
if mk: print(f'需要 0 で在庫 0 に解けた市場 {zero}/{mk}（{zero / mk:.3f}）')
