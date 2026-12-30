# (2389) c378wb 国の水の予算の線の門を、計器 water_s の無い生から読む（事前登録 measurements/m2389_20261229_prereg_wb.txt の [B]。線の数は設計 §8 のまま・走りの前に固定）
#   畳む：python -I -X utf8 gate_wb.py fold <生の置き場> <種の始め> <種の終わり> <出力.json>
#   読む：python -I -X utf8 gate_wb.py read <基線.json> <線.json> [--rep=<基線の成績表>,<線の成績表>]   片方の組（種 1〜10 か 11〜20）だけでも読める
# 読む表＝nation_s・fiscal_s・nationgood_s・region_s・pcost_s（5 つとも種 1〜10 と 11〜20 の両方に在る）
# 届き＝(nationgood_s の〈上下水道〉の demandQty−shortageQty)÷(0.04×region_s の都市の人〔populationK−ruralPopulationK〕の四半期の平均)。財の表の札 Y は Y−1 年 12 月の 1 か月の値。
#   窓は点で代える：1845〜54 年＝札 1850／1890〜1909 年＝札 1890・1900・1910／1930〜49 年＝札 1930・1940・1950（点の和÷点の和）。
# 札（(2392) 合流が腕の前に替えた・線の数と計算は同じ・事前登録の追記 2 の名乗り）：働き・止め＝狙いの量（破れたら採らない）／世界・読む＝世界の数（破れたら記録の先頭に書いて採る）。
# どの線も、組ごとに同じ種どうしの比（働きは差）の中央。片方の組でも当たれば当たり。
import collections as C, json, math, re, statistics as st, sys
N9 = ('清', 'ロシア', 'オスマン', 'フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本', 'アメリカ')
WIN = {'1845〜54': (1850,), '1890〜1909': (1890, 1900, 1910), '1930〜49': (1930, 1940, 1950)}
ERA = ((1783, 1815), (1816, 1849), (1850, 1899), (1900, 1949)); EARLY = ((1783, 1789), (1790, 1799), (1800, 1809), (1810, 1815))
MARK = {'上下水道': '水', '鋼': '鋼', 'セメント': 'セ'}
def rows(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); i = [h.index(c) for c in cols]; m = max(i) + 1
        for l in f:
            v = l.rstrip('\r\n').split('\t', m); yield [v[k] for k in i]
def fold(D, a, b, out):
    O = {}
    for s in range(a, b + 1):
        X = C.defaultdict(float); pr = C.defaultdict(list); q = C.defaultdict(set); af = C.defaultdict(list); bad = 0
        def num(x):
            nonlocal bad
            v = float(x)
            if math.isfinite(v): return v
            bad += 1; return 0.0
        for qq, y, n, pop, gdp, p, ad in rows(f'{D}/nation_s{s}.tsv', ('quarter', 'year', 'nation', 'populationK', 'realGdpPerYear', 'priceLevel', 'adminFillMeanShare')):
            if int(qq) < 0: continue
            q[y].add(qq); X['人|' + y] += num(pop); X['産|' + y] += num(gdp); pr[y].append(num(p))
            if n in N9 and y in ('1820', '1850', '1900'): af[n, y].append(num(ad))
        for y in q: X['人|' + y] /= len(q[y]); X['産|' + y] /= len(q[y]); X['物|' + y] = st.median(pr[y])
        for (n, y), v in af.items(): X[f'行|{n}|{y}'] = st.fmean(v)
        for m, n, y, cl, tr, rev, pay, bo in rows(f'{D}/fiscal_s{s}.tsv', ('monthIndex', 'nation', 'year', 'claimInfraPerMonth', 'treasuryEndStock', 'revenueBasePerMonth', 'payRateShare', 'borrowedPerMonth')):
            cl = num(cl); X['水負'] += cl < 0
            if n not in N9: continue
            r = num(rev); X[f'払|{n}|{y}'] += cl * num(pay); X[f'歳|{n}|{y}'] += r; X[f'借|{n}|{y}'] += num(bo)
            if r > 0: X[f'月|{n}|{y}'] += 1; X[f'薄|{n}|{y}'] += num(tr) < 3 * r
        for y, g, a1, b1, c1 in rows(f'{D}/nationgood_s{s}.tsv', ('year', 'good', 'producedQty', 'demandQty', 'shortageQty')):
            if g in MARK:
                for t, v in (('作', a1), ('注', b1), ('欠', c1)): X[f'{MARK[g]}{t}|{y}'] += num(v)
        Q = C.defaultdict(set)
        for qq, y, pop, ru in rows(f'{D}/region_s{s}.tsv', ('quarter', 'year', 'populationK', 'ruralPopulationK')):
            if int(y) % 10 == 0: X['必|' + y] += .04 * (float(pop) - float(ru)); Q[y].add(qq)
        for y in Q: X['必|' + y] /= len(Q[y])
        for y, g, c1, cg, p, sq in rows(f'{D}/pcost_s{s}.tsv', ('year', 'good', 'unitCostCapW', 'unitCostCapWGold', 'priceDemW', 'srcProdQty')):
            if g == '上下水道':
                c1, cg, p, sq = (float(x) for x in (c1, cg, p, sq))
                if all(map(math.isfinite, (c1, cg, p, sq))) and c1 > 0: X['損|' + y] += max(0.0, c1 - p) * cg / c1 * sq
        X['非'] = bad; O[str(s)] = dict(X); print(s, len(X), flush=True)
    json.dump(O, open(out, 'w', encoding='utf-8', newline='\n'), ensure_ascii=False)
