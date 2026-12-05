import sys
p,a,b=sys.argv[1:4]
d=open(p,'rb').read(); a=a.encode(); b=b.encode()
assert d.count(a)==1,(p,a,d.count(a))
open(p,'wb').write(d.replace(a,b))
