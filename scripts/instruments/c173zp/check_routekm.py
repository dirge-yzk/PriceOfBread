# (1549) c173zp 検算の台本：migration_s・xmig_s の routeKm だけが変わってよい。
# 使い方：python -I check_routekm.py <基準の tsv> <腕の tsv>   0＝宣言どおり・非 0＝不一致（最初の出力の行に理由）。
# 確かめる物：①行の数と見出しが同じ ②routeKm 以外の全ての列が全行で文字列まで一致 ③routeKm は数か nan・inf・-inf
# ④xmig_s は有限の routeKm が greatCircleKm 以上（相対 1e-9）。migration_s は座標の列が無いので有限か nan かだけ。
import sys, math

def read(p):
    with open(p, 'rb') as f:
        t = f.read().decode('utf-8')
    ls = [l for l in t.replace('\r\n', '\n').split('\n') if l != '']
    return ls[0].split('\t'), [l.split('\t') for l in ls[1:]]

def num(s):
    return {'nan': math.nan, 'inf': math.inf, '-inf': -math.inf}.get(s) if s in ('nan', 'inf', '-inf') else float(s)

def main():
    if len(sys.argv) != 3: print('引数は基準と腕の 2 本'); return 2
    hb, rb = read(sys.argv[1]); ha, ra = read(sys.argv[2])
    if hb != ha: print('見出しが違う'); return 1
    if 'routeKm' not in ha: print('routeKm の列が無い'); return 1
    if len(rb) != len(ra): print(f'行の数が違う {len(rb)} と {len(ra)}'); return 1
    k = ha.index('routeKm'); g = ha.index('greatCircleKm') if 'greatCircleKm' in ha else -1
    nfin = 0
    for n, (x, y) in enumerate(zip(rb, ra), 2):
        if len(x) != len(ha) or len(y) != len(ha): print(f'列の数が違う {n} 行'); return 1
        for c in range(len(ha)):
            if c != k and x[c] != y[c]: print(f'{n} 行・列 {ha[c]} が違う {x[c]} と {y[c]}'); return 1
        try: v = num(y[k])
        except Exception: print(f'{n} 行の routeKm が数でない {y[k]}'); return 1
        if v is None: print(f'{n} 行の routeKm が数でない'); return 1
        if math.isfinite(v):
            nfin += 1
            if v < 0: print(f'{n} 行の routeKm が負'); return 1
            if g >= 0 and v < num(y[g]) * (1 - 1e-9) - 1e-12: print(f'{n} 行の routeKm {v} が大圏 {y[g]} を下回る'); return 1
    print(f'一致 行 {len(ra)}・routeKm 有限 {nfin}')
    return 0

sys.exit(main())
