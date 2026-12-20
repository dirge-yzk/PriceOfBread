# (2132) c322mf 紙の台本：生薬の果実の使いすぎの直し（医薬品の既定の作り方〈生薬〉の果実 1.3741→0.25・台帳 A119・A120・設計 D:/PoB_work/spare_1205/root1221_medfruit.md 版 2）。
# scripts/instruments/c319md/gate_md.py の写しから要る所だけを取り、次を替えた（事前登録 measurements/m2132_20261221_prereg_mf.txt）：
#   ・作り方の量 q（医薬品とワインの果実の量）はじかに書かず、基線の木と腕の木の PriceOfBread.SimCore/goods.json から読む。
#   ・主の道（門〈働いた〉）：prodcap の果実の作った量（output×lastInputFill・種の和・md_gate.txt の P3・P5 の素の列と同じ定義）の腕÷基線が、
#     1850 年と 1913 年の両方で 0.6 以下。外れたら中身で分ける：腕の木の q が基線の木の q と同じ＝〈機構の欠陥（木に q が入っていない）〉／
#     q が入っていて量が下がらない＝〈働いていない（量が下がらない・記録の先頭に書く＝上書き 1）〉。
#   ・記録だけ（門にしない・作者 2026-11-16 ①・台帳 A113）：P1・医薬品の作った量の比（0.7 の線）・R4・医薬品の果実÷ワインの果実・R5・R6。
# 呼び方：python -I -X utf8 scripts/instruments/c322mf/gate_mf.py <基線の生> <腕の生> <基線の木> <腕の木> [種の起点=1] [種の数=10]
#   木＝リポジトリの根のフォルダ・goods.json のファイル・git:<コミット>（今いるリポジトリで git show <コミット>:PriceOfBread.SimCore/goods.json）のどれか。
#   M：gate_mf.py D:/PoB_work/keep_2125/base_ins <M の生> git:867095fc8 <合わせた木> 1 10
#   S11：gate_mf.py D:/PoB_work/keep_2125/a11 <S11 の生> git:867095fc8 <合わせた木> 11 10
#   旗 0（何もしない実装）：腕に基線の生と基線の木を渡す＝比 1.0 で主の道は赤・判定は〈機構の欠陥〉。
import sys, os, json, subprocess
sys.stdout.reconfigure(newline='\n')   # measurements/ は LF
base, arm, tb, ta = sys.argv[1:5]
s0 = int(sys.argv[5]) if len(sys.argv) > 5 else 1
ns = int(sys.argv[6]) if len(sys.argv) > 6 else 10
GATE_Y = (1850, 1913); GATE_MAX = 0.6
P1Y = [1800, 1810, 1820, 1830, 1840, 1850, 1860]
REC = [1784, 1790] + P1Y + [1870, 1880, 1890, 1900, 1910, 1913]

def goods(t):
    if t.startswith('git:'):
        txt = subprocess.run(['git', 'show', t[4:] + ':PriceOfBread.SimCore/goods.json'], capture_output=True, check=True).stdout.decode('utf-8-sig')
    else:
        p = t if t.endswith('.json') else os.path.join(t, 'PriceOfBread.SimCore', 'goods.json')
        with open(p, 'rb') as f: txt = f.read().decode('utf-8-sig')
    gs = json.loads(txt); ids = {g['name']: g['id'] for g in gs}
    def q(name, inp):
        g = next(x for x in gs if x['name'] == name)
        return sum(i['qtyPerOutput'] for i in g['inputs'] if i['goodId'] == ids[inp])
    med = next(x for x in gs if x['name'] == '医薬品')
    return q('医薬品', '果実'), q('ワイン', '果実'), len(med['inputs'])

def prodcap(d):
    st = {}; made = {}
    for s in range(s0, s0 + ns):
        p = os.path.join(d, f'prodcap_s{s}.tsv')
        if not os.path.exists(p): return None, None
        with open(p, encoding='utf-8') as f:
            h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            for ln in f:
                c = ln.rstrip('\n').split('\t'); g = c[ix['good']]
                if g not in ('医薬品', '果実', 'ワイン', '硫酸'): continue
                y = int(c[ix['year']]); fill = float(c[ix['lastInputFill']]); out = float(c[ix['output']])
                made[(g, y)] = made.get((g, y), 0.0) + out * fill
                if g == '医薬品' and c[ix['recipe']] == '(既定)' and float(c[ix['capacity']]) > 0:
                    a = st.setdefault(y, [0, 0]); a[0] += 1
                    if fill < 0.05: a[1] += 1
    return st, made

