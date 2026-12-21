# (2124) c319md 紙の台本（(2119) c318md の gate_md.py の写し＋事前登録 measurements/m2124_20261220_prereg_md.txt §14 の直し）：
#   ・門 (a)〈作った量の比 ≥0.7〉を〈働いた〉の主の道から外し、桁の線（≥0.1）だけ残す（帯の道の ≥0.7 はそのまま）。
#   ・記録 R5（1800〜1913・種の和・腕÷基線）：医療の作った量（nationgood）・人口で重みを付けた医療の充足（HealthFill の欄は表に無い＝nationgood の医療の (需要−不足)÷需要 を anchor の popK で重みを付けた近似）・扶養力（anchor の capacity）と人口（anchor の popK）。
#   ・記録 R6（1870〜1913・種の和・腕÷基線）：医薬品とワインの作った量の比・果実の値段の比（nationgood の priceMeanGold を popK で重みを付けた平均）と、NG の候補の 1 行（止める線にしない）。
# 以下は (2119) の頭の注の写し。
# (2119) c318md 紙の台本：薬の鎖の 1 本目（医薬品の既定の作り方を果実だけへ・台帳 A117 案 B）の門 P1・P2 と記録を、基線の生と腕の生から同じ口で数える。
# (2113) c317md の gate_md.py の写し＋次の直し（事前登録 measurements/m2119_20261220_prereg_md.txt §3・§5）：
#   ・帯の読みの条件を、構築で決まる〈化学が投入にある 0 行〉から〈果実が州に無い行・果実の在庫 0 の行が基線から増えていない〉へ替えた。
#   ・記録 R3：硫酸を投入に持つ作り手（財ごと）の止まった行・行の数（sinkgood）と、作り手の行の数（prodcap の能力が正の行）と、国の工場の倒産の数の和（factory）。
#   ・記録 R4：医薬品が使う果実÷果実の作った量（1913 年まで・作り方の量は基線 0.3・腕 Q_ARM の定数＝財の表の literal の写し）。
# 呼び方：python -I -X utf8 scripts/instruments/c319md/gate_md.py <基線の生> <腕の生> [種の起点=1] [種の数=10] [帯の代わりの基線の生] [その種の起点=1]
#   M：gate_md.py D:/PoB_work/keep_2115/base_ins <M の生> 1 10 ・ S11：gate_md.py E:/PoB_work/keep_2106/a11 <S11 の生> 11 10 D:/PoB_work/keep_2115/base_ins 1
#   P1（門）：prodcap の医薬品（既定）の行のうち能力（capacity）が正の行で、届いた比 lastInputFill が 0.05 未満の割合（種を合わせる）。
#             1800〜1860 年の 7 つの見本の年の最大が 0.10 以下で〈働いた〉・0.20 を超えたら止める線。
#   P2（門）：sinkgood の医薬品の行（届いた比 0.05 未満・1869 年まで・種の起点から 3 種）の数が基線の 1/5 以下。
#   帯：0.10＜P1≦0.20（または P2 が基線の 1/5 を超える）の時、腕の〈果実が州に無い〉〈果実の在庫 0〉の行（化学の有無に依らず数える）が
#       どちらも基線以下で、かつ医薬品の作った量の比（腕÷基線）が 0.7 以上なら〈働いた（帯の読み）〉＝残りの止まりの原因を起票する。
#   追記 2（腕の前の反証役の高・2026-12-20 後半）：〈働いた〉の緑の道にも次の 2 つを足す（帯の道にも同じ (b) を足す）＝倒産で分母から抜けた作り手で緑にならない。
#     (a) 医薬品の作った量の比（1800〜1860 の見本の年 7 つ・種の和・腕÷基線）≥0.7。
#     (b) 能力が正の医薬品（既定）の行の数の比（同じ年・種の和・腕÷基線）≥0.9（prodcap は州ごとに既定の作り方の行を毎年出す＝倒産した作り手は能力 0 の行になる）。
#     記録 R3 に、硫酸・ソーダ灰・医薬品の既定の作り方で能力が 0 の行（倒産か規模 0）の数を財ごとに足す。
#   旗 0（腕に基線の生を渡す）：P1・P2 は落ち、P1 は止める線に当たる（帯の条件そのものは旗 0 でも満たされる＝旗 0 を落とすのは P1 の止める線）。
#   腕の生に 1800〜1860 の見本の年 7 つが全て無ければ判定せずに止める。財と作り方の名は文字で引く（作り方の札は prodcap が (既定)・sinkgood が空）。
import sys, os
base, arm = sys.argv[1], sys.argv[2]
s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
# 引数 5・6（S11 だけ）：基線の生に表が無い時、帯の 2 つの量（果実の行の数・医薬品の作った量）の代わりの基線＝別の種（M の基線 keep_2115 の種 1〜）を当てる近似。P1・P2 の基線の列には使わない。
alt = sys.argv[5] if len(sys.argv) > 5 else None
alt0 = int(sys.argv[6]) if len(sys.argv) > 6 else 1
YEARS = [1800, 1810, 1820, 1830, 1840, 1850, 1860]
REC = [1784, 1790] + YEARS + [1870, 1880, 1890, 1900, 1910, 1913]
CHEM = ('硫酸', 'ソーダ灰')
Q_BASE, Q_ARM = 0.3, 1.3740814814814817   # 医薬品 1 単位の果実の量（旧の表・新の表の literal の写し＝記録 R4 だけに使う）

