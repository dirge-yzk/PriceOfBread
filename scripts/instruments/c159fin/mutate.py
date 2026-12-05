# (1472) c159fin 突然変異の台本：使い捨ての木に 1 本ずつ差し替え、InvfinInstrumentTests（μ6 は ValueCountRatchetTests）を回して赤の試験の名を書く。
#   python mutate.py <使い捨ての木> <artifacts> <出力の txt>
# 差し替えはバイトで行い、1 本ごとに git checkout で戻す。期待（事前登録 [3]）と違えば行の頭に ★ を付ける。
import subprocess, sys, re
tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
INV = 'PriceOfBread.SimCore/Instruments/InstrumentsInvfin.cs'
MUT = [
 ('μ0 段の受け口を空にする（何もしない実装）', INV, '        var st = _invfinStep;\n        if (st is null || !st.Live || st.N != nations.Count) return;\n', '        var st = _invfinStep;\n        if (st is not null) return;\n        if (st is null || !st.Live || st.N != nations.Count) return;\n', 'Invfin', ['T1', 'T2', 'T3T5', 'T4']),
 ('μ1 配当の払いの列を 0 で書く', INV, 'A(st.DvC[i]); A(st.DvO[i]);', 'A(0); A(0);', 'Invfin', ['T1', 'T3T5']),
 ('μ2 逃避の受けの符号を逆に書く', INV, 'A(st.InC[i]); A(st.InO[i]);', 'A(-st.InC[i]); A(-st.InO[i]);', 'Invfin', ['T1']),
 ('μ3 Step の末の呼びを Instruments.On の外へ', 'PriceOfBread.SimCore/CapitalMarket.cs', '        if (Instruments.On) Instruments.InvfinStage(nations, 3);\n', '        Instruments.InvfinStage(nations, 3);\n', 'Invfin', ['T2', 'T6']),
 ('μ3b 国内の逃避の後の印を Instruments.On の外へ', 'PriceOfBread.SimCore/CapitalMarket.cs', '            if (Instruments.On) { Instruments.CpwdMark(nations, i, 0, flightTotal); Instruments.InvfinMark(nations, i, 1); }\n', '            if (Instruments.On) { Instruments.CpwdMark(nations, i, 0, flightTotal); }\n            Instruments.InvfinMark(nations, i, 1);\n', 'Invfin', ['T2', 'T6']),
 ('μ4 予算の呼びに 0 を渡す', 'PriceOfBread.SimCore/EconomyStep.cs', 'Instruments.InvfinBudget(world, region, budget);', 'Instruments.InvfinBudget(world, region, 0);', 'Invfin', ['T3T5']),
 ('μ5 貸しの増えと減りを取り違える', INV, 'if (d > 0) a.Lent += d; else if (d < 0) a.Repaid -= d;', 'if (d > 0) a.Repaid += d; else if (d < 0) a.Lent -= d;', 'Invfin', ['T4']),
 ('μ6 ValueCountRatchetTests の表を 422 に（数が 423 ちょうどか）', 'PriceOfBread.Tests/ValueCountRatchetTests.cs', '[InlineData("Instruments", 423)]', '[InlineData("Instruments", 422)]', 'ValueCountRatchetTests', ['Value']),
 ('μ7 穴埋めの資本家とそれ以外を取り違える', INV, 'if (p.ClassId == PopClass.Capitalist) a.BsCap += need; else a.BsNon += need;', 'if (p.ClassId == PopClass.Capitalist) a.BsNon += need; else a.BsCap += need;', 'Invfin', ['T4', 'T3T5']),
]
lines = []
for name, f, old, new, filt, expect in MUT:
    p = tree + '/' + f
    b = open(p, 'rb').read(); o = old.encode('utf-8')
    if b.count(o) != 1:
        lines.append(f'★ {name}：差し替え点が {b.count(o)} 本（1 本のはず）'); continue
    open(p, 'wb').write(b.replace(o, new.encode('utf-8')))
    r = subprocess.run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace')
    if r.returncode != 0:
        lines.append(f'★ {name}：ビルドが失敗'); subprocess.run(['git', '-C', tree, 'checkout', '--', f]); continue
    r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '--no-build', '--filter', 'FullyQualifiedName~' + ('InvfinInstrumentTests' if filt == 'Invfin' else filt)], cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace')
    failed = sorted(set(re.findall(r'^\s+失敗 PriceOfBread\.Tests\.\w+\.(\w+)', r.stdout, re.M)))
    tags = sorted(set(t.split('_')[0] if filt == 'Invfin' else 'Value' for t in failed))
    summ = (re.findall(r'失敗:\s*\d+、合格:\s*\d+', r.stdout) or ['合計の行なし'])[-1]
    ok = set(tags) == set(expect)
    lines.append(f"{'' if ok else '★ '}{name}：赤＝{','.join(tags) or 'なし'}（予言 {','.join(expect)}）・{summ}・赤の試験 {','.join(failed) or 'なし'}")
    subprocess.run(['git', '-C', tree, 'checkout', '--', f])
st = subprocess.run(['git', '-C', tree, 'status', '--short'], capture_output=True, text=True).stdout.strip()
lines.append('差し替えの戻し残り：' + (st or 'なし'))
open(out, 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
