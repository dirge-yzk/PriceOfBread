# -*- coding: utf-8 -*-
"""(1772) c229ra 侵略の糧食の門の読み手。

使い方
  python -I -X utf8 read_ra.py paper <基線の生>                 # 事前登録の紙（基線の生だけ）
  python -I -X utf8 read_ra.py arm <基線の生> <腕の生> [種の起点]  # 合流の読み（M と S11 にそのまま掛ける）

紙（paper）
  ① 門 11（糧食）が縛る試みの割合＝warentry_s の r_canned÷evals・sh_canned÷sh_calls（時代別）
  ② 門 11 で落ちた国×年の、国の在庫（nationgood_s の stockQty＝州の和＝首都の在庫の上界）から見た
     持てる量 H(T)＝Σ 在庫×(1−劣化)^T と、要る量 req＝20＋20×M（M＝標的の軍事力・生に無い＝0.5・1・5 を並べる）の比
  ③ 遠征の長さ T ごとに、缶詰が〈値段÷生き残り〉で最も安い国×年の割合（缶詰の在庫が正のとき）
腕（arm）
  ④ invade_s の右端の列（月数・要る量・持てる量・旧の缶詰の在庫・財ごとの買い）を読む：
     遠征の件数・新の門と旧の門の可否の数え・缶詰の買いの割合（時代別・T 別）・生き残りの割合
  ⑤ 戦争の行（wars_s の行の数）・侵略の件数・屈服の数を基線と並べる（記録）
  ⑥ 家計の缶詰（nationgood_s の 缶詰 の demandQty の和）を基線と並べる（記録）
計器の列は名で読む（列の数で行を捨てない＝★(749)）。エンジンの関数は呼ばない。
"""
import csv, glob, json, os, sys, math
from collections import defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))))


def food_goods():
    """goods.json の nutrition>0 かつ nonTradeable でない財（この線で缶詰も入る）＋缶詰。名→劣化。"""
    p = os.path.join(ROOT, 'PriceOfBread.SimCore', 'goods.json')
    g = json.load(open(p, encoding='utf-8-sig'))
    out = {}
    for x in g:
        if ((x.get('nutrition') or -1) > 0 and not x.get('nonTradeable')) or x['name'] == '缶詰':
            out[x['name']] = (x['id'], float(x['wearRatePerMonth']))
    return out


def rows(path):
    with open(path, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r, None)
        if h is None:
            return
        for line in r:
            if len(line) < len(h):
                continue
            yield dict(zip(h, line))


def seeds(d, table):
    out = {}
    for p in glob.glob(os.path.join(d, table + '_s*.tsv')):
        s = os.path.basename(p)[len(table) + 2:-4]
        if s.isdigit():
            out[int(s)] = p
    return dict(sorted(out.items()))


def era(y):
    y = int(y)
    return '1783-1814' if y < 1815 else '1815-1870' if y < 1871 else '1871-1914' if y < 1915 else '1915-1950'


def fnum(v):
    try:
        x = float(v)
        return x if math.isfinite(x) else 0.0
    except ValueError:
        return 0.0


def q(xs, p):
    if not xs:
        return float('nan')
    xs = sorted(xs)
    return xs[min(len(xs) - 1, int(p * (len(xs) - 1) + 0.5))]


