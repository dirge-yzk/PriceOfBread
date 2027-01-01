# read96.py の確かめ：手で置いた数の偽の表で 12 仕事と 2 つの全試験を作り、1 か所ずつ変えて、2 つの決めの終了の番号と当たった線が手で置いた物になるかを見る。python -I -X utf8 fake_test.py <空の置き場>
import io, json, os, re, shutil, subprocess, sys, tarfile
from concurrent.futures import ThreadPoolExecutor
sys.stdout.reconfigure(encoding='utf-8'); H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H); sys.dont_write_bytecode = True; from post96 import HEAD
O = os.path.abspath(sys.argv[1]); assert not os.path.exists(O); os.makedirs(O + '/kit'); shutil.copy(H + '/read_w1.py', O + '/kit/'); shutil.copy(H + '/../read96.py', O + '/read96.py'); N = ('日本', 'イギリス', '清'); W = {'m': 'ma', 'b': 'sb', 't': 'lx'}; JOB = {'a': range(1, 6), 'b': range(6, 11), 'c': range(11, 16), 'd': range(16, 21), '9': [901]}; nan = float('nan')
S = {'m': 'a' * 40, 'b': 'b' * 40, 't': 'c' * 40, 'least': {'b': 100, 't': 100}, 'gb': 'AB', 'gl': 'L', 'mutb': 4, 'mutl': 1, 'open': {a: {'cap84': 150.0, 'cap': 150.0, 'fill': 1.0, 'sea': 200.0} for a in 'mbt'}}; json.dump(S, open(O + '/kit/sha.json', 'w'))
def table(a, j, ch):
    T = {t: [h.split()] for t, h in HEAD.items()}; F = {}
    def row(t, **k):
        h = HEAD[t].split(); k.setdefault('year', 0)
        for c in ch:
            if c[0] == a and c[1] == t: k.update(c[2](k) or {})
        T[t].append([k[x] for x in h])
    for s in JOB[j]:
        L = []; P = []; lx = {'shipDue': 10.0, 'shipCut': 5.0}
        for y in range(1783, 1951):
            for n in N:
                if y > 1783: row('sh', s=s, year=y, nation=n, cap=50.0, target=50.0, paid=7.0, crewPaid=nan if a == 'm' else 3.0); P.append((y, n, 7.0, 3.0))
                row('bk', s=s, year=y, nation=n, earned=500.0, paid=480.0, savings={'m': 100.0, 'b': 80.0, 't': 82.0}[a], merchantK=40.0); row('pf', s=s, year=y, nation=n, famineK=10.0, popK=3e4); row('gd', s=s, year=y, nation=n, gdp=1e6)
                for g in 'ma': row('lu', s=s, year=y, nation=n, cls=g, earned=500.0, needPaid=300.0, allot=90.0, luxPaid=57.5 if a == 't' else 60.0, shipDue=10.0 if a == 't' else nan, shipCut=5.0 if a == 't' else nan, zeroMonths=3, popMonths=12)
                row('pd', s=s, year=y, nation=n, region=n + '州', famineK=10.0, popK=3e4); row('cd', s=s, year=y, nation=n, classId=2, className='労働者', famineK=10.0, sizeK=100.0)
                if a == 't' and y > 1783:
                    k = {'s': s, 'year': y, 'nation': n, **lx}
                    for c in ch:
                        if c[0] == a and c[1] == 'lux_s': k.update(c[2](k) or {})
                    L.append((y, 4 * (y - 1784) + 3, n, k['shipDue'], k['shipCut']))
            row('ck', s=s, year=y, seaWeight=200.0, over=1e-16, left=1e-16); row('mb', s=s, year=y, merchMonthsK=1000.0, starve=.1, merchQ=400.0, bankruptK=.01, foodK=1000.0, low1=0.0, low2=10.0, low3=50.0); row('wg', s=s, year=y, gdp=3e6, popK=9e4); row('fd', s=s, year=y, unmet=100.0, popMonths=1e6)
            if a != 'm': row('sx', s=s, year=y, full=30.0, one=0.0, used=65.0, capT=100.0)
            row('pg', s=s, year=y, paid=10, over=0, drift=0.0, free=6, freeBad=0, open=10, openBuilt=9, gain=12, newRows=0 if a == 'm' else 32)
        row('chk', s=s, lastQ=667, quarters=668, badN=0, badCols='-', famYear=1.0, famRegion=1.0, famClass=1.0)
        if a == 't': F[f'lux_s{s}'] = [('year', 'quarter', 'nation', 'shipDue', 'shipCut'), *L]; F[f'trnation_s{s}'] = [('year', 'nation', 'shipPaidPerYear', 'crewPaidPerYear'), *P]
    b = io.BytesIO()
    with tarfile.open(fileobj=b, mode='w:gz', compresslevel=1) as z:
        for n, r in {**T, **F}.items(): q = ''.join('\t'.join(map(str, x)) + '\n' for x in r).encode(); m = tarfile.TarInfo(f'./{n}.tsv'); m.size = len(q); z.addfile(m, io.BytesIO(q))
    return b.getvalue()
