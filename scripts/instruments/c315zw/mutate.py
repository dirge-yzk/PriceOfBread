# 表の突然変異：使い捨ての写し（作業フォルダ）に 1 か所ずつ壊した表を作り、count_edits.py が赤（終了コード 1）になることを確かめる
import subprocess, sys, os
src = 'measurements/m2105_lb_testedits.tsv'
wd = sys.argv[1]
os.makedirs(wd, exist_ok=True)
L = open(src, 'rb').read().decode('utf8').split('\n')
def lines_with(s): return [i for i, l in enumerate(L) if s in l][0]
muts = {}
muts['M1_行を消す'] = [l for i, l in enumerate(L) if i != 30]
m = list(L); m[10] = m[10].replace('DiscoveryWorldShareTests.cs:51', 'DiscoveryWorldShareTests.cs:52'); muts['M2_鍵を書き換える'] = m
m = list(L); c = m[5].split('\t'); c[4] = '区分でない'; m[5] = '\t'.join(c); muts['M3_区分を不正にする'] = m
m = list(L)
for i, l in enumerate(m):
    if l.startswith('WriterRatchetTests.cs') and 'ClaimProducers' in l: m[i] = l.replace('ClaimProducers', 'XXXX')
muts['M4_計算量の名を消す'] = m
ok = True
for k, v in muts.items():
    p = os.path.join(wd, k + '.tsv'); open(p, 'wb').write('\n'.join(v).encode('utf8'))
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', 'scripts/instruments/c315zw/count_edits.py', p], capture_output=True)
    out = r.stdout.decode('utf8').strip().split('\n')
    print(k, '終了コード', r.returncode, '赤' if r.returncode == 1 else '緑（穴）', '|', out[-2] if len(out) > 1 else out[-1])
    ok &= r.returncode == 1
print('全て赤' if ok else '穴あり'); sys.exit(0 if ok else 1)
