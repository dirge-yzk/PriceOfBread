# (2108) 表の検査の突然変異：旧の台本（a431d3d51 の count_edits.py）と新の台本を、同じ種類の壊し方で当てる
# 使い方：python -I -X utf8 scripts/instruments/c315zw/mutate_zc.py <作業フォルダ> <出力の tsv>
# 旧の台本は旧の表（a431d3d51 の版）、新の台本は今の表に壊しを当てる。期待：旧の Mx1・Mx2 は緑（穴）・新は全て赤。
import subprocess, sys, os, shutil
wd, outp = sys.argv[1], sys.argv[2]
os.makedirs(wd, exist_ok=True)
def git(*a): return subprocess.run(['git', *a], capture_output=True, check=True).stdout
here = 'scripts/instruments/c315zw/'
shutil.copy(here + 'hunks.py', os.path.join(wd, 'hunks.py'))
open(os.path.join(wd, 'old_count_edits.py'), 'wb').write(git('show', 'a431d3d51:' + here + 'count_edits.py'))
old_tbl = git('show', 'a431d3d51:measurements/m2105_lb_testedits.tsv').decode('utf8').split('\n')
new_tbl = open('measurements/m2105_lb_testedits.tsv', 'rb').read().decode('utf8').split('\n')
def idx(L, key): return [i for i, l in enumerate(L) if l.startswith(key + '\t')][0]
def setcol(L, i, col, v):
    c = L[i].split('\t'); c[col] = v; L[i] = '\t'.join(c)
def mut(L, kind):
    m = list(L)
    if kind == 'Mx1_2行の区分を入れ替える':
        a, b = idx(m, 'WriterRatchetTests.cs:345'), idx(m, 'DiscoveryClockTests.cs:' + [l.split('\t')[0] for l in m if l.startswith('DiscoveryClockTests.cs:')][0].split(':')[1])
        ca, cb = m[a].split('\t')[4], m[b].split('\t')[4]
        setcol(m, a, 4, cb); setcol(m, b, 4, ca)
    elif kind == 'Mx2_名簿の内と外を1行入れ替える':
        a, b = idx(m, 'FranceTests.cs:112'), idx(m, 'WriterRatchetTests.cs:409')
        setcol(m, a, 5, '内'); setcol(m, b, 5, '外')
    else:
        del m[idx(m, 'WriterRatchetTests.cs:417')]
    return m
kinds = ['Mx1_2行の区分を入れ替える', 'Mx2_名簿の内と外を1行入れ替える', 'Mx3_行を1つ消す']
def run(script, tbl):
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', script, tbl], capture_output=True)
    return r.returncode, r.stdout.decode('utf8').strip().split('\n')[-1]
rows = ['突然変異\t旧の台本の終了コード\t旧の判定\t新の台本の終了コード\t新の判定\t新の最後の行']
ok = True
for k in kinds:
    po = os.path.join(wd, 'old_' + k + '.tsv'); pn = os.path.join(wd, 'new_' + k + '.tsv')
    open(po, 'wb').write('\n'.join(mut(old_tbl, k)).encode('utf8'))
    open(pn, 'wb').write('\n'.join(mut(new_tbl, k)).encode('utf8'))
    ro, _ = run(os.path.join(wd, 'old_count_edits.py'), po)
    rn, last = run(here + 'count_edits.py', pn)
    rows.append(f"{k}\t{ro}\t{'赤' if ro else '緑（穴）'}\t{rn}\t{'赤' if rn else '緑（穴）'}\t{last}")
    ok &= rn == 1
# 対照：壊さない表は新の台本で緑
r0, _ = run(here + 'count_edits.py', 'measurements/m2105_lb_testedits.tsv')
rows.append(f"対照_壊さない\t-\t-\t{r0}\t{'緑' if r0 == 0 else '赤'}\t")
ok &= r0 == 0
open(outp, 'wb').write(('\n'.join(rows) + '\n').encode('utf8'))
print('\n'.join(rows)); print('門を満たす' if ok else '穴あり'); sys.exit(0 if ok else 1)
