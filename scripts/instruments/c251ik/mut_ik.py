# (1845) c251ik 突然変異の台本：使い捨ての木で BilateralMarket.cs を 1 か所ずつ壊し、門 G1〜G3（IdleKeyByNameTests）を名指しの --filter で回して赤と緑を表にする。
# 呼び方：python -I -X utf8 scripts/instruments/c251ik/mut_ik.py <使い捨ての木> <出力フォルダ> <隔離ビルドのフォルダ>
import subprocess, sys, os, re, glob
sys.stdout.reconfigure(newline='\n')
tree, out, art = sys.argv[1], sys.argv[2], sys.argv[3]
SRC = os.path.join(tree, 'PriceOfBread.SimCore', 'BilateralMarket.cs')
MUTS = [
    ('mu1', 'keys[g] = goodById[g] is { } gd ? IdleNameKey(gd.Name) : 0u;', 'keys[g] = (uint)g;', '財の鍵を番号 g へ戻す'),
    ('mu2', 'keys[g] = goodById[g] is { } gd ? IdleNameKey(gd.Name) : 0u;', 'keys[g] = (uint)(g >= 125 ? g + 1 : g);', '財の鍵を互換 g+1 へ戻す'),
    ('mu3', '(idleGoodKey[g] * 0x9E3779B1u)', '((uint)g * 0x9E3779B1u)', 'hh の行で配列を読まず番号 g を使う'),
    ('mu4', 'uint h = 2166136261u;', 'uint h = 0u;', 'IdleNameKey の基を 0 に'),
]
TESTS = {'G1': '財の鍵は財の番号に依らず名で決まる', 'G2': '鍵はFNV1aで財どうし重ならない', 'G3': '同じ名の財は番号を動かしても清算の番の四半期が同じ'}
os.makedirs(out, exist_ok=True)
orig = open(SRC, 'rb').read()
rows = []
for key, old, new, what in MUTS:
    o, n = old.encode(), new.encode()
    assert orig.count(o) == 1, key
    open(SRC, 'wb').write(orig.replace(o, n))
    open(os.path.join(out, f'{key}.diff'), 'wb').write(f'--- {old}\n+++ {new}\n# {what}\n'.encode())
    rd = os.path.join(out, f'{key}_trx')
    r = subprocess.run(['dotnet', 'test', os.path.join(tree, 'PriceOfBread.Tests'), '-c', 'Release', '--artifacts-path', art,
                        '--filter', 'FullyQualifiedName~IdleKeyByNameTests', '--logger', 'trx;LogFileName=r.trx', '--results-directory', rd],
                       capture_output=True)
    open(os.path.join(out, f'{key}.log'), 'wb').write(r.stdout[-4000:] + r.stderr[-2000:])
    trx = open(os.path.join(rd, 'r.trx'), encoding='utf-8-sig').read() if os.path.exists(os.path.join(rd, 'r.trx')) else ''
    res = {}
    for g, name in TESTS.items():
        m = re.search(r'testName="[^"]*' + re.escape(name) + r'[^"]*"[^>]*outcome="(\w+)"', trx)
        res[g] = ('赤' if m.group(1) == 'Failed' else '緑' if m.group(1) == 'Passed' else m.group(1)) if m else 'ビルド失敗' if r.returncode else '無'
    rows.append((key, what, res))
    open(SRC, 'wb').write(orig)
assert open(SRC, 'rb').read() == orig
with open(os.path.join(out, 'mutation_table.tsv'), 'w', encoding='utf-8', newline='\n') as f:
    f.write('mutant\twhat\tG1\tG2\tG3\n')
    for key, what, res in rows: f.write(f'{key}\t{what}\t{res["G1"]}\t{res["G2"]}\t{res["G3"]}\n')
print(open(os.path.join(out, 'mutation_table.tsv'), encoding='utf-8').read())
