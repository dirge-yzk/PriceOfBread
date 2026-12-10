# (1762) ck の読み手と紙の台本（記録だけ・採否に使わない）。m1738/discread.py の [W][E][F][K] はそのまま呼び、d ごとの最初の解禁の年と知識の在庫の紙を足す。
#   python -I -X utf8 read_ck.py <基線の生> <腕の生> <種の起点> <種の数> [参照の比 w_ref（無ければ基線から解く）] [括弧のある世界の生 n1]
#   [D] disc_s の E 行（国が行を解いた）から、d＝(行の年代−1780)÷10 ごとに最初に解いた年（種ごとの最小・種の中央値・解いた種の数）。行の年代は clock_s の T 行から引く。
#   [P] 紙：知識の在庫 K＝Σ w'×月（w'＝W÷(平＋農＋W)・W＝clock_s の W 行・平と農＝labor_s の第 4 四半期の売れ高の和）を、
#       D＝K÷(120×w_ref)（十年の単位）にして、段 S＝(D÷d−1)÷幅＋0.5 が 1/2 に届く年（D≧d）を d ごとに（種ごと→中央値）。
#       隣の d の重なり：同じ 10 年の窓に入る d の数の最大（3 以上なら〈一斉に開く〉）。旧の時計（W≧W0·d）の同じ年も並べる。
import sys, os, runpy, statistics as st
B, A, SB, N = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
WREF = float(sys.argv[5]) if len(sys.argv) > 5 and sys.argv[5] not in ('', '-') else None
N1 = sys.argv[6] if len(sys.argv) > 6 else None
W0, WIDTH = 7854.08, 0.1
seeds = list(range(SB, SB + N))

sys.argv = [sys.argv[0], B, A, str(SB), str(N)]
runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'm1738', 'discread.py'), run_name='__main__')

def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    h = lines[0].split('\t')
    return [dict(zip(h, l.split('\t'))) for l in lines[1:] if l]

def med(xs):
    return st.median(xs) if xs else float('nan')

def decades(root, s):
    c = rows(os.path.join(root, f'clock_s{s}.tsv'))
    if c is None: return None
    return {x['row']: int(x['decade']) for x in c if x['kind'] == 'T'}

def first_by_d(root, s):
    dec = decades(root, s); e = rows(os.path.join(root, f'disc_s{s}.tsv'))
    if dec is None or e is None: return None
    out = {}
    for x in e:
        if x['kind'] != 'E' or x['row'] not in dec: continue
        d = (dec[x['row']] - 1780) // 10
        if d <= 0: continue
        y = int(x['year'])
        if d not in out or y < out[d]: out[d] = y
    return out

def traj(root, s):
    c = rows(os.path.join(root, f'clock_s{s}.tsv')); lb = rows(os.path.join(root, f'labor_s{s}.tsv'))
    if c is None or lb is None: return None
    W = {int(x['year']): float(x['worldTotalPerMonth']) for x in c if x['kind'] == 'W'}
    L = {}
    for x in lb:
        if int(x['quarter']) % 4 != 3: continue
        y = int(x['year']); L[y] = L.get(y, 0) + float(x['plainSoldPerMonth']) + float(x['farmSoldPerMonth'])
    return [(y, W[y], W[y] / (L[y] + W[y])) for y in sorted(W) if y in L and L[y] + W[y] > 0]

def dset(root):
    for s in seeds:
        dec = decades(root, s)
        if dec: return sorted({(v - 1780) // 10 for v in dec.values() if v > 1780})
    return []

print('\n[D] d ごとに最初に解いた年（E 行・種の中央値・解かない種は 9999・解いた種の数）')
ds = dset(B) or dset(A)
fb = {s: first_by_d(B, s) for s in seeds}; fa = {s: first_by_d(A, s) for s in seeds}
print('d\t旧\t新\t種(旧/新)')
for d in ds:
    vb = [f.get(d, 9999) for f in fb.values() if f is not None]; va = [f.get(d, 9999) for f in fa.values() if f is not None]
    print(f'{d}\t{med(vb)}\t{med(va)}\t{sum(v < 9999 for v in vb)}/{sum(v < 9999 for v in va)}')

def wref_of(root):
    vs = []
    for s in seeds:
        t = traj(root, s)
        if t: vs.append(med([r for _, _, r in t]))
    return med(vs)

def paper(root, lab, wref):
    per = {d: [] for d in ds}; old = {d: [] for d in ds}; kend = []
    for s in seeds:
        t = traj(root, s)
        if not t: continue
        k, yp = 0.0, 1783
        hit = {}; ohit = {}
        for y, w, r in t:
            k += r * 12 * (y - yp); yp = y
            D = k / (120 * wref)
            for d in ds:
                if d not in hit and D >= d: hit[d] = y
                if d not in ohit and w >= W0 * d: ohit[d] = y
        kend.append(k / (120 * wref))
        for d in ds:
            per[d].append(hit.get(d, 9999)); old[d].append(ohit.get(d, 9999))
    ys = {d: med(per[d]) for d in ds}
    print(f'  {lab}: 新（在庫 D≧d）' + ' '.join(f'd{d}:{ys[d]:g}' for d in ds))
    print(f'  {lab}: 旧（W≧W0·d） ' + ' '.join(f'd{d}:{med(old[d]):g}' for d in ds))
    fin = sorted(v for v in ys.values() if v < 9999)
    mx = max((sum(1 for v in fin if a <= v < a + 10) for a in fin), default=0)
    print(f'  {lab}: 同じ 10 年の窓に入る d の数の最大＝{mx}（3 以上なら一斉）・1950 年の末の D の中央値＝{med(kend):.2f}・種 {len(kend)}')
    return ys

if WREF is None:
    WREF = wref_of(B)
    print(f'\n[P] 紙（知識の在庫）：w_ref＝基線の種ごとの w\' の中央値の中央値＝{WREF:.6f}（引数で与えれば固定）')
else:
    print(f'\n[P] 紙（知識の在庫）：w_ref＝{WREF:.6f}（引数）')
paper(B, '基線', WREF)
paper(A, '腕', WREF)
if N1:
    paper(N1, 'n1', WREF)
print('  経路の確かめ（紙）：w\' を一律に 1.2 倍した基線の d の年（早まれば経済→知識の向き）')
_tr = traj
def traj(root, s, _f=_tr):
    t = _f(root, s)
    return None if t is None else [(y, w, r * 1.2) for y, w, r in t]
paper(B, '基線×1.2', WREF)
traj = _tr
