# (1524) c170rc：崩壊の講和の届き（Diplomacy.cs:2404）の紙の台本と、合流の M・S11 で読む記録の読み手。
# 使い方：python -I -X utf8 scripts/instruments/c170rc/rc_read.py <生のフォルダ> <種の最初> <種の最後>
#   例：基線 E:/PoB_work/keep_1523/base_ins 1 10 ／ S11 の生 <...>/a11 11 20 ／ N1 E:/PoB_work/keep_1515/n1 1 10
# エンジンの関数は呼ばない。式は事前登録 measurements/m1524_20261202_prereg_rc.txt の文から独立に書いた：
#   旧＝1.5×Clamp01(2×勝ち手の累計の押し÷(両者の和＋1e-12))・新＝1.5×勝ち手の累計の押し÷(両者の和＋1e-12)。
# 敗者の決め方は計器の旗（oldCollapseAFlag・oldCollapseBFlag）から：片側だけならその側・両側なら書き換えの後の戦勝点の符号
#   （符号 0 なら厭戦の大きい側）。表の数は 10 桁の有効数字なので、一致は相対 1e-7 で見る。
# 出力は全て記録（採否の門ではない＝作者 2026-11-16 の①）。〈形の一致〉の行だけが〈機構が狙いどおり働いたか〉の世界の側の読み。
import sys, os, collections

HOME = ('Core', 'Integrated')   # 本国格（cederule_s の tierBefore）
UK = 'イギリス'