def prodcap(d, k0=None):
    k0 = s0 if k0 is None else k0
    st = {}; made = {}; nofr = {}; acidrows = {}; dead = {}
    for s in range(k0, k0 + ns):
        p = os.path.join(d, f'prodcap_s{s}.tsv')
        if not os.path.exists(p): return None, None, None, None, None
        fruit = set(); stopped = []
        with open(p, encoding='utf-8') as f:
            h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            for ln in f:
                c = ln.rstrip('\n').split('\t')
                g = c[ix['good']]
                if g not in ACID_USERS and g not in ('医薬品', '硫酸', '果実', 'ソーダ灰'): continue
                y = int(c[ix['year']])
                cap = float(c[ix['capacity']])
                if g in DEADG and c[ix['recipe']] == '(既定)' and cap <= 0 and y <= 1913: dead[(g, y)] = dead.get((g, y), 0) + 1
                if g in ACID_USERS:
                    if cap > 0 and y <= 1913: acidrows[(g, y)] = acidrows.get((g, y), 0) + 1
                    if g not in ('医薬品', '硫酸', '果実'): continue
                fill = float(c[ix['lastInputFill']]); out = float(c[ix['output']])
                made[(g, y)] = made.get((g, y), 0.0) + out * fill
                if g == '果実' and out * fill > 0: fruit.add((y, c[ix['region']]))
                if g == '医薬品' and c[ix['recipe']] == '(既定)' and cap > 0:
                    a = st.setdefault(y, [0, 0, 0.0, 0.0])
                    a[0] += 1; a[2] += cap
                    if fill < 0.05: a[1] += 1; a[3] += cap; stopped.append((y, c[ix['region']]))
        for y, r in stopped:
            if (y, r) not in fruit: nofr[y] = nofr.get(y, 0) + 1
    return st, made, nofr, acidrows, dead

def sink(d, k0=None):
    k0 = s0 if k0 is None else k0
    n = 0; cause = {'化学が投入にある': 0, 'うち化学が州に無い': 0, '果実が州に無い': 0, '果実の在庫0': 0, 'それ以外': 0}
    fr = {'果実が州に無い（化学に依らず）': 0, '果実の在庫0（化学に依らず）': 0}
    acid = {}
    for s in range(k0, k0 + 3):
        p = os.path.join(d, f'sinkgood_s{s}.tsv')
        if not os.path.exists(p): return None, None, None, None
        with open(p, encoding='utf-8') as f:
            h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            for ln in f:
                if '医薬品' not in ln and '硫酸' not in ln: continue
                c = ln.rstrip('\n').split('\t')
                g = c[ix['good']]; y = int(c[ix['year']]); fill = float(c[ix['lastInputFill']])
                if g != '医薬品' and y <= 1913 and any(c[ix[f'inputGood{k}']] == '硫酸' for k in (1, 2, 3)):
                    a = acid.setdefault(g, [0, 0]); a[0] += 1
                    if fill < 0.05: a[1] += 1
                if g != '医薬品': continue
                if y > 1869 or fill >= 0.05: continue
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
                if frabs: fr['果実が州に無い（化学に依らず）'] += 1
                if fr0: fr['果実の在庫0（化学に依らず）'] += 1
                if chem:
                    cause['化学が投入にある'] += 1
                    if chemabs: cause['うち化学が州に無い'] += 1
                elif frabs: cause['果実が州に無い'] += 1
                elif fr0: cause['果実の在庫0'] += 1
                else: cause['それ以外'] += 1
    return n, cause, fr, acid

