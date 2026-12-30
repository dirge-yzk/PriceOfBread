# (2413) read_rep.py の自己の試し：基線 m2412 の本物の畳みを線に見立て、甲と乙が効いた形（負の国庫 .02 倍・切り下げ 0）にして、1 か所ずつ壊し、終了の番号と当たった線が予定どおりかを見る。
#   python -I -X utf8 self_rep.py <畳みの置き場（base が在る所）> <空の作業の置き場> [始め:終わり]   環境 SELF_POOL＝同時の数（既定 5）
import csv, json, os, re, shutil, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
H = os.path.dirname(os.path.abspath(__file__)); M = f'{H}/../../../measurements/'; TB = (M + 'b10_20261230_m2412_ins', M + 'b10s11_20261230_m2412_ins')
N9 = ('フランス', 'イギリス', '清', '日本', 'ロシア', 'プロイセン', 'アメリカ', 'オーストリア', 'オスマン'); FR = 'フランス'; G1, G2, ALL = range(1, 11), range(11, 21), range(1, 21)
def tab(p):
    with open(p, encoding='utf-8') as f: r = list(csv.reader(f, delimiter='\t')); return r[0], r[1:]
def cell(t, col, cond, val, S=ALL): return ('cell', t, col, cond, val, S)
def drop(t, cond, S): return ('drop', t, None, cond, None, S)
mul = lambda k: (lambda v: repr(float(v) * k)); al = lambda x: True; na = lambda g: (lambda x: x['nation'] == g); at = lambda g, y: (lambda x: x['nation'] == g and x['year'] == str(y)); yq = lambda y: (lambda x: 1783 + int(x['q']) // 4 == y)
JQ = {s: 4 * (1800 - 1783) + s for s in range(1, 4)}   # 種 1〜3 のオスマンに、甲が立って段が上がった決めを 1 つずつ置く
good = [cell('fis', 'negShare', al, mul(.02)), cell('fis', 'devalued', al, '0'), cell('nat', 'hits', lambda x: x['nation'] == 'オスマン' and x['year'] == str(1783 + JQ[int(x['s'])] // 4), '1', tuple(JQ))]
wp = lambda y, k, S=ALL: [cell('wld', 'popK', yq(y), mul(k), S), cell('wld', 'foodPop', yq(y), mul(k), S)]; fam = lambda g, k, S=ALL: [cell('fam', 'famineK', na(g) if g else al, mul(k), S)]
dft = lambda S: [cell('fis', 'defaults', at('オスマン', 1900), '1', S)]
def cost(v): return ('txt', '.cost', r'推定の計算量（1試合）: [\d.]+ 秒', f'推定の計算量（1試合）: {v} 秒')
def cases(dev):
    d = lambda k: [cell('fis', 'devalued', lambda x: x['nation'] == '清' and x['year'] == '1800' and x['s'] == '1', repr(k * dev))]
    o = [('壊さない', [], 0, []), ('効きが無い（基線のまま）', None, 1, [6, 7, '甲0']), ('破綻 1', [('txt', '', '破綻（未完走）: 0/10', '破綻（未完走）: 1/10')], 1, [1]), ('異常 2', [('txt', '', '異常総数: 0', '異常総数: 2')], 1, [1]), ('数でない値', [cell('chk', 'badN', al, '3', (13,))], 1, [1]), ('人口の帳のずれ', [cell('x_close', 'over', al, '1', (4,))], 1, [1]),
         ('世界の飢え 1.125 倍', fam(None, 1.125), 1, [2]), ('世界の飢え 1.115 倍', fam(None, 1.115), 0, []), ('世界の飢え 1.30 倍・片方の組＝20 種の和で', fam(None, 1.30, G1), 3, ['和']), ('世界の飢え 1.20 倍・片方の組', fam(None, 1.20, G1), 0, []),
         ('人口 1849 年 .984', wp(1849, .984), 1, [3]), ('人口 1849 年 .986', wp(1849, .986), 0, []), ('人口 1949 年 .969・片方', wp(1949, .969, G2), 0, []), ('人口 1899 年 .969', wp(1899, .969), 1, [3]), ('食の届き 1913 年 .994', [cell('wld', 'foodPop', yq(1913), mul(.994))], 1, [3]), ('食の届き 1913 年 .996', [cell('wld', 'foodPop', yq(1913), mul(.996))], 0, []),
         ('負の額 .11 倍', [cell('fis', 'negShare', al, mul(5.5))], 1, [6]), ('負の額 .09 倍', [cell('fis', 'negShare', al, mul(4.5))], 0, []), ('切り下げ .21 倍', d(.21), 1, [7]), ('切り下げ .19 倍', d(.19), 0, []), ('不履行 3 種ずつ', dft((1, 2, 3, 11, 12, 13)), 1, [8]), ('不履行 3 種と 2 種', dft((1, 2, 3, 11, 12)), 0, []),
         ('計算量 280.1', [cost(280.1)], 1, [9]), ('計算量 279.9', [cost(279.9)], 0, []), ('世界の産出 1850 年 .89', [cell('x_wld', 'realGdp', lambda x: x['year'] == '1850', mul(.89))], 1, [10]), ('世界の産出 1850 年 .91', [cell('x_wld', 'realGdp', lambda x: x['year'] == '1850', mul(.91))], 0, []), ('読む線 清の歳入 1900 年 .79', [cell('x_nat', 'revenue', at('清', 1900), mul(.79))], 3, []),
         ('列が無い', [('col', 'fis', 'negShare', None, None, (5,))], 2, []), ('四半期が欠ける', [drop('wld', lambda x: x['q'] == '300', (12,))], 2, []), ('国の年が欠ける', [drop('nat', lambda x: x['year'] == '1850', (2,))], 2, []), ('違う生の畳み', [('raw',)], 2, []), ('種の畳みが無い', [('lost', 7)], 2, []), ('成績表が無い', [('nob',)], 2, [])]
    for g, up, dn in (('オーストリア', 1.57, 1.55), ('オスマン', 1.55, 1.53), (FR, 1.67, 1.65), ('ネーデルラント', 2.08, 2.06)): o += [(f'{g} の飢え {up}', fam(g, up), 1, [4]), (f'{g} の飢え {dn}', fam(g, dn), 0, [])]
    o += [('甲が 1 度も立たない', [cell('nat', 'hits', al, '0', tuple(JQ)), drop('hit', al, tuple(JQ))], 3, ['甲0']), ('甲は立つが段が 1 度も上がらない', [cell('hit', 'up', al, '0', tuple(JQ))], 3, ['甲0']), ('段が上がった決めが 1 つだけ', [cell('hit', 'up', al, '0', (1, 2))], 0, []), ('甲の決めの表が足りない', [drop('hit', al, (2,))], 2, []), ('甲の決めの表が無い', [('nohit', 6)], 2, [])]
    o += [('フランスの飢え 3 倍・片方の組', fam(FR, 3, G1), 0, [])]
    for g, y, up, dn in (('オーストリア', 1849, .940, .942), ('オスマン', 1899, .954, .956), (FR, 1913, .892, .894), ('ネーデルラント', 1949, .697, .699)): o += [(f'{g} の人口 {y} 年 {up}', [cell('nat', 'popK', at(g, y), mul(up))], 1, [4]), (f'{g} の人口 {y} 年 {dn}', [cell('nat', 'popK', at(g, y), mul(dn))], 0, [])]
    return o
def run(a):
    n, ops, code, want, B, W, k = a; w = f'{W}/c{k}'; shutil.rmtree(w, ignore_errors=True); os.makedirs(w); base = ops is None; ops = [] if base else good + ops; ch = {}
    for o in ops:
        if o[0] in ('cell', 'drop', 'col'): [ch.setdefault((s, o[1]), []).append(o) for s in o[5]]
    for s in ALL:
        d = f'{w}/line/s{s}'; os.makedirs(d); src = f'{B}/base/s{s}'
        if ('lost', s) in ops: shutil.rmtree(d); continue
        for f in os.listdir(src):
            t = f[:-4]
            if t == 'hit': continue
            if (s, t) not in ch: os.link(f'{src}/{f}', f'{d}/{f}'); continue
            h, r = tab(f'{src}/{f}')
            for o in ch[s, t]:
                if o[0] == 'cell': i = h.index(o[2]); r = [[*x[:i], o[4](x[i]) if callable(o[4]) else o[4], *x[i + 1:]] if o[3](dict(zip(h, x))) else x for x in r]
                elif o[0] == 'drop': r = [x for x in r if not o[3](dict(zip(h, x)))]
                else: i = h.index(o[2]); h = h[:i] + h[i + 1:]; r = [x[:i] + x[i + 1:] for x in r]
            open(f'{d}/{f}', 'w', encoding='utf-8', newline='\n').write('\n'.join('\t'.join(x) for x in [h, *r]) + '\n')
        r = [[str(s), str(JQ[s]), 'オスマン', '1', '1', '1']] if s in JQ and not base else []; h = 's q nation formula short up'.split()
        for o in ch.get((s, 'hit'), []): r = [] if o[0] == 'drop' else [[*x[:5], o[4]] for x in r]
        if ('nohit', s) not in ops: open(f'{d}/hit.tsv', 'w', encoding='utf-8', newline='\n').write('\n'.join('\t'.join(x) for x in [h, *r]) + '\n')
        if ('raw',) in ops and s == 9: j = json.load(open(f'{d}/fold.done', encoding='utf-8')); os.remove(f'{d}/fold.done'); j['raw'] = 'd:/x'; json.dump(j, open(f'{d}/fold.done', 'w', encoding='utf-8'))
    raw = [json.load(open(f'{B}/base/s{s}/fold.done', encoding='utf-8'))['raw'] for s in (1, 11)]; T = []
    for i, p in enumerate(TB):
        for x in ('', '.cost'):
            u = open(p + x, encoding='utf-8').read()
            for o in ops:
                if o[0] == 'txt' and o[1] == x: u, c = re.subn(o[2] if x else re.escape(o[2]), o[3], u); assert c, o
            if ('nob',) not in ops or i: open(f'{w}/b{i}{x}', 'w', encoding='utf-8').write(u)
        T.append(f'{w}/b{i}')
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', f'{H}/read_rep.py', *raw, *T, w, '--base', *raw, *TB], capture_output=True, text=True, encoding='utf-8', env={**os.environ, 'REP_BASEFOLD': f'{B}/base'}); end = next((l for l in r.stdout.split('\n') if l.startswith('結び：')), ''); p = end.partition('｜')[0]
    got = [int(x) for x in re.findall(r'(?:当たった線 |／)(\d+)（', p)] + ['和'] * ('訳を読むまで採らない' in end) + ['甲0'] * ('甲で段が上がった決めが 0' in end); shutil.rmtree(w, ignore_errors=True); good_ = r.returncode == code and got == want
    return good_, ('　' if good_ else '★違う ') + f'{n}：終了 {r.returncode}・線 {got or "無し"}（予定 {code}・{want or "無し"}）' + r.stderr[-300:] + ('' if good_ else '\n    ' + (end or r.stdout[:300]))
if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8'); B, W = sys.argv[1:3]; dev = sum(float(dict(zip(h, x))['devalued']) for s in ALL for h, r in [tab(f'{B}/base/s{s}/fis.tsv')] for x in r if x[2] in N9); C = cases(dev); lo, hi = map(int, sys.argv[3].split(':')) if len(sys.argv) > 3 else (0, len(C)); ok = True
    with ThreadPoolExecutor(int(os.environ.get('SELF_POOL', '5'))) as p:
        for g, l in p.map(run, [(*c, B, W, k) for k, c in enumerate(C) if lo <= k < hi]): ok &= g; print(l, flush=True)
    print(f'{lo}:{hi}/{len(C)}', '予定どおり' if ok else '違う組が在る'); sys.exit(not ok)
