# (1494) c163im 門と記録の台本（値の式が着いた輸入を 2 度数える件の 2 回目）。腕の前の紙と、合流の M・S11 に同じ台本を掛ける。
#   使い方: python -X utf8 -I gate_im2.py <基線の ins> <比べる ins> [--null <N1 の ins>] [--seeds 1-10] [--name M]
#   基線と比べる側は同じ種の範囲を読む（S11 なら基線＝E:/PoB_work/keep_1487/a11・--seeds 11-20・N1 は無い＝門 C の除外は〈N1 なし〉と書く）。
#   読む表: nationgood・mongood（門）／tradeskip・tskpair・pband_s（記録・無い側は〈なし〉）。エンジンの関数は呼ばない（表だけを読む）。
#   門 A（採否）：1 回目の門 1 の字のまま（scripts/instruments/c160im/paper_im.py の MAIN＝'ゴム' を含む 8 財）。基線の r＞1.2 かつ基線の mongood の maxPxr＜20 の
#     (種,国,年,財) の、比べる側÷基線の priceMeanGold を 10 種と国でまとめた中央≧1.2。'生ゴム' に替えた同じ量は記録（名の食い違いを名乗る）。
#   門 C（止める線と同じ扱い）：IsColonial の 11 財（Catalog.cs:219）と米・砂糖・綿花・硫黄の、3 区間の越境の輸入（crossImportQty）の種の和が
#     基線の 1/10 未満の組が 0 件。除く：基線の和＜1 の組・N1 でも 1/10 未満の組。
import sys, os, csv, statistics as st
sys.stdout.reconfigure(newline='\n')

MAIN = ['茶', 'コーヒー', '香辛料', '砂糖', '米', '綿花', '硫黄', 'ゴム']
MAIN_RAW = ['茶', 'コーヒー', '香辛料', '砂糖', '米', '綿花', '硫黄', '生ゴム']
COLONIAL = ['生ゴム', 'パーム油', '象牙', 'サトウキビ', 'カカオ', '香辛料', 'アヘン', 'グアノ', '茶', 'コーヒー', '金鶏樹皮']
GC = COLONIAL + ['米', '砂糖', '綿花', '硫黄']
PER = [(1783, 1849), (1850, 1899), (1900, 1950)]
EXPORT4 = ['茶', 'コーヒー', '生ゴム', 'パーム油']


def f(x):
    try:
        v = float(x)
        return v if v == v else None
    except (TypeError, ValueError):
        return None


def rows(d, t, s):
    p = os.path.join(d, f'{t}_s{s}.tsv')
    if not os.path.exists(p):
        return None
    with open(p, encoding='utf-8', newline='') as fh:
        return list(csv.DictReader(fh, delimiter='\t'))


def period(y):
    for i, (a, b) in enumerate(PER):
        if a <= y <= b:
            return i
    return None


