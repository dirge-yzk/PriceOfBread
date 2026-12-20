# (2113) c317md 紙の台本：薬の鎖の 1 本目（医薬品の既定の作り方を果実だけへ）の門 P1・P2 と記録 P3・P5 を、基線の生と腕の生から同じ口で数える。
# 呼び方：python -I -X utf8 scripts/instruments/c317md/gate_md.py <基線の生> <腕の生> [種の起点=1] [種の数=10]
#   P1（門）：prodcap の医薬品（既定）の行のうち能力（capacity）が正の行で、届いた比 lastInputFill が 0.05 未満の割合（種を合わせる）。
#             1800〜1860 年の 7 つの見本の年の最大が 0.10 以下で〈働いた〉・0.20 を超えたら止める線。
#   P2（門）：sinkgood の医薬品の行（届いた比 0.05 未満・1869 年まで・種の起点から 3 種）の数が基線の 1/5 以下。
#   P3・P5（記録）：硫酸（全ての作り方）の作った量（output×lastInputFill の和・prodcap）・医薬品の止まりの能力の重みの割合・果実の作った量。
# 腕の生に基線を渡すと旗 0（何もしない実装）の盤面＝P1・P2 は落ちる（この台本の確かめ）。財と作り方の名は文字で引く（作り方の札は prodcap が (既定)・sinkgood が空）。
# 追記 2（腕の前の反証役の指摘・2026-12-20）：
#   (a) 止まった行を原因ごとに分ける。P1＝同じ種・同じ年に州で果実を作っているか（作らない／作る）。P2＝その行の投入に硫酸かソーダ灰があるか（化学が投入にある・
#       うち化学が州に無い＝在庫 0・前の月の輸入 0・州で作った量 0）、果実が州に無い（同じ 3 つが 0）、果実の在庫 0、それ以外。
#   (b) 医薬品の作った量（output×lastInputFill・1800〜1860 の見本の年 7 つの和・種の和）の腕÷基線を判定の行に並べる（記録の先頭・止める線にしない）。
#   (c) 0.10＜P1≦0.20（または P2 が基線の 1/5 を超える）の帯：腕の sinkgood の止まった行に化学の投入が 0 行で、かつ (b) の比が 0.7 以上なら〈働いた（帯の読み）〉
#       ＝残りの止まりの原因を 00一覧へ根の側の直しとして起票する。どちらかが外れたら〈働いていない〉。P1＞0.20 は止める線のまま。
#   (d) 腕の生に 1800〜1860 の見本の年 7 つが全て無ければ判定せずに止める（max の NaN の置き場で結果が変わらないように）。
import sys, os
base, arm = sys.argv[1], sys.argv[2]
s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
YEARS = [1800, 1810, 1820, 1830, 1840, 1850, 1860]
REC = [1784, 1790] + YEARS + [1870, 1880, 1890, 1900, 1910, 1913]
CHEM = ('硫酸', 'ソーダ灰')

def prodcap(d):
    st = {}; made = {}; nofr = {}
    for s in range(s0, s0 + ns):
        p = os.path.join(d, f'prodcap_s{s}.tsv')
        if not os.path.exists(p): return None, None, None
        fruit = set(); stopped = []
        with open(p, encoding='utf-8') as f:
            h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            for ln in f:
                if '医薬品' not in ln and '硫酸' not in ln and '果実' not in ln: continue
                c = ln.rstrip('\n').split('\t')
                g = c[ix['good']]
                if g not in ('医薬品', '硫酸', '果実'): continue
                y = int(c[ix['year']])
                cap = float(c[ix['capacity']]); fill = float(c[ix['lastInputFill']]); out = float(c[ix['output']])
                made[(g, y)] = made.get((g, y), 0.0) + out * fill
                if g == '果実' and out * fill > 0: fruit.add((y, c[ix['region']]))
                if g == '医薬品' and c[ix['recipe']] == '(既定)' and cap > 0:
                    a = st.setdefault(y, [0, 0, 0.0, 0.0])
                    a[0] += 1; a[2] += cap
                    if fill < 0.05: a[1] += 1; a[3] += cap; stopped.append((y, c[ix['region']]))
        for y, r in stopped:
            if (y, r) not in fruit: nofr[y] = nofr.get(y, 0) + 1
    return st, made, nofr