def paper(base):
    fg = food_goods()
    print('# 糧食の財（goods.json・nutrition>0 かつ取引できる＋缶詰）:', ', '.join(f'{k}(劣化{v[1]})' for k, v in fg.items()))
    # ① 門 11 の割合
    agg = defaultdict(lambda: [0, 0, 0, 0, 0, 0])
    blocked = defaultdict(int)   # (seed, year, nation) -> r_canned
    for s, p in seeds(base, 'warentry').items():
        for r in rows(p):
            e = era(r['year'])
            a = agg[e]
            a[0] += int(fnum(r['evals'])); a[1] += int(fnum(r['r_canned'])); a[2] += int(fnum(r['r_ok']))
            a[3] += int(fnum(r['sh_calls'])); a[4] += int(fnum(r['sh_canned'])); a[5] += int(fnum(r['sh_pass']))
            if fnum(r['r_canned']) > 0:
                blocked[(s, r['year'], r['nation'])] += int(fnum(r['r_canned']))
    print('\n## ① 門 11（糧食）が縛る試み（warentry_s・全種の和）')
    print('時代\tevals\tr_canned\tr_ok\tr_canned÷evals\tsh_calls\tsh_canned\tsh_pass\tsh_canned÷sh_calls')
    tot = [0] * 6
    for e in sorted(agg):
        a = agg[e]
        tot = [x + y for x, y in zip(tot, a)]
        print(f'{e}\t{a[0]}\t{a[1]}\t{a[2]}\t{a[1]/max(1,a[0]):.4f}\t{a[3]}\t{a[4]}\t{a[5]}\t{a[4]/max(1,a[3]):.4f}')
    print(f'計\t{tot[0]}\t{tot[1]}\t{tot[2]}\t{tot[1]/max(1,tot[0]):.4f}\t{tot[3]}\t{tot[4]}\t{tot[5]}\t{tot[4]/max(1,tot[3]):.4f}')
    # ② 在庫から見た持てる量
    stock = {}   # (seed, year, nation) -> {good: (stock, price)}
    hh = defaultdict(float)
    for s, p in seeds(base, 'nationgood').items():
        for r in rows(p):
            if r['good'] in fg:
                stock.setdefault((s, r['year'], r['nation']), {})[r['good']] = (fnum(r['stockQty']), fnum(r['priceMeanGold']))
                if r['good'] == '缶詰':
                    hh[era(r['year'])] += fnum(r['demandQty'])
    Ts = [0, 0.5, 1, 3, 6, 10]
    print('\n## ② 門 11 で落ちた国×年（{} 件）の国の在庫から見た持てる量 H(T)＝Σ 在庫×(1−劣化)^T（首都の在庫の上界）'.format(len(blocked)))
    print('T(月)\tH の中央\tH の 10%\tH の 90%\t旧＝缶詰の在庫の中央\treq40÷H の中央\treq120÷H の中央\tH≥40 の割合\tH≥120 の割合')
    for T in Ts:
        hs, cs = [], []
        for k in blocked:
            st = stock.get(k)
            if not st:
                continue
            h = sum(v[0] * (1 - fg[g][1]) ** T for g, v in st.items())
            hs.append(h); cs.append(st.get('缶詰', (0, 0))[0])
        if not hs:
            print(f'{T}\t（照合 0 件）'); continue
        r40 = [40 / h if h > 0 else float('inf') for h in hs]
        r120 = [120 / h if h > 0 else float('inf') for h in hs]
        print(f'{T}\t{q(hs,.5):.1f}\t{q(hs,.1):.1f}\t{q(hs,.9):.1f}\t{q(cs,.5):.2f}\t{q(r40,.5):.4g}\t{q(r120,.5):.4g}\t{sum(h>=40 for h in hs)/len(hs):.3f}\t{sum(h>=120 for h in hs)/len(hs):.3f}')
    # ③ T ごとに缶詰が最も安い割合
    ncan = sum(1 for st in stock.values() if st.get('缶詰', (0, 0))[0] > 0)
    print(f'\n## 缶詰の在庫が正の国×年：{ncan} 件（全 {len(stock)} 件）')
    print('\n## ③ 缶詰の値段が立つ国×年で（缶詰は在庫 0 でも値段で並べる）、〈値段÷(1−劣化)^T〉の最も安い財が缶詰の割合（全ての国×年・nationgood_s）')
    print('T(月)\t国×年\t缶詰が最安\t割合\t最安の財の内訳（上位 4）')
    for T in Ts:
        n = c = 0
        top = defaultdict(int)
        for k, st in stock.items():
            if st.get('缶詰', (0, 0))[1] <= 0:
                continue
            best = None
            for g, (sq, pr) in st.items():
                if (sq <= 0 and g != '缶詰') or pr <= 0:   # 缶詰は在庫 0 でも値段で並べる（基線では缶詰の在庫が全ての国×年で 0＝出回った時の見込み）
                    continue
                s_ = (1 - fg[g][1]) ** T
                key = pr / s_ if s_ > 0 else float('inf')
                if best is None or key < best[0] or (key == best[0] and fg[g][0] < fg[best[1]][0]):
                    best = (key, g)
            if best is None:
                continue
            n += 1; top[best[1]] += 1
            if best[1] == '缶詰':
                c += 1
        print(f'{T}\t{n}\t{c}\t{c/max(1,n):.3f}\t' + ' '.join(f'{g}:{v}' for g, v in sorted(top.items(), key=lambda x: -x[1])[:4]))
    print('\n## 家計の缶詰の需要（nationgood_s の demandQty の和・時代別・記録）')
    for e in sorted(hh):
        print(f'{e}\t{hh[e]:.1f}')
    print('\n## 旗 0（今の形＝缶詰だけを数える）の確かめ：② の〈旧＝缶詰の在庫の中央〉が要る量 40 に届くか＝届かなければ門 T1（パンだけの在庫で開く）は旧の形で赤')


