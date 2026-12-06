# (1661) 合流の記録の台本（門ではない・予言 measurements/m1661_20261206/prediction.txt [5]・腕の前に書いた）。
# rc (1658) の [T18] の分子（paper_rc.py と同じ数え方）を、反証役 v の中の読み分けで 2 つに分ける：
#   持ち越し＝前の四半期に既に 兵＞前の四半期の max(器, 席)×(1＋TOL)・下から越えた＝それ以外。
# あわせて反証役 v2 の中の記録：列強（イギリス・プロイセン・フランス・ドイツ・オーストリア・ロシア・アメリカ・日本・イタリア）と清の兵の人口比の最大を、
#   全期間と 1914〜1918 年に分けて並べる（人口 1 万以上・nation_s の soldierK÷populationK）。
# 呼び方：python -I -X utf8 t18split.py <生のフォルダ> <種の起点> <種の終点>
import csv, os, sys

TOL = 0.01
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


d, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
bind = leak = carry = below = 0
mx = {}
for s in range(s0, s1 + 1):
    ct = rd(os.path.join(d, 'conscripttgt_s%d.tsv' % s))
    if ct is None:
        print('種 %d：conscripttgt_s が無い' % s)
    else:
        ck = {(r['quarter'], r['nation']): r for r in ct}
        for r in ct:
            if r['atWarFlag'] != '1' or r['lawCode'] == '0':
                continue
            old, econ, sold = fl(r['oldWarTargetK']), fl(r['econLimitK']), fl(r['soldierK'])
            if econ is None or old is None or not econ < old:
                continue
            bind += 1
            pr = ck.get((str(int(r['quarter']) - 1), r['nation']))
            if pr is None or sold is None:
                continue
            ps, pe, pz = fl(pr['soldierK']), fl(pr['econLimitK']), fl(pr['seatsK'])
            hi = max(econ, pe or 0, fl(r['seatsK']) or 0, pz or 0)
            if ps is not None and sold > ps * (1 + TOL) and sold > hi * (1 + TOL):
                leak += 1
                if ps > max(pe or 0, pz or 0) * (1 + TOL):
                    carry += 1
                else:
                    below += 1
    nat = rd(os.path.join(d, 'nation_s%d.tsv' % s)) or []
    for r in nat:
        pop, sk = fl(r['populationK']), fl(r['soldierK'])
        if not pop or pop < 10.0 or sk is None:
            continue
        n = r['nation'] if r['nation'] in POWERS else None
        if n is None:
            continue
        y = int(r['year'])
        e = mx.setdefault(n, [0.0, 0.0])
        e[0] = max(e[0], sk / pop)
        if 1914 <= y <= 1918:
            e[1] = max(e[1], sk / pop)
print('[T18 の読み分け] %s 種 %d〜%d：bind %d・分子 %d（%.2f%%）＝持ち越し %d・下から越えた %d' % (d, s0, s1, bind, leak, 100.0 * leak / max(1, bind), carry, below))
print('[兵の人口比の最大] 国 全期間 1914〜1918（史実の 10 倍の幅＝列強 0.003〜1.3・1914〜1918 の下端 0.011・清 0.0003〜0.03〈確証なし〉）')
for n in POWERS:
    if n in mx:
        print('  %s %.4f %.4f' % (n, mx[n][0], mx[n][1]))
