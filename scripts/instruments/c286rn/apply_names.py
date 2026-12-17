# Catalog.cs の BuiltinGoods の行へ BaseRecipeName 名前つき引数を足し、goods.json に baseRecipeName を足す（バイトで読み書き）
import re, sys
names = {}
for ln in open('scripts/instruments/c286rn/names.tsv', 'rb').read().decode('utf-8').splitlines():
    if ln.strip():
        a, b = ln.split('\t'); names[a] = b
p = 'PriceOfBread.SimCore/Catalog.cs'
src = open(p, 'rb').read().decode('utf-8')
out = []; done = set(); inb = False
for line in src.split('\n'):
    if 'BuiltinGoods =' in line: inb = True
    elif inb and line.startswith('    ];'): inb = False
    m = re.match(r'(\s*new\(\w+Id, ")([^"]+)(".*)$', line) if inb else None
    if m and m.group(2) in names:
        nm = m.group(2)
        code, sep, cmt = line.partition('//')
        code = code.rstrip()
        assert code.endswith('),'), line
        code = code[:-2] + ', BaseRecipeName: "%s"),' % names[nm]
        line = code + ((('   //' + cmt) if sep else ''))
        done.add(nm)
    out.append(line)
assert done == set(names), set(names) - done
open(p, 'wb').write('\n'.join(out).encode('utf-8'))
# goods.json
jp = 'PriceOfBread.SimCore/goods.json'
raw = open(jp, 'rb').read()
txt = raw.decode('utf-8-sig')
res = []; cur = None; cnt = 0
lines = txt.split('\r\n')
for ln in lines:
    m = re.match(r'    "name": "(.*)",$', ln)
    if m: cur = m.group(1)
    if re.match(r'    "depositYears": ', ln):
        val = names.get(cur, '') if True else ''
        res.append(ln + ',')
        res.append('    "baseRecipeName": "%s"' % val)
        if cur in names: cnt += 1
        continue
    res.append(ln)
assert cnt == len(names), cnt
open(jp, 'wb').write(b'\xef\xbb\xbf' + '\r\n'.join(res).encode('utf-8'))
print('ok', len(done), cnt)
