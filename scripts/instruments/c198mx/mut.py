# (1664) c198mx の突然変異（使い捨ての木に当てる）。呼び方：python -I -X utf8 mut.py <木> <μ の名>
# 置き換えはバイトで読み書きし、1 か所だけ当たることを確かめる（CRLF のファイルは \n を CRLF に直して探す）。
import sys

T = sys.argv[1]; M = sys.argv[2]
CO = 'PriceOfBread.SimCore/Coefficients.p04_trade.cs'
MN = 'PriceOfBread.SimCore/MultiNationSim.cs'
WD = 'PriceOfBread.SimCore/World.cs'
TR = 'PriceOfBread.SimCore/Territory.cs'
RO = 'PriceOfBread.Tests/RetiredNameRosterTests.cs'

MUTS = {
    'mu0': [],
    # μ1 消した名を Coefficients へ戻す
    'mu1': [(CO, 'public double OpportunityWageWeight', 'public double ClosedWealthMultiple = 1.0;\n    public double OpportunityWageWeight')],
    # μ1b μ1 に加えて名簿の正規表現から名を抜く（名簿が見張りの本体であることの対照）
    'mu1b': [(CO, 'public double OpportunityWageWeight', 'public double ClosedWealthMultiple = 1.0;\n    public double OpportunityWageWeight'),
             (RO, '|ClosedWealthMultiple|', '|')],
    # μ2 ForEachDiscoveryStep に旗の読みを戻す
    'mu2': [(MN, 'bool par = DiscParallel(); if (Instruments.On)', 'bool DiscoveredFollowsOwner = true; bool par = DiscParallel() && DiscoveredFollowsOwner; if (Instruments.On)')],
    # μ3 World.cs の union に、容認なら 0.95 を掛ける形を戻す
    'mu3': [(WD, 'double union = 1.0;', 'double union = LaborUnion == LaborUnionLaw.Tolerated ? 0.95 : 1.0;')],
    # μ4 Territory.Adopt の向け直しを外す
    'mu4': [(TR, ' r.Discovered = to.Discovered;', ' ;')],
}

for rel, old, new in MUTS[M]:
    p = f'{T}/{rel}'
    b = open(p, 'rb').read()
    o = old.encode('utf-8'); nw = new.encode('utf-8')
    if b'\r\n' in b:
        o = o.replace(b'\n', b'\r\n'); nw = nw.replace(b'\n', b'\r\n')
    c = b.count(o)
    if c != 1:
        print(f'当たらない（{c} か所）：{rel}：{old[:60]}'); sys.exit(2)
    open(p, 'wb').write(b.replace(o, nw))
    print(f'当てた：{M}：{rel}')
print(f'終わり：{M}')
