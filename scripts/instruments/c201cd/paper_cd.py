# (1676) c201cd 紙の台本：徴兵の深さの重み 3 本・床・皆兵の法の倍率を Military.Step の式から消す線（A058 束 5）の §0 の読みと、合流の M・S11 の記録の読み。
# 呼び方：python -I -X utf8 paper_cd.py <生のフォルダ> <種の起点> <種の終点>
#   例（§0・基線）：paper_cd.py D:/PoB_work/keep_1675/base_ins 1 10
#   例（合流の M）：paper_cd.py <M の出力>/ins 1 10
#   例（合流の S11）：paper_cd.py <S11 の出力>/ins 11 20
# 読む表：conscripttgt_s（(1658) の計器・国×四半期）・nation_s（populationK・soldierK・conscriptionLaw）・wars_s（戦争の行・deadK）。
# この台本はエンジンの関数を呼ばない・係数を読まない：割合の値は下の定数（4ce6a5d02 の既定）を自分で持つ。
# 門ではない＝全て記録（作者 2026-11-16 の決まり①・門は単体の機構の試験 ConscriptDepthRemovalTests）。
import csv, os, sys, statistics

FMIN, FMAX, FMOB = 0.02, 0.12, 0.22    # 床 ConscriptionFloorFraction・ConscriptionFraction・MobilizationConscriptFrac（4ce6a5d02 の既定）
LAWF_OLD = {1: 1.0, 2: 2.5}            # 旧の法の倍率（選抜 1・皆兵 UniversalConscriptionFactor 2.5）＝基線の生の目標の上界と下界を組むためだけ
POWERS = ['イギリス', 'プロイセン', 'ドイツ', 'フランス', 'オーストリア', 'ロシア', 'アメリカ', '日本', 'イタリア', '清']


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


def tgt(seats, econ, frac, man):
    # 目標＝max(席, min(器, 割合×母数))（Military.WarSeat の旗 1 の形）
    w = frac * man
    return max(seats, econ if econ < w else w)


