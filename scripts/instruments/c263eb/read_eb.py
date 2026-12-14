# (1893) c263eb 平時の禁輸の出口の 2 回目の記録の台本（c262eb/read_eb.py を写した・基線の生・腕の生・種の起点を引数で受ける）。
# 2 回目の形：外す線をライバルの線 RivalTensionThreshold 40 へ（1 回目は友好の線 FriendlyTensionMax 20）。紙 [2] は新の線 40・[2a] は旧の線 20（記録）。
# 足した記録：紙の往復（外れてから同じ組に再び挑発の禁輸が立つまでの長さと件数）・計器の 5 列（旧の線の資格の延べ・往復の件数と長さの和・ならしだけの形の候補の資格の件数と長さの和）。
# 使い方: python -I -X utf8 read_eb.py <基線の生> [<腕の生>] [--seed0 1] [--seeds 10]
#   基線だけ: 紙の予言（基線の生の tensionwhy_s と wars_s から推す＝【推】）。腕も渡す: 腕の dipcool_s の禁輸の列の実測と、同じ数え方の基線を並べる（1 回目の腕の生は新しい 5 列が無い＝その行は〈列なし〉）。
# エンジンの関数は呼ばない（表だけを読む）。数は [9]（史実の桁の線＝門・作者 2026-11-16 ①）のほかは全て〈記録〉＝門にしない。
# 読む表: tensionwhy・wars・dipcool・nation・trnation・trroute（M の生に全てある・S11 は trroute が無い＝開放度は nan）。
import csv, sys, os, math, statistics as st
from collections import defaultdict

csv.field_size_limit(10**9)
args = list(sys.argv[1:])
seed0, nseeds = 1, 10
if '--seed0' in args: i = args.index('--seed0'); seed0 = int(args[i + 1]); del args[i:i + 2]
if '--seeds' in args: i = args.index('--seeds'); nseeds = int(args[i + 1]); del args[i:i + 2]
BASE = args[0]; ARM = args[1] if len(args) > 1 else None
SEEDS = list(range(seed0, seed0 + nseeds))
YEARS = (1800, 1850, 1900)
FRIENDLY = 20.0   # Coefficients.p04_trade.cs:82 FriendlyTensionMax（旧の線・既定・腕で変えない）
RIVAL = 40.0      # Coefficients.p04_trade.cs:83 RivalTensionThreshold（新の線・既定・腕で変えない）
BIG6 = ('イギリス', 'フランス', 'プロイセン', 'ロシア', 'オーストリア', 'アメリカ')
# [9] の線の中心＝平時の 2 国の間の通商の断絶（関税戦争・禁輸）の長さの中央 24 か月：露独の関税戦争 1893〜1894 約 12・米の禁輸法 1807-12〜1809-03 約 14・
# 仏瑞の関税戦争 1892-12〜1895-07 約 24〜31（24 で数える）・墺とセルビアの豚戦争 1906〜1911 約 60・仏伊の関税戦争 1888〜1898 約 120（月）の 5 件の中央。
HIST_MONTHS = 24.0
LO9, HI9 = HIST_MONTHS / 10, HIST_MONTHS * 10


