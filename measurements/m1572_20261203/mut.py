# 使い捨ての木 T に突然変異 1 本を当てる（バイトで読み書き）。使い方: mut.py <木> <mu1|mu2|mu3>
import sys
T,m=sys.argv[1],sys.argv[2]
def rep(p,o,n):
    b=open(p,'rb').read().decode('utf-8'); assert b.count(o)==1,(p,o,b.count(o)); open(p,'wb').write(b.replace(o,n).encode('utf-8'))
S=T+'/PriceOfBread.SimCore/'
if m=='mu1':
    rep(S+'Simulation.cs','Math.Max(0, femaleLit - c.FertilityLitOnset), c.FertilityFloor','Math.Max(0, femaleLit - c.FertilityLitOnset) - 0.15 * World.Regions.Average(rr => rr.TotalIndustrialization), c.FertilityFloor')
elif m=='mu2':
    rep(S+'World.cs','r.InvestorPopIndex >= 0;   // 適格は','r.InvestorPopIndex >= 0 && r.TotalIndustrialization < 5.0;   // 適格は')
elif m=='mu3':
    rep(S+'World.cs','        return Math.Max(0, units);','        return Math.Max(0, 5.0 - r.TotalIndustrialization) * Math.Max(0, units);')
