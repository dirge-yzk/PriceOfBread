# (1678) c201pu の突然変異（使い捨ての木に当てる）。呼び方：python -I -X utf8 mut.py <木> <μ の名>
# 木は git checkout で元に戻してから当てる（mut.sh が戻す）。置き換えはバイトで読み書きし、1 か所だけ当たることを確かめる（Diplomacy.cs は CRLF）。
import sys

T = sys.argv[1]; M = sys.argv[2]
DIP = 'PriceOfBread.SimCore/Diplomacy.cs'

MUTS = {
    # μ1 行の始まりの添字を 1 つずらす（各行の最初の組が抜ける）
    'mu1': [(DIP, 'for (int k = start[i]; k < start[i + 1]; k++)', 'for (int k = start[i] + 1; k < start[i + 1]; k++)')],
    # μ2 AddTension を body の中へ移す（1 本の糸の段から外す）
    'mu2': [(DIP, '                reach[k] = ThreatReachOf(big, other, bw + pv, c);\r\n',
                  '                reach[k] = ThreatReachOf(big, other, bw + pv, c);\r\n                if (reach[k] > 0) AddTension(big, other, c.ThreatTensionPerMonth * pairs[k].Threat * reach[k], TensionReason.Threat);\r\n'),
            (DIP, '            if (reach[k] > 0) AddTension(big, other, c.ThreatTensionPerMonth * threat * reach[k], TensionReason.Threat);\r\n', '')],
    # μ3 HasAlliance の早い戻りを外す
    'mu3': [(DIP, '                if (HasAlliance(big, other)) continue;', '                /* μ3 */')],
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
