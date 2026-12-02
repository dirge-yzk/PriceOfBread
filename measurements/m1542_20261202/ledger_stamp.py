import sys
p = sys.argv[1]
S = '＝(1539) c172rx・355c3ab24）'
name = lambda n: '—（' + n + ' は消した' + S
line = lambda t: '—（〈' + t + '〉の行は消えた' + S
R = {
 'Diplomacy.cs:2231:blockade *= c.RationingBlockadeRelief': line('blockade *= c.RationingBlockadeRelief'),
 'Coefficients.p06_rank_discovery.cs:64:PrizeCargoShare': name('PrizeCargoShare'),
 'Coefficients.p06_rank_discovery.cs:63:PrizeMoneyRatePerMonth': name('PrizeMoneyRatePerMonth'),
 'Diplomacy.cs:709:CollectPrize': name('CollectPrize'),
 'Diplomacy.cs:727:raiderNaval': name('raiderNaval'),
 'Coefficients.p05_port_insurance.cs:18:InsurancePayoutFrac': name('InsurancePayoutFrac'),
 'World.cs:1071:LastBlockadeRisk': name('LastBlockadeRisk'),
 'Diplomacy.cs:737:vw.GdpPerMonth': line('vw.GdpPerMonth'),
 'Coefficients.p04_trade.cs:123:WarExhaustionBlockade': name('WarExhaustionBlockade'),
 'Diplomacy.cs:2229:blockade': line('double blockade = c.WarExhaustionBlockade'),
 'Coefficients.p09_kingship_tax.cs:81:RationingBlockadeRelief': name('RationingBlockadeRelief'),
 'Diplomacy.cs:2231:WartimeRationing': line('WartimeRationing ?? false) blockade'),
 'Diplomacy.cs:2229:WarExhaustionBlockade': name('WarExhaustionBlockade'),
 'Diplomacy.cs:2231:RationingBlockadeRelief': name('RationingBlockadeRelief'),
 'Diplomacy.cs:2258:海上封鎖': line('"海上封鎖"'),
 'MultiNationSim.cs:1263:LastBlockadeRisk': name('LastBlockadeRisk'),
 'MultiNationSim.cs:1255:InsurancePayoutFrac': name('InsurancePayoutFrac'),
}
d = open(p, 'rb').read().decode('utf-8')
out = []; cnt = {k: 0 for k in R}
for ln in d.split('\n'):
    if ln.startswith('| ') and ln.count('|') > 8:
        f = ln.split('|')
        toks = f[5].strip().split(';')
        ch = False
        for i, t in enumerate(toks):
            if t in R:
                cnt[t] += 1; toks[i] = R[t]; ch = True
        if ch:
            lead = f[5][:len(f[5]) - len(f[5].lstrip())]; tail = f[5][len(f[5].rstrip()):]
            f[5] = lead + ';'.join(toks) + tail; ln = '|'.join(f)
    out.append(ln)
open(p, 'wb').write('\n'.join(out).encode('utf-8'))
for k, v in cnt.items(): print(v, k)
