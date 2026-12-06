# ★(1669) c199dt：μ4 が当てる字（PairParallel の `c.ProjectionRuleMin > 1.0`）は係数ごと消した＝μ4 は今の木には当たらない（記録として残す・(1585) の前例）。
# (1655) c196dp の突然変異（使い捨ての木に当てる）。呼び方：python -I -X utf8 mut.py <木> <μ の名>
# 木は git checkout で元に戻してから当てる（mut.sh が戻す）。置き換えはバイトで読み書きし、1 か所だけ当たることを確かめる（Diplomacy.cs は CRLF・ArmyShape.cs は LF）。
import sys

T = sys.argv[1]; M = sys.argv[2]
DIP = 'PriceOfBread.SimCore/Diplomacy.cs'
ARM = 'PriceOfBread.SimCore/ArmyShape.cs'

MUTS = {
    # μ1 _projStep を並列で書く（並列の中で ProjectionPeek の代わりに Projection を呼ぶ＝表へ書く getter）
    'mu1': [(DIP, 'double pv = ProjectionPeek(big, other, c, out bool stored);', 'bool stored = false; double pv = Projection(big, other, c);'),
            (ARM, 'double proj = dip.ProjectionPeek(ps[j], ps[i], c, out bool stored);', 'bool stored = false; double proj = dip.Projection(ps[j], ps[i], c);')],
    # μ2 足す順を並列の終わりの順にする（並列の中で組の番号を ConcurrentQueue へ入れ、1 本の糸はその順で表へ書き AddTension）
    'mu2': [(DIP, 'var reach = new double[m]; var proj = new double[m]; var fresh = new bool[m];',
             'var reach = new double[m]; var proj = new double[m]; var fresh = new bool[m]; var _mu2q = new System.Collections.Concurrent.ConcurrentQueue<int>();'),
            (DIP, 'var (big, other, _, bw) = pairs[k];', '_mu2q.Enqueue(k); var (big, other, _, bw) = pairs[k];'),
            (DIP, '        for (int k = 0; k < m; k++)\r\n        {\r\n            var (big, other, threat, _) = pairs[k];',
                  '        foreach (int k in _mu2q)\r\n        {\r\n            var (big, other, threat, _) = pairs[k];')],
    # μ3 遅延の控えの getter を並列の中で呼ぶ（SyncGdp・RegionPopsThisStep を呼んで捨てる）
    'mu3': [(DIP, 'var (big, other, _, bw) = pairs[k];', 'var (big, other, _, bw) = pairs[k]; SyncGdp(other, other.Nation!); RegionPopsThisStep(other.Nation!);')],
    # μ4 ProjectionRuleMin の分岐を外す
    'mu4': [(DIP, '!TradeReachDiag.On && c.ProjectionRuleMin > 1.0;', '!TradeReachDiag.On;')],
    # μ5 ProjectionPeek が表に鍵が無い時に書く（Projection と同じ）
    'mu5': [(DIP, '        stored = false;\r\n        return ProjectionCore(x, y, c);', '        stored = false;\r\n        return Projection(x, y, c);')],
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