class Side:
    def __init__(self, d, seeds):
        self.d = d
        self.ng = {}      # (s,nat,yr,good) -> dict（役務を除く・需要 1 以上・欠けなし）
        self.mon = {}     # (s,nat,good) -> maxPxr
        self.imp = {}     # (good, period) -> 越境の輸入の種の和（全ての行）
        self.impall = 0.0
        self.impgood = {}
        self.prod = {}    # good -> 輸出国の行の産出の和
        self.soap = {}    # nat -> 石鹸の産出の和
        self.opium = {}   # 10 年 -> 清のアヘンの越境の輸入
        self.missing = []
        for s in seeds:
            ng = rows(d, 'nationgood', s)
            if ng is None:
                self.missing.append(f'nationgood_s{s}')
                continue
            for r in ng:
                if r.get('tier') == 'Service':
                    continue
                yr = int(r['year']); g = r['good']; nat = r['nation']
                I = f(r['crossImportQty']) or 0.0
                X = f(r['crossExportQty']) or 0.0
                P0 = f(r['producedQty']) or 0.0
                self.impall += I
                self.impgood[g] = self.impgood.get(g, 0.0) + I
                pi = period(yr)
                if g in GC and pi is not None:
                    self.imp[(g, pi)] = self.imp.get((g, pi), 0.0) + I
                if g in EXPORT4 and X > I:
                    self.prod[g] = self.prod.get(g, 0.0) + P0
                if g == '石鹸' and nat in ('イギリス', 'フランス'):
                    self.soap[nat] = self.soap.get(nat, 0.0) + P0
                if g == 'アヘン' and nat == '清':
                    dec = yr // 10 * 10
                    self.opium[dec] = self.opium.get(dec, 0.0) + I
                P, D, Sh, Stk, pg = (f(r[k]) for k in ('producedQty', 'demandQty', 'shortageQty', 'stockQty', 'priceMeanGold'))
                if None in (P, D, Sh, Stk) or D < 1:
                    continue
                now = max(P + I, min(P + I + Stk, D))
                fix = max(P + I, min(P + Stk, D))
                self.ng[(s, nat, r['year'], g)] = dict(P=P, D=D, Sh=Sh, I=I, pg=pg, r=(now / fix if fix > 0 else None))
            mg = rows(d, 'mongood', s)
            if mg is None:
                self.missing.append(f'mongood_s{s}')
            for r in mg or []:
                self.mon[(s, r['nation'], r['goodName'])] = f(r['maxPxr'])


def gate_a(b, a, goods):
    ratios = []
    ub = []
    per = {g: [] for g in goods}
    for k, v in b.ng.items():
        s, nat, yr, g = k
        if g not in goods or v['r'] is None or v['r'] <= 1.2:
            continue
        mx = b.mon.get((s, nat, g))
        w = a.ng.get(k)
        if mx is not None and mx < 20 and w and v['pg'] and w['pg'] and v['pg'] > 0:
            ratios.append(w['pg'] / v['pg']); per[g].append(w['pg'] / v['pg']); ub.append(v['r'])
    return ratios, ub, per


def short_ratio(side, pred):
    sh = d = 0.0
    n = 0
    for k, v in side.ng.items():
        if pred(k, v):
            sh += v['Sh']; d += v['D']; n += 1
    return n, (sh / d if d > 0 else float('nan'))


def tradeskip(d, seeds):
    tot = {}
    nrow = 0
    have = False
    for s in seeds:
        t = rows(d, 'tradeskip', s)
        if t is None:
            continue
        have = True
        for r in t:
            nrow += 1
            for c in ('xpEndPriceHigh', 'xpEndXPriceSmall', 'xpEndXNeedSmall', 'xpEndYZero', 'xpEndBudget', 'xpEndCapMid', 'xpEndDealt', 'xpEndGuard'):
                tot[c] = tot.get(c, 0.0) + (f(r.get(c)) or 0.0)
    return (nrow, tot) if have else None


def tskpair(d, seeds):
    sel = {}
    have = False
    for s in seeds:
        t = rows(d, 'tskpair', s)
        if t is None:
            continue
        have = True
        for r in t:
            sel.setdefault((s, r['year'], r['nation'], r['good']), set()).add(r['seller'])
    if not have:
        return None
    return len(sel), sum(1 for v in sel.values() if len(v) == 1)


def pband(d, seeds):
    tot = {}
    have = False
    for s in seeds:
        t = rows(d, 'pband_s', s)
        if t is None:
            continue
        have = True
        for r in t:
            g = r['good']
            x = tot.setdefault(g, [0.0, 0.0])
            x[0] += f(r.get('bandHitMonths')) or 0.0; x[1] += f(r.get('regionMonths')) or 0.0
    return tot if have else None


