import sys
p,o,n=sys.argv[1:4]
b=open(p,'rb').read(); ob=o.encode(); 
if b.count(ob)!=1: print("count",b.count(ob)); sys.exit(1)
open(p,'wb').write(b.replace(ob,n.encode()))
