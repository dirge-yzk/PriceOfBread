# (2193) c337we 突然変異：使い捨ての木で 1 本ずつ当て、WarEntryLandSurplusTests を回す。python -I -X utf8 mutate.py <木> <出力> [番号...]
import sys, subprocess, re, os
T, O = sys.argv[1], sys.argv[2]; only = sys.argv[3:]
D='PriceOfBread.SimCore/Diplomacy.cs'; A='PriceOfBread.SimCore/ArmyShape.cs'; W='PriceOfBread.SimCore/World.cs'; P='PriceOfBread.Runner/PlayHarness.cs'
gate='return self.LandSurplus * Projection(self, target, c) >= Resistance(target, c) * (1 - tau * tau);'
M=[
('M1','余り＞0 を外す','1',D,'        if (!(self.LandSurplus > 0)) return false;\n',''),
('M2a','住民を抑える兵を外す','2・3・4',D,'=> target.Military + SettlementGarrison(target, c);','=> target.Military;'),
('M2b','抵抗を max(0.05, 軍) に戻す','2・3・4',D,'=> target.Military + SettlementGarrison(target, c);','=> Math.Max(0.05, target.Military);'),
('M3a','屈服線だけ標的の軍を読む','3',D,'=> c.ColonizeSubmitRatio * Resistance(target, c);','=> c.ColonizeSubmitRatio * target.Military;'),
('M3b','門だけ標的の軍を読む','2・4',D,gate,gate.replace('Resistance(target, c)','target.Military')),
('M3c','投射の床 0.05 を戻す','3',D,'=> great.LandPower * Projection(great, target, c);','=> great.LandPower * Math.Max(0.05, Projection(great, target, c));'),
('M4','国の無い標的の人口を 0 と読む','4',D,'        else foreach (var col in x.ColonyList) people += col.PopSize;\n        return c.Internal','        return c.Internal'),
('M5','τ² を τ にする','5',D,gate,gate.replace('tau * tau','tau')),
('M6a','緊張をそのまま読む（門）','6',D,'double hostile = TensionWithoutThreat(self, target);','double hostile = Tension(self, target);'),
('M6b','負の差をそのまま二乗する','6',D,'double tau = hostile <= 0 ? 0 : hostile / c.WarDeclareTension;','double tau = hostile / c.WarDeclareTension;'),
('M7','交戦中の組で敵意の重みの分も足す','7',A,'if (atWar.Count == 0 || !atWar.Contains(Diplomacy.Key(ps[i], ps[j]))) needLp','needLp'),
('M8a','FrontPush から投射を外す','8',D,'=> x.LandPower / Math.Max(1, fronts) * Projection(x, y, c) * (Land','=> x.LandPower / Math.Max(1, fronts) * (Land'),
('M8b','FrontPush から陸戦の有無を外す','8',D,'* (LandBattleHappens(x, y, c) ? 1.0 : 0.0) * (1.0 + c.AirControlPushWeight','* (1.0 + c.AirControlPushWeight'),
('M9a','属国の項を消す','9',A,'- foePush - depGarrison;','- foePush;'),
('M9b','属国の敵意 3 割を 0 にする','9',A,'h *= 1.0 - c.AllyAttentionDiscount;','h = 0;'),
('M9c','属国の敵意 3 割を 1 にする','9',A,'h *= 1.0 - c.AllyAttentionDiscount;','h *= 1.0;'),
('M10','国内の治安の項を消す','10',A,'p.LandPower - p.NeedInternal - needLp[i]','p.LandPower - needLp[i]'),
('M11','調停に陸の余りの門を足す','11',D,'reason = "戦争が始まったばかり"; return false; }\n','reason = "戦争が始まったばかり"; return false; }\n        if (!(g.LandSurplus > 0)) { reason = "陸の余りが不足"; return false; }\n'),
('M12a','PlanInvade が World.Invade を直に呼ぶ','12',W,'        me.PendingInvade = me.PendingInvade is { } p && p.Target == target && p.Interest == interest ? null : (target, interest);\n        return me.PendingInvade is not null;','        return Invade(target, interest);'),
('M12b','命令 !invade が World.Invade を直に呼ぶ','12',P,'return w.PlanInvade(t, aim)','return w.Invade(t, aim)'),
('M13a','門の投射を外す','13',D,gate,gate.replace(' * Projection(self, target, c)','')),
('M13b','比べを肯定形にする（NaN で開く）','13',D,'        if (!(self.LandSurplus > 0)) return false;\n        double hostile = TensionWithoutThreat(self, target);\n        double tau = hostile <= 0 ? 0 : hostile / c.WarDeclareTension;\n        '+gate,'        if (self.LandSurplus <= 0) return false;\n        double hostile = TensionWithoutThreat(self, target);\n        double tau = hostile <= 0 ? 0 : hostile / c.WarDeclareTension;\n        return !(self.LandSurplus * Projection(self, target, c) < Resistance(target, c) * (1 - tau * tau));'),
('M13c','同盟の門を外す','13',W,'if (Diplomacy.HasAlliance(SelfPower, target)) { reason = "同盟国"; return false; }',''),
('M13d','AI の 0.2 の線を戻す','13',D,'            double proj = Projection(great, q, c);   // 到達可能性','            if (Projection(great, q, c) < 0.2) continue;\n            double proj = Projection(great, q, c);   // 到達可能性'),
('M14','RemovePower の片づけを外す','14',D,'            if (q.PendingInvade is { } plan && plan.Target == p) q.PendingInvade = null;   // (2193)\n',''),
]
os.makedirs(O, exist_ok=True); rowsf=os.path.join(O,'mutations.txt'); out=[]
def run(cmd): return subprocess.run(cmd,capture_output=True).stdout.decode('utf-8','replace')
def test(name):
    b=run(['dotnet','build',T+'/PriceOfBread.Tests','-c','Release','-v','q'])
    if ' error ' in b: return 'ビルドの赤 '+[l for l in b.split('\n') if ' error ' in l][0][:300], []
    t=run(['dotnet','test',T+'/PriceOfBread.Tests','-c','Release','--no-build','--filter','FullyQualifiedName~WarEntryLandSurplusTests'])
    open(os.path.join(O,'..','mut_raw_'+name+'.log') if False else os.path.join('D:/PoB_work/c337we','mut_raw_'+name+'.log'),'w',encoding='utf-8').write(t)
    red=sorted(set(re.findall(r'^\s+失敗 PriceOfBread\.Tests\.WarEntryLandSurplusTests\.(\S+)',t,re.M))); tot=[l.strip() for l in t.split('\n') if '合計:' in l]
    return (tot[-1] if tot else '集計なし'), red
