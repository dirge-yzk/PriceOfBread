# (1659) c197ds の突然変異（使い捨ての木に当てる）。呼び方：python -I -X utf8 mut.py <木> <μ の名>
# 木は git checkout で元に戻してから当てる（mut.sh が戻す）。置き換えはバイトで読み書きし、1 か所だけ当たることを確かめる（どれも LF）。
import sys

T = sys.argv[1]; M = sys.argv[2]
MNS = 'PriceOfBread.SimCore/MultiNationSim.cs'
DIP = 'PriceOfBread.SimCore/Diplomacy.cs'

MUTS = {
    'mu0': [],
    # μ1 旗 0 でも並列（par から旗の判定を外す）
    'mu1': [(MNS, 'bool par = DiscParallel() && DiscFollowsOwnerAll();', 'bool par = DiscParallel();')],
    # μ2 旗 1 の判定を逆にする
    'mu2': [(MNS, 'if (!(s.World.Coef.DiscoveredFollowsOwner > 0)) return false;', 'if (!(s.World.Coef.DiscoveredFollowsOwner <= 0)) return false;')],
    # μ3 (1655) dp の μ3：遅延の控えの getter を並列の中で呼ぶ（SyncGdp・RegionPopsThisStep を呼んで捨てる）
    'mu3': [(DIP, 'var (big, other, _, bw) = pairs[k];', 'var (big, other, _, bw) = pairs[k]; SyncGdp(other, other.Nation!); RegionPopsThisStep(other.Nation!);')],
    # μ4 旗 0 の時も口 3 は逆の順（逐次の枝の旗の判定を外す）
    'mu4': [(MNS, 'else if (DiscMode == 3 && DiscFollowsOwnerAll())', 'else if (DiscMode == 3)')],
}

for rel, old, new in MUTS[M]:
    p = f'{T}/{rel}'
    b = open(p, 'rb').read()
    o = old.encode('utf-8'); nw = new.encode('utf-8')
    c = b.count(o)
    if c != 1:
        print(f'当たらない（{c} か所）：{rel}：{old[:60]}'); sys.exit(2)
    open(p, 'wb').write(b.replace(o, nw))
    print(f'当てた：{M}：{rel}')
print(f'終わり：{M}')