def bankrupt(d):
    out = {}
    for s in range(s0, s0 + ns):
        p = os.path.join(d, f'factory_s{s}.tsv')
        if not os.path.exists(p): return None
        with open(p, encoding='utf-8') as f:
            h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            for ln in f:
                c = ln.rstrip('\n').split('\t'); y = int(c[ix['year']])
                if y in REC: out[y] = out.get(y, 0.0) + float(c[ix['factoryBankruptCount']])
    return out

R5Y = list(range(1800, 1914)); R6Y = list(range(1870, 1914))
def natrec(d, k0=None):
    # (2124) 記録 R5・R6 の素：年ごとに種の和。HealthFill の欄は計器の表に無い＝医療の (需要−不足)÷需要 を国の人口で重みを付けた近似で代える（名乗り）。
    k0 = s0 if k0 is None else k0
    o = {}
    for s in range(k0, k0 + ns):
        pa = os.path.join(d, f'anchor_s{s}.tsv'); pn = os.path.join(d, f'nationgood_s{s}.tsv')
        if not (os.path.exists(pa) and os.path.exists(pn)): return None
        pop = {}; cap = {}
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
    # 年の和の比（腕÷基線）。num/den を渡すと重みつきの平均（Σnum÷Σden）を年ごとに取り、年の平均の比。
    def v(o):
        if o is None: return float('nan')
        if num:
            xs = [o[y][num] / o[y][den] for y in years if y in o and o[y].get(den, 0) > 0]
            return sum(xs) / len(xs) if xs else float('nan')
        return sum(o[y].get(key, 0.0) for y in years if y in o)
    b = v(bo); a = v(ao)
    return b, a, (a / b) if b == b and b > 0 else float('nan')

