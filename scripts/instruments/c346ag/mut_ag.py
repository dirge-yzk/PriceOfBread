# (2238) c346ag 突然変異：使い捨ての木（git worktree・HEAD）で 1 つずつ当てて議題の試験 9 本を走らせ、赤の名を予言と並べる。
# 呼び方：python -I -X utf8 scripts/instruments/c346ag/mut_ag.py <使い捨ての木> <作業フォルダ> <出力>   （木は先に git worktree add --detach で作る）
import os, re, subprocess, sys
import xml.etree.ElementTree as ET
sys.stdout.reconfigure(encoding='utf-8')
tree, work, out = sys.argv[1:4]
P, I = 'PriceOfBread.SimCore/Parliament.cs', 'PriceOfBread.SimCore/Instruments/InstrumentsAgenda.cs'
BASE = '3a4c562c9'
MUT = [
 ('mu0', '対照（字を変えない）', None, '', '', ''),
 ('乙1', '先に取った組を見ない（常に 1 番目＝旧の規則）', P, 'if (!taken) { pick[k] = i; break; }', 'break;', 'A1 A2 A3 A4 A6 A7'),
 ('乙2', '軸だけで比べる', P, ' && t.Increase == ds[i].Increase;', ';', 'A3'),
 ('乙3', '直前の思想の組だけを見る', P, 'for (int j = 0; j < k && !taken; j++)', 'for (int j = Math.Max(0, k - 1); j < k && !taken; j++)', 'A1 A2 (A6 A7)'),
 ('乙4', '足りない時に最後の要求を取る', P, 'pick[k] = 0;', 'pick[k] = ds.Count - 1;', 'A4'),
 ('乙5', '公示の組み立てが番号を読まず 1 番目を取る', P, 'demandsByFamily[fams[k]]![pick[k]];', 'demandsByFamily[fams[k]]![0];', 'A1 A6 A7'),
 ('乙6', '計器の 1 番目の列へ取った要求を書く', I, 'ds[0].Axis.ToString(), ds[0].Increase ? "1" : "0"', 'axis.ToString(), inc ? "1" : "0"', 'A7'),
 ('乙7', '要求 0 の族の向きの既定を下げへ', P, 'axes[k] = default; inc[k] = true;', 'axes[k] = default; inc[k] = false;', 'A5'),
 ('乙9', '計器が加担の思想を常に −1 と書く', I, 'cells[2] = I(w.ElectionPushIdeology);', 'cells[2] = I(-1);', 'A9'),
 ('乙10', '計器が達成の印を常に 0 と書く', I, 'w.ManifestoDone ? "1" : "0"', 'w.ManifestoDone ? "0" : "0"', 'A9'),
 ('乙8', '計器が表の選びを見ない', I, 'if (!Wants("agenda_s")) return;', '', 'A8'),
]
FILT = 'FullyQualifiedName~ElectionAgendaTests|FullyQualifiedName~AgendaInstrumentTests|FullyQualifiedName~ElectionEventTests.A6'
def git(*a): subprocess.run(['git', '-C', tree, *a], check=True, capture_output=True)
def run(tag, filt):
    trx = os.path.join(work, f'mut_{tag}.trx'); log = os.path.join(work, f'mut_{tag}.log')
    if os.path.exists(trx): os.remove(trx)
    with open(log, 'wb') as f:
        rc = subprocess.run(['dotnet', 'test', os.path.join(tree, 'PriceOfBread.Tests'), '-c', 'Release', '--artifacts-path', os.path.join(work, 'mut_art'), '--disable-build-servers',
                             '--filter', filt, '--logger', f'trx;LogFileName={os.path.abspath(trx)}'], stdout=f, stderr=subprocess.STDOUT).returncode
    if not os.path.exists(trx): return None, rc
    res = {}
    for e in ET.parse(trx).getroot().iter():
        if e.tag.endswith('UnitTestResult'):
            m = re.search(r'\.(A\d)_', e.attrib['testName'])
            res[m[1]] = e.attrib['outcome']
    return res, rc
lines = ['(2238) c346ag 突然変異（使い捨ての木 ' + subprocess.run(['git', '-C', tree, 'rev-parse', '--short', 'HEAD'], capture_output=True, text=True).stdout.strip() + '・台本 scripts/instruments/c346ag/mut_ag.py）',
         '名\t変えた所\t予言した赤\t見た赤\t走った本数\t判定']
def note(tag, what, want, res):
    if res is None: red, n, ok = 'ビルドが落ちた', 0, False
    else:
        r = sorted(k for k, v in res.items() if v != 'Passed'); red = ' '.join(r) or '無し'; n = len(res)
        must = set(re.sub(r'\(.*?\)', '', want).split()); may = set(re.findall(r'A\d', want))
        ok = must <= set(r) <= may
    lines.append(f'{tag}\t{what}\t{want or "無し"}\t{red}\t{n}\t{"予言どおり" if ok else "予言の外"}'); print(lines[-1], flush=True)
for tag, what, path, a, b, want in MUT:
    if path:
        fp = os.path.join(tree, path); s = open(fp, 'rb').read(); a8 = a.encode()
        assert s.count(a8) == 1, (tag, s.count(a8))
        open(fp, 'wb').write(s.replace(a8, b.encode()))
    try: note(tag, what, want, run(tag, FILT)[0])
    finally: git('checkout', '--', '.')
# 着手前の木に A6 だけを置く
new = subprocess.run(['git', '-C', tree, 'show', 'HEAD:PriceOfBread.Tests/ElectionEventTests.cs'], capture_output=True, check=True).stdout
head = subprocess.run(['git', '-C', tree, 'rev-parse', 'HEAD'], capture_output=True, text=True).stdout.strip()
git('checkout', '--detach', BASE)
open(os.path.join(tree, 'PriceOfBread.Tests/ElectionEventTests.cs'), 'wb').write(new)
try: note('muold', '着手前の木（' + BASE + '）に A6 だけを置く', 'A6', run('old', 'FullyQualifiedName~ElectionEventTests.A6')[0])
finally: git('checkout', '--', '.'); git('checkout', '--detach', head)
open(out, 'wb').write(('\n'.join(lines) + '\n').encode())
