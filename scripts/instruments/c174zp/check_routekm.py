# (1555) c174zp 検算の台本：migration_s・xmig_s の routeKm だけが変わってよい（m1549 の台本の書き直し・2026-12-03 の事前登録 [0] 改め 2）。
# 使い方：python -I check_routekm.py <基準の tsv> <腕の tsv>   0＝宣言どおり・非 0＝不一致（最初の出力の行に理由）。最後の行に数を名乗る。
# routeKm の意味＝清算と同じ費用の距離（PairKmCore の値・換算の km）。大圏を下回る行がありうる＝〈大圏以上〉は検査しない（行の数を名乗るだけ）。
# 確かめる物：
#  (a) 見出し・行の数・routeKm 以外の全ての列が全行で文字列まで一致。
#  (b) routeKm は数か nan・inf・-inf。有限の値は負でない。
#  (c) 四半期ごとに、routeKm が nan でない行の端点の州の集まり S（清算の写しにある州）を作る。nan の行は両端のどちらかが S の外（写しにある州の組が nan なら失敗）。
#  (d) 腕の有限の行が 0 なら失敗。nan でない行の割合が基準の割合の 99% 未満でも失敗（全て nan・ほぼ nan で通さない）。有限の行の割合が 0.5 未満でも失敗（全て inf で通さない）。
#      inf は〈清算に道が無い組〉の正当な値（極北・島など。種 1 で migration_s 2.8%・xmig_s 1.5%＝(1555) 事前登録 [6]）＝有限に数えない・失敗にもしない。
#  (e) 有限・nan・inf・大圏割れの行の数を 1 行で名乗る。
import sys, math

def read(p):
    with open(p, 'rb') as f:
        t = f.read().decode('utf-8')
    ls = [l for l in t.replace('\r\n', '\n').split('\n') if l != '']
    return ls[0].split('\t'), [l.split('\t') for l in ls[1:]]

def num(s):
    if s in ('nan', 'inf', '-inf'): return {'nan': math.nan, 'inf': math.inf, '-inf': -math.inf}[s]
    return float(s)

def share(rows, k, finite=True):   # finite=True＝有限の割合・False＝nan でない割合（inf を含む）
    n = 0
    for r in rows:
        try:
            v = num(r[k])
            if (math.isfinite(v) if finite else not math.isnan(v)): n += 1
        except Exception: pass
    return n / len(rows) if rows else 0.0

def main():
    if len(sys.argv) != 3: print('引数は基準と腕の 2 本'); return 2
    hb, rb = read(sys.argv[1]); ha, ra = read(sys.argv[2])
    if hb != ha: print('見出しが違う'); return 1
    if 'routeKm' not in ha: print('routeKm の列が無い'); return 1
    if len(rb) != len(ra): print(f'行の数が違う {len(rb)} と {len(ra)}'); return 1
    k = ha.index('routeKm'); g = ha.index('greatCircleKm') if 'greatCircleKm' in ha else -1
    qi = ha.index('quarter'); fi = ha.index('fromRegion'); ti = ha.index('toRegion')
    nfin = nnan = ninf = nbelow = 0
    vals = []
    for n, (x, y) in enumerate(zip(rb, ra), 2):
        if len(x) != len(ha) or len(y) != len(ha): print(f'列の数が違う {n} 行'); return 1
        for c in range(len(ha)):
            if c != k and x[c] != y[c]: print(f'{n} 行・列 {ha[c]} が違う {x[c]} と {y[c]}'); return 1
        try: v = num(y[k])
        except Exception: print(f'{n} 行の routeKm が数でない {y[k]}'); return 1
        vals.append(v)
        if math.isnan(v): nnan += 1
        elif math.isinf(v): ninf += 1
        else:
            nfin += 1
            if v < 0: print(f'{n} 行の routeKm が負 {v}'); return 1
            if g >= 0 and v < num(y[g]) * (1 - 1e-9) - 1e-12: nbelow += 1
    S = set()
    for y, v in zip(ra, vals):
        if not math.isnan(v): S.add((y[qi], y[fi])); S.add((y[qi], y[ti]))
    for n, (y, v) in enumerate(zip(ra, vals), 2):
        if math.isnan(v) and (y[qi], y[fi]) in S and (y[qi], y[ti]) in S:
            print(f'{n} 行：両方の州が写しにあるのに routeKm が nan（四半期 {y[qi]}・{y[fi]}→{y[ti]}）'); return 1
    sa, sb = share(ra, k, False), share(rb, k, False); fa = share(ra, k)
    msg = f'行 {len(ra)}・有限 {nfin}・nan {nnan}・inf {ninf}・大圏割れ {nbelow}（記録だけ）・非 nan の割合 {sa:.6f}（基準 {sb:.6f}）・有限の割合 {fa:.6f}'
    if len(ra) > 0 and nfin == 0: print('有限の routeKm が 0 行＝全て nan か inf ' + msg); return 1
    if sa < 0.99 * sb: print('nan でない行の割合が基準の 99% 未満 ' + msg); return 1
    if fa < 0.5: print('有限の行の割合が 0.5 未満 ' + msg); return 1
    print('一致 ' + msg)
    return 0

sys.exit(main())
