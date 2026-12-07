# (1690) c204fj 注：旗 ConscriptTargetByEnvelope は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1658) c197rc 紙の台本：戦時の徴募の目標を軍事費の器から導く線の §0 の読みと、合流の M・S11 の記録の読み。
# 呼び方：python -I -X utf8 paper_rc.py <生のフォルダ> <種の起点> <種の終点> [<比べる生のフォルダ>]
#   例（§0）：paper_rc.py D:/PoB_work/keep_1657/base_ins 1 10
#   例（合流の M）：paper_rc.py <出力>/ins 1 10 D:/PoB_work/keep_1657/base_ins
#   例（合流の S11）：paper_rc.py <S11 の出力>/ins 11 20 E:/PoB_work/keep_1657/a11
# 読む表：nation_s・admrule_s・stock_s・soldiervac_s（どれも基線にある）・conscripttgt_s（この線の計器＝腕にだけある・無ければ飛ばす）。
# 戦時の四半期＝admrule_s の atWarFlag 1。兵の人口比＝nation_s の soldierK÷populationK（人口 1 万以上の国）。
# 門は単体の機構の試験（ConscriptTargetByEnvelopeTests）＝この台本の数は全て記録（作者 2026-11-16 の決まり①）。
import csv, os, sys, statistics

LAWF = {0: 0.0, 1: 1.0, 2: 2.5}     # 徴兵の法の倍率（志願 0＝徴募しない・選抜 1・皆兵 UniversalConscriptionFactor 2.5）
FMIN, FMAX, FMOB, MAXSOLD = 0.02, 0.12, 0.22, 0.04
TOL = 0.01                           # [18] の許し（相対 1%）＝四半期の末の器の小さな揺れを数えない
FOCUS = ['清', 'イギリス', 'プロイセン', 'フランス']


def rd(p):
    if not os.path.exists(p):
        return None
    with open(p, encoding='utf-8', newline='') as f:
        return list(csv.DictReader(f, delimiter='\t'))


def fl(x):
    try:
        v = float(x)
        return v if v == v else None
    except (TypeError, ValueError):
        return None


def med(a):
    return statistics.median(a) if a else float('nan')


def read(d, s0, s1):
    acc = {}
    tgt = {'rows': 0, 'warRows': 0, 'bind': 0, 'over': 0, 'oldGtNew': 0, 'nat': {}, 'bindLaw': 0, 'leak': 0, 'leakNat': {}}
    qing = [0.0, 0.0]
    allmax = 0.0
    for s in range(s0, s1 + 1):
        nat = rd(os.path.join(d, 'nation_s%d.tsv' % s))
        adm = rd(os.path.join(d, 'admrule_s%d.tsv' % s))
        if nat is None or adm is None:
            print('  種 %d：nation_s か admrule_s が無い＝飛ばす' % s)
            continue
        nk = {(r['quarter'], r['nation']): r for r in nat}
        st = {(r['time'].lower(), r['nation']): r for r in (rd(os.path.join(d, 'stock_s%d.tsv' % s)) or [])}
        sv = {(r['q'], r['nation']): r for r in (rd(os.path.join(d, 'soldiervac_s%d.tsv' % s)) or [])}
        for r in nat:
            pop, sk = fl(r['populationK']), fl(r['soldierK'])
            if pop and pop >= 10.0 and sk is not None:
                allmax = max(allmax, sk / pop)
                if r['nation'] == '清':
                    qing[0] = max(qing[0], sk); qing[1] = max(qing[1], sk / pop)
        for a in adm:
            if a['atWarFlag'] != '1':
                continue
            q, n = a['quarter'], a['nation']
            key = n if n in FOCUS else '他'
            e = acc.setdefault(key, {'n': 0, 'share': [], 'lawN': 0, 'loGt': 0, 'hiGt': 0, 'econ': 0, 'pay': [], 'ready': [], 'equip': [], 'soldOverSeat': []})
            e['n'] += 1
            r = nk.get((q, n))
            seats, man, sold = fl(a['seatsK']), fl(a['manLimitK']), fl(a['soldierK'])
            if a['popSideDecidesFlag'] == '0':
                e['econ'] += 1
            if r is not None:
                pop = fl(r['populationK'])
                if pop and sold is not None:
                    e['share'].append(sold / pop)
                law = int(fl(r['conscriptionLaw']) or 0)
                if law >= 1 and seats is not None and man:
                    e['lawN'] += 1
                    nm = man / MAXSOLD
                    f = FMOB if r['mobilizedFlag'] == '1' else FMAX
                    if FMIN * LAWF[law] * nm > seats:
                        e['loGt'] += 1
                    if f * LAWF[law] * nm > seats:
                        e['hiGt'] += 1
            if seats and sold is not None:
                e['soldOverSeat'].append(sold / seats)
            v = sv.get((q, n))
            if v is not None and fl(v.get('seatPayRate')) is not None:
                e['pay'].append(fl(v['seatPayRate']))
            t = st.get(('q' + q, n))
            if t is not None:
                if fl(t.get('militaryReadinessShare')) is not None:
                    e['ready'].append(fl(t['militaryReadinessShare']))
                if fl(t.get('capitalEquipFillShare')) is not None:
                    e['equip'].append(fl(t['capitalEquipFillShare']))
        ct = rd(os.path.join(d, 'conscripttgt_s%d.tsv' % s))
        if ct is not None:
            ck = {(r['quarter'], r['nation']): r for r in ct}
            for r in ct:
                tgt['rows'] += 1
                if r['atWarFlag'] != '1':
                    continue
                tgt['warRows'] += 1
                old, new, econ, sold = fl(r['oldWarTargetK']), fl(r['newWarTargetK']), fl(r['econLimitK']), fl(r['soldierK'])
                if old is not None and new is not None and old > new * (1 + 1e-9):
                    tgt['oldGtNew'] += 1
                if econ is not None and old is not None and econ < old:
                    tgt['bind'] += 1
                if r['lawCode'] != '0' and econ is not None and old and new:
                    k = r['nation'] if r['nation'] in FOCUS else '他'
                    tgt['nat'].setdefault(k, ([], []))[0].append(econ / old)
                    if sold is not None:
                        tgt['nat'][k][1].append(sold / new)
                if econ is not None and sold is not None and sold > max(econ, fl(r['seatsK']) or 0) * (1 + 1e-9):
                    tgt['over'] += 1
                # [18] の数え方（事前登録の追記 [18]・反証役の高の直し）：分母＝徴兵の法あり（lawCode≥1）かつ器＜旧の頂（bind）の戦時の行。
                # 分子＝そのうち、兵が前の四半期より増えた（×(1＋TOL)）かつ 兵＞max(器, 席) の上界×(1＋TOL)。上界の器と席は、この四半期と前の四半期の大きい方
                # （四半期の中で器が下がっただけの行を数えない）。戦時は兵が減る道が無い（除隊は平時だけ）＝器の上に残った兵は数えず、器を超えて引いた行だけを数える。
                if r['lawCode'] != '0' and econ is not None and old is not None and econ < old:
                    tgt['bindLaw'] += 1
                    pr = ck.get((str(int(r['quarter']) - 1), r['nation']))
                    if pr is not None and sold is not None:
                        ps, pe, pz = fl(pr['soldierK']), fl(pr['econLimitK']), fl(pr['seatsK'])
                        hi = max(econ, pe or 0, fl(r['seatsK']) or 0, pz or 0)
                        if ps is not None and sold > ps * (1 + TOL) and sold > hi * (1 + TOL):
                            tgt['leak'] += 1
                            k = r['nation'] if r['nation'] in FOCUS else '他'
                            tgt['leakNat'][k] = tgt['leakNat'].get(k, 0) + 1
    return acc, tgt, qing, allmax