def reach(d, ys, t='届'): return sum((d[f'水注|{y}'] - d[f'水欠|{y}']) if t == '届' else d[f'水{t}|{y}'] for y in ys) / sum(d[f'必|{y}'] for y in ys)
def thin(d, e):
    f = lambda k: sum(d.get(f'{k}|{n}|{y}', 0) for n in N9 for y in range(e[0], e[1] + 1)); return f('薄') / f('月')
def flags(p, S):   # 手元の成績表の要注意フラグの行（SelfPlay.cs:1548）の k＝旗の種の数。行は k>0 の時だけ出る＝無ければ 0。種の組か異常総数の行が合わなければ決めずに止める
    t = open(p, encoding='utf-8-sig').read(); h = re.search(r'seeds (\d+)\.\.(\d+)', t); a = re.search(r'異常総数: (\d+)', t); m = re.search(r'損失financing率が高い：(\d+)/(\d+) 試合', t)
    if not h or not a or [int(h[1]), int(h[2])] != [int(S[0]), int(S[-1])]: raise SystemExit(f'★決められない：{p} の種の組か異常総数の行が合わない')
    k = int(m[1]) if m else 0
    if k > int(a[1]) or (m and int(m[2]) != len(S)): raise SystemExit(f'★決められない：{p} の旗の種 {k} と異常総数 {a[1]} が合わない')
    return k, int(a[1])