if not only or 'M_none' in only:
    s,red=test('M_none'); out.append(f'対照（変異なし）\t{s}\t赤 {red or "なし"}')
for (n,desc,pred,f,old,new) in M:
    if only and n not in only: continue
    subprocess.run(['git','-C',T,'checkout','-q','--','.'])
    p=os.path.join(T,f); b=open(p,'rb').read().decode('utf-8')
    if '\r\n' in b: old=old.replace('\n','\r\n'); new=new.replace('\n','\r\n')
    if b.count(old)!=1: out.append(f'{n}\t{desc}\t当て損ね {b.count(old)}'); print(out[-1],flush=True); continue
    open(p,'wb').write(b.replace(old,new).encode('utf-8'))
    s,red=test(n); ids=sorted({int(re.match(r'T(\d+)',r)[1]) for r in red}); want=[int(x) for x in pred.split('・')]
    ok='予言どおり' if ids==want else '予言の内（多い）' if set(want)<=set(ids) else '予言と違う' if ids else '緑のまま'
    out.append(f'{n}\t{desc}\t予言 {pred}\t赤 {"・".join(map(str,ids)) or "なし"}\t{ok}\t{" ".join(red)}\t{s}'); print(out[-1],flush=True)
subprocess.run(['git','-C',T,'checkout','-q','--','.'])
open(rowsf,'w',encoding='utf-8',newline='\n').write('\n'.join(out)+'\n')
