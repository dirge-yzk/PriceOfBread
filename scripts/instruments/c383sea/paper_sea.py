# (2410) c383sea 紙の台本（読むだけ・エンジンの関数は呼ばない）：門の期待の数を、設計の値と、着手前の木 b107e0f42 の式の両方で手で数え、着手前の木では門が落ちる事を並べる。後ろの段は基線の生から、止める線の相手の数と予言の元を出す。
#   python -I -X utf8 paper_sea.py [<畳みの M の置き場> <畳みの S11 の置き場>]（畳み＝fold_sea.py の出力）
import csv, math, statistics as st, sys
VS, VT, PS, PT, COAL, H = 4430, 11500, 1.1, .35, .184, 55     # 設計の値
OLD_CAP, OLD_MULT, OLD_FUEL, OLD_PORT = 30, 2.5, .0016, 1.0    # 着手前の係数
use = lambda km, wait=1.0: (km / VS + PS * wait) / 2            # 重さ 1 が片方の端から取る帆船の時間
mult = lambda km: (km / VS + PS) / (km / VT + PT); sea = lambda km: km / VT / (km / VT + PT)
R = []
def gate(n, what, new, old, tol=1e-3): R.append((n, what, new, old, '落ちる' if any(abs(a - b) > tol * max(1, abs(a)) for a, b in zip(new, old)) else '★通る'))
gate('H1', '重さ 100・8,000 km の両端の時間', [100 * use(8000)], [100])
gate('H2', '同 2,000 km', [100 * use(2000)], [100])
gate('H3', '両端の残り 100 で通る重さ（8,000・2,000 km）', [100 / use(8000), 100 / use(2000)], [100, 100])
gate('H4', '汽船の倍（2,000・8,000 km・荷の無い国）', [mult(2000), mult(8000), PS / PT], [OLD_MULT] * 3)
gate('H5', '設備 20 の後の港の分÷前（潜在量 50 と 5）', [30 / 50, 0], [1, 1])
gate('H6', '同じ隻数の石炭 8,000÷2,000 km', [sea(8000) / sea(2000)], [1])
gate('H15', '開幕の船腹（重さ 1,000・7,000 km・片方の設備 400）', [1000 * 7000 / VS + 1600 * PS / 2], [2000])
gate('H19', '運賃の受け取り 汽船 35.2÷帆船 100', [1], [100 / mult(5000) / 100])
gate('H20', '船腹 0.8 倍の時の律速率（設備 70 の港・設備の無い港）', [.8, .8], [min(1, (.8 * 100 + 70 * OLD_PORT) / 100), .8])
gate('H21', '待ちの無い国の汽船の倍', [VT / VS], [OLD_MULT])
gate('H22', '設備＝潜在量の港へ払うか（1＝払う）', [0], [1])
gate('H23', '国の荷の km だけ 2 倍の時の土地の見込みの倍', [1], [use(10000) / use(5000)])
gate('H24', '両端の設備が違う 1 件の通る重さ（残り 100 と 1e6・逆）', [100 / use(5000, .4), 100 / use(5000)], [100, 100])
gate('H25', '船の無い国の通らなかった荷の運び（重さ 100・6,000 km）', [100 * 6000 / 2], [0])
gate('H26', '買った 1 隻が船腹へ足す量（帆船・汽船）', [H, H], [OLD_CAP, OLD_CAP * OLD_MULT])
print('門\t中身\t設計の数\t着手前の木の式の数\t着手前の木では')
for n, w, a, b, x in R: print(n, w, '・'.join(f'{v:.4g}' for v in a), '・'.join(f'{v:.4g}' for v in b), x, sep='\t')
bad = [r[0] for r in R if r[4] != '落ちる']; print('結び：門', len(R), '・着手前の木で通ってしまう門', bad or '無し')
print(f'手の数：汽船の海にいる割合 {sea(2000):.3f}→{sea(8000):.3f}・H1÷H2 {use(8000) / use(2000):.3f}（km 4 倍）・km 2 倍（4,000→8,000）なら {use(8000) / use(4000):.3f} 倍＝全体では 2 倍にならない')
if len(sys.argv) > 2:
    T = lambda t: [r for d in sys.argv[1:3] for r in csv.DictReader(open(f'{d}/{t}.tsv', encoding='utf-8'), delimiter='\t')]
    W = '世界'; S = [str(s) for s in range(1, 21)]
    q = {(r['s']): int(r['colonies']) for r in T('cp') if r['q'] == '268' and r['nation'] == '清'}; v = [q.get(s, 0) for s in S]
    print(f'基線 L4：1850 年の清の植民地の州 種 1〜10 {st.mean(v[:10]):.2f}・1〜20 {st.mean(v):.2f}・標準偏差 {st.stdev(v):.2f}・種ごと', *v)
    k = {r['s']: float(r['sea']) for r in T('sk') if r['year'] == '1790' and r['nation'] == W}; v = [k[s] for s in S]
    print(f'基線 L5②：1790 年の世界の海の荷の重さ 平均 {st.mean(v):.4g}・種ごとの振れ（標準偏差÷平均） {st.stdev(v) / st.mean(v):.3f}・種 1〜10÷11〜20 {st.mean(v[:10]) / st.mean(v[10:]):.3f}')
    o = [r for r in T('os') if r['solved'] == '1']; print(f'基線 L5①：開幕の船腹÷目標−1 の最大 {max(abs(float(r["after"]) / float(r["target"]) - 1) for r in o if float(r["target"]) > 0):.2g}（解いた国 {len(o) / 20:.0f}）')
    tr = {}
    for r in T('tr'):
        if r['nation'] == W and r['route'] == '1': tr[r['s'], int(r['year'])] = (float(r['weight']), float(r['weightSeaKm']))
    pt = {(r['s'], int(r['year'])): (float(r['built']), float(r['pot'])) for r in T('pt') if r['nation'] == W}
    def need(s, y): w, h = tr[s, y]; b, p = pt.get((s, y), (0, 0)); return h / w / VS + PS * max(0, 1 - b / p if p > 0 else 1)
    print('予言の元：要る船の時間÷重さ（1790 年の世界＝1・通った名指しの荷・設備は世界の和で引く＝粗い）：' + '・'.join(f'{y} 年 {st.mean(need(s, y) / need(s, 1790) for s in S):.2f}' for y in (1830, 1850, 1900)))
    j = {(r['s'], int(r['year'])): float(r['jammed']) for r in T('sc') if r['nation'] == W}; print('基線：海が詰まった州 ' + '・'.join(f'{y} 年 {st.mean(j[s, y] for s in S):.1f}' for y in (1790, 1830, 1850, 1870, 1900, 1930)))
