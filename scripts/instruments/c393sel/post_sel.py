# (2448) c393sel 世界の数の畳み。scripts/instruments/c379ob/post_ob.py の表（wq・ny・fam・ng・hol・jmp・me・fd・chk）をそのまま作り、次の 3 つを足す。
#   md 種×10 年：本国の州の商人の先月の手取り（merch_s の merchSettledPerMonth・四半期の 2 か月目）の、正の和 take と負の和 loss（国の物価で割る）
#   rc 種×四半期の終わりの 1 か月：越境の成約の額の世界の和（nation_s の exportsPerClearing・金建て）÷世界の物価（国の物価×為替を実質の産出で重み付けした平均）
#   vo 種×表の在る年：値段の揺れ＝州×財×月の〈値段÷基準〉の対数の上から 10% と下から 10% の幅（pband_s の Priced の 2 列）の、需要の量×基準の値段の重みの平均
#   使い方：python -I -X utf8 post_sel.py <生の置き場> <先の場所> [種,種…]
import collections as C, glob, math, os, re, sys
from multiprocessing import Pool
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'c379ob'))
import post_ob as P
HEAD = {**{k: v for k, v in P.HEAD.items() if k != 'ob'}, 'md': ['s', 'decade', 'take', 'loss'], 'rc': ['s', 'q', 'recv'], 'vo': ['s', 'year', 'spread']}
def rows(D, t, s):
    with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        k = {c: i for i, c in enumerate(f.readline().rstrip('\r\n').split('\t'))}
        for l in f: yield k, l.rstrip('\r\n').split('\t')
def num(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if math.isfinite(v) else 0.0
def one(a):
    D, s, ref = a; s, R = P.one((D, s)); R.pop('ob'); pl = {}; W = C.defaultdict(lambda: [0.0] * 3)
    for k, v in rows(D, 'nation', s):
        q = int(v[k['quarter']])
        if q < 0: continue
        p = num(v[k['priceLevel']]); pl[q, v[k['nation']]] = p; e = W[q]; g = num(v[k['realGdpPerYear']]); e[0] += num(v[k['exportsPerClearing']]); e[1] += g * p * num(v[k['fxRate']]); e[2] += g
    M = C.defaultdict(lambda: [0.0] * 2)
    for k, v in rows(D, 'merch', s):
        q = int(v[k['quarter']])
        if q < 0 or v[k['tier']] not in ('Core', 'Integrated') or not num(v[k['merchantK']]) > 1e-6: continue
        p = pl.get((q, v[k['nation']]), 0.0); x = num(v[k['merchSettledPerMonth']])
        if p > 0: M[(1783 + q // 4) // 10 * 10][x < 0] += abs(x) / p
    V = C.defaultdict(lambda: [0.0] * 2)
    for k, v in rows(D, 'pband', s):
        lo, hi, d = num(v[k['lnPriceOverRefPlP10Priced']]), num(v[k['lnPriceOverRefPlP90Priced']]), num(v[k['demandQtyYear']]) * ref.get(v[k['good']], 0.0)
        if num(v[k['pricedMonths']]) > 0: e = V[int(v[k['year']])]; e[0] += d * (hi - lo); e[1] += d
    R['md'] = [(d, *e) for d, e in sorted(M.items())]; R['rc'] = [(q, e[0] * e[2] / e[1]) for q, e in sorted(W.items()) if e[1] > 0]; R['vo'] = [(y, e[0] / e[1]) for y, e in sorted(V.items()) if e[1] > 0]
    return s, R
if __name__ == '__main__':
    from read_ob import REF
    D, OUT = sys.argv[1:3]; Z = sorted(int(re.search(r'_s(\d+)\.tsv$', p).group(1)) for p in glob.glob(D + '/nation_s*.tsv')); Z = [s for s in Z if len(sys.argv) < 4 or str(s) in sys.argv[3].split(',')]; assert Z, '生が無い'; os.makedirs(OUT, exist_ok=True)
    O = {t: open(f'{OUT}/{t}.tsv.tmp{os.getpid()}', 'w', encoding='utf-8', newline='\n') for t in HEAD}   # (2453) 全部書いてから置き換える
    for t, f in O.items(): f.write('\t'.join(HEAD[t]) + '\n')
    with Pool(int(os.environ.get('POST_POOL', '4'))) as p:
        for s, R in p.imap(one, [(D, s, REF) for s in Z]):
            for t, f in O.items(): f.write(''.join('\t'.join([str(s), *('%.12g' % x if isinstance(x, float) else str(x) for x in v)]) + '\n' for v in R[t]))
            print('種', s, {t: len(v) for t, v in R.items()}, flush=True)
    for t, f in O.items(): f.close(); os.replace(f.name, f'{OUT}/{t}.tsv')
