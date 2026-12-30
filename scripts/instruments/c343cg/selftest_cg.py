# (2415) read_cg.py の自己試験：偽の表（種 1〜10・清）と偽の木（Fiscal.cs の十分の一税の行だけ）を作り、
#   受け取りの行が在る側は全部を印字して終了 0・0 本の側は線と記録を印字してから終了 2・線の量が 0 種なら何も印字せず終了 2 を確かめる。
# 使い方：python -I -X utf8 selftest_cg.py   （失敗なら 1・全部通れば 0）
import os, subprocess, sys, tempfile
HERE = os.path.dirname(os.path.abspath(__file__)); RD = os.path.join(HERE, 'read_cg.py')
YS = [1783, 1790, 1800, 1820, 1830, 1840, 1850, 1870, 1900]
HD = {'class': 'time\tnation\tyear\tclassName\tsizeK\tsavingsStock\tearnedPerMonth', 'flow': 'quarter\tnation\tclassId\tkind\tsourceFile\tsourceLine\tamountPerMonth',
      'recipeout': 'year\tnation\tgood\trecipe\toutputSum\tcapacitySum', 'pcost': 'year\tnation\tgood\tpriceDemW\tdemandQty', 'pop': 'scope\tquarter\tnation\tnEduFillShare\tnEduLitShare',
      'nation': 'quarter\tyear\tnation\tnominalGdpPerYear\trealGdpPerYear\tpriceLevel\tdirectTaxNetMeanPerMonth\ttotalPopulationK', 'fiscal': 'monthIndex\tnation\ttreasuryEndStock',
      'opening': 'time\tnation\tclassK0\tclassK5\tclassK6\tclassK7\tclassK12\tpopK\tnominalGdpPerYear\ttreasuryOverRevenueMonth'}
def make(root, name, tithe, lines_ok=True, tl=7):
    d = os.path.join(root, name); os.makedirs(d)
    for s in range(1, 11):
        R = {k: [h] for k, h in HD.items()}
        for y in YS:
            if y in (1800, 1830) and not lines_ok: continue
            R['class'].append(f'q{(y - 1783) * 4}\t清\t{y}\t聖職者\t{100 + s + (y - 1783)}\t5\t3')
        if lines_ok: R['recipeout'].append('1800\t清\t教育\t教会の学校\t10\t20')
        if tithe:
            for y in YS: R['flow'].append(f'{(y - 1783) * 4}\t清\t6\tgive\tFiscal.cs\t{tl}\t{2 + s}')
        else:
            R['flow'].append(f'0\t清\t6\tgive\tFiscal.cs\t{tl + 1}\t9')   # 別の行の払いだけ＝十分の一税の行に当たらない
        for k, v in R.items(): open(os.path.join(d, f'{k}_s{s}.tsv'), 'w', encoding='utf-8').write('\n'.join(v) + '\n')
    return d
def run(*a):
    r = subprocess.run([sys.executable, '-I', '-X', 'utf8', RD, *a], capture_output=True, encoding='utf-8'); return r.returncode, r.stdout
ok = True
def chk(n, c):
    global ok; print(('通る ' if c else '赤 ') + n); ok &= bool(c)
with tempfile.TemporaryDirectory() as t:
    tree = os.path.join(t, 'tree'); os.makedirs(os.path.join(tree, 'PriceOfBread.SimCore'))
    open(os.path.join(tree, 'PriceOfBread.SimCore', 'Fiscal.cs'), 'w', encoding='utf-8').write('a\n' * 6 + 'x = titheCollected = World.Transfer(fromWeights: titheClaim);\nb\n')
    g = make(t, 'g', True); z = make(t, 'z', False); n = make(t, 'n', False, lines_ok=False)
    rc, o = run(g, g, tree); chk('受け取りの行が在る側は終了 0', rc == 0 and '線（世界の数）' in o and '記録 十分の一税の受け取り（月）' in o and '決められない' not in o)
    rc, o = run(g, g); chk('木を省くと今の木（Fiscal.cs の行が在る）を読む', rc in (0, 2))
    rc, o = run(z, z, tree, tree); chk('受け取りが 0 本の側は線と記録を印字してから終了 2', rc == 2 and '線（世界の数）' in o and '記録 聖職者（千人）' in o and o.rstrip().splitlines()[-1].startswith('決められない：') and '十分の一税の受け取りの行が 0 本' in o)
    rc, o = run(g, z, tree, tree); chk('基準の側だけ 0 本でも印字してから終了 2・腕の側は言わない', rc == 2 and '線（世界の数）' in o and '基準の十分の一税' in o and '腕の十分の一税' not in o)
    rc, o = run(n, n, tree, tree); chk('線の量が 0 種なら何も印字せず終了 2', rc == 2 and '線（世界の数）' not in o and '0 種' in o)
sys.exit(0 if ok else 1)