JOB.update({'oa': range(141, 146), 'ob': range(146, 151)})   # 開幕の幅の 10 種
BASE = {(a, j): table(a, j, []) for a in W for j in JOB if j != '9' or a != 'm'}
def full(a):
    F = {f'tests_{p}.txt': f"part={p} rc=0 sec=9 {{'Passed': 20}}\n\n" for p in ('H1', 'H2', 'I1', 'I2', 'T1', 'T2', 'R', 'UI')}; F['tests_R.txt'] = "part=R rc=0 sec=9 {'Passed': 20, 'NotExecuted': 5}\n\n"; F.update({'code.txt': f'code={S[a]}\n', 'list.txt': 'tests=145 ui=20 heavy=6\n', 'full.txt': 'Passed!  - Failed:     0, Passed:     6, Skipped:     0, Total:     6\n'})
    if a == 't': F.update({f'mut_{g}.tsv': 'n0 x\t緑\tx\n' + ''.join(f'{g}{i}\t赤\t予定どおり\n' for i in range(n)) for g, n in (('A', 2), ('B', 2), ('L', 1))}); F.update({'ident.txt': 'again b.txt 同じ\nident の結び：合う（同じ木の 2 回と、計器の列の前と後）\n土台の結び：合う（main と、計器の列だけを足した木）\n', 'save.txt': 'savetest OK 9\n'})
    w = {'b': 'sb901', 't': 'lx901'}[a]; F.update({f'{w}_info.txt': f'rc=0 post_rc=0 sec=9 head={S[a]} q=668\n', f'{w}_b.txt': '破綻（未完走）: 0/1\nデッドロック発生: 0/1    異常総数: 0\n'})
    return F
def run(i, c):
    nm, want, text, ch, files, drop, args = c; ch = [(a, t, (lambda k, e=e: e if k['s'] == 901 else None)) for a in 'bt' for t, e in (('sh', {'paid': 9e9, 'crewPaid': 9e9, 'cap': 9e7, 'target': 9e7}), ('ck', {'seaWeight': 9e7}), ('bk', {'savings': 9e9}), ('lu', {'luxPaid': 9e9}))] if ch == 'K901' else ch; d = f'{O}/{i}'; os.makedirs(d + '/r'); X = {'b': full('b'), 't': full('t')}
    for a in W:
        for j in 'abcd':
            w = f'{W[a]}_{j}'; z = {'b': '破綻（未完走）: 0/5\nデッドロック発生: 0/5    異常総数: 0\nハーネス不合格を含む試合: 0/5\n', 'info': f'rc=1 post_rc=0 sec=9 head={S[a]} q=668\n', 'cost': '条件: seeds（5種）・各668四半期\n推定の計算量（1試合）: 265.0 秒\n'}
            for k, v in z.items(): open(f'{d}/r/{w}_{k}.txt', 'w', encoding='utf-8').write(files.get(f'{w}_{k}', lambda x: x)(v))
            if w not in drop: open(f'{d}/r/{w}_rd.tgz', 'wb').write(table(a, j, ch) if any(q[0] == a for q in ch) else BASE[a, j])
    for a, F in X.items():
        os.makedirs(f'{d}/{a}'); [open(f'{d}/{a}/{n}', 'w', encoding='utf-8').write(files.get(f'{a}/{n}', lambda x: x)(v)) for n, v in F.items()]; open(f"{d}/{a}/{ {'b': 'sb901', 't': 'lx901'}[a]}_rd.tgz", 'wb').write(table(a, '9', ch) if any(q[0] == a for q in ch) else BASE[a, '9'])
    shutil.copytree(O + '/kit', d + '/kit'); shutil.copy(O + '/read96.py', d + '/read96.py'); os.makedirs(d + '/open10'); c10 = [(q[0].lower(), *q[1:]) for q in ch if q[0].isupper()]
    for a in W:
        for j in 'ab':
            w = f'{W[a]}_{j}'; open(f'{d}/open10/{w}_info.txt', 'w', encoding='utf-8').write(files.get(f'open10/{w}', lambda x: x)(f'rc=1 post_rc=0 sec=9 head={S[a]} q=28\n'))
            if 'open10/' + w not in drop: open(f'{d}/open10/{w}_rd.tgz', 'wb').write(table(a, 'o' + j, c10) if any(q[0] == a for q in c10) else BASE[a, 'o' + j])
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', d + '/read96.py', d + '/r', f'--full={d}/t', f'--fullb={d}/b', *args], capture_output=True, text=True, encoding='utf-8'); t = r.stdout + r.stderr; end = t[t.rfind('## 船の線だけの決め'):]
    ok = r.returncode == want and text in (end if not text.startswith('!') else t) or (text.startswith('!') and r.returncode == want and text[1:] in t); shutil.rmtree(d); return ok, f'{"○" if ok else "★違う"} {nm}：終了 {r.returncode}（期待 {want}）・字〈{text}〉' + ('' if ok else '\n' + t[-1800:]), t