def read(B, L, rep):
    end = []
    for g, S in (('1〜10', range(1, 11)), ('11〜20', range(11, 21))):
        S = [str(s) for s in S if str(s) in B and str(s) in L]
        if not S: print(f'== 種 {g}：無い'); continue
        A = [(L[s], B[s]) for s in S]; print(f'== 種 {g}（{len(S)} 種・同じ種どうしの中央）')
        ra = lambda k: st.median(a[k] / b[k] for a, b in A if b.get(k, 0) > 0 and k in a); di = lambda f: st.median(f(a) - f(b) for a, b in A)
        def put(kind, name, vals, hit, sign=False):
            h = any(hit(v) for _, v in vals); end.append((kind, name, g)) if h else None
            print(f'  {"★当たり" if h else "通る"}［{kind}］{name}：' + '・'.join(f'{k} {v:{"+" if sign else ""}.3f}' for k, v in vals))
        put('働き', '届き 1890〜1909 年と 1930〜49 年の両方（差が .10 未満なら外れ）', [(k, di(lambda d: reach(d, WIN[k]))) for k in ('1890〜1909', '1930〜49')], lambda v: not v >= .10, True)
        put('働き', '届き 1845〜54 年（基線未満なら外れ）', [('1845〜54', di(lambda d: reach(d, WIN['1845〜54'])))], lambda v: not v >= 0, True)
        put('止め', '配線：注文÷必要 札 1900（.90 未満）', [('線の側', st.median(a['水注|1900'] / a['必|1900'] for a, _ in A))], lambda v: not v >= .90)
        put('止め', '式の誤り：水の請求が負の国×月・数でない値', [('線の側', sum(a.get('水負', 0) + a.get('非', 0) for a, _ in A))], lambda v: v > 0)
        put('世界', '世界の人口 1849 年（.985 倍未満）', [(1849, ra('人|1849'))], lambda v: v < .985)
        put('世界', '世界の人口（.97 倍未満）', [(y, ra(f'人|{y}')) for y in (1899, 1913, 1949)], lambda v: v < .97)
        put('世界', '世界の産出（.90 倍未満）', [(y, ra(f'産|{y}')) for y in (1820, 1850, 1900, 1949)], lambda v: v < .90)
        v = sorted((ra(f'行|{n}|{y}'), n, y) for n in N9 for y in (1820, 1850, 1900) if sum(f'行|{n}|{y}' in a and b.get(f'行|{n}|{y}', 0) > 0 for a, b in A) >= min(5, len(A)))
        put('世界', '行政の足り 9 国（.8 倍未満・低い順に 3 つ）', [(f'{n}{y}', x) for x, n, y in v[:3]], lambda x: x < .8)
        no = [f'{n}{y}' for n in N9 for y in (1820, 1850, 1900) if (n, y) not in {(b, c) for _, b, c in v}]
        if no: print('    出せない（対が足りない）：' + '・'.join(no)); end.append(('読む', '行政の足りが出せない国', g))
        if rep: f = [flags(p, S) for p in rep]; put('世界', f'損を信用で埋める旗の種（基線 {f[0][0]} → 線 {f[1][0]}・3 種以上多い・異常総数 {f[0][1]} → {f[1][1]}）', [('差', f[1][0] - f[0][0])], lambda x: x >= 3, True)
        put('読む', '鋼の足り（.8 倍未満）', [(y, st.median((a[f'鋼作|{y}'] / a[f'鋼注|{y}']) / (b[f'鋼作|{y}'] / b[f'鋼注|{y}']) for a, b in A)) for y in (1800, 1820, 1830)], lambda x: x < .8)
        r = []
        for n in N9:
            z = []
            for a, _ in A:
                cur = best = 0
                for y in range(1783, 1950): w = a.get(f'歳|{n}|{y}', 0); cur = cur + 1 if w > 0 and a[f'払|{n}|{y}'] / w > .2 else 0; best = max(best, cur)
                z.append(best)
            r.append((n, st.median(z)))
        put('読む', '水の予算（請求×支払い率＝払いの上の端）が歳入の .2 を超える続きの年（10 年以上）', r, lambda x: x >= 10)
        put('読む', '水道局の損の近い数（1.6 倍を超える）', [('札 1850〜1950', st.median(sum(a.get(f'損|{y}', 0) for y in range(1850, 1951, 10)) / sum(b.get(f'損|{y}', 0) for y in range(1850, 1951, 10)) for a, b in A))], lambda x: x > 1.6)
        put('読む', '物価の水準（1.05 倍を超える）', [(y, ra(f'物|{y}')) for y in (1820, 1850, 1900, 1949)], lambda x: x > 1.05)
        put('読む', '国庫が 3 か月分に足りない月 9 国（1 ポイントを超えて増える）', [(f'{e[0]}〜{e[1]}', di(lambda d: thin(d, e))) for e in ERA], lambda x: x > .01, True)
        put('読む', '世界の人口（1.05 倍を超える）', [(y, ra(f'人|{y}')) for y in (1849, 1949)], lambda x: x > 1.05)
        print('  記録：届き（基線→線）' + '・'.join(f'{k} {st.median(reach(b, w) for _, b in A):.3f}→{st.median(reach(a, w) for a, _ in A):.3f}' for k, w in {'1800': (1800,), '1820': (1820,), **WIN}.items()) + '｜作った量÷必要の差（指示の近い数）' + '・'.join(f'{k} {di(lambda d: reach(d, w, "作")):+.3f}' for k, w in WIN.items()))
        print('  記録：種ごとの届きの差 ' + '｜'.join(f'{k} ' + ' '.join(f'{reach(a, w) - reach(b, w):+.2f}' for a, b in A) for k, w in WIN.items()))
        print('  記録：人口 1949 年 種ごと ' + ' '.join(f'{a["人|1949"] / b["人|1949"]:.3f}' for a, b in A) + '｜アメリカ・オスマンの行政の足り 1820 年 種ごと ' + '／'.join(' '.join(f'{a[k] / b[k]:.2f}' for a, b in A if b.get(k, 0) > 0 and k in a) for k in ('行|アメリカ|1820', '行|オスマン|1820')))
        print(f'  記録：セメントの作った量 札 1900 {ra("セ作|1900"):.2f} 倍・足り ' + '→'.join(f'{st.median(d["セ作|1900"] / d["セ注|1900"] for d in x):.3f}' for x in zip(*A)) + '｜起債÷歳入 9 国の和 ' + '・'.join(f'{e[0]}〜{e[1]} ' + '→'.join(f'{sum(d.get(f"借|{n}|{y}", 0) for d in x for n in N9 for y in range(e[0], e[1] + 1)) / sum(d.get(f"歳|{n}|{y}", 0) for d in x for n in N9 for y in range(e[0], e[1] + 1)):.2%}' for x in list(zip(*A))[::-1]) for e in EARLY) + '（通貨を直さない和）')
    print('結び：' + ('・'.join(f'［{k}］{n}（種 {g}）' for k, n, g in end) or 'どの線にも当たらない') + '〈AI の推奨・確認待ち〉')
if __name__ == '__main__':
    a = sys.argv
    if a[1] == 'fold': fold(a[2], int(a[3]), int(a[4]), a[5])
    else: read(*(json.load(open(p, encoding='utf-8')) for p in a[2:4]), next((x[6:].split(',') for x in a[4:] if x.startswith('--rep=')), None))
