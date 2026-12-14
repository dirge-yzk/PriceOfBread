# (1873) c258dg 削除の束 γ の記録の台本（海上保険・運河の通行料と配当・ダイナマイトを火薬へ・クロムを消す）。
# 使い方：python -I -X utf8 read_dg.py <基線の生> <腕の生 または -> <種の起点 1 か 11> [種の数 10] [--prem-line N]
#   --prem-line N＝基線の flow_s の BilateralMarket.cs の行 N（保険料の受け取り＝giveIncome）を数える（m1872 は 1216）。腕は保険料の行が無いので 0。
# 数える物（種ごとの値の和を種の数で割った平均・年は表の書く年）：
#   1 越境の輸入の量（nationgood crossImportQty の全財の和）と海路の成約の額（trroute routeCode=1 の valueGoldPerYear）
#   2 国庫の OtherIn と OtherOut（treasledger・全ての国・その年の 4 四半期の和）＝通行料は OtherOut→OtherIn で動いていた
#   3 スエズとパナマの開通の年（canal_s・種ごと）
#   4 革の産出（nationgood producedQty）と製法ごとの割合（recipeout outputSum）
#   5 火薬の産出と製法ごとの割合（ダイナマイトは基線では別の財＝その産出も並べる）
#   6 鉱山の増強材の買い（ppower の iron・gunpowder・dynamite の BoostEstQty）
#   7 戦争の行（wars_s の行の数・記録だけ）
#   8 保険料の受け取り（flow_s の BilateralMarket.cs:<prem-line> giveIncome の amountPerMonth×3 の年の和）
#   9 火薬・硝石・弾薬の需要の量（nationgood demandQty の全国の和）と値（priceMeanGold の需要の量で重みを付けた国の平均）
#     ＝6 の増強材は計器の見込み（解禁と採算の門を通さない）なので、鉱山の火薬の実際の需要と値の経路はこの行で読む（事前登録の追記 [11]）。
# エンジンの関数は呼ばない（生の表だけを読む）。
import sys, os, csv
from collections import defaultdict

args = [a for a in sys.argv[1:]]
prem_line = None
if '--prem-line' in args:
    i = args.index('--prem-line'); prem_line = args[i + 1]; del args[i:i + 2]
base, arm, s0 = args[0], args[1], int(args[2])
ns = int(args[3]) if len(args) > 3 else 10
seeds = list(range(s0, s0 + ns))
YEARS = [1800, 1830, 1850, 1870, 1900, 1920, 1940]


def rows(d, t, s):
    p = os.path.join(d, f'{t}_s{s}.tsv')
    if not os.path.exists(p):
        return None
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r, None)
        if h is None:
            return None
        ix = {k: j for j, k in enumerate(h)}
        out = []
        for row in r:
            if len(row) == len(h):
                out.append((ix, row))
        return out


