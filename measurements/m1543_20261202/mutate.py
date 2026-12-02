import sys
p='D:/PoB_work/c173pd_work/mut/PriceOfBread.SimCore/Model.cs'
orig=open(p+'.orig','rb').read() if len(sys.argv)>1 else None
kind=sys.argv[1]
b=open(p+'.orig','rb').read()
new_loop=b"            cum += weights is null ? pops[i].Size : weights[i];\n            double upTo = amount * (cum / total);\n            double share = upTo - prev;\n            prev = upTo;\n"
assert b.count(new_loop)==1
if kind=='m1':
    b=b.replace(new_loop,b"            double share = i < pops.Count - 1 ? amount * ((weights is null ? pops[i].Size : weights[i]) / total) : amount - prev;\n            prev += share;\n")
elif kind=='m2':
    b=b.replace(new_loop,b"            double share = amount * ((weights is null ? pops[i].Size : weights[i]) / total);\n")
elif kind=='m3':
    s=b"if (income) pops[i].EarnedPerMonth += new MoneyPerMonth(share);"
    assert b.count(s)==1; b=b.replace(s,b"")
elif kind=='none':
    pass
open(p,'wb').write(b)
print('mutated',kind)
