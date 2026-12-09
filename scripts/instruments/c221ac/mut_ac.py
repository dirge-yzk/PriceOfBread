# (1742) c221ac 突然変異：使い捨ての木（git worktree --detach）に 1 つずつ戻し、名指しの --filter で赤を確かめる。
#   python -I -X utf8 mut_ac.py <使い捨ての木> <artifacts> <出力>   各行：M 名・戻した物・フィルタ・結果（失敗の数）
import sys, subprocess, re
tree, art, out = sys.argv[1:4]
BS = chr(92)
def rd(p): return open(f'{tree}/{p}', 'rb').read().decode('utf-8')
def wr(p, s): open(f'{tree}/{p}', 'wb').write(s.encode('utf-8'))
ROSTER = 'FullyQualifiedName~RetiredNameRosterTests'
NEW = 'FullyQualifiedName~DeletedAc1742Tests'
def m1():
    p = 'PriceOfBread.SimCore/Model.cs'; s = rd(p); assert 'Pension, Modernization,\n' in s
    wr(p, s.replace('Pension, Modernization,\n', 'Pension, Modernization, AntiCorruption,\n'))
    return p
def m2():
    p = 'PriceOfBread.SimCore/World.cs'; s = rd(p); k = '    public double OversightV2\n'; assert k in s
    wr(p, s.replace(k, '    public bool BornOfSecession { get; internal set; }\n' + k)); return p
def m3():
    p = 'PriceOfBread.SimCore/Agents.cs'; s = rd(p)
    wr(p, s + '\npublic sealed class ModernizerAgent : INationAgent { public void DecideQuarter(World w) { } }\n'); return p
def m4():
    p = 'PriceOfBread.SimCore/World.cs'; s = rd(p); k = '    public double OversightV2\n'; assert k in s
    wr(p, s.replace(k, '    public double EffectiveCorruption => 0.0;\n' + k)); return p
def m5():
    p = 'PriceOfBread.SimCore/Instruments/InstrumentsScalars.cs'; s = rd(p); k = 'nation' + BS + 'tpopK'; assert k in s
    wr(p, s.replace(k, 'nation' + BS + 'tborn' + BS + 'tpopK', 1)); return p
def m6():
    p = 'PriceOfBread.SimCore/Model.cs'; s = rd(p); k = 'Subsidy, ColonialUpkeep,'; assert k in s
    wr(p, s.replace(k, 'Subsidy, Megaproject, ColonialUpkeep,')); return p
MUT = [('M1 区分 AntiCorruption を戻す', m1, ROSTER), ('M2 BornOfSecession を戻す', m2, ROSTER), ('M3 ModernizerAgent を戻す', m3, ROSTER),
       ('M4 EffectiveCorruption を戻す', m4, ROSTER), ('M5 scalars_s の見出しへ born を戻す', m5, NEW), ('M6 区分 Megaproject を戻す（fiscal_s の列が増える）', m6, NEW + '|' + ROSTER)]
lines = []
for name, f, flt in MUT:
    p = f()
    r = subprocess.run(['dotnet', 'test', f'{tree}/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '--nologo', '--filter', flt], capture_output=True)
    txt = r.stdout.decode('utf-8', errors='replace')
    m = re.search(r'(成功|失敗)!.*?失敗:\s*(\d+)、合格:\s*(\d+)', txt)
    res = f'失敗 {m.group(2)}・合格 {m.group(3)}' if m else ('ビルドの失敗 rc=%d' % r.returncode)
    lines.append(f'{name}｜{flt}｜{res}')
    print(lines[-1], flush=True)
    subprocess.run(['git', '-C', tree, 'checkout', '--', p])
open(out, 'w', encoding='utf-8').write('\n'.join(lines) + '\n')