# 硫酸を投入に持つ財は、基線の sinkgood（種の起点の 1 本）の行の投入の欄から集める（エンジンの表を引かない）。基線に表が無ければ腕から集める。
ACID_USERS = set()
for p0 in (os.path.join(base, f'sinkgood_s{s0}.tsv'), os.path.join(arm, f'sinkgood_s{s0}.tsv')):
    if not os.path.exists(p0): continue
    with open(p0, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            if '硫酸' not in ln: continue
            c = ln.rstrip('\n').split('\t')
            if any(c[ix[f'inputGood{k}']] == '硫酸' for k in (1, 2, 3)): ACID_USERS.add(c[ix['good']])
    break
ACID_USERS.discard('医薬品')
DEADG = ('硫酸', 'ソーダ灰', '医薬品')

bs, bm, bnf, bacr, bdead = prodcap(base); as_, am, anf, aacr, adead = prodcap(arm)
if as_ is None: sys.exit(f'腕の生に prodcap の表が無い：{arm}')
miss = [y for y in YEARS if not (as_.get(y) and as_[y][0])]
if miss: sys.exit(f'止める（判定しない）：腕の生の prodcap に 1800〜1860 の見本の年が欠ける {miss}：{arm}')
if bs is None: print('# 基線の生に prodcap の表が無い（S11 の a11 など）＝基線の列は nan・P1 は絶対の線だけで読む'); bs, bm, bnf, bacr, bdead = {}, {}, {}, {}, {}
print(f'# 基線 {base}\n# 腕 {arm}\n# 種 {s0}〜{s0+ns-1}（P2 と R3 の sinkgood は {s0}〜{s0+2}）')
print('year\t基線_止まり\t腕_止まり\t基線_能力重み\t腕_能力重み\t基線_行\t腕_行\t基線_止まりのうち州で果実を作らない\t腕_止まりのうち州で果実を作らない')
for y in REC:
    b = bs.get(y, [0, 0, 0, 0]); a = as_.get(y, [0, 0, 0, 0])
    r = lambda x: (x[1] / x[0]) if x[0] else float('nan')
    w = lambda x: (x[3] / x[2]) if x[2] else float('nan')
    print(f'{y}\t{r(b):.4f}\t{r(a):.4f}\t{w(b):.4f}\t{w(a):.4f}\t{b[0]}\t{a[0]}\t{bnf.get(y, 0)}/{b[1]}\t{anf.get(y, 0)}/{a[1]}')
p1 = max(as_[y][1] / as_[y][0] for y in YEARS)
p1b = max(((bs[y][1] / bs[y][0]) if bs.get(y) and bs[y][0] else float('nan') for y in YEARS), default=float('nan'))
nb, cb, fb, ab = sink(base); na, ca, fa, aa = sink(arm)
if na is None: sys.exit(f'腕の生に sinkgood の表が無い：{arm}')
print('記録 P3・P5 の素（作った量の和＝output×lastInputFill・種の和）')
print('year\t硫酸_基線\t硫酸_腕\t果実_基線\t果実_腕\t医薬品_基線\t医薬品_腕')
for y in REC:
    print(f'{y}\t' + '\t'.join(f'{m.get((g, y), 0.0):.6g}' for g in ('硫酸', '果実', '医薬品') for m in (bm, am)))
print('記録 R4（医薬品が使う果実÷果実の作った量・作り方の量は基線 0.3・腕 1.3741 の写し）')
print('year\t基線\t腕')
for y in REC:
    fbv = bm.get(('果実', y), 0.0); fav = am.get(('果実', y), 0.0)
    print(f'R4\t{y}\t' + (f'{bm.get(("医薬品", y), 0.0) * Q_BASE / fbv:.4f}' if fbv > 0 else 'nan') + '\t' + (f'{am.get(("医薬品", y), 0.0) * Q_ARM / fav:.4f}' if fav > 0 else 'nan'))
print('記録 R3（硫酸を投入に持つ作り手・医薬品を除く）：財\tsinkgood の止まった行/行（〜1913・種 3 つ）基線\t腕\tprodcap の能力が正の行（〜1913・種の和）基線\t腕')
for g in sorted(ACID_USERS):
    b3 = ab.get(g, [0, 0]) if ab else [0, 0]; a3 = aa.get(g, [0, 0])
    print(f'R3\t{g}\t{b3[1]}/{b3[0]}\t{a3[1]}/{a3[0]}\t{sum(v for (gg, y), v in bacr.items() if gg == g)}\t{sum(v for (gg, y), v in aacr.items() if gg == g)}')
bkb = bankrupt(base) or {}; bka = bankrupt(arm) or {}
print('記録 R3（国の工場の倒産の数の和・全ての財・種の和）year\t基線\t腕')
for y in REC: print(f'R3bk\t{y}\t{bkb.get(y, float("nan")):.0f}\t{bka.get(y, float("nan")):.0f}')
print('記録 R3（追記 2：既定の作り方で能力が 0 の行＝倒産か規模 0・種の和）財\tyear\t基線\t腕')
for g in DEADG:
    for y in REC: print(f'R3dead\t{g}\t{y}\t' + (f'{bdead.get((g, y), 0)}' if bs else 'nan') + f'\t{adead.get((g, y), 0)}')
print('P2 の止まった行の原因（〜1869・種 3 つ）\t' + '\t'.join(f'{k} 基線 {cb[k] if cb else "無し"}・腕 {ca[k]}' for k in ca))
print('P2 の止まった行の果実（化学に依らず数える）\t' + '\t'.join(f'{k} 基線 {fb[k] if fb else "無し"}・腕 {fa[k]}' for k in fa))
if fb is None and alt:
    bs_alt, bm_alt, _, _, _ = prodcap(alt, alt0); _, _, fb, _ = sink(alt, alt0)
    print(f'# 帯の基線の代わり（近似・別の種）：{alt} 種 {alt0}〜{alt0+ns-1}（果実の行は {alt0}〜{alt0+2}）')
    print('P2 の止まった行の果実（帯の代わりの基線）\t' + '\t'.join(f'{k} 代わりの基線 {fb[k]}・腕 {fa[k]}' for k in fa))
else: bm_alt = bm; bs_alt = bs
mb = sum(bm_alt.get(('医薬品', y), 0.0) for y in YEARS); ma = sum(am.get(('医薬品', y), 0.0) for y in YEARS)
mr = (ma / mb) if mb > 0 else float('nan')
rb = sum(bs_alt[y][0] for y in YEARS if bs_alt and bs_alt.get(y)); ra = sum(as_[y][0] for y in YEARS)
rr = (ra / rb) if rb > 0 else float('nan')
mrok = mr == mr and mr >= 0.7; rrok = rr == rr and rr >= 0.9
mrmag = mr == mr and mr >= 0.1   # (2124) 主の道は桁の線だけ（≥0.1）・帯の道は ≥0.7 のまま
ok1 = p1 <= 0.10
stop1 = p1 > 0.20
ok2 = (na <= nb / 5) if nb is not None else None
print(f'P1\t1800〜1860 の止まりの最大\t基線 {p1b:.4f}\t腕 {p1:.4f}\t門 ≤0.10 {"緑" if ok1 else "赤"}\t止める線 >0.20 {"当たる" if stop1 else "当たらない"}')
if nb is None: print(f'P2\tsinkgood の医薬品の止まった行（〜1869）\t基線 無し\t腕 {na}\t門 読まない（基線の表が無い）')
else: print(f'P2\tsinkgood の医薬品の止まった行（〜1869）\t基線 {nb}\t腕 {na}\t門 ≤{nb/5:.1f} {"緑" if ok2 else "赤"}')
print(f'作った量の比\t医薬品の作った量（1800〜1860 の見本の年 7 つ・種の和）腕÷基線 {mr:.4f}（基線 {mb:.6g}・腕 {ma:.6g}）\t(2124) 主の道の桁の線 ≥0.1 {"緑" if mrmag else "赤"}\t帯の道の ≥0.7 {"緑" if mrok else "赤"}')
print(f'行の数の比\t能力が正の医薬品（既定）の行（同じ年・種の和）腕÷基線 {rr:.4f}（基線 {rb}・腕 {ra}）\t追記 2 (b) 門 ≥0.9 {"緑" if rrok else "赤"}')
frok = fb is not None and all(fa[k] <= fb[k] for k in fa)
band = mrok and rrok and frok
if stop1: v = '働いていない（止める線）'
elif ok1 and ok2 is not False and mrmag and rrok: v = '働いた'
elif band: v = '働いた（帯の読み＝果実が州に無い行と果実の在庫 0 の行が基線から増えず作った量の比 ≥0.7・残りの原因を起票する）'
else: v = '働いていない'
nb_o = natrec(base); na_o = natrec(arm)
if nb_o is None and alt: nb_o = natrec(alt, alt0); print(f'# R5・R6 の基線は代わり（近似・別の種）：{alt} 種 {alt0}〜{alt0+ns-1}')
print('記録 R5（1800〜1913・種の和・腕÷基線）\t量\t基線\t腕\t比')
for nm, args in (('医療の作った量', ('医療',)), ('人口で重みを付けた医療の充足（近似）の年の平均', (None, 'hfw', 'hw')),
                 ('扶養力（anchor の capacity の年の和）', ('cap',)), ('人口（anchor の popK の年の和）', ('pop',))):
    b, a, r = recline(nb_o, na_o, R5Y, *args)
    print(f'R5\t{nm}\t{b:.6g}\t{a:.6g}\t{r:.4f}')
for y in REC:
    if y < 1800: continue
    print(f'R5y\t{y}\t' + '\t'.join(f'{recline(nb_o, na_o, [y], *args)[2]:.4f}' for args in (('医療',), (None, 'hfw', 'hw'), ('cap',), ('pop',))))
print('記録 R6（1870〜1913・種の和・腕÷基線）\t量\t基線\t腕\t比')
r6 = {}
for nm, args in (('医薬品の作った量', ('医薬品',)), ('ワインの作った量', ('ワイン',)), ('果実の値段（人口で重みを付けた平均の年の平均）', (None, 'fpw', 'fw'))):
    b, a, r = recline(nb_o, na_o, R6Y, *args); r6[nm[:3]] = r
    print(f'R6\t{nm}\t{b:.6g}\t{a:.6g}\t{r:.4f}')
wr = r6['ワイン']; fp = r6['果実の']
ngc = (wr == wr and wr < 0.5) or (fp == fp and fp > 2.0)
print(f'R6NG\tワインの作った量の比 <0.5 か果実の値段の比 >2 で〈バランスの破壊〉の NG の候補（確証なし側・止める線にしない）\tワイン {wr:.4f}・果実の値段 {fp:.4f}\t{"候補" if ngc else "候補に当たらない"}')
print('判定\t' + v)
