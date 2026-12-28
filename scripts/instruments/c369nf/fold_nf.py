# (2350) c369nf：1 つの腕（種 1〜10＝a と 種 11〜20＝b）の生を畳み、read_nf.py が読む形に並べる。
#   python -I -X utf8 fold_nf.py <出力の置き場> base|food <木の sha 40 桁> <M の生> <M の成績表> <S11 の生> <S11 の成績表> [木の根（州の緯度の表・既定はこの台本の木）]
#   成績表＝measure.sh の出力（.cost が隣に在る）。M と S11 の SOURCE-HASH が同じで、種の範囲と四半期が合わなければ止まる（別の木の生を混ぜない）。終わりに sha.json へ木の sha を足す。
import json, os, re, shutil, subprocess, sys
H = os.path.dirname(os.path.abspath(__file__)); a = [x.replace('\\', '/') for x in sys.argv[1:]]; assert len(a) in (7, 8), '引数の数'
OUT, arm, sha = a[:3]; ROOT = a[7] if len(a) > 7 else os.path.join(H, '..', '..', '..'); assert arm in ('base', 'food') and re.fullmatch('[0-9a-f]{40}', sha); os.makedirs(OUT, exist_ok=True); hs = set()
places = os.path.join(ROOT, 'PriceOfBread.SimCore', 'places.json'); assert os.path.exists(places), places
for g, raw, rep, s0 in (('a', a[3], a[4], 1), ('b', a[5], a[6], 11)):
    n = f'{OUT}/{arm}_{g}'; c = open(rep + '.cost', encoding='utf-8').read(); m = re.search(r'条件: seeds (\d+)\.\.(\d+)（10種）・各668四半期.*?SOURCE-HASH ([0-9a-f]+)', c); assert m and (int(m[1]), int(m[2])) == (s0, s0 + 9), f'{rep}.cost の条件の行が違う {m and m[0]}'
    hs.add(m[3]); shutil.copyfile(rep, n + '_b.txt'); shutil.copyfile(rep + '.cost', n + '_cost.txt')
    files = len(os.listdir(raw)); s4 = sum(x.startswith('s4cost_s') for x in os.listdir(raw)); assert s4 == (10 if g == 'a' else 0), f'{raw} の s4cost が {s4} 本（a は 10・b は 0 の見込み＝違えば NF_NOS4 と fold を見直す）'
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', H + '/post_nf.py', raw, n], capture_output=True, text=True, encoding='utf-8', env=dict(os.environ, POST_PLACES=places, POST_POOL=os.environ.get('POST_POOL', '5')))
    if r.returncode: open(n + '_error.txt', 'w', encoding='utf-8').write((r.stdout + r.stderr)[-3000:]); print(r.stderr[-1500:]); sys.exit(1)
    open(n + '_info.txt', 'w', encoding='utf-8', newline='\n').write(f'rc=0 head={sha} SOURCE-HASH={m[3]} files={files} raw={raw}\n' + r.stdout); print(arm, g, '畳んだ', m[3])   # rc=0＝成績表が最後の行（.cost）まで書けている
assert len(hs) == 1, f'M と S11 の木が違う {hs}'
p = f'{OUT}/sha.json'; j = json.load(open(p, encoding='utf-8')) if os.path.exists(p) else {}; j[arm] = sha; json.dump(j, open(p, 'w', encoding='utf-8', newline='\n')); print('済み', arm, sha[:9], hs)
