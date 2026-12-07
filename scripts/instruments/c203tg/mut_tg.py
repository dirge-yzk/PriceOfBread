# (1687) 突然変異の台本：使い捨ての木 D:/PoB_work/c203tg_work/mutwt に 1 本ずつ当て、絞った試験を回し、元へ戻す。
import subprocess, sys, pathlib
W = pathlib.Path('D:/PoB_work/c203tg_work/mutwt')
ART = 'D:/PoB_work/c203tg_work/mut_art'
MUTS = [
 ('mu1','PriceOfBread.SimCore/Fiscal.cs','        double unpaid = 1.0 - payRate;\n        if (w.OnGoldStandard','        double unpaid = 1.0 - payRate;\n        if (true) return unpaid;\n        if (w.OnGoldStandard','ArrearsOpenedRoomTests'),
 ('mu2','PriceOfBread.SimCore/Transport.cs','=> b.TotalPot > 1e-9 ? r.GdpOutputMemo / b.TotalPot : b.Even;','=> RegionShare(b, r);','RailNeedByOutputTests'),
 ('mu3','PriceOfBread.SimCore/EconomyStep.cs','p.SubsistenceBasis * need * p.Size / (u * t)','p.SubsistenceBasis * need * p.Size * (u * t)','SubstInstrumentTests|FullyQualifiedName~Subsist'),
 ('mu4','PriceOfBread.SimCore/PlayText.cs','経過 {war.Months} か月　自国側の戦勝点 {mine:+0.00;-0.00;0.00}"','経過 {war.Months} か月　自国側の戦勝点 {mine:+0.00;-0.00;0.00}　厭戦 自国 {self.WarExhaustion:P0}・相手 {foe.WarExhaustion:P0}"','PlayTextTests|FullyQualifiedName~RetiredNameRosterTests'),
]
for name, rel, a, b, flt in MUTS:
    if len(sys.argv) > 1 and name not in sys.argv[1:]: continue
    p = W / rel; orig = p.read_bytes(); aa = a.encode(); assert orig.count(aa) == 1, (name, orig.count(aa))
    p.write_bytes(orig.replace(aa, b.encode()))
    try:
        r = subprocess.run(['dotnet','test','PriceOfBread.Tests','-c','Release','--artifacts-path',ART,'--filter','FullyQualifiedName~'+flt], cwd=W, capture_output=True, text=True, encoding='utf-8', errors='replace')
        out = r.stdout.splitlines()
        res = [l for l in out if '失敗' in l or 'error' in l.lower()][:6]
        print(name, flt, 'exit', r.returncode, '赤' if r.returncode != 0 else '緑（穴）')
        for l in res: print('  ', l.strip()[:200])
    finally:
        p.write_bytes(orig)
