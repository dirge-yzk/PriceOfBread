# (1478) 注：過去の台本。CultureRealms の表を読む正規表現は今の CultureRealms.cs の形に当たらない＝7db965c3a の写しでだけ動く。
# (1459) 補助：python stats.py <種の始め> <種の終わり>　→ out/q6_numbers.txt（支配度の分布・文化の表の州の数・始めの持ち数）
import sys, collections, statistics
sys.path.insert(0, sys.path[0])
from common import *
s0, s1 = int(sys.argv[1]), int(sys.argv[2])
YS = [1783, 1800, 1850, 1900, 1949]
vals = collections.defaultdict(list)
for s in range(s0, s1 + 1):
    with open(KEEP + 'rule_s%d.tsv' % s, encoding='utf-8') as f:
        h = f.readline().rstrip().split(chr(9)); iS = h.index('ruleStateShare')
        for line in f:
            a = line.split(chr(9), iS + 1); q = int(a[0])
            if q % 4 != 3: continue
            y = 1783 + q // 4
            if y in YS and a[4] != 'Colonial': vals[y].append(float(a[iS]))
o = open(W + 'out/q6_numbers.txt', 'w', encoding='utf-8')
o.write('支配度（ruleStateShare・植民地の区分を除く州・年末・種 %d〜%d）の分布' % (s0, s1) + chr(10))
for y in YS:
    v = sorted(vals[y]); n = len(v)
    o.write('%d 年：州×種 %d／10%% %.2f／25%% %.2f／中央 %.2f／75%% %.2f／90%% %.2f／0.5 以上の割合 %.2f／0.6 以上 %.2f／0.7 以上 %.2f' % (y, n, v[n // 10], v[n // 4], v[n // 2], v[3 * n // 4], v[9 * n // 10], sum(1 for x in v if x >= 0.5) / n, sum(1 for x in v if x >= 0.6) / n, sum(1 for x in v if x >= 0.7) / n) + chr(10))
byc = collections.defaultdict(list); held = collections.Counter()
for n in world['nations']:
    for p in n['provinces']:
        if p.get('culture'): byc[p['culture']].append(p['city']); held[(n['name'], p['culture'])] += 1
import re
table = re.findall(r'new\("([^"]+)", "([^"]+)", "([^"]+)", "([^"]+)"\)', open(W + 'src_CultureRealms.cs', encoding='utf-8-sig').read())
o.write(chr(10) + '文化の表（CultureRealms.Table）を州の名簿へ焼く時の数' + chr(10))
for cu, nm, gn, cap in table:
    c = byc[cu]
    o.write('%s：州 %d（%s）／half %d／都 %s は名簿の%s／始めの持ち数 %s' % (cu, len(c), '・'.join(c), len(c) // 2 + 1, cap, '中' if cap in c else '外', ' '.join('%s=%d' % (k[0], v) for k, v in held.items() if k[1] == cu)) + chr(10))
o.write('world.json で文化の札を持つ州 %d／札の種類 %d／表に載る 5 文化の州の和 %d' % (sum(len(v) for v in byc.values()), len(byc), sum(len(byc[t[0]]) for t in table)) + chr(10))
o.close(); print('ok')
