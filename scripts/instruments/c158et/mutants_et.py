# (1465) c158et 突然変異の台本：使い捨ての木で 1 本ずつ置き換え→ EducationTargetByRoomTests を回し→試験ごとの合否を書く→戻す
# 引数: 木 成果物のフォルダ 出力のフォルダ
import sys, os, subprocess, re, glob
tree, art, outd = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(outd, exist_ok=True)
SP = 'PriceOfBread.SimCore/SelfPlay.cs'; GV = 'PriceOfBread.SimCore/Government.cs'
NEWLINE = 'p.EducationLaw = RoomOf(w, 1.0) > w.Coef.FiscalStressBufferMonths * EducationGapPerMonth(w) ? EducationLaw.Compulsory : EducationLaw.Public;'
MUT = [
 ('M0', '旗を読まない（旗 0 の形）', SP, 'if (w.Coef.EducationTargetByRoom > 0)', 'if (w.Coef.EducationTargetByRoom > 1)'),
 ('M1', '比の向きを逆', SP, NEWLINE, NEWLINE.replace('RoomOf(w, 1.0) >', 'RoomOf(w, 1.0) <')),
 ('M2', '国庫の項を消して常に義務教育', SP, NEWLINE, 'p.EducationLaw = EducationLaw.Compulsory;'),
 ('M3', '構えの条件を戻す（Modernize の時だけ）', SP, 'if (w.Coef.EducationTargetByRoom > 0)', 'if (w.Coef.EducationTargetByRoom > 0 && s == Stance.Modernize)'),
 ('M4', '法の門を飛ばす（StepLevel の MandateGate を教育法で真に）', GV, 'if (MandateGate(w, a, increasing, ci + (increasing ? 1 : -1)))', 'if (a == PolicyAxis.EducationLaw || MandateGate(w, a, increasing, ci + (increasing ? 1 : -1)))'),
 ('M5', '月数を消す', SP, NEWLINE, NEWLINE.replace('w.Coef.FiscalStressBufferMonths * EducationGapPerMonth(w)', 'EducationGapPerMonth(w)')),
 ('M6', 'バッファを消す', SP, NEWLINE, NEWLINE.replace('RoomOf(w, 1.0)', 'RoomOf(w, 0.0)')),
 ('M7', '未就学の項を消す（不足＝need 全て）', SP, 'Math.Max(0, 1.0 - pp.EducationFill)', '1.0'),
 ('M8', '国の買いを戻さない（国の買いの後の EducationFill だけを読む＝反証の高の旧の式）', SP, 'gap += r.StateSpent[(int)TreasuryCat.Education];', 'gap += 0;'),
]
only = sys.argv[4].split(',') if len(sys.argv) > 4 else None
summary = open(os.path.join(outd, 'mut_summary.txt'), 'a', encoding='utf-8', newline='\n')
for key, desc, f, old, new in MUT:
    if only and key not in only: continue
    p = os.path.join(tree, f); b = open(p, 'rb').read()
    o, n = old.encode('utf-8'), new.encode('utf-8')
    if b.count(o) != 1:
        summary.write(f'{key}\t置き換えの元が {b.count(o)} 件＝飛ばした\n'); summary.flush(); continue
    open(p, 'wb').write(b.replace(o, n))
    try:
        trxd = os.path.join(outd, 'trx_' + key)
        r = subprocess.run(['dotnet', 'test', os.path.join(tree, 'PriceOfBread.Tests/PriceOfBread.Tests.csproj'), '-c', 'Release', '--artifacts-path', art,
                            '--filter', 'FullyQualifiedName~EducationTargetByRoomTests', '--logger', 'trx;LogFileName=t.trx', '--results-directory', trxd],
                           capture_output=True, text=True, encoding='utf-8', errors='replace')
        res = []
        for t in glob.glob(os.path.join(trxd, '*.trx')):
            x = open(t, encoding='utf-8').read()
            for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]*)"[^>]*outcome="(\w+)"', x):
                res.append((m.group(1).replace('PriceOfBread.Tests.EducationTargetByRoomTests.', ''), m.group(2)))
        res.sort()
        with open(os.path.join(outd, f'mut_{key}.txt'), 'w', encoding='utf-8', newline='\n') as g:
            g.write(f'{key} {desc}\nファイル {f}\n元: {old}\n後: {new}\nrc={r.returncode}\n')
            for nm, oc in res: g.write(f'{oc}\t{nm}\n')
            if not res: g.write(r.stdout[-3000:])
        red = [nm for nm, oc in res if oc != 'Passed']
        summary.write(f'{key}\t{desc}\t赤 {len(red)}/{len(res)}\t' + '・'.join(red) + '\n'); summary.flush()
    finally:
        open(p, 'wb').write(b)
summary.close()