R5Y = list(range(1800, 1914)); R6Y = list(range(1870, 1914))
def natrec(d):
    # c319md/gate_md.py の natrec の写し（記録 R5・R6 の素・年ごとに種の和）。
    o = {}
    for s in range(s0, s0 + ns):
        pa = os.path.join(d, f'anchor_s{s}.tsv'); pn = os.path.join(d, f'nationgood_s{s}.tsv')
        if not (os.path.exists(pa) and os.path.exists(pn)): return None
        pop = {}
        with open(pa, encoding='utf-8') as f:
            h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            for ln in f:
                c = ln.rstrip('\n').split('\t'); y = int(c[ix['year']])
                if y < 1800 or y > 1913: continue
                k = (y, c[ix['nation']]); a = pop.setdefault(k, [0.0, 0.0, 0])
                a[0] += float(c[ix['popK']]); a[1] += float(c[ix['capacity']]); a[2] += 1
        for (y, n), a in pop.items():
            r = o.setdefault(y, {}); r['pop'] = r.get('pop', 0.0) + a[0] / a[2]; r['cap'] = r.get('cap', 0.0) + a[1] / a[2]
        with open(pn, encoding='utf-8') as f:
            h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            for ln in f:
                c = ln.rstrip('\n').split('\t'); g = c[ix['good']]
                if g not in ('医療', '医薬品', 'ワイン', '果実'): continue
                y = int(c[ix['year']])
                if y < 1800 or y > 1913: continue
                r = o.setdefault(y, {}); pa_ = pop.get((y, c[ix['nation']]))
                w = (pa_[0] / pa_[2]) if pa_ else 0.0
                r[g] = r.get(g, 0.0) + float(c[ix['producedQty']])
                if g == '医療':
                    dm = float(c[ix['demandQty']]); sh = float(c[ix['shortageQty']])
                    if dm > 0 and w > 0: r['hfw'] = r.get('hfw', 0.0) + w * (dm - sh) / dm; r['hw'] = r.get('hw', 0.0) + w
                if g == '果実':
                    p = float(c[ix['priceMeanGold']])
                    if p == p and p > 0 and w > 0: r['fpw'] = r.get('fpw', 0.0) + w * p; r['fw'] = r.get('fw', 0.0) + w
    return o

def recline(bo, ao, years, key, num=None, den=None):
    def v(o):
        if o is None: return float('nan')
        if num:
            xs = [o[y][num] / o[y][den] for y in years if y in o and o[y].get(den, 0) > 0]
            return sum(xs) / len(xs) if xs else float('nan')
        return sum(o[y].get(key, 0.0) for y in years if y in o)
    b = v(bo); a = v(ao)
    return b, a, (a / b) if b == b and b > 0 else float('nan')

def ratio(a, b): return (a / b) if b > 0 else float('nan')

