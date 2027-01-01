# (2421) read_ger.py の確かめ（前の本番の fake_test.py の写し）：基線 m2420 の種 1〜20 の本物の表を畳んだ物を基線に見立て、設計の数えどおりに細菌学が広がる作り物を〈この線〉に見立てて、1 か所ずつ壊し、終了の番号と、当たった線の番号（全 20 種／組だけ）が手で置いた物になるかを見る。
#   python -I -X utf8 test_read_ger.py <基線 M の畳み> <基線 S11 の畳み> <空の置き場> [始め:終わり]（0 番＝壊さない対照は必ず回す）
import csv, hashlib, os, re, shutil, subprocess, sys
sys.stdout.reconfigure(encoding='utf-8'); H = os.path.dirname(os.path.abspath(__file__)); BM, BS, O = sys.argv[1:4]; G = '細菌学'; TT = ('hsh', 'kn', 'grm', 'nat', 'fam', 'car', 'lit', 'liv', 'prc', 'chk')
M = {}; HD = {}
for p in (BM, BS):
    for t in TT: HD[t], *v = list(csv.reader(open(f'{p}/{t}.tsv', encoding='utf-8'), delimiter='\t')); M.setdefault(t, []).extend(v)
S = tuple(str(k) for k in range(1, 21)); PART = {'M': S[:10], 'S': S[10:]}; HALF = S[:10]; TWO = ('1', '2'); YR = lambda q: 1783 + q // 4; FQ = {s: min(int(r[1]) for r in M['kn'] if r[0] == s and r[4] == G) for s in S}; OLD = {s: {r[3] for r in M['kn'] if r[0] == s and r[4] == G} for s in S}
def line(plan=(5, 29, 42, 50), grow=.35, Z=S, plan0=(5, 29, 42, 50), grow0=.35):   # Z の種だけ plan・grow、ほかの種は plan0・grow0。知る国の数：最初から 4 四半期後・1889 年・1899 年・1949 年の終わり
    L = {t: [list(r) for r in v] for t, v in M.items()}; KY = {}
    for s in S:
        f = FQ[s]; A = {r[3]: int(r[1]) for r in L['kn'] if r[0] == s and r[4] == G}; live = [(r[2], float(r[3])) for r in L['nat'] if r[0] == s and r[1] == '1883']; rest = [g for g, p in sorted(live, key=lambda z: -z[1]) if g not in A]; lo = f
        for hi, n in zip((f + 4, 427, 467, 667), plan if s in Z else plan0):
            while sum(q <= hi for q in A.values()) < n and rest: A[rest.pop(0)] = lo + 1 + (len(A) * 7) % (hi - lo)
            while sum(q <= hi for q in A.values()) > n: g = max((g for g, q in A.items() if q <= hi), key=lambda g: A[g]); A[g] = hi + 1   # 元の国の遅い開きが混じって多い分は後ろへ
            lo = hi
        L['kn'] = [r for r in L['kn'] if not (r[0] == s and r[4] == G)] + [[s, str(q), str(9000 + i), g, G, '20', '50', '33'] for i, (g, q) in enumerate(A.items())]
        for r in L['grm']:
            if r[0] == s: q = int(r[1]); r[3:] = [str(sum(x < q for x in A.values())), str(40 if q > f else 0), '0.3' if q > f else '0']
        for r in L['hsh']:
            if r[0] == s and int(r[2]) > f: r[4] = hashlib.sha1((r[4] + 'x').encode()).hexdigest()[:16]
        for t in ('nat', 'fam'):
            for r in L[t]:
                if r[0] == s and r[2] in A and r[2] not in OLD[s]: k = 1 + (grow if s in Z else grow0) * min(1, max(0, (int(r[1]) - YR(A[r[2]])) / 40)); r[3] = '%.12g' % (float(r[3]) * k); r[4] = '%.12g' % (float(r[4]) * (k if t == 'fam' else k ** .67))
        KY[s] = A
    return L, KY
L0, KY = line(); NEW = {s: set(KY[s]) - OLD[s] for s in S}; isnew = lambda r: r[2] in NEW[r[0]]
def mul(T, t, c, k, f=lambda r: True):
    for r in T[t]:
        if f(r): r[c] = '%.12g' % (float(r[c]) * k)
def care(T, frac, k, KK=None, even=0):   # 知った翌々年の足りを、知る前の年の k 倍へ（知った国の frac の割合・残りは .9 倍）
    R = {(r[0], r[2], int(r[1])): r for r in T['car']}; al = [(s, g, YR(q)) for s in S for g, q in sorted((KK or KY)[s].items())]; al = [x for x in al if (*x[:2], x[2] - 1) in R and (*x[:2], x[2] + 2) in R]; B0 = {x: float(R[(*x[:2], x[2] - 1)][4]) for x in al}
    for i, x in enumerate(al): R[(*x[:2], x[2] + 2)][4] = '%.12g' % (B0[x] * (k if (i % even == 0 if even else i < frac * len(al)) else .9))
