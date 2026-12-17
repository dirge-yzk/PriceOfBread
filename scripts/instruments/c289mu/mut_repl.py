# (2008) c289mu 突然変異の置き換え（バイトで読み書き・元が 1 箇所でなければ止める）
# 使い方: python -I -X utf8 mut_repl.py <Territory.cs> <M1|M2|M3>
import sys
p, m = sys.argv[1], sys.argv[2]
d = open(p, 'rb').read()
ret = 'return r.ProductivityBonus * wagePull * land * Math.Max(OpportunityFactorFloor, pushPenalty) * Math.Max(OpportunityFactorFloor, housingFriction);'.encode('utf-8')
pairs = {
    'M0': [],
    'M1': [(ret, 'double unempM = 0; foreach (var pp in r.Pops) if (!pp.IsSoldier) unempM += pp.Size * pp.UnemploymentRate.Value; return r.ProductivityBonus * wagePull * land * (1.0 - unempM / pop) * Math.Max(OpportunityFactorFloor, pushPenalty) * Math.Max(OpportunityFactorFloor, housingFriction);'.encode('utf-8'))],
    'M2': [(ret, 'return r.ProductivityBonus * wagePull * land * Math.Max(OpportunityFactorFloor, housingFriction);'.encode('utf-8'))],
    'M3': [(ret, 'return r.ProductivityBonus * land * Math.Max(OpportunityFactorFloor, pushPenalty) * Math.Max(OpportunityFactorFloor, housingFriction);'.encode('utf-8'))],
}
for a, b in pairs[m]:
    if d.count(a) != 1:
        sys.exit(f'置き換えの元が 1 箇所でない：{d.count(a)}')
    d = d.replace(a, b)
open(p, 'wb').write(d)
print(f'{m} を入れた')
