# (1527) c170zi：test_cearn_sameline.py の突然変異。ident_check.py の写しを 1 か所ずつ書き換え、試験を回して赤になった件を並べる。
#   使い方：python -I -X utf8 mut_sameline.py <作業フォルダ>
#   出力：突然変異ごとに 予言の件（事前登録 [3]）・赤になった件・予言の件が全て赤か。元の ident_check.py は書かない。
import sys, os, subprocess

work = os.path.abspath(sys.argv[1])
here = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(here, '..', 'ident', 'ident_check.py'), 'rb').read()
test = os.path.join(here, 'test_cearn_sameline.py')
os.makedirs(work, exist_ok=True)

MUT = [
    ('μ0 書き換えなし', None, None, []),
    ('μ1 行の字が変われば常に許す', b'if not _cearn_sameline(xa[i]):', b'if False:', ['b1', 'b2', 'c', 'e', 'f', 'g']),
    ('μ2 許しを外す', b'if not _cearn_sameline(xa[i]):', b'if True:', ['a', 'a2']),
    ('μ3 呼びの数の比べを外す（集合で比べる）', b'ca, cb = sorted(_CALL_RE.findall(pr[0])), sorted(_CALL_RE.findall(pr[1]))',
     b'ca, cb = sorted(set(_CALL_RE.findall(pr[0]))), sorted(set(_CALL_RE.findall(pr[1])))', ['c']),
    ('μ4 種類と入口の表の確かめを外す', b" and any(x.decode('ascii') in SAMELINE_CALLS.get(kind, ()) for x in ca)", b'', ['e']),
    ('μ5 同じ番号の組の条件を外す', b' and i2 - i1 == j2 - j1 and i1 == j1:', b' and i2 - i1 == j2 - j1:', ['d']),
    ('μ6 呼びを注つきの生の行から拾う', b'pair[i1 + k + 1] = (la[i1 + k], lb[j1 + k])',
     b"pair[i1 + k + 1] = (a.split(b'\\n')[i1 + k], bb.split(b'\\n')[j1 + k])", ['g']),
    ('μ7 字句を読み切れない行の除外を外す', b' and not any(t in x for x in pr for t in _KEY_SKIP)', b'', ['h']),
]
bad = False
for n, (name, old, new, want) in enumerate(MUT):
    s = src
    if old is not None:
        if s.count(old) != 1:
            print(name, '：書き換える字が', s.count(old), '回＝当てられない'); bad = True; continue
        s = s.replace(old, new)
    p = os.path.join(work, f'ident_check_mu{n}.py')
    with open(p, 'wb') as f:
        f.write(s)
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', test, os.path.join(work, f't{n}'), p], capture_output=True, text=True, encoding='utf-8')
    red = [ln.split()[1] for ln in r.stdout.splitlines() if ln.startswith('✗')]
    last = (r.stdout.strip().splitlines() or ['(出力なし) ' + r.stderr[-200:]])[-1]
    hit = all(w in red for w in want) and (bool(red) == bool(want))
    bad |= not hit
    print(f'{name}\t予言の赤 {",".join(want) or "なし"}\t赤 {",".join(red) or "なし"}\t{"予言どおり" if hit else "予言と違う"}\trc={r.returncode}\t{last[:60]}')
print('MUTFAIL' if bad else 'MUTOK')
sys.exit(1 if bad else 0)