def main():
    av = sys.argv[1:]
    opt = {'--null': None, '--seeds': '1-10', '--name': 'arm'}
    pos = []
    i = 0
    while i < len(av):
        if av[i] in opt:
            opt[av[i]] = av[i + 1]; i += 2
        else:
            pos.append(av[i]); i += 1
    base, arm = pos[0], pos[1]
    a0, a1 = (int(x) for x in opt['--seeds'].split('-'))
    seeds = range(a0, a1 + 1)
    name = opt['--name']
    B, A = Side(base, seeds), Side(arm, seeds)
    N = Side(opt['--null'], seeds) if opt['--null'] else None
    print(f'# (1494) c163im gate_im2.py 基線={base} 比べる側={arm}（{name}）N1={opt["--null"] or "なし"} 種 {a0}〜{a1}')
    for nm, sd in (('基線', B), (name, A)) + ((('N1', N),) if N else ()):
        if sd.missing:
            print(f'  欠けた表 {nm}：{" ".join(sd.missing)}')
    names = set(k[3] for k in B.ng) | set(B.impgood)
    lost = [g for g in GC + MAIN if g not in names]
    print(f'  財の名の確かめ（基線の表に無い名）：{lost or "なし"}')
    # 門 A
    ratios, ub, per = gate_a(B, A, MAIN)
    med = st.median(ratios) if ratios else float('nan')
    print(f'門 A：行 {len(ratios)}・{name}÷基線 の priceMeanGold の中央 {med:.4f}（門＝1.2 以上）→ {"緑" if med >= 1.2 else "赤"}')
    print(f'  上界（静かな見積もり＝同じ行の基線の r の中央）：{st.median(ub) if ub else float("nan"):.4f}')
    for g in MAIN:
        v = per[g]
        print(f'  記録 {g}：行 {len(v)}・中央 {st.median(v) if v else float("nan"):.4f}')
    r2, _, per2 = gate_a(B, A, MAIN_RAW)
    print(f'記録（門 A の 8 財の〈ゴム〉を〈生ゴム〉に替えた同じ量）：行 {len(r2)}・中央 {st.median(r2) if r2 else float("nan"):.4f}・生ゴムの行 {len(per2["生ゴム"])}')
    # 門 C
    bad = []
    print(f'門 C：越境の輸入の種の和（{name}÷基線・N1÷基線）')
    for g in GC:
        cells = []
        for pi, (y0, y1) in enumerate(PER):
            b = B.imp.get((g, pi), 0.0); a = A.imp.get((g, pi), 0.0)
            n = N.imp.get((g, pi), 0.0) if N else None
            ra = a / b if b > 0 else float('nan')
            rn = (n / b if b > 0 else float('nan')) if N else None
            tag = ''
            if b < 1:
                tag = '除く（基線＜1）'
            elif N and n < b / 10:
                tag = '除く（N1 も 1/10 未満）'
            elif a < b / 10:
                tag = '赤'; bad.append((g, y0, y1, ra))
            cells.append(f'{y0}〜{y1} 基線 {b:.1f} 比 {ra:.3f}' + (f' N1 {rn:.3f}' if N else '') + (f' {tag}' if tag else ''))
        print(f'  {g}：' + '／'.join(cells))
    print(f'門 C：1/10 未満の組 {len(bad)} 件（門＝0 件）→ {"緑" if not bad else "赤"}' + ('' if N else '（N1 なし＝N1 の除外は掛けていない）'))
    for g, y0, y1, ra in bad:
        print(f'  赤の組：{g} {y0}〜{y1} 比 {ra:.3f}')
    # 記録の段
    print('記録：越境の輸入の世界の和（役務を除く・全ての財）' + f' 基線 {B.impall:.1f}・{name} {A.impall:.1f}・比 {A.impall / B.impall if B.impall else float("nan"):.4f}'
          + (f'・N1÷基線 {N.impall / B.impall:.4f}' if N and B.impall else ''))
    for nm, pred in (('輸入国の行（産出＜需要の 1 割・需要 1 以上）', lambda k, v: v['P'] < 0.1 * v['D']),):
        def agg(sd):
            D = I = 0.0
            for k, v in sd.ng.items():
                if pred(k, v):
                    D += v['D']; I += v['I']
            return D, I
        bD, bI = agg(B); aD, aI = agg(A)
        print(f'記録：{nm} ΣD の比 {aD / bD if bD else float("nan"):.4f}・I÷D の比 {(aI / aD) / (bI / bD) if bD and aD and bI else float("nan"):.4f}')
    g5 = lambda k, v: v['I'] > 0.05 * v['D'] and v['Sh'] > 0.02 * v['D']
    nb, sb = short_ratio(B, g5); na, sa = short_ratio(A, g5)
    print(f'記録（旧の門 5）：輸入 5% 超かつ不足 2% 超の行 基線 {nb}・{name} {na}・比 {na / nb if nb else float("nan"):.4f}／その行の Σ不足÷Σ需要 基線 {sb:.4f}・{name} {sa:.4f}')
    m8 = lambda k, v: k[3] in MAIN
    _, sb8 = short_ratio(B, m8); _, sa8 = short_ratio(A, m8)
    print(f'記録（旧の門 B）：主な 8 財の全ての行の Σ不足÷Σ需要 基線 {sb8:.4f}・{name} {sa8:.4f}・比 {sa8 / sb8 if sb8 else float("nan"):.4f}')
    for nm, d in (('基線', base), (name, arm)):
        ts = tradeskip(d, seeds)
        tp = tskpair(d, seeds)
        if ts is None:
            print(f'記録 tradeskip {nm}：なし')
        else:
            print(f'記録 tradeskip {nm}：行 {ts[0]}・' + '・'.join(f'{c} {v:.0f}' for c, v in ts[1].items()))
        print(f'記録 tskpair {nm}：' + ('なし' if tp is None else f'(種,年,国,財) {tp[0]}・売り手が 1 つ {tp[1]}'))
    pb, pa = pband(base, seeds), pband(arm, seeds)
    if pb is None or pa is None:
        print(f'記録 pband_s：基線 {"あり" if pb else "なし"}・{name} {"あり" if pa else "なし"}')
    else:
        print('記録 pband_s（bandHitMonths／regionMonths・種の和）基線 → ' + name)
        for g in MAIN + ['生ゴム', 'パーム油']:
            x, y = pb.get(g, [0, 0]), pa.get(g, [0, 0])
            print(f'  {g}：{x[0]:.0f}／{x[1]:.0f} → {y[0]:.0f}／{y[1]:.0f}')
    print('記録：財ごとの越境の輸入の種の和の比（全ての年）')
    print('  ' + '・'.join(f'{g} {A.impgood.get(g, 0) / B.impgood[g]:.3f}' if B.impgood.get(g) else f'{g} -' for g in GC))
    print('記録（向き）：越境の輸入 1850〜1899 → 1900〜1950')
    for g in ('パーム油', '生ゴム'):
        for nm, sd in (('基線', B), (name, A)) + ((('N1', N),) if N else ()):
            p1, p2 = sd.imp.get((g, 1), 0.0), sd.imp.get((g, 2), 0.0)
            print(f'  {g} {nm}：{p1:.1f} → {p2:.1f}（{"増える" if p2 > p1 else "増えない"}）')
    print('記録（向き）：清のアヘンの越境の輸入（10 年ごと・1780〜1880 年代）')
    for nm, sd in (('基線', B), (name, A)) + ((('N1', N),) if N else ()):
        print(f'  {nm}：' + '・'.join(f'{dd} {sd.opium.get(dd, 0.0):.1f}' for dd in range(1780, 1890, 10)))
    print('記録：輸出国の行（越境の輸出＞輸入）の産出の和 基線 → ' + name)
    print('  ' + '・'.join(f'{g} {B.prod.get(g, 0):.0f}→{A.prod.get(g, 0):.0f}' for g in EXPORT4))
    print('記録：英仏の石鹸の産出の和 基線 → ' + name + '：' + '・'.join(f'{n} {B.soap.get(n, 0):.0f}→{A.soap.get(n, 0):.0f}' for n in ('イギリス', 'フランス')))


main()
