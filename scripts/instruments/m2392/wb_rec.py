# (2392) 線 c378wb〔国の水の予算〕の記録の足し（腕の前に置く・反証役の中 2 件と低 1 件への答え・記録だけ・門でない）。線の数と対の比は c378wb/gate_wb.py が正で、ここでは動かさない。
#   python -I -X utf8 wb_rec.py <基線_M.json> <基線_S.json> <線_M.json> <線_S.json>     （json は gate_wb.py fold の出力）
# (甲) 人口・産出・行政の足り・物価・届き：組の中央（同じ番号の種を対にしない）と、組の揺れの幅（平均の差の両側 5%＝2.10×√((分散の和)÷10)・基線の平均で割る）。幅の外は *
# (乙) 種の数：1949 年の人口が .97 倍未満と 1.05 倍超・アメリカとオスマンの 1820 年の行政の足りが .8 倍未満（設計 §8 の対の比。前の腕 arms69 は 1.05 倍超 5/10・2/10、オスマン .8 倍未満 2/10・2/10）
# (丙) 国ごとの起債÷歳入（どちらも自国の通貨＝比は通貨に依らない）と起きた種の数・国庫が 3 か月分に足りない月の割合
import json, math, statistics as st, sys
N9 = ('清', 'ロシア', 'オスマン', 'フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本', 'アメリカ')
EARLY = ((1783, 1789), (1790, 1799), (1800, 1809), (1810, 1815)); ERA = ((1783, 1815), (1816, 1849), (1850, 1899), (1900, 1949))
WIN = {'1845〜54': (1850,), '1890〜1909': (1890, 1900, 1910), '1930〜49': (1930, 1940, 1950)}
G = [json.load(open(p, encoding='utf-8')) for p in sys.argv[1:5]]; BM, BS, LM, LS = G
P = (('種 1〜10', BM, LM), ('種 11〜20', BS, LS))
reach = lambda d, ys: sum(d[f'水注|{y}'] - d[f'水欠|{y}'] for y in ys) / sum(d[f'必|{y}'] for y in ys)
Q = [(f'人口 {y}', lambda d, y=y: d.get(f'人|{y}')) for y in (1849, 1899, 1913, 1949)] + [(f'産出 {y}', lambda d, y=y: d.get(f'産|{y}')) for y in (1820, 1850, 1900, 1949)] \
    + [(f'行政の足り {n} {y}', lambda d, n=n, y=y: d.get(f'行|{n}|{y}')) for n in N9 for y in (1820, 1850, 1900)] + [(f'物価 {y}', lambda d, y=y: d.get(f'物|{y}')) for y in (1820, 1850, 1900, 1949)] \
    + [(f'届き {k}', lambda d, w=w: reach(d, w)) for k, w in WIN.items()]
print('(甲)\t量', *(f'{g} 基線の中央→線の中央\t平均の比\t幅%' for g, _, _ in P), sep='\t')
for nm, f in Q:
    o = []
    for g, B, L in P:
        b, l = [[v for v in map(f, D.values()) if v is not None] for D in (B, L)]
        if min(len(b), len(l)) < 3: o.append(f'居る種 {len(b)}→{len(l)}\t-\t-'); continue
        mb, ml = st.mean(b), st.mean(l); w = 2.10 * math.sqrt(st.variance(b) / len(b) + st.variance(l) / len(l))
        o.append(f'{st.median(b):.4g}→{st.median(l):.4g}{"" if len(b) == len(l) == 10 else f"〔種 {len(b)}→{len(l)}〕"}\t{ml / mb:.3f}{"*" if abs(ml - mb) > w else ""}\t{w / mb * 100:.1f}')
    print('', nm, *o, sep='\t')
print('(乙)\t同じ番号の種どうしの比で数えた種')
for g, B, L in P:
    def c(k, t): r = [L[s][k] / B[s][k] for s in B if s in L and B[s].get(k, 0) > 0 and k in L[s]]; return f'{sum(map(t, r))}/{len(r)}'
    print('', g, '人口 1949 年 .97 倍未満 ' + c('人|1949', lambda x: x < .97), '1.05 倍超 ' + c('人|1949', lambda x: x > 1.05), *(f'{n} 1820 年の行政の足り .8 倍未満 ' + c(f'行|{n}|1820', lambda x: x < .8) for n in ('アメリカ', 'オスマン')), sep='\t')
S = lambda D, k, n, e: [sum(d.get(f'{k}|{n}|{y}', 0) for y in range(e[0], e[1] + 1)) for d in D.values()]
for nm, a, b, E in (('起債÷歳入', '借', '歳', EARLY + ERA[1:]), ('国庫が 3 か月分に足りない月', '薄', '月', EARLY + ERA[1:])):
    print(f'(丙)\t{nm}（基線→線〔起きた種の数〕）', *(f'{e[0]}〜{e[1]}' for e in E), sep='\t')
    for g, B, L in P:
        for n in N9:
            o = []
            for e in E:
                z = [(S(D, a, n, e), S(D, b, n, e)) for D in (B, L)]
                o.append('→'.join(f'{sum(x) / sum(y):.2%}〔{sum(v > 0 for v in x)}〕' if sum(y) else '-' for x, y in z))
            if any(c in '123456789' for c in ''.join(o)): print('', f'{g} {n}', *o, sep='\t')   # 全部 0 の国は出さない
