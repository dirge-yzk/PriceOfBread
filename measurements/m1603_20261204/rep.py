import sys
path, old, new = sys.argv[1:4]
b = open(path,'rb').read().decode('utf-8')
assert b.count(old)==1, (path, old, b.count(old))
open(path,'wb').write(b.replace(old,new).encode('utf-8'))