B = '=== バッチ自己対戦 ===\n破綻（未完走）: %d/%d\nデッドロック発生: %d/%d    終盤決着: 0    異常総数: %d\n=== ゲート0 ===\n'; COST = '推定の計算量（1試合）: %.1f 秒（内訳は下）\n'; C = []   # (名, 期待の終了, 期待の線, 直し(main, 線, 2 回目, 札))
add = lambda n, rc, ks, fn: C.append((n, rc, ks, fn))
def rep(**k):
    def f(m, l, s, x): T, K = line(**k); care(T, 0, 0, K); l.update(T); s.update({t: [list(r) for r in v if r[0] == '1'] for t, v in T.items()})
    return f
def cell(t, c, val, key, both=True):   # key に当たる最初の行の列 c を val に（2 回目の走りも同じ字にそろえる）
    def f(m, l, s, x):
        for T in (l, s) if both else (l,):
            for r in T[t]:
                if key(r): r[c] = val; break
    return f
yr = lambda y: (lambda r: r[1] == y); both = lambda y, k: (lambda m, l, s, x: [mul(l, 'nat', c, k, yr(y)) for c in (3, 4)])   # 人口と産出を同じ倍（1 人あたりは同じ）
H1 = lambda f=lambda r: True: (lambda r: r[0] in HALF and f(r)); H8 = lambda r: r[0] in S[:8]; half = lambda y, k: (lambda m, l, s, x: [mul(l, 'nat', c, k, H1(yr(y))) for c in (3, 4)])
add('壊さない（対照）', 0, '', lambda m, l, s, x: None)
add('最初の四半期ちょうどの人口の表が違う', 1, '1', cell('hsh', 4, 'aaaa', lambda r: r[0] == '1' and r[1] == 'pop' and int(r[2]) == FQ['1']))
add('1784 年の国の表が違う（種 13）', 1, '1', cell('hsh', 4, 'aaaa', lambda r: r[0] == '13' and r[1] == 'nation' and r[2] == '7'))
add('発見の表の行の数だけが違う（種 20）', 1, '1', cell('hsh', 3, '1', lambda r: r[0] == '20' and r[1] == 'idn' and r[2] == '10'))
add('最初の国の四半期が 1 つ遅い（種 7）', 1, '1', lambda m, l, s, x: [r.__setitem__(1, str(int(r[1]) + 1)) for r in l['kn'] if r[0] == '7' and r[4] == G])
add('最初の四半期の次から違う（当たりでない）', 0, '', cell('hsh', 4, 'bbbb', lambda r: r[0] == '1' and r[1] == 'pop' and int(r[2]) == FQ['1'] + 1))
add('誰も知らない間に 1 国の到達が 0 でない', 1, '2', lambda m, l, s, x: [cell('grm', c, v, lambda r: r[0] == '1' and r[1] == '300')(m, l, s, x) for c, v in ((4, '1'), (5, '1e-09'))])
for n, k, p, q in (('1899 年に 19 か国', '3', (5, 15, 19, 45), (5, 15, 20, 45)), ('4 四半期後に 11 か国', '4', (11, 29, 42, 50), (10, 29, 42, 50)), ('1889 年に 37 か国', '4b', (5, 37, 42, 50), (5, 36, 42, 50))):
    add(n, 1, k, rep(plan=p)); add(n + '（境の内側の 1 つ）', 0, '', rep(plan=q)); add(n + '（種 1〜10 だけ）', 3, '組 ' + k, rep(plan=p, Z=HALF)); add(n + '（種 11〜20 だけ）', 3, '組 ' + k, rep(plan=p, Z=S[10:])); add(n + '（2 種だけ＝当たりでない）', 0, '', rep(plan=p, Z=TWO))
add('世界の人口 1899 年 1.12 超', 4, '5', both('1899', 1.12)); add('世界の人口 1949 年 1.00 未満', 4, '5', both('1949', .85)); add('世界の人口 1949 年 1.18 超', 4, '5', both('1949', 1.10)); add('新しく知る国の人口 1949 年 1.5 超', 4, '5', rep(grow=.55))
add('世界の人口 1949 年 1.18 超（種 1〜10 だけ）', 3, '組 5', half('1949', 1.12)); add('新しく知る国の人口 1.5 超（種 11〜20 だけ）', 3, '組 5', rep(grow=.60, Z=S[10:], grow0=.30))
add('診療の足りが半分を割る国 35%', 4, '6', lambda m, l, s, x: care(l, .35, .45)); add('同 25%・どの種にも散らす（内）', 0, '', lambda m, l, s, x: care(l, 0, .45, None, 4)); add('同 25%・若い番号の種に固まる', 3, '組 6', lambda m, l, s, x: care(l, .25, .45))
def few(m, l, s, x):   # 翌々年の行が残る国が 3 つ
    bad = {(a, g, YR(KY[a][g]) + 2) for a, g in [(a, g) for a in S for g in sorted(KY[a])][3:]}; l['car'] = [r for r in l['car'] if (r[0], r[2], int(r[1])) not in bad]
