# (1497) c164sg：World.cs の SetStateTarget の役務の行に突然変異を当てる（バイトで読み書き）。
#   python mut_apply.py <World.cs> mu0|mu1|mu2
import sys

sys.stdout.reconfigure(encoding='utf-8')
p, m = sys.argv[1], sys.argv[2]
b = open(p, 'rb').read()
head = '    public bool SetStateTarget(int regionIndex, int goodId, int target)'.encode('utf-8')
i = b.find(head)
if i < 0:
    sys.exit('SetStateTarget が無い')
key = b'Catalog.Goods[goodId].Tier == GoodTier.Service) return false;'
j = b.find(key, i)
if j < 0 or j - i > 400:
    sys.exit('役務の行が無い')
ls = b.rfind(b'\n', 0, j) + 1
le = b.find(b'\n', j) + 1
if m == 'mu0':
    print('変えない')
elif m == 'mu1':
    b = b[:ls] + b[le:]
    print('役務の行を外す')
elif m == 'mu2':
    line = b[ls:le].replace(b'GoodTier.Service', b'GoodTier.Producer', 1)
    b = b[:ls] + line + b[le:]
    print('比べを GoodTier.Producer へ')
else:
    sys.exit('知らない突然変異')
open(p, 'wb').write(b)
