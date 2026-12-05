import sys
p='D:/PoB_work/c173pd_work/mut2/PriceOfBread.SimCore/Model.cs'
b=open(p+'.orig','rb').read()
kind=sys.argv[1]
up=b"            double upTo = amount * (cum / total);\n"
guard=b"        if (weights is not null && weights.Count != pops.Count) throw new InvariantViolationException("
assert b.count(up)==1 and b.count(guard)==1
if kind=='m4':
    b=b.replace(up,b"            double upTo = amount * (cum / total) * (1 + 1e-12);\n")
elif kind=='m5':
    i=b.index(guard); j=b.index(b"\n",i)+1; b=b[:i]+b[j:]
elif kind!='none': raise SystemExit('kind?')
open(p,'wb').write(b)
print('mutated',kind)