def arm(base, armd, start=1):
    fg = food_goods()
    byid = {v[0]: k for k, v in fg.items()}
    for lab, d in (('基線', base), ('腕', armd)):
        nw = sum(sum(1 for _ in rows(p)) for p in seeds(d, 'wars').values())
        inv = [r for p in seeds(d, 'invade').values() for r in rows(p)]
        sub = sum(1 for r in inv if r.get('submitted') == '1')
        print(f'## {lab}：戦争の行 {nw}・侵略 {len(inv)}・屈服 {sub}・種 {len(seeds(d, "wars"))}')
        hh = defaultdict(float)
        for p in seeds(d, 'nationgood').values():
            for r in rows(p):
                if r['good'] == '缶詰':
                    hh[era(r['year'])] += fnum(r['demandQty'])
        print('  家計の缶詰の需要（時代別）：' + ' '.join(f'{e}:{v:.1f}' for e, v in sorted(hh.items())))
    # 反証役の低の指摘：侵略の手前の門（膨張の意志・兵力・船・制海権）が縛る側へ移るかの予言を読む行（基線と腕・同じ数え方）
    gk = ('r_will', 'r_mil', 'r_ship', 'r_sea', 'r_canned', 'r_ok')
    print('\n## 侵略の門ごとの縛り（warentry_s・全種の和÷evals）')
    print('腕\tevals\t' + '\t'.join(gk))
    for lab, d in (('基線', base), ('腕', armd)):
        g = defaultdict(int)
        for p in seeds(d, 'warentry').values():
            for r in rows(p):
                g['evals'] += int(fnum(r['evals']))
                for k in gk: g[k] += int(fnum(r.get(k, 0)))
        print(f'{lab}\t{g["evals"]}\t' + '\t'.join(f'{g[k]/max(1, g["evals"]):.4f}' for k in gk))
    print('（予言〈遠征の買いが首都の主食の値を押し上げる〉は読む行なし＝記録だけ）')
    inv = [r for p in seeds(armd, 'invade').values() for r in rows(p)]
    if not inv or 'rationMonths' not in inv[0]:
        print('## 腕の invade_s に糧食の列が無い（列 rationMonths）＝読めない'); return
    buyc = [c for c in inv[0] if c.startswith('rationBuy_')]
    print('\n## 遠征ごとの糧食（腕の invade_s の右端の列）')
    newok = sum(1 for r in inv if fnum(r['rationHold']) >= fnum(r['rationReq']))
    oldok = sum(1 for r in inv if fnum(r['oldCannedStock']) >= fnum(r['rationReq']))
    print(f'遠征 {len(inv)}・新の門で通る（持てる量≥要る量・作りの上で全件＝確かめの数）{newok}・旧の門で通った筈（缶詰の在庫≥要る量）{oldok}')
    for keyf, lab in ((lambda r: era(r['year']), '時代'), (lambda r: 'T<1' if fnum(r['rationMonths']) < 1 else 'T<3' if fnum(r['rationMonths']) < 3 else 'T<6' if fnum(r['rationMonths']) < 6 else 'T≥6', '遠征の月数')):
        acc = defaultdict(lambda: [0, 0.0, 0.0, 0.0, 0.0])
        for r in inv:
            a = acc[keyf(r)]
            tot = sum(fnum(r[c]) for c in buyc)
            can = fnum(r.get('rationBuy_' + str(fg['缶詰'][0]), 0))
            a[0] += 1; a[1] += tot; a[2] += can; a[3] += fnum(r['rationDelivered']); a[4] += fnum(r['rationReq'])
        print(f'{lab}\t遠征\t買った量\t缶詰\t缶詰の割合\t届いた量÷買った量\t届いた量÷要る量')
        for k in sorted(acc):
            a = acc[k]
            print(f'{k}\t{a[0]}\t{a[1]:.1f}\t{a[2]:.1f}\t{a[2]/a[1] if a[1] > 0 else float("nan"):.3f}\t{a[3]/a[1] if a[1] > 0 else float("nan"):.3f}\t{a[3]/a[4] if a[4] > 0 else float("nan"):.3f}')
    tot = defaultdict(float)
    for r in inv:
        for c in buyc:
            tot[byid.get(int(c.split('_')[1]), c)] += fnum(r[c])
    print('財ごとの買った量（全遠征）：' + ' '.join(f'{g}:{v:.1f}' for g, v in sorted(tot.items(), key=lambda x: -x[1])))
    # 門 11 の割合（腕）
    a = [0, 0, 0, 0]
    for p in seeds(armd, 'warentry').values():
        for r in rows(p):
            a[0] += int(fnum(r['evals'])); a[1] += int(fnum(r['r_canned'])); a[2] += int(fnum(r['sh_calls'])); a[3] += int(fnum(r['sh_canned']))
    print(f'\n門 11（糧食・列の鍵 canned のまま）：r_canned÷evals {a[1]}/{a[0]}={a[1]/max(1,a[0]):.4f}・影の評価で門 11 に落ちた数 sh_canned {a[3]}（sh_calls は基線でも 0 の列＝割合にしない）')


if __name__ == '__main__':
    if len(sys.argv) >= 3 and sys.argv[1] == 'paper':
        paper(sys.argv[2])
    elif len(sys.argv) >= 4 and sys.argv[1] == 'arm':
        arm(sys.argv[2], sys.argv[3], int(sys.argv[4]) if len(sys.argv) > 4 else 1)
    else:
        print(__doc__); sys.exit(2)
