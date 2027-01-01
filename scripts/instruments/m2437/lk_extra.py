# (2437) 線 c389lk（銀行の貸しの取り立ては、持ち手に翌月の食の代金と次の税を残す）の足しの読み。反証役 v2 の低 3 と [5] の予言のため。全て記録だけ・門ではない。腕の前に数え方を決めた。読むだけ。
#   python -I -X utf8 lk_extra.py <基線の畳んだ表の並び> <線の畳んだ表の並び>   （表＝fxloankeep/read_loankeep.py fold の出力・コンマ区切り・種 1〜10）
# F＝首都の資本家が翌月に払う食の代金・底＝食の直前の貯蓄の四半期の最小・稼ぎが足りない＝稼ぎ < F÷.95＋所得税（read_loankeep.py の judge と同じ式）。死の単位は千人（種の和）。
import collections as C, math, sys
def F(x):
    try: return float(x)
    except ValueError: return math.nan
def band(y): return '〜1849' if y < 1850 else '1850〜1899' if y < 1900 else '1900〜'
def rd(ps):
    o = C.Counter(); H = C.Counter(); D = C.Counter(); per = []
    for p in ps.split(','):
        n = C.Counter()
        with open(p, encoding='utf-8') as f:
            f.readline()
            for l in f:
                a = l.rstrip('\n').split('\t'); y = int(a[1]); K, E, L, f1, hm, rp, fam, tr, bs, hd = map(F, a[3:]); n['国×四半期'] += 1; o['首都の資本家の死', band(y)] += fam
                if not (K > 1e-3 and f1 == f1 and hm < math.inf): continue
                fd = f1 * K; T = tr * E if tr == tr else 0.0; s = '稼ぎが足りない' if E < fd / .95 + T else '稼ぎは足りる'; h = hd == hd and hd > 0
                if h: n['縛った'] += 1; H[a[2]] += 1; o['縛った四半期', band(y)] += 1; o['縛った四半期', s] += 1; o['縛った四半期のうち死の在る数', s] += fam > 0; o['縛った四半期の死', s] += fam
                if hm < .8 * fd: n['底 .8F 未満'] += 1; o['底 .8F 未満', s] += 1; o['底 .8F 未満の死', s] += fam; o['底 .8F 未満のうち縛った', s] += h; D[a[2]] += fam if s == '稼ぎは足りる' else 0
                if fam > 0: o['死の在る四半期', s] += 1; o['死', s] += fam; o['死・底が F 以上', s] += fam if hm >= fd else 0
        per.append((n['縛った'], n['底 .8F 未満'], n['国×四半期']))
    return o, H, D, per
if __name__ == '__main__':
    X, Y = rd(sys.argv[1]), rd(sys.argv[2])
    print('量\t分け\t基線\t線')
    for k in sorted(set(X[0]) | set(Y[0])): print(*k, f'{X[0][k]:.5g}', f'{Y[0][k]:.5g}', sep='\t')
    print('種ごとの（縛った・底 .8F 未満・国×四半期）：基線', X[3], '線', Y[3], sep='\t')
    print('縛った四半期の多い国（線）', *(f'{n} {v}' for n, v in Y[1].most_common(12)), sep='\t')
    for nm, z in (('基線', X), ('線', Y)): print(f'稼ぎは足りるのに底 .8F 未満の死の多い国（{nm}・千人）', *(f'{n} {v:.3g}' for n, v in z[2].most_common(8)), sep='\t')