def sink(d):
    n = 0; cause = {'化学が投入にある': 0, 'うち化学が州に無い': 0, '果実が州に無い': 0, '果実の在庫0': 0, 'それ以外': 0}
    for s in range(s0, s0 + 3):
        p = os.path.join(d, f'sinkgood_s{s}.tsv')
        if not os.path.exists(p): return None, None
        with open(p, encoding='utf-8') as f:
            h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            for ln in f:
                if '医薬品' not in ln: continue
                c = ln.rstrip('\n').split('\t')
                if c[ix['good']] != '医薬品': continue
                if int(c[ix['year']]) > 1869 or float(c[ix['lastInputFill']]) >= 0.05: continue
                n += 1
                chem = chemabs = frabs = fr0 = False
                for k in (1, 2, 3):
                    gk = c[ix[f'inputGood{k}']]
                    if not gk: continue
                    stv = float(c[ix[f'inputStock{k}']]); im = float(c[ix[f'inputPrevImport{k}']]); pr = float(c[ix[f'inputLastProduced{k}']])
                    absent = stv == 0 and im == 0 and pr == 0
                    if gk in CHEM:
                        chem = True; chemabs = chemabs or absent
                    elif gk == '果実':
                        frabs = frabs or absent; fr0 = fr0 or stv == 0
                if chem:
                    cause['化学が投入にある'] += 1
                    if chemabs: cause['うち化学が州に無い'] += 1
                elif frabs: cause['果実が州に無い'] += 1
                elif fr0: cause['果実の在庫0'] += 1
                else: cause['それ以外'] += 1
    return n, cause

bs, bm, bnf = prodcap(base); as_, am, anf = prodcap(arm)
if as_ is None: sys.exit(f'腕の生に prodcap の表が無い：{arm}')
miss = [y for y in YEARS if not (as_.get(y) and as_[y][0])]
if miss: sys.exit(f'止める（判定しない）：腕の生の prodcap に 1800〜1860 の見本の年が欠ける {miss}：{arm}')
if bs is None: print('# 基線の生に prodcap の表が無い（S11 の a11 など）＝基線の列は nan・P1 は絶対の線だけで読む'); bs, bm, bnf = {}, {}, {}
print(f'# 基線 {base}\n# 腕 {arm}\n# 種 {s0}〜{s0+ns-1}（P2 は {s0}〜{s0+2}）')
print('year\t基線_止まり\t腕_止まり\t基線_能力重み\t腕_能力重み\t基線_行\t腕_行\t基線_止まりのうち州で果実を作らない\t腕_止まりのうち州で果実を作らない')
for y in REC:
    b = bs.get(y, [0, 0, 0, 0]); a = as_.get(y, [0, 0, 0, 0])
    r = lambda x: (x[1] / x[0]) if x[0] else float('nan')
    w = lambda x: (x[3] / x[2]) if x[2] else float('nan')
    print(f'{y}\t{r(b):.4f}\t{r(a):.4f}\t{w(b):.4f}\t{w(a):.4f}\t{b[0]}\t{a[0]}\t{bnf.get(y, 0)}/{b[1]}\t{anf.get(y, 0)}/{a[1]}')
p1 = max(as_[y][1] / as_[y][0] for y in YEARS)
p1b = max(((bs[y][1] / bs[y][0]) if bs.get(y) and bs[y][0] else float('nan') for y in YEARS), default=float('nan'))
nb, cb = sink(base); na, ca = sink(arm)
if na is None: sys.exit(f'腕の生に sinkgood の表が無い：{arm}')
print('記録 P3・P5 の素（作った量の和＝output×lastInputFill・種の和）')
print('year\t硫酸_基線\t硫酸_腕\t果実_基線\t果実_腕\t医薬品_基線\t医薬品_腕')
for y in REC:
    print(f'{y}\t' + '\t'.join(f'{m.get((g, y), 0.0):.6g}' for g in ('硫酸', '果実', '医薬品') for m in (bm, am)))
print('P2 の止まった行の原因（〜1869・種 3 つ）\t' + '\t'.join(f'{k} 基線 {cb[k] if cb else "無し"}・腕 {ca[k]}' for k in ca))
mb = sum(bm.get(('医薬品', y), 0.0) for y in YEARS); ma = sum(am.get(('医薬品', y), 0.0) for y in YEARS)
mr = (ma / mb) if mb > 0 else float('nan')
ok1 = p1 <= 0.10
stop1 = p1 > 0.20
ok2 = (na <= nb / 5) if nb is not None else None
print(f'P1\t1800〜1860 の止まりの最大\t基線 {p1b:.4f}\t腕 {p1:.4f}\t門 ≤0.10 {"緑" if ok1 else "赤"}\t止める線 >0.20 {"当たる" if stop1 else "当たらない"}')
if nb is None: print(f'P2\tsinkgood の医薬品の止まった行（〜1869）\t基線 無し\t腕 {na}\t門 読まない（基線の表が無い）')
else: print(f'P2\tsinkgood の医薬品の止まった行（〜1869）\t基線 {nb}\t腕 {na}\t門 ≤{nb/5:.1f} {"緑" if ok2 else "赤"}')
print(f'作った量の比\t医薬品の作った量（1800〜1860 の見本の年 7 つ・種の和）腕÷基線 {mr:.4f}（基線 {mb:.6g}・腕 {ma:.6g}）\t記録の先頭（止める線にしない）')
band = mr == mr and mr >= 0.7 and ca['化学が投入にある'] == 0
if stop1: v = '働いていない（止める線）'
elif ok1 and ok2 is not False: v = '働いた'
elif band: v = '働いた（帯の読み＝止まりの元に硫酸とソーダ灰が無く作った量の比 ≥0.7・残りの原因を起票する）'
else: v = '働いていない'
print('判定\t' + v)