def fnum(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except ValueError:
        return 0.0


def read(d, pl):
    if d == '-':
        return None
    R = {'imp': defaultdict(float), 'impv': defaultdict(float),'sea': defaultdict(float), 'oin': defaultdict(float), 'oout': defaultdict(float),
         'canal': [], 'prod': defaultdict(float), 'rec': defaultdict(float), 'boost': defaultdict(float),
         'wars': 0, 'prem': defaultdict(float), 'miss': [], 'notab': set(),
         'dq': defaultdict(float), 'pw': defaultdict(float)}
    for s in seeds:
        ng = rows(d, 'nationgood', s)
        if ng is None:
            R['miss'].append(s); continue
        for ix, r in ng:
            y = int(r[ix['year']])
            R['imp'][y] += fnum(r[ix['crossImportQty']])
            R['impv'][y] += fnum(r[ix['crossImportValue']])
            g = r[ix['good']]
            if g in ('革', '火薬', 'ダイナマイト', 'クロム'):
                R['prod'][(g, y)] += fnum(r[ix['producedQty']])
            if g in ('火薬', '硝石', '弾薬'):
                dq = fnum(r[ix['demandQty']])
                R['dq'][(g, y)] += dq
                R['pw'][(g, y)] += dq * fnum(r[ix['priceMeanGold']])
        tr = rows(d, 'trroute', s)
        if tr is None:
            R['notab'].add('trroute_s')
        for ix, r in tr or []:
            if r[ix['routeCode']] == '1':
                R['sea'][int(r[ix['year']])] += fnum(r[ix['valueGoldPerYear']])
        for ix, r in rows(d, 'treasledger', s) or []:
            it = r[ix['item']]
            if it == 'OtherIn':
                R['oin'][int(r[ix['year']])] += fnum(r[ix['value']])
            elif it == 'OtherOut':
                R['oout'][int(r[ix['year']])] += fnum(r[ix['value']])
        for ix, r in rows(d, 'canal', s) or []:
            R['canal'].append((s, r[ix['canalId']], int(r[ix['openedYear']])))
        for ix, r in rows(d, 'recipeout', s) or []:
            g = r[ix['good']]
            if g in ('革', '火薬', 'ダイナマイト'):
                R['rec'][(g, r[ix['recipe']], int(r[ix['year']]))] += fnum(r[ix['outputSum']])
        for ix, r in rows(d, 'ppower', s) or []:
            y = int(r[ix['year']])
            for c in ('iron', 'gunpowder', 'dynamite'):
                k = c + 'BoostEstQty'
                if k in ix:
                    R['boost'][(c, y)] += fnum(r[ix[k]])
        w = rows(d, 'wars', s)
        R['wars'] += len(w or [])
        if pl is not None:
            key = f'giveIncome\tBilateralMarket.cs\t{pl}\t'
            fp = os.path.join(d, f'flow_s{s}.tsv')
            if not os.path.exists(fp):
                R['notab'].add('flow_s'); continue
            with open(fp, encoding='utf-8') as f:
                for line in f:
                    if key in line:
                        c = line.rstrip('\n').split('\t')
                        R['prem'][int(c[1])] += 3 * fnum(c[8])
    return R


def near(dct, y):
    ys = sorted({k for k in dct})
    if not ys:
        return None
    return min(ys, key=lambda v: abs(v - y))


def show(tag, R):
    if R is None:
        return
    n = len(seeds) - len(R['miss'])
    print(f'== {tag}  種 {seeds[0]}〜{seeds[-1]}（欠け {R["miss"]}）・値は種あたりの平均')
    def line(name, dct):
        cells = []
        for y in YEARS:
            cells.append(f'{y}:{dct.get(y, 0.0) / max(n, 1):.4g}')
        print(f'  {name}  ' + '  '.join(cells))
    line('1 越境の輸入の量', R['imp'])
    line('1 越境の輸入の額', R['impv'])
    line('1 海路の成約の額（年・金・trroute）', R['sea'])
    if R['notab']:
        print(f'  （表が無い＝その行は 0：{sorted(R["notab"])}）')
    line('2 国庫 OtherIn', R['oin'])
    line('2 国庫 OtherOut', R['oout'])
    print(f'  2 OtherIn の全期間の和 {sum(R["oin"].values()) / max(n, 1):.6g}  OtherOut の全期間の和 {sum(R["oout"].values()) / max(n, 1):.6g}')
    op = defaultdict(list)
    for s, c, y in R['canal']:
        op[c].append(f's{s}:{y}')
    for c in sorted(op):
        print(f'  3 開通の年 {c}  ' + ' '.join(op[c]) + f'  （開いた種 {len(op[c])}/{n}）')
    for g in ('革', '火薬', 'ダイナマイト', 'クロム'):
        line(f'4/5 産出 {g}', {y: v for (gg, y), v in R['prod'].items() if gg == g})
    for g in ('革', '火薬', 'ダイナマイト'):
        recs = sorted({rc for (gg, rc, y) in R['rec'] if gg == g})
        for y in YEARS:
            tot = sum(R['rec'].get((g, rc, y), 0.0) for rc in recs)
            if tot <= 0:
                continue
            parts = ' '.join(f'{rc}={R["rec"].get((g, rc, y), 0.0) / tot:.3f}' for rc in recs)
            print(f'  4/5 製法の割合 {g} {y}  {parts}')
    for c in ('iron', 'gunpowder', 'dynamite'):
        line(f'6 増強材の買い {c}', {y: v for (cc, y), v in R['boost'].items() if cc == c})
    for g in ('火薬', '硝石', '弾薬'):
        line(f'9 需要の量 {g}', {y: v for (gg, y), v in R['dq'].items() if gg == g})
        cells = []
        for y in YEARS:
            q = R['dq'].get((g, y), 0.0)
            cells.append(f'{y}:{(R["pw"].get((g, y), 0.0) / q if q > 0 else float("nan")):.4g}')
        print(f'  9 値（需要の重み・金） {g}  ' + '  '.join(cells))
    print(f'  7 戦争の行 {R["wars"]}（種あたり {R["wars"] / max(n, 1):.1f}）')
    if R['prem']:
        line('8 保険料の受け取り（年）', R['prem'])
        print(f'  8 保険料の全期間の和 {sum(R["prem"].values()) / max(n, 1):.6g}')


B = read(base, prem_line)
A = read(arm, None)
show('基線', B)
show('腕', A)
if A is not None:
    print('== 同じ盤面の新÷旧（種あたりの平均の比）')
    for k, nm in (('imp', '越境の輸入の量'), ('impv', '越境の輸入の額'),('sea', '海路の成約の額'), ('oout', 'OtherOut'), ('oin', 'OtherIn')):
        cells = []
        for y in YEARS:
            b = B[k].get(y, 0.0); a = A[k].get(y, 0.0)
            cells.append(f'{y}:{(a / b if b else float("nan")):.4f}')
        print(f'  {nm}  ' + '  '.join(cells))
