# (1996) c287fi 突然変異（使い捨ての木で 1 本ずつ当てて試験 NonSeatInputFillTests を回し、試験ごとの赤と緑を表にする）。
# 呼び方：python -I -X utf8 mut.py <使い捨ての木> <artifacts> <出力の表>
# 木は線の木と同じ SelfPlay.cs と試験を持つこと（呼び手が写す）。各変異の後に元のバイトへ戻す。
import sys, os, subprocess, re
tree, art, outp = sys.argv[1], sys.argv[2], sys.argv[3]
SP = os.path.join(tree, 'PriceOfBread.SimCore', 'SelfPlay.cs')
NEW = b'q.Capacity / q.HeadsLastMonth * q.LastInputFill : q.Productivity * Discovery.Gate(rg, q);'
MUTS = [
    ('M1', '充足を読まない（dd427ed75 の旧の形＝何もしない実装）', NEW, b'q.Capacity / q.HeadsLastMonth : q.Productivity * Discovery.Gate(rg, q);'),
    ('M2', '充足を 2 回掛ける', NEW, b'q.Capacity / q.HeadsLastMonth * q.LastInputFill * q.LastInputFill : q.Productivity * Discovery.Gate(rg, q);'),
    ('M3', '1 人あたりの量を前の月の産出÷頭数で読む', NEW, b'q.Output / q.HeadsLastMonth : q.Productivity * Discovery.Gate(rg, q);'),
    ('M4', '席の道の率にも候補の充足を掛ける', b'if (!double.IsNaN(e)) return e / (cell.Seats * seatP);', b'if (!double.IsNaN(e)) return e / (cell.Seats * seatP) * pr.LastInputFill;'),
    ('M5', '頭数の控えが 0 の枝でも充足を掛ける', NEW, b'q.Capacity / q.HeadsLastMonth * q.LastInputFill : q.Productivity * Discovery.Gate(rg, q) * q.LastInputFill;'),
]
orig = open(SP, 'rb').read()
lines = ['変異\t中身\tビルド\t' + '\t'.join(['F1(placed)', 'F1(置く前)', 'F2(placed)', 'F2(置く前)', 'F3', 'F4'])]
keys = [('F1_', 'True'), ('F1_', 'False'), ('F2_', 'True'), ('F2_', 'False'), ('F3_', None), ('F4_', None)]
def run(tag):
    trx = os.path.join(os.path.dirname(outp), 'mut_%s.trx' % tag)
    b = subprocess.run(['dotnet', 'build', os.path.join(tree, 'PriceOfBread.Tests'), '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], capture_output=True)
    if b.returncode != 0: return 'ビルド赤', {}
    subprocess.run(['dotnet', 'test', os.path.join(tree, 'PriceOfBread.Tests'), '-c', 'Release', '--no-build', '--artifacts-path', art,
                    '--filter', 'FullyQualifiedName~PriceOfBread.Tests.NonSeatInputFillTests.', '--logger', 'trx;LogFileName=' + trx], capture_output=True)
    res = {}
    t = open(trx, 'rb').read().decode('utf-8')
    for m in re.finditer(r'testName="([^"]*)"[^>]*outcome="([A-Za-z]+)"', t):
        res[m.group(1)] = m.group(2)
    return 'ok', res
def cell(res, k):
    pre, arg = k
    for n, o in res.items():
        if pre in n and (arg is None or ('placed: ' + arg) in n):
            return '緑' if o == 'Passed' else '赤'
    return '無'
try:
    for tag, desc, a, b in [('M0', '変異なし（線の形）', None, None)] + MUTS:
        if a is not None:
            if orig.count(a) != 1: lines.append('%s\t%s\t当て先が 1 か所でない（%d）' % (tag, desc, orig.count(a))); continue
            open(SP, 'wb').write(orig.replace(a, b))
        st, res = run(tag)
        lines.append('\t'.join([tag, desc, st] + [cell(res, k) for k in keys]))
        open(SP, 'wb').write(orig)
finally:
    open(SP, 'wb').write(orig)
open(outp, 'wb').write(('\n'.join(lines) + '\n').encode('utf-8'))