qb, wb, nb_in = goods(tb); qa, wa, na_in = goods(ta)
bs, bm = prodcap(base); as_, am = prodcap(arm)
if as_ is None: sys.exit(f'腕の生に prodcap の表が無い：{arm}')
if bs is None: sys.exit(f'基線の生に prodcap の表が無い：{base}')
miss = [y for y in GATE_Y + tuple(P1Y) if not am.get(('果実', y)) or not bm.get(('果実', y))]
if miss: sys.exit(f'止める（判定しない）：生の prodcap に門の年が欠ける {miss}')
print(f'# 基線 {base}（木 {tb}）\n# 腕 {arm}（木 {ta}）\n# 種 {s0}〜{s0+ns-1}')
print(f'# 木の作り方：医薬品の果実 q 基線 {qb!r}・腕 {qa!r}（投入の数 基線 {nb_in}・腕 {na_in}）／ワインの果実 基線 {wb!r}・腕 {wa!r}')
print('year\t果実_基線\t果実_腕\t果実_比\t医薬品_基線\t医薬品_腕\t医薬品_比\tワイン_基線\tワイン_腕\tワイン_比\t硫酸_比\tR4_基線\tR4_腕\t薬果÷酒果_基線\t薬果÷酒果_腕\tP1_基線\tP1_腕')
for y in REC:
    f0, f1 = bm.get(('果実', y), 0.0), am.get(('果実', y), 0.0)
    m0, m1 = bm.get(('医薬品', y), 0.0), am.get(('医薬品', y), 0.0)
    w0, w1 = bm.get(('ワイン', y), 0.0), am.get(('ワイン', y), 0.0)
    a0, a1 = bm.get(('硫酸', y), 0.0), am.get(('硫酸', y), 0.0)
    p0 = bs.get(y, [0, 0]); p1 = as_.get(y, [0, 0])
    print(f'{y}\t{f0:.6g}\t{f1:.6g}\t{ratio(f1, f0):.4f}\t{m0:.6g}\t{m1:.6g}\t{ratio(m1, m0):.4f}\t{w0:.6g}\t{w1:.6g}\t{ratio(w1, w0):.4f}\t{ratio(a1, a0):.4f}'
          f'\t{ratio(qb * m0, f0):.4f}\t{ratio(qa * m1, f1):.4f}\t{ratio(qb * m0, wb * w0):.4f}\t{ratio(qa * m1, wa * w1):.4f}'
          f'\t{ratio(p0[1], p0[0]):.4f}\t{ratio(p1[1], p1[0]):.4f}')
fr = {y: ratio(am[('果実', y)], bm[('果実', y)]) for y in GATE_Y}
ok = all(v == v and v <= GATE_MAX for v in fr.values())
print('主の道\t果実の作った量の比（腕÷基線）\t' + '\t'.join(f'{y} {fr[y]:.4f}' for y in GATE_Y) + f'\t門 両方 ≤{GATE_MAX} {"緑" if ok else "赤"}')
p1a = max(ratio(as_[y][1], as_[y][0]) for y in P1Y if as_.get(y)); p1b = max(ratio(bs[y][1], bs[y][0]) for y in P1Y if bs.get(y))
print(f'記録 P1\t1800〜1860 の医薬品（既定）の止まりの最大\t基線 {p1b:.4f}\t腕 {p1a:.4f}\t（設計の止める線 0.20 は記録に下げた・事前登録 §5）')
mr = {y: ratio(am.get(('医薬品', y), 0.0), bm.get(('医薬品', y), 0.0)) for y in REC if y >= 1850}
low = [y for y, v in mr.items() if not (v == v and v >= 0.7)]
print('記録 医薬品の作った量の比（1850〜1913）\t' + '\t'.join(f'{y} {v:.4f}' for y, v in mr.items()) + f'\t0.7 を下回る年 {low if low else "無し"}')
nb_o = natrec(base); na_o = natrec(arm)
print('記録 R5（1800〜1913・種の和・腕÷基線）\t量\t基線\t腕\t比')
for nm, args in (('医療の作った量', ('医療',)), ('人口で重みを付けた医療の充足（近似）の年の平均', (None, 'hfw', 'hw')),
                 ('扶養力（anchor の capacity の年の和）', ('cap',)), ('人口（anchor の popK の年の和）', ('pop',))):
    b, a, r = recline(nb_o, na_o, R5Y, *args)
    print(f'R5\t{nm}\t{b:.6g}\t{a:.6g}\t{r:.4f}')
print('記録 R6（1870〜1913・種の和・腕÷基線）\t量\t基線\t腕\t比')
for nm, args in (('医薬品の作った量', ('医薬品',)), ('ワインの作った量', ('ワイン',)), ('果実の値段（人口で重みを付けた平均の年の平均）', (None, 'fpw', 'fw'))):
    b, a, r = recline(nb_o, na_o, R6Y, *args)
    print(f'R6\t{nm}\t{b:.6g}\t{a:.6g}\t{r:.4f}')
if ok: v = '働いた'
elif qa == qb: v = '働いていない（機構の欠陥＝腕の木に新しい q が入っていない）'
else: v = '働いていない（q は木に入っているが果実の量が下がらない＝記録の先頭に書く・上書き 1）'
print('判定\t' + v)