def rows(path):
    with open(path, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    if not lines:
        return [], {}
    h = lines[0].split('\t')
    return [l.split('\t') for l in lines[1:] if l], {n: i for i, n in enumerate(h)}


def fl(x):
    try:
        return float(x)
    except ValueError:
        return float('nan')


def same(a, b):
    return abs(a - b) <= 1e-7 * max(1.0, abs(b))


def old_form(w, l):
    q = 2.0 * w / (w + l + 1e-12)
    q = 0.0 if not (q > 0) else (1.0 if q > 1 else q)
    return 1.5 * q


def new_form(w, l):
    return 1.5 * w / (w + l + 1e-12)


BINS = [(0.0, 0.5), (0.5, 1.0), (1.0, 1.2), (1.2, 1.4), (1.4, 1.5 - 1e-7), (1.5 - 1e-7, 9.9)]


def binof(v):
    for k, (a, b) in enumerate(BINS):
        if a <= v < b:
            return k
    return len(BINS) - 1


def main():
    if len(sys.argv) < 4:
        print('使い方：rc_read.py <生のフォルダ> <種の最初> <種の最後>')
        return 2
    d, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    seeds = list(range(s0, s1 + 1))
    missing = collections.Counter()
    W = collections.Counter()
    distS = [0] * len(BINS); distNew = [0] * len(BINS); distOld = [0] * len(BINS)
    seedStuck = {}
    for s in seeds:
        p = os.path.join(d, f'wexit_s{s}.tsv')
        if not os.path.exists(p):
            missing['wexit_s'] += 1; continue
        R, ix = rows(p)
        n = st = 0
        for r in R:
            ca, cb = r[ix['oldCollapseAFlag']] == '1', r[ix['oldCollapseBFlag']] == '1'
            if not (ca or cb):
                continue
            sc = fl(r[ix['imposeScore']]); pa = fl(r[ix['cumPushA']]); pb = fl(r[ix['cumPushB']])
            if ca and cb:
                if sc < 0: aLoses = True
                elif sc > 0: aLoses = False
                else: aLoses = fl(r[ix['exhA']]) > fl(r[ix['exhB']])
            else:
                aLoses = ca
            w, l = (pb, pa) if aLoses else (pa, pb)
            o, nw, a = old_form(w, l), new_form(w, l), abs(sc)
            n += 1; W['rows'] += 1
            if same(a, o): W['matchOld'] += 1
            if same(a, nw): W['matchNew'] += 1
            if same(o, nw): W['oldEqNew'] += 1
            if a >= 1.5 - 1e-7: W['stuck'] += 1; st += 1
            if nw >= 1.5 - 1e-7: W['stuckNew'] += 1
            if l == 0: W['loserPush0'] += 1
            if w + l <= 1e-12: W['pushSum0'] += 1
            if o >= 1.0: W['oldDecisive'] += 1
            if nw >= 1.0: W['newDecisive'] += 1
            if o >= 1.0 and nw < 1.0: W['oldDecNewNot'] += 1
            if o >= 1.2: W['old12'] += 1
            if nw >= 1.2: W['new12'] += 1
            if o >= 1.4: W['old14'] += 1
            if nw >= 1.4: W['new14'] += 1
            distS[binof(a)] += 1; distNew[binof(nw)] += 1; distOld[binof(o)] += 1
        seedStuck[s] = (st, n)
    n = max(1, W['rows'])
    print(f'# rc_read {d} 種 {s0}〜{s1}  欠けた表 {dict(missing) or "なし"}')
    print('## A. wexit_s の崩壊の書き換えの行（oldCollapseA か B が 1）')
    print(f'行 {W["rows"]}・書き換えの後の |戦勝点|＝旧の式 {W["matchOld"]}（{W["matchOld"]/n:.3f}）・＝新の式 {W["matchNew"]}（{W["matchNew"]/n:.3f}）・旧と新が同じ値の行 {W["oldEqNew"]}')
    print(f'1.5 に張り付く行（|戦勝点|≥1.5−1e-7）{W["stuck"]}（{W["stuck"]/n:.3f}）・新の式で張り付く行 {W["stuckNew"]}（負け手の押し 0 の行 {W["loserPush0"]}・押しの和 0 の行 {W["pushSum0"]}）')
    print(f'決定的（≥1.0）旧 {W["oldDecisive"]}・新 {W["newDecisive"]}・旧で決定的で新で届かない（戦争が続く側へ移る）{W["oldDecNewNot"]}')
    print(f'本国の割譲の門 1.2 以上 旧 {W["old12"]}・新 {W["new12"]}・属国化の門 1.4 以上 旧 {W["old14"]}・新 {W["new14"]}')
    lab = ['[0,0.5)', '[0.5,1)', '[1,1.2)', '[1.2,1.4)', '[1.4,1.5)', '1.5']
    print('分布 ' + '・'.join(f'{lab[k]} 表 {distS[k]}/旧の式 {distOld[k]}/新の式 {distNew[k]}' for k in range(len(BINS))))
    print('種ごとの張り付き ' + ' '.join(f's{s}:{a}/{b}' for s, (a, b) in sorted(seedStuck.items())))

    print('## B. 記録（採否に使わない）')
    ced = collections.Counter(); ukRecv = collections.Counter(); ukSeeds = set(); ukN = 0; ukCore = 0
    for s in seeds:
        p = os.path.join(d, f'cederule_s{s}.tsv')
        if not os.path.exists(p):
            missing['cederule_s'] += 1; continue
        R, ix = rows(p)
        for r in R:
            if r[ix['how']] == 'Ceded' and r[ix['tierBefore']] in HOME:
                ced[r[ix['sender']]] += 1
                if r[ix['sender']] == UK:
                    ukN += 1; ukSeeds.add(s); ukRecv[r[ix['receiver']]] += 1
                    if r[ix['tierBefore']] == 'Core': ukCore += 1
    print(f'本国格の割譲（cederule_s・Ceded・tierBefore∈Core/Integrated）全ての国 {sum(ced.values())}・送り手の上位 ' + ' '.join(f'{k}{v}' for k, v in ced.most_common(6)))
    print(f'英の本国格の割譲 {ukN}（Core {ukCore}）・起きた種 {len(ukSeeds)}（{sorted(ukSeeds)}）・相手 ' + ' '.join(f'{k}{v}' for k, v in ukRecv.most_common()))
    cs = 0; csHome = 0; csUk = 0; have = 0
    for s in seeds:
        p = os.path.join(d, f'cess_s{s}.tsv')
        if not os.path.exists(p):
            missing['cess_s'] += 1; continue
        have += 1; R, ix = rows(p)
        for r in R:
            cs += 1
            if r[ix['tier']] in HOME:
                csHome += 1
                if r[ix['loser']] == UK: csUk += 1
    print(f'cess_s（{have} 種）行 {cs}・本国格 {csHome}・英が敗者の本国格 {csUk}' if have else 'cess_s 無し')
    cp = cp12 = cpUk = 0; have = 0
    for s in seeds:
        p = os.path.join(d, f'cessp_s{s}.tsv')
        if not os.path.exists(p):
            missing['cessp_s'] += 1; continue
        have += 1; R, ix = rows(p)
        for r in R:
            cp += 1
            if fl(r[ix['absScoreIndex']]) >= 1.2: cp12 += 1
            if r[ix['loser']] == UK: cpUk += 1
    print(f'cessp_s（{have} 種）講和 {cp}・|戦勝点|≥1.2 {cp12}・英が敗者 {cpUk}' if have else 'cessp_s 無し')
    dep = collections.Counter(); have = 0
    for s in seeds:
        p = os.path.join(d, f'dep_s{s}.tsv')
        if not os.path.exists(p):
            missing['dep_s'] += 1; continue
        have += 1; R, ix = rows(p)
        for r in R:
            if r[ix['callerMember']] == 'ResolvePeace' and r[ix['kindCode']] == '1':
                dep[r[ix['callerLine']]] += 1
    print(f'講和の属国化・従属化（dep_s・ResolvePeace・kindCode 1・{have} 種）計 {sum(dep.values())}・行ごと ' + ' '.join(f':{k} {v}' for k, v in sorted(dep.items())) if have else 'dep_s 無し')
    im = 0; have = 0
    for s in seeds:
        p = os.path.join(d, f'imp_s{s}.tsv')
        if not os.path.exists(p):
            missing['imp_s'] += 1; continue
        have += 1; R, ix = rows(p); im += len(R)
    print(f'矯正講和（imp_s・{have} 種）{im}' if have else '矯正講和 imp_s 無し')
    tp = 0; have = 0
    for s in seeds:
        p = os.path.join(d, f'tport_s{s}.tsv')
        if not os.path.exists(p):
            missing['tport_s'] += 1; continue
        have += 1; R, ix = rows(p); last = {}
        for r in R:
            nat, f = r[ix['nation']], r[ix['treatyEngineFlag']] == '1'
            if f and not last.get(nat, False): tp += 1
            last[nat] = f
    print(f'条約港の始まり（tport_s・treatyEngineFlag の 0→1・{have} 種）{tp}' if have else 'tport_s 無し')
    rep = 0.0; cn = 0; have = 0
    for s in seeds:
        p = os.path.join(d, f'cpeace_s{s}.tsv')
        if not os.path.exists(p):
            missing['cpeace_s'] += 1; continue
        have += 1; R, ix = rows(p)
        for r in R:
            v = fl(r[ix['repRealIndex']])
            if v == v: rep += v
            cn += 1
    print(f'崩壊講和の賠償の和（cpeace_s・repRealIndex・{have} 種）{rep:.6g}・行 {cn}' if have else '崩壊講和の賠償 cpeace_s 無し')
    section_c(d, seeds)
    print(f'# 欠けた表（種の数）{dict(missing) or "なし"}')
    return 0


def pct(v, q):
    if not v:
        return float('nan')
    v = sorted(v)
    return v[min(len(v) - 1, int(q * (len(v) - 1) + 0.5))]


def section_c(d, seeds):
    # 反証役の指摘 1（腕の前）で足した記録：崩壊のまま講和に入らない戦争の長さ。
    # 戦争＝同じ (powerIdA, powerIdB) の行の続き（月の飛びが 1 を超えたら別の戦争）。
    # 〈崩壊のまま続く月〉＝崩壊の旗が立ち、表の決定的・疲れ・調停の旗が全て 0 で、押しの和が正の行（その月に講和の条件が立たない）。
    # 紙の見込み（旗 0 の生にだけ意味がある）：旧で決定的・新で届かない最初の行で、勝ち手の厭戦が 0.9×切り目へ届くまでの月数を、
    #   その戦争の直前 12 か月の勝ち手の厭戦の月の増えの平均で割って見積もる（増えが 0 以下なら届かない＝inf）。
    WPE = 0.9   # WarPeaceExhaustion（Coefficients.p04_trade.cs の既定・計器は読まない）
    streaks, contMonths, endAlive, eta = [], [], 0, []
    wars = 0
    for s in seeds:
        p = os.path.join(d, f'wexit_s{s}.tsv')
        if not os.path.exists(p):
            continue
        R, ix = rows(p)
        lastMonth = max((int(r[ix['month']]) for r in R), default=0)
        byPair = collections.defaultdict(list)
        for r in R:
            byPair[(r[ix['powerIdA']], r[ix['powerIdB']])].append(r)
        for rs in byPair.values():
            runs, cur, prev = [], [], None
            for r in rs:
                m = int(r[ix['month']])
                if prev is not None and m - prev > 1:
                    runs.append(cur); cur = []
                cur.append(r); prev = m
            if cur: runs.append(cur)
            for run in runs:
                col = [r for r in run if r[ix['oldCollapseAFlag']] == '1' or r[ix['oldCollapseBFlag']] == '1']
                if not col:
                    continue
                wars += 1
                k = best = cnt = 0
                for r in run:
                    c = (r[ix['oldCollapseAFlag']] == '1' or r[ix['oldCollapseBFlag']] == '1') and r[ix['oldDecisiveFlag']] == '0' \
                        and r[ix['oldWearyFlag']] == '0' and r[ix['forcedFlag']] == '0' and r[ix['pushSumPositiveFlag']] == '1'
                    k = k + 1 if c else 0
                    best = max(best, k); cnt += 1 if c else 0
                streaks.append(best); contMonths.append(cnt)
                if int(run[-1][ix['month']]) == lastMonth and run[-1] in col:
                    endAlive += 1
                for j, r in enumerate(run):
                    ca, cb = r[ix['oldCollapseAFlag']] == '1', r[ix['oldCollapseBFlag']] == '1'
                    if not (ca or cb):
                        continue
                    sc = fl(r[ix['imposeScore']]); pa = fl(r[ix['cumPushA']]); pb = fl(r[ix['cumPushB']])
                    aLoses = (sc < 0 if sc != 0 else fl(r[ix['exhA']]) > fl(r[ix['exhB']])) if (ca and cb) else ca
                    w, l = (pb, pa) if aLoses else (pa, pb)
                    if not (old_form(w, l) >= 1.0 and new_form(w, l) < 1.0):
                        continue
                    wi = 'B' if aLoses else 'A'
                    e = fl(r[ix['exh' + wi]]); cut = fl(r[ix['cut' + wi]])
                    back = run[max(0, j - 12):j + 1]
                    de = (e - fl(back[0][ix['exh' + wi]])) / max(1, len(back) - 1)
                    need = WPE * cut - e
                    eta.append(0.0 if need <= 0 else (need / de if de > 0 else float('inf')))
                    break
    print('## C. 崩壊のまま講和に入らない戦争（反証役の指摘 1・記録）')
    print(f'崩壊の行のある戦争 {wars}・崩壊のまま続く月（決定的・疲れ・調停の旗が 0）の続きの最長：中央 {pct(streaks, .5)}・90% {pct(streaks, .9)}・最大 {max(streaks, default=0)}'
          f'・12 か月以上 {sum(1 for x in streaks if x >= 12)}・60 か月以上 {sum(1 for x in streaks if x >= 60)}・120 か月以上 {sum(1 for x in streaks if x >= 120)}'
          f'・月の合計 {sum(contMonths)}・最後の月に崩壊のまま残る戦争 {endAlive}')
    fin = [x for x in eta if x != float('inf')]
    print(f'紙の見込み（旗 0 の生だけ）：旧で決定的・新で届かない戦争 {len(eta)}・勝ち手が疲れの線へ届く月数 中央 {pct(fin, .5):.1f}・90% {pct(fin, .9):.1f}・最大 {max(fin, default=0):.1f}'
          f'・36 か月超 {sum(1 for x in fin if x > 36)}・120 か月超 {sum(1 for x in fin if x > 120)}・届かない（増え 0 以下）{len(eta) - len(fin)}')


if __name__ == '__main__':
    sys.exit(main())