late = lambda k: k['year'] < 1890
_X = [(a, 'sh', lambda k: {'paid': 9e9, 'crewPaid': 9e9}) for a in 'BT'] + [(a, 'ck', lambda k: {'over': .5, 'left': .5}) for a in 'BT'] + [(a, 'sh', lambda k: {'cap': 9e7, 'target': 9e7} if k['year'] >= 1790 else None) for a in 'BT']
CASES = [('全部を読む時、10 種の走りの値は決める線へ混ざらない', 0, '船の線と贅沢の直しの両方', _X, {}, (), ()), ('全部を読む時、種 901 の値は決める線へ混ざらない', 0, '船の線と贅沢の直しの両方', 'K901', {}, (), ()), ('関所：種 901 だけ船腹 10 倍＝並べるだけ', 0, '!arms96 を送ってよい', [('t', 'sh', lambda k: {'cap': 500.0})], {}, (), ('--only=gate',)), ('関所：10 種の船だけの海の荷 .4 倍', 2, '!開幕の幅', [('B', 'ck', lambda k: {'seaWeight': 80.0})], {}, (), ('--only=gate',)), ('関所：10 種の 1 本だけ 2 倍＝平均は幅の内', 0, '!arms96 を送ってよい', [('T', 'sh', lambda k: {'cap': 100.0} if k['s'] == 141 else None)], {}, (), ('--only=gate',)), ('関所：10 種の走りが違う木', 2, '!開幕の幅', [], {'open10/lx_b': lambda x: x.replace('c' * 40, 'd' * 40)}, (), ('--only=gate',)), ('関所：10 種の走りが欠ける', 2, '!開幕の幅', [], {}, ('open10/sb_a',), ('--only=gate',)), ('関所：10 種の船腹が nan', 2, '!開幕の幅', [('T', 'sh', lambda k: {'cap': nan} if k['s'] == 150 and k['year'] == 1789 else None)], {}, (), ('--only=gate',)), ('全部通る', 0, '船の線と贅沢の直しの両方', [], {}, (), ()), ('贅沢の払いが減らない', 1, '線2', [('t', 'lu', lambda k: {'luxPaid': 60.0})], {}, (), ()), ('減った種が 15', 1, '線2', [('t', 'lu', lambda k: {'luxPaid': 60.1 if k['s'] > 15 else 57.0})], {}, (), ()),
 ('減りすぎ .5', 1, '線2', [('t', 'lu', lambda k: {'luxPaid': 55.0})], {}, (), ()), ('減りは 1810 年から後だけ', 1, '線2', [('t', 'lu', lambda k: {'luxPaid': 60.0 if k['year'] < 1810 else 57.5})], {}, (), ()),
 ('細った額 .39（後の期だけ）', 1, '線1', [('t', 'lux_s', lambda k: None if late(k) else {'shipCut': 3.9})], {}, (), ()), ('細った額 .401', 0, '両方', [('t', 'lux_s', lambda k: {'shipCut': 4.01})], {}, (), ()), ('引きすぎ 1.15', 1, 'W1', [('t', 'lux_s', lambda k: {'shipDue': 11.5})], {}, (), ()),
 ('1 か国が lux_s に無い形＝払いだけ大きい国', 1, 'W1', [('t', 'lux_s', lambda k: {'shipDue': 0.0} if k['nation'] == '清' else None)], {}, (), ()),
 ('船だけの破産 1.3 倍', 10, 'H1', [('b', 'mb', lambda k: {'bankruptK': .013})], {}, (), ()), ('直した木の食 1 か月分 2%', 1, 'H3', [('t', 'mb', lambda k: {'low1': 20.0})], {}, (), ()), ('両方の飢え 1.4 倍', 11, 'H2', [(a, 'mb', lambda k: {'starve': .14}) for a in 'bt'], {}, (), ()),
 ('船だけの木の試験が赤', 10, 'K1', [], {'b/tests_R.txt': lambda x: "part=R rc=1 sec=9 {'Passed': 19, 'Failed': 1, 'NotExecuted': 5}\nPriceOfBread.Tests.X.y\tz\n"}, (), ()), ('試験が 1 本抜けた', 2, '決められない', [], {'t/tests_H1.txt': lambda x: x.replace('20', '19')}, (), ()),
 ('組の割りが動いただけ', 0, '両方', [], {'t/tests_T1.txt': lambda x: x.replace('20', '35'), 't/tests_T2.txt': lambda x: x.replace('20', '5')}, (), ()), ('船の線の壊しが違う', 11, 'K1', [], {'t/mut_B.tsv': lambda x: x.replace('B1\t赤\t予定どおり', 'B1\t緑\t★違う')}, (), ()),
 ('贅沢の壊しが違う', 1, 'K1', [], {'t/mut_L.tsv': lambda x: x.replace('赤\t予定どおり', '緑\t★違う')}, (), ()), ('計器の列の前と後が違う', 1, 'K1', [], {'t/ident.txt': lambda x: '★pre nation_s901.tsv 違う\nident の結び：★予定と違う\n土台の結び：合う\n'}, (), ()),
 ('船だけの持ち帰りが無い', 22, '船の線が決められない', [], {}, ('sb_c',), ()), ('直した木の持ち帰りが無い', 2, '船の線は通った', [], {}, ('lx_d',), ()), ('main の持ち帰りが無い', 22, '決められない', [], {}, ('ma_a',), ()), ('船だけの計算量 281', 10, 'K2', [], {'sb_b_cost': lambda x: x.replace('265.0', '281.0')}, (), ()),
 ('直した木に異常', 1, 'K1', [], {'lx_a_b': lambda x: x.replace('異常総数: 0', '異常総数: 1') + '異常の行 seed1 何か\n'}, (), ()), ('違う木', 2, '決められない', [], {'lx_a_info': lambda x: x.replace('c' * 40, 'd' * 40)}, (), ()), ('船腹が足りない', 10, 'K7', [('b', 'sh', lambda k: {'cap': 30.0} if k['year'] >= 1790 else None)], {}, (), ()),
 ('日本の死が 16 種で多い＝止めない', 0, '!☆ 贅沢の直しが足した害：日本', [('t', 'pf', lambda k: {'famineK': 12.0 if k['nation'] == '日本' and k['s'] < 17 else 9.0})], {}, (), ()), ('日本の死が 14 種で多い', 0, '!・ 揺れと区別できない：日本', [('t', 'pf', lambda k: {'famineK': 12.0 if k['nation'] == '日本' and k['s'] < 15 else 9.0})], {}, (), ()),
 ('片方の番号だけ（船）', 1, 'H1', [('b', 'mb', lambda k: {'bankruptK': .013})], {}, (), ('--only=ship',)), ('片方の番号だけ（贅沢）', 0, 'H1', [('b', 'mb', lambda k: {'bankruptK': .013})], {}, (), ('--only=lux',)), ('セーブが違う', 11, 'K1', [], {'t/save.txt': lambda x: 'savetest 不一致 3（2量）\n'}, (), ()), ('セーブの字が空', 22, 'セーブ', [], {'t/save.txt': lambda x: ''}, (), ()), ('セーブのビルドが赤', 22, 'セーブ', [], {'t/save.txt': lambda x: 'error CS0000\n'}, (), ()),
 ('船の壊しの後に木が戻らない', 22, '元へ戻っていない', [], {'t/mut_A.tsv': lambda x: x + ' M PriceOfBread.SimCore/Transport.cs\n'}, (), ()), ('贅沢の壊しの後に木が戻らない', 2, '元へ戻っていない', [], {'t/mut_L.tsv': lambda x: x + ' M PriceOfBread.SimCore/Transport.cs\n'}, (), ()),
 ('土台の腕が main と違う', 22, '土台の腕', [], {'t/ident.txt': lambda x: x.replace('土台の結び：合う', '土台の結び：★予定と違う')}, (), ()),
 ('両方の開幕の船腹 10 倍', 22, '開幕の幅', [(a, 'sh', lambda k: {'cap': 500.0, 'target': 500.0} if k['year'] < 1790 else None) for a in 'bt'], {}, (), ()), ('船だけの 1784 年の船腹 1.3 倍', 20, '開幕の幅', [('b', 'sh', lambda k: {'cap': 65.0} if k['year'] == 1784 else None)], {}, (), ()),
 ('海の荷 100 分の 1', 22, '開幕の幅', [(a, 'ck', lambda k: {'seaWeight': 2.0} if k['year'] < 1790 else None) for a in 'bt'], {}, (), ()), ('1790 年から後だけ船腹が 3 倍＝幅は鳴らない', 0, '両方', [(a, 'sh', lambda k: {'cap': 150.0} if k['year'] >= 1790 else None) for a in 'bt'], {}, (), ()),
 ('使った割合 .65＝番号に入らない', 0, '!旧の扱いなら鳴る・2 個以上', [], {}, (), ()), ('食の 2 か月分 5% を書く', 0, '!1940 5.00', [('t', 'mb', lambda k: {'low2': 50.0})], {}, (), ()), ('届かなかった食 2 倍を書く', 0, '!直した木÷main 1790 2.000', [('t', 'fd', lambda k: {'unmet': 200.0})], {}, (), ()),
 ('使った時間の列が無い（線 2 も船だけの木を読む）', 22, '走りの表', [('b', 'sx', lambda k: {'used': 0.0})], {}, (), ()),
 ('関所：全部そろう', 0, '!arms96 を送ってよい', [], {}, (), ('--only=gate',)), ('関所：10 種の船腹 10 倍', 2, '!開幕の幅', [('T', 'sh', lambda k: {'cap': 500.0})], {}, (), ('--only=gate',)), ('関所：船だけの木の種 901 が違う木', 2, '!違う木か', [], {'b/sb901_info.txt': lambda x: x.replace('b' * 40, 'd' * 40)}, (), ('--only=gate',)),
 ('関所：種 901 の破綻', 1, '!arms96 を送らない', [], {'t/lx901_b.txt': lambda x: x.replace('破綻（未完走）: 0', '破綻（未完走）: 1')}, (), ('--only=gate',)), ('関所：壊しが違う', 1, '!arms96 を送らない', [], {'t/mut_B.tsv': lambda x: x.replace('B1\t赤\t予定どおり', 'B1\t緑\t★違う')}, (), ('--only=gate',)), ('関所：セーブの字が空', 2, '!arms96 を送らない', [], {'t/save.txt': lambda x: ''}, (), ('--only=gate',)),
 ('関所：走りが 1 つ欠けていても読める', 0, '!arms96 を送ってよい', [], {}, ('sb_c',), ('--only=gate',)),
 ('W2 が届いても採否は同じ', 1, '線2', [('t', 'bk', lambda k: {'savings': 200.0}), ('t', 'lu', lambda k: {'luxPaid': 60.0})], {}, (), ())]
with ThreadPoolExecutor(4) as p: R = list(p.map(lambda x: run(*x), enumerate(CASES)))
print('\n'.join(r[1] for r in R)); open(O + '/first.txt', 'w', encoding='utf-8').write(R[0][2]); n = sum(not r[0] for r in R); print(f'確かめ {len(R)} 件：' + (f'★{n} 件違う' if n else '期待どおり')); sys.exit(bool(n))