def show(label, d, s0, s1):
    acc, tgt, qing, allmax = read(d, s0, s1)
    print('[%s] %s 種 %d〜%d' % (label, d, s0, s1))
    print('  [R4] 清の兵K の最大 %.4g・清の兵の人口比の最大 %.3g・全ての国（人口 1 万以上）の兵の人口比の最大 %.3g' % (qing[0], qing[1], allmax))
    for k in FOCUS + ['他']:
        e = acc.get(k)
        if not e:
            print('  %s 戦時の四半期 0' % k); continue
        ln = max(1, e['lawN'])
        print('  %s 戦時の四半期 %d・兵の人口比 中央 %.4f 最大 %.4f・徴兵の法あり %d（割合の項＞席：床 0.02 で %.2f・頂 %.2f）・器が席を決める（popSide 0）%.2f・兵÷席 中央 %.2f 最大 %.3g・兵の受け取り 中央 %.3f・即応度 中央 %.4f・装備の充足 中央 %.4f'
              % (k, e['n'], med(e['share']), max(e['share']) if e['share'] else float('nan'), e['lawN'], e['loGt'] / ln, e['hiGt'] / ln,
                 e['econ'] / max(1, e['n']), med(e['soldOverSeat']), max(e['soldOverSeat']) if e['soldOverSeat'] else float('nan'),
                 med(e['pay']), med(e['ready']), med(e['equip'])))
    if tgt['rows']:
        print('  [T] conscripttgt_s 行 %d・戦時 %d・器が割合の項より小さい（econ＜旧の頂）%d・旧の頂＞新の頂 %d・兵＞max(器, 席) %d'
              % (tgt['rows'], tgt['warRows'], tgt['bind'], tgt['oldGtNew'], tgt['over']))
        print('  [T18] 門（[18]）：徴兵の法ありの bind %d・器を超えて兵が増えた行 %d（%.2f%%）＝門〈1%% 以下〉は %s・国の内訳 %s'
              % (tgt['bindLaw'], tgt['leak'], 100.0 * tgt['leak'] / max(1, tgt['bindLaw']),
                 '通る' if tgt['bindLaw'] > 0 and tgt['leak'] <= 0.01 * tgt['bindLaw'] else '落ちる',
                 ' '.join('%s %d' % (k, v) for k, v in sorted(tgt['leakNat'].items()))))
        for k in FOCUS + ['他']:
            a, b = tgt['nat'].get(k, ([], []))
            print('  [T] %s 徴兵の法ありの戦時の行 %d・器÷旧の頂 中央 %.3f・器＜旧の頂の割合 %.2f・兵÷新の頂 中央 %.2f 最大 %.3g'
                  % (k, len(a), med(a), sum(1 for x in a if x < 1) / max(1, len(a)), med(b), max(b) if b else float('nan')))
    else:
        print('  [T] conscripttgt_s が無い（基線）')


if __name__ == '__main__':
    d, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    show('腕' if len(sys.argv) > 4 else '基線', d, s0, s1)
    if len(sys.argv) > 4:
        show('基線', sys.argv[4], s0, s1)
