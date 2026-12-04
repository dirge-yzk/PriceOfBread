# (1602) c183fs 突然変異：使い捨ての木で 1 つずつ置き換え→ビルド→絞った試験（trx）→戻す。呼び方：python -I -X utf8 mut.py <木> <出力の道> [μ の名...]
import sys, subprocess, os, re
tree, out = sys.argv[1], sys.argv[2]
only = sys.argv[3:]
FE='PriceOfBread.SimCore/FactoryEquipment.cs'; ES='PriceOfBread.SimCore/EconomyStep.cs'; W='PriceOfBread.SimCore/World.cs'
CO='PriceOfBread.SimCore/Coefficients.p04_trade.cs'; FST='PriceOfBread.Tests/FactorySlotTests.cs'
DEP='''    internal static void DepreciateSlots(Region r, double dep)
    {
        foreach (var s in r.Producers)
        {
            if (!Eligible(s)) continue;
            double pr = s.Scale - s.BuiltScale;
            if (pr > 0) s.Scale = s.BuiltScale + pr * (1.0 - dep);
        }
    }

    internal static void Dismantle('''
MUT = {
 'mu1_減価を戻す': [(ES,'            // (1602) ⑤ 旗 FactorySlots の席は減価しない（工業化度の減価は上の 2 行のまま＝能力は工業化度を読まない）','            if (slotsOn) FactoryEquipment.DepreciateSlots(region, dep);'),(FE,'    internal static void Dismantle(',DEP)],
 'mu2_棟を旧の単位へ': [(FE,'        if (!placed || !(c.FactorySlots > 0)','        if (placed || !placed || !(c.FactorySlots > 0)')],
 'mu3_頭数を席へ': [(ES,'s.HeadsLastMonth = FactoryEquipment.InjectedHeads(s);','s.HeadsLastMonth = s.Scale;')],
 'mu4_完成と払い下げを旧へ': [(W,'double unitSeats = FactoryEquipment.UnitSeats(p, Coef, r.SlotsPlaced);','double unitSeats = Coef.FactoryBuildScale;'),(W,'return FactoryEquipment.SlotsActive(Coef, placed) ? price * StateProfitShare(p) : price;','return price;')],
 'mu5_置きを旧へ': [(FE,'double ns = s.Bankrupt || !(Discovery.Gate(r, s) > 0) ? 0.0 : s.HeadsLastMonth > 0 ? HeadSeats(s) : s.Scale * k;','double ns = s.Bankrupt ? 0.0 : s.HeadsLastMonth > 0 ? HeadSeats(s) : 0.0;')],
 'mu6_既定を0へ': [(CO,'public double FactorySlots = 1;','public double FactorySlots = 0;')],
 'mu7_β の盤面を旗0へ': [(FST,'        var w = Make(39, 1).World;\n        Region? rr = null;','        var w = Make(39, 0).World;\n        Region? rr = null;')],
}
FILTER='FullyQualifiedName~FactorySlotTests|FullyQualifiedName~FactorySlotLinkTests|FullyQualifiedName~FactoryEquipmentTests|FullyQualifiedName~StateFactoryTests|FullyQualifiedName~FactoryCounterTests|FullyQualifiedName~RootSupplyTests|FullyQualifiedName~WeaponParallelTests|FullyQualifiedName~MilitaryTests|FullyQualifiedName~PhantomProductionTests'
def sh(cmd):
    return subprocess.run(cmd, cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace')
res = open(out, 'a', encoding='utf-8', newline='\n')
for name, reps in MUT.items():
    if only and name not in only: continue
    sh(['git','checkout','--','.'])
    ok = True
    for f, o, n in reps:
        p = os.path.join(tree, f); b = open(p,'rb').read().decode('utf-8')
        if b.count(o) != 1: res.write(f'{name}\t置き換えの数 {b.count(o)}\t{f}\n'); ok = False; break
        open(p,'wb').write(b.replace(o, n).encode('utf-8'))
    if not ok: continue
    trx = os.path.join(os.path.dirname(out), 'trx_mut'); os.makedirs(trx, exist_ok=True)
    r = sh(['dotnet','test','PriceOfBread.Tests','-c','Release','--artifacts-path','D:/PoB_work/c183fs_work/art_mut','--filter',FILTER,'--logger',f'trx;LogFileName={name}.trx','--results-directory',trx])
    fails = sorted(set(re.findall(r'^\s+失敗 PriceOfBread\.Tests\.(\S+)', r.stdout, re.M)))
    summ = [l.strip() for l in r.stdout.splitlines() if '合計' in l and ('失敗' in l or '成功' in l)]
    res.write(f'{name}\t{summ[-1] if summ else "要約なし rc=%d" % r.returncode}\n')
    for fl in fails: res.write(f'  赤 {fl}\n')
    res.flush()
sh(['git','checkout','--','.'])
res.close()