def rows(d, t, s):
    p = os.path.join(d, f'{t}_s{s}.tsv')
    if not os.path.exists(p): return
    with open(p, encoding='utf-8', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t')


def has(d, t, s): return os.path.exists(os.path.join(d, f'{t}_s{s}.tsv'))


def fl(x):
    try:
        v = float(x); return v if v == v else None
    except (TypeError, ValueError): return None


def med(xs):
    xs = [x for x in xs if x is not None]
    return st.median(xs) if xs else float('nan')


def mean(xs):
    xs = [x for x in xs if x is not None]
    return sum(xs) / len(xs) if xs else float('nan')


def g(x): return 'nan' if x is None or x != x else f'{x:.4g}'


def pk(a, b): return (a, b) if a <= b else (b, a)


def war_q(d, s):
    """交戦中の組×四半期（wars_s の行＝終わった四半期 q と月数から、始まりの四半期を戻す）。"""
    w = defaultdict(set)
    for r in rows(d, 'wars', s):
        q1 = int(r['q']); m = int(float(r['months'])); q0 = q1 - math.ceil(m / 3)
        for q in range(q0, q1 + 1): w[pk(r['sideA'], r['sideB'])].add(q)
    return w


def paper(d, s, thr=None):
    """【推】挑発の禁輸の組を tensionwhy の Provocation の増えで立て、交戦で外し（終戦の解除）、
    交戦でなく緊張が thr（既定 RIVAL＝新の線）未満の四半期で外す（ならしの条件は表に無い＝外れの上界・長さの下界）。
    往復：この形で外した組に、後で再び挑発の禁輸が立った件数と、外れてから立つまでの月数（紙）。"""
    thr = RIVAL if thr is None else thr
    war = war_q(d, s)
    by = defaultdict(list); yq = {}
    for r in rows(d, 'tensionwhy', s):
        q = int(r['q']); y = int(r['year']); yq[y] = max(yq.get(y, -1), q)
        by[pk(r['nationA'], r['nationB'])].append((q, fl(r['tension']) or 0.0, fl(r['Provocation']) or 0.0))
    snap = {y: 0 for y in YEARS}
    durs = []; censored = 0; starts = 0; warcut = 0; cens_len = []; regap = []
    snapq = {yq[y]: y for y in YEARS if y in yq}
    for k, xs in by.items():
        xs.sort(); on = False; q0 = 0; prev = 0.0; qrel = None
        for q, t, pv in xs:
            atwar = q in war.get(k, ())
            if pv > prev + 1e-9 and not atwar and not on:
                on = True; q0 = q; starts += 1
                if qrel is not None: regap.append(3 * (q - qrel)); qrel = None
            prev = pv
            if on and atwar: on = False; warcut += 1; qrel = None; continue
            if on and t < thr: durs.append(3 * (q - q0)); on = False; qrel = q; continue
            if on and q in snapq:
                snap[snapq[q]] += 1
        if on: censored += 1; cens_len.append(3 * (xs[-1][0] - q0))
    return snap, durs, censored, starts, warcut, cens_len, regap


def trade(d, s):
    tn = {}
    for r in rows(d, 'trnation', s): tn[(int(r['year']), r['nation'])] = r
    yq = defaultdict(int)
    for r in rows(d, 'nation', s):
        y = int(r['year']); yq[y] = max(yq[y], int(r['quarter']))
    gdp = {}
    for r in rows(d, 'nation', s):
        y = int(r['year'])
        if y in YEARS and int(r['quarter']) == yq.get(y): gdp[(y, r['nation'])] = fl(r['nominalGdpPerYear'])
    cross = defaultdict(float)
    for r in rows(d, 'trroute', s):
        y = int(r['year'])
        if y not in YEARS or r['sellerNation'] == r['buyerNation']: continue
        v = fl(r['valueGoldPerYear']) or 0.0
        cross[(y, r['sellerNation'])] += v; cross[(y, r['buyerNation'])] += v
    if not has(d, 'trroute', s): cross = None
    z = sum(1 for r in tn.values() if ((fl(r['freightPaidGoldPerYear']) or 0) - (fl(r['freightPaidDomesticGoldPerYear']) or 0)) <= 0)
    return gdp, cross, z


def dipcool(d, s):
    """腕の dipcool_s の禁輸の 4 列（無ければ None）：年末の四半期の平時の組・外れの資格の延べ・外れた延べ・外れた組の長さの和（月）。"""
    if not has(d, 'dipcool', s): return None
    out = {'snap': {}, 'exit': 0, 'rel': 0, 'age': 0.0, 'q': 0, 'endN': None, 'endMed': None,
           'new5': False, 'exitOld': 0, 're': 0, 'reGap': 0.0, 'alt': 0, 'altAge': 0.0}
    yq = {}; rs = list(rows(d, 'dipcool', s))
    if not rs or 'embPeacePairs' not in rs[0]: return None
    out['new5'] = 'embReraiseRows' in rs[0]   # (1893) の 5 列（1 回目の腕の生には無い）
    for r in rs: yq[int(r['year'])] = max(yq.get(int(r['year']), -1), int(r['quarter']))
    for r in rs:
        y = int(r['year']); q = int(r['quarter']); out['q'] += 1
        out['exit'] += int(r['embExitRows']); out['rel'] += int(r['embReleasedRows']); out['age'] += fl(r['embReleasedAgeMonthsSum']) or 0.0
        if out['new5']:
            out['exitOld'] += int(r['embExitRowsOld']); out['re'] += int(r['embReraiseRows']); out['reGap'] += fl(r['embReraiseGapMonthsSum']) or 0.0
            out['alt'] += int(r['embAltRampRows']); out['altAge'] += fl(r['embAltRampAgeSum']) or 0.0
        if y in YEARS and q == yq[y]: out['snap'][y] = int(r['embPeacePairs'])
    out['endN'] = int(rs[-1]['embPeacePairs']); out['endMed'] = fl(rs[-1].get('embPeaceAgeMedMonths'))
    return out


def report(name, d):
    print(f'## {name}（種 {SEEDS[0]}〜{SEEDS[-1]}）')
    P = {s: paper(d, s) for s in SEEDS}
    print('[1]【推】挑発の禁輸の組（交戦でない・tensionwhy の Provocation の増えで立てる・緊張 40 未満で外す新の形の下）の年末の数（種の平均）：'
          + ''.join(f' {y} {g(mean([P[s][0][y] for s in SEEDS]))}' for y in YEARS))
    durs = [x for s in SEEDS for x in P[s][1]]
    rg = [x for s in SEEDS for x in P[s][6]]
    print(f'[2]【推】新の線 40：外れるまでの月数（ならしの条件は表に無い＝長さの下界）：件数 {len(durs)}・中央 {g(med(durs))}・平均 {g(mean(durs))}'
          f'・外れずに末まで残る組 {sum(P[s][2] for s in SEEDS)}（その長さの中央 {g(med([x for s in SEEDS for x in P[s][5]]))}）・立った延べ {sum(P[s][3] for s in SEEDS)}・交戦で切れた延べ {sum(P[s][4] for s in SEEDS)}'
          f'・往復（外れた後に同じ組へ再び立った）{len(rg)}・その間の月数の中央 {g(med(rg))}・平均 {g(mean(rg))}')
    P20 = {s: paper(d, s, FRIENDLY) for s in SEEDS}; d20 = [x for s in SEEDS for x in P20[s][1]]; r20 = [x for s in SEEDS for x in P20[s][6]]
    print(f'[2a]【推】記録：旧の線 20（1 回目の形）の紙（比べるだけ）：件数 {len(d20)}・中央 {g(med(d20))}・平均 {g(mean(d20))}・末まで残る組 {sum(P20[s][2] for s in SEEDS)}・往復 {len(r20)}')
    T = {s: trade(d, s) for s in SEEDS}
    print('[3] 大国 6 の交易÷GDP（越境の成約の額÷名目 GDP・国×種の中央）：', end='')
    for y in YEARS:
        if any(T[s][1] is None for s in SEEDS): print(f' {y} nan（trroute の表が無い）', end=''); continue
        print(f' {y} {g(med([T[s][1].get((y, n), 0.0) / v for s in SEEDS for (yy, n), v in T[s][0].items() if yy == y and n in BIG6 and v and v > 0]))}', end='')
    print()
    print(f'[4] 越境の運賃が 0 の国×年（全種の和）：{sum(T[s][2] for s in SEEDS)}')
    print('[5] 交易の開放度の中央（越境の成約の額÷名目 GDP・国×種）：', end='')
    for y in YEARS:
        if any(T[s][1] is None for s in SEEDS): print(f' {y} nan（trroute の表が無い）', end=''); continue
        print(f' {y} {g(med([T[s][1].get((y, n), 0.0) / v for s in SEEDS for (yy, n), v in T[s][0].items() if yy == y and v and v > 0]))}', end='')
    print()
    print(f'[6] 戦争の行（wars_s の行・全種の和・記録）：{sum(1 for s in SEEDS for _ in rows(d, "wars", s))}')
    Dc = {s: dipcool(d, s) for s in SEEDS}
    if any(v is None for v in Dc.values()):
        print('[7]〜[9] dipcool_s の禁輸の列が無い生（基線）＝実測なし')
        return
    print('[7] 計器：平時の禁輸の組の年末の数（種の平均）：' + ''.join(f' {y} {g(mean([Dc[s]["snap"].get(y) for s in SEEDS]))}' for y in YEARS))
    ex = sum(Dc[s]['exit'] for s in SEEDS); rel = sum(Dc[s]['rel'] for s in SEEDS); age = sum(Dc[s]['age'] for s in SEEDS)
    print(f'[8] 記録（門にしない・一致は試験 E が門）：計器の外れの資格の延べ（計器が自分で組む規則）{ex}・エンジンが外した延べ {rel}・一致 {"はい" if ex == rel else "いいえ"}（旧の木は外した延べ 0）')
    m9 = age / rel if rel else None
    v9 = 'なし（外れが 0）' if m9 is None else ('内' if LO9 <= m9 <= HI9 else '外')
    print(f'[9] 史実の桁の線（門）：外れた平時の禁輸の長さの平均 {g(m9)} か月（線 {LO9:g}〜{HI9:g}・平時の通商の断絶 5 件の中央 約 {HIST_MONTHS:g} か月）→ 線の{v9}')
    print(f'[10] 記録：末の四半期に外れずに残る平時の禁輸の組 {sum(Dc[s]["endN"] for s in SEEDS)}（種の和）・その長さの中央（種ごとの中央の中央）{g(med([Dc[s]["endMed"] for s in SEEDS if Dc[s]["endN"]]))} か月')
    if not all(Dc[s]['new5'] for s in SEEDS):
        print('[11]〜[13] (1893) の計器の 5 列が無い生（1 回目の腕）＝列なし')
        return
    eo = sum(Dc[s]['exitOld'] for s in SEEDS)
    print(f'[11] 記録：同じ盤面の旧の線 20 の外れの資格の延べ {eo}（新の線 40 の資格の延べ {ex}・旧≦新）')
    re = sum(Dc[s]['re'] for s in SEEDS); rgap = sum(Dc[s]['reGap'] for s in SEEDS)
    print(f'[12] 記録（往復・門にしない）：外れた組に再び平時の禁輸が立った件数 {re}（外れの延べ {rel} の {g(re / rel if rel else None)}）・外れてから立つまでの長さの平均 {g(rgap / re if re else None)} か月')
    al = sum(Dc[s]['alt'] for s in SEEDS); aa = sum(Dc[s]['altAge'] for s in SEEDS)
    print(f'[13] 記録（形の候補・同じ盤面）：ならしだけの形〈交戦でなく両向きの挑発のならしが流れ切った月に外す・線なし〉なら外れの資格に初めて入る件数 {al}・その長さの平均 {g(aa / al if al else None)} か月（軌道の変わりは数えない）')


report('基線', BASE)
if ARM: report('腕', ARM)