def main():
    d, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    rules = ['cur_lo', 'cur_hi', 'a', 'b']
    # cur_lo＝今の式の深さ 0（床×法の倍率・総動員なら 0.22×法の倍率）・cur_hi＝今の式の深さ 1（0.12×法の倍率・総動員なら 0.22×法の倍率）
    # a＝推奨（0.12・総動員なら 0.22・法の倍率なし）・b＝深さ 0（0.02・総動員なら 0.22・法の倍率なし）
    bind = {k: {1: 0, 2: 0} for k in rules}
    share = {k: {1: [], 2: []} for k in rules}
    n = {1: 0, 2: 0}
    actual = {1: [], 2: []}
    src = {'lawF1_univ': 0, 'lawF25_univ': 0}
    # [P5]（反証役の中 2 の記録）：総動員でない戦時で、(a) の形で器が止めない行（目標＝0.12×母数の側）の数と、その行の実際の 兵÷人口
    p5n = {1: 0, 2: 0}
    p5free = {1: 0, 2: 0}
    p5act = {1: [], 2: []}
    # [P6]（反証役の低 4 の記録）：戦時に徴兵の法を皆兵（段 2）へ上げた件数（総動員の四半期かどうかで分ける）と、その前後の闘争度
    p6 = {'mob': 0, 'nomob': 0}
    p6dmil = []
    p6ddis = []
    mx = {}
    prus10 = 0.0
    wars = civil = 0
    dead = 0.0
    seeds = 0
    for s in range(s0, s1 + 1):
        ct = rd(os.path.join(d, 'conscripttgt_s%d.tsv' % s))
        nat = rd(os.path.join(d, 'nation_s%d.tsv' % s))
        if ct is None or nat is None:
            print('  種 %d：conscripttgt_s か nation_s が無い＝飛ばす' % s)
            continue
        seeds += 1
        nk = {(r['quarter'], r['nation']): r for r in nat}
        for r in nat:
            pop, sk = fl(r['populationK']), fl(r['soldierK'])
            if not pop or pop < 10.0 or sk is None:
                continue
            k = r['nation']
            if k in POWERS:
                mx[k] = max(mx.get(k, 0.0), sk / pop)
            y = fl(r['year'])
            if k == 'プロイセン' and y is not None and 1910 <= y < 1920:
                prus10 = max(prus10, sk / pop)
        for r in ct:
            if r['atWarFlag'] != '1':
                continue
            law = int(fl(r['lawCode']) or 0)
            if law not in (1, 2):
                continue
            rn = nk.get((r['quarter'], r['nation']))
            pop = fl(rn['populationK']) if rn else None
            if not pop or pop < 10.0:
                continue
            seats, econ, man, sold = fl(r['seatsK']), fl(r['econLimitK']), fl(r['natManpowerK']), fl(r['soldierK'])
            if seats is None or econ is None or man is None:
                continue
            if law == 2:
                lf = fl(r['lawFactorRatio'])
                if lf is not None and abs(lf - 1.0) < 1e-12:
                    src['lawF1_univ'] += 1
                elif lf is not None and abs(lf - 2.5) < 1e-12:
                    src['lawF25_univ'] += 1
            mob = r['mobilizedFlag'] == '1'
            n[law] += 1
            if sold is not None:
                actual[law].append(sold / pop)
            lf = LAWF_OLD[law]
            fr = {'cur_lo': (FMOB if mob else FMIN) * lf, 'cur_hi': (max(FMAX, FMOB) if mob else FMAX) * lf,
                  'a': max(FMAX, FMOB) if mob else FMAX, 'b': FMOB if mob else FMIN}
            for k in rules:
                t = tgt(seats, econ, fr[k], man)
                share[k][law].append(t / pop)
                if econ < fr[k] * man:
                    bind[k][law] += 1
            if not mob:
                p5n[law] += 1
                if not (econ < FMAX * man):
                    p5free[law] += 1
                    if sold is not None:
                        p5act[law].append(sold / pop)
        mobq = {(r['quarter'], r['nation']) for r in ct if r['mobilizedFlag'] == '1'}
        dc = {(r['quarter'], r['nation']): r for r in (rd(os.path.join(d, 'dcont_s%d.tsv' % s)) or [])}
        for r in rd(os.path.join(d, 'lawstep_s%d.tsv' % s)) or []:
            if r['axis'] != 'ConscriptionLaw' or r['toStage'] != '2' or r['fromStage'] == '2' or r['atWarFlag'] != '1':
                continue
            p6['mob' if (r['quarter'], r['nation']) in mobq else 'nomob'] += 1
            q0 = r['quarter']
            q4 = str(int(q0) + 4)
            a0, a4 = dc.get((q0, r['nation'])), dc.get((q4, r['nation']))
            if a0 and a4:
                m0, m4 = fl(a0['militancyMeanShare']), fl(a4['militancyMeanShare'])
                d0, d4 = fl(a0['discontentMeanShare']), fl(a4['discontentMeanShare'])
                if m0 is not None and m4 is not None:
                    p6dmil.append(m4 - m0)
                if d0 is not None and d4 is not None:
                    p6ddis.append(d4 - d0)
        w = rd(os.path.join(d, 'wars_s%d.tsv' % s)) or []
        wars += len(w)
        for r in w:
            if r.get('civilWarFlag') == '1':
                civil += 1
            v = fl(r.get('deadK'))
            if v is not None:
                dead += v
    print('[P0] 生 %s 種 %d〜%d（読めた種 %d）・戦時かつ徴兵の法あり・人口 10 千以上の国×四半期：選抜 %d・皆兵 %d' % (d, s0, s1, seeds, n[1], n[2]))
    print('[P0] 皆兵の行の法の倍率の列（出どころ）：1.0 の行 %d（(1676) 後の計器＝新の式）・2.5 の行 %d（旧の式）' % (src['lawF1_univ'], src['lawF25_univ']))
    print('[P1] 目標が器で止まる割合（器＜割合の項）と 目標÷人口 の中央（規則ごと・選抜／皆兵）')
    for k in rules:
        print('  %-6s 器で止まる 選抜 %.4f・皆兵 %.4f ／ 目標÷人口の中央 選抜 %.4f%%・皆兵 %.4f%%' % (
            k, bind[k][1] / max(1, n[1]), bind[k][2] / max(1, n[2]), 100 * med(share[k][1]), 100 * med(share[k][2])))
    print('[P2] 実際の 兵÷人口 の中央（戦時・この生）：選抜 %.4f%%・皆兵 %.4f%%' % (100 * med(actual[1]), 100 * med(actual[2])))
    print('[P3] 兵÷人口の最大（全期間・人口 10 千以上）：' + '・'.join('%s %.4f' % (k, mx[k]) for k in POWERS if k in mx) + '／プロイセン 1910 年代 %.4f%%' % (100 * prus10))
    print('[P4] 戦争 %d 本（内戦 %d）・戦死の和 %.0f 千人' % (wars, civil, dead))
    print('[P5] 総動員でない戦時（選抜 %d・皆兵 %d 行）で (a) の器が止めない割合：選抜 %.4f・皆兵 %.4f ／ その行の実際の 兵÷人口 の中央：選抜 %.4f%%・皆兵 %.4f%%' % (
        p5n[1], p5n[2], p5free[1] / max(1, p5n[1]), p5free[2] / max(1, p5n[2]), 100 * med(p5act[1]), 100 * med(p5act[2])))
    print('[P6] 戦時に徴兵の法を皆兵へ上げた件数：総動員の四半期 %d・それ以外 %d ／ 4 四半期後の差の中央（dcont）：闘争度 %+.5f・不満度 %+.5f（組 %d）' % (
        p6['mob'], p6['nomob'], med(p6dmil), med(p6ddis), len(p6dmil)))


if __name__ == '__main__':
    sys.stdout.reconfigure(newline='\n')   # 出力を LF で（Windows の文字モードの CRLF にしない）
    main()