add('線 6 の数えられる国が 3 つ', 2, '', few)
add('飢えの死が世界で 6 倍', 4, '7', lambda m, l, s, x: mul(l, 'fam', 4, 6)); add('飢えの死が新しく知る国だけ 30 倍', 4, '7', lambda m, l, s, x: mul(l, 'fam', 4, 30, isnew)); add('飢えの死の比は 1.4・差は .005 より小さい（内）', 0, '', lambda m, l, s, x: mul(l, 'fam', 4, 1.4))
add('飢えの死が種 1〜8 だけ 6 倍（国ごとの表も見る）', 3, '組 7', lambda m, l, s, x: mul(l, 'fam', 4, 6, H8)); add('飢えの死が 1 国（ネーデルラント）だけ 50 倍（線でなく国ごとの表の印）', 0, '', lambda m, l, s, x: mul(l, 'fam', 4, 50, lambda r: r[2] == 'ネーデルラント'))
add('転炉鋼を知る国が減る', 4, '8', lambda m, l, s, x: l.__setitem__('kn', [r for r in l['kn'] if not (r[4] == '転炉鋼' and int(r[2]) % 2)])); add('転炉鋼を知る国が種 13〜20 だけ減る', 3, '組 8', lambda m, l, s, x: l.__setitem__('kn', [r for r in l['kn'] if not (r[4] == '転炉鋼' and r[0] in S[12:] and int(r[2]) % 2)])); add('名簿の外の行が消える（当たりでない）', 0, '', lambda m, l, s, x: l.__setitem__('kn', [r for r in l['kn'] if r[4] not in ('汽船', '装甲艦')]))
add('世界の 1 人あたり産出 1949 年が下がる', 4, '9', lambda m, l, s, x: mul(l, 'nat', 4, .90, lambda r: r[1] == '1949' and not isnew(r))); add('新しく知る国の 1 人あたりだけ .80 未満', 4, '9', lambda m, l, s, x: (mul(l, 'nat', 4, .86, lambda r: r[1] == '1949' and isnew(r)), mul(l, 'nat', 4, 1.2, lambda r: r[1] == '1949' and not isnew(r))))
add('世界の 1 人あたり産出が種 1〜10 だけ下がる', 3, '組 9', lambda m, l, s, x: (mul(l, 'nat', 4, .85, H1(lambda r: r[1] == '1949' and not isnew(r))), mul(l, 'nat', 4, 1.15, lambda r: r[0] not in HALF and r[1] == '1949')))
add('推定 280.5 秒', 1, '10', lambda m, l, s, x: x.update(cost={'M': 280.5, 'S': 280.5})); add('推定が S11 の側だけ 281 秒（どちらか片方でも全体の当たり）', 1, '10', lambda m, l, s, x: x.update(cost={'M': 262.0, 'S': 281.0})); add('推定 280.0 秒ちょうど（内）', 0, '', lambda m, l, s, x: x.update(cost={'M': 280.0, 'S': 280.0})); add('線で異常 1 件', 1, '11', lambda m, l, s, x: x.update(lb=(0, 0, 1))); add('線で破綻 1 種', 1, '11', lambda m, l, s, x: x.update(lb=(1, 0, 0)))
add('線の数でない値', 1, '11', lambda m, l, s, x: l['chk'][12].__setitem__(3, '1'))
add('main の側で異常', 2, '', lambda m, l, s, x: x.update(mb=(0, 0, 1))); add('線の表の四半期が欠ける', 2, '', lambda m, l, s, x: l.__setitem__('grm', [r for r in l['grm'] if r[1] != '500']))
add('線の S11 の畳んだ表が 1 つ無い', 2, '', lambda m, l, s, x: x.update(drop='line_S/fam.tsv')); add('線の M の成績表が無い', 2, '', lambda m, l, s, x: x.update(drop='line_M_b')); add('線の S11 の計算量が無い', 2, '', lambda m, l, s, x: x.update(drop='line_S_b.cost'))
add('main の種が 1 つ足りない', 2, '', lambda m, l, s, x: m.__setitem__('chk', m['chk'][:19])); add('線の木に 3 列が無い（main を取り違えた）', 2, '', lambda m, l, s, x: [r.__setitem__(3, '-1') for r in l['grm']]); add('main で細菌学が 1 国も開かない種', 2, '', lambda m, l, s, x: m.__setitem__('kn', [r for r in m['kn'] if not (r[0] == '12' and r[4] == G)]))
add('線で細菌学が 1 国も開かない', 1, '1 3', lambda m, l, s, x: l.__setitem__('kn', [r for r in l['kn'] if r[4] != G])); add('当たりと〈決められない〉が重なる', 1, '10', lambda m, l, s, x: (few(m, l, s, x), x.update(cost={'M': 300.0, 'S': 300.0})))
add('世界の数の当たりと狙いの量の当たりが重なる', 1, '3 7', lambda m, l, s, x: (rep(plan=(5, 15, 19, 45))(m, l, s, x), mul(l, 'fam', 4, 6))); add('世界の数の当たりと組だけの当たりが重なる', 3, '9 組 7', lambda m, l, s, x: (mul(l, 'fam', 4, 6, H8), mul(l, 'nat', 4, .90, lambda r: r[1] == '1949' and not isnew(r))))
add('基線どうし（何もしない実装・増えた 3 列だけ在る）', 1, '3', lambda m, l, s, x: l.update({t: [list(r) for r in (m[t] if t != 'grm' else [[*r[:3], str(sum(int(k[1]) < int(r[1]) for k in M['kn'] if k[0] == r[0] and k[4] == G)), '0', '0'] for r in M['grm']])] for t in m}))
add('全 20 種の当たりと組だけの当たりが重なる', 1, '10 組 7', lambda m, l, s, x: (mul(l, 'fam', 4, 6, H8), x.update(cost={'M': 300.0, 'S': 300.0}))); add('組だけの当たりと〈決められない〉が重なる', 2, '組 7', lambda m, l, s, x: (few(m, l, s, x), mul(l, 'fam', 4, 6, H8)))
if __name__ == '__main__':
    lo, hi = (int(x) if x else None for x in sys.argv[4].split(':')) if len(sys.argv) > 4 else (0, None); bad = 0; care(L0, 0, 0)
    for i in sorted({0} | set(range(len(C))[lo:hi])):
        n, rc, ks, fn = C[i]; m, l = ({t: [list(r) for r in v] for t, v in T.items()} for T in (M, L0)); s = {t: [list(r) for r in v if r[0] == '1'] for t, v in l.items()}; x = {'cost': {'M': 262.0, 'S': 262.0}, 'lb': (0, 0, 0), 'mb': (0, 0, 0)}; fn(m, l, s, x)
        P = f'{O}/c'; shutil.rmtree(P, ignore_errors=True); os.makedirs(P)
        for a, T in (('main', m), ('line', l)):
            for p, Z in PART.items():
                b = x[a[0] + 'b'] if p == 'S' else (0, 0, 0); os.makedirs(f'{P}/{a}_{p}'); w = lambda f, t: open(f'{P}/{a}_{p}{f}', 'w', encoding='utf-8', newline='\n').write(t); w('_b', B % (b[0], 10, b[1], 10, b[2])); w('_b.cost', COST % (x['cost'][p] if a == 'line' else 261.0))
                for t, v in T.items(): w(f'/{t}.tsv', '\n'.join('\t'.join(r) for r in [HD[t], *(r for r in v if r[0] in Z)]) + '\n')
        if x.get('drop'): os.remove(f'{P}/{x["drop"]}')
        r = subprocess.run([sys.executable, '-I', '-X', 'utf8', H + '/read_ger.py', *(f'{P}/{q}' for q in ('main_M', 'main_S', 'line_M', 'line_S', 'line_M_b', 'line_S_b', 'main_M_b', 'main_S_b'))], capture_output=True); o = r.stdout.decode('utf-8', 'replace'); e = r.stderr.decode('utf-8', 'replace').strip()
        t = next((q for q in o.split('\n') if q.startswith('当たった線：')), ''); u, _, v = t.partition('｜決められない')[0].partition('｜組だけの当たり：'); fd = lambda q: ' '.join(re.findall(r'(?:：|／)(\d+b?)（', '：' + q.split('当たった線：')[-1])); g = ' '.join(q for q in (fd(u), '組 ' + fd(v) if fd(v) else '') if q); ok = r.returncode == rc and g == ks and not e; bad += not ok
        print(f'{"合" if ok else "違う"}\t{i} {n}\t期待 {rc}・線 {ks or "無し"}\t実際 {r.returncode}・線 {g or "無し"}\t{(t or o.strip().split(chr(10))[-1])[:170]}' + (f'\t{e[-700:]}' if e else ''), flush=True)
        if '国ごとの表' in n: print('　　' + next((q for q in o.split('\n') if q.startswith('★')), '★の国は無い')[:200])
    print(f'違い {bad}／{len(C)} とおり')
