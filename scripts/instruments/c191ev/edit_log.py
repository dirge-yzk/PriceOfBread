# (1635) c191ev: 書き手の行を 1 行ずつ置き換える（行の数と各行の改行の字を保つ・バイトで読み書き）
import sys, json
root = sys.argv[1]
g = {}; exec(open(sys.argv[2], encoding='utf-8').read(), g); spec = g['SPEC']
bad = 0
for fn, edits in spec.items():
    p = root + '/' + fn
    data = open(p, 'rb').read()
    lines = data.split(b'\n')
    n0 = len(lines)
    for ln, old, new in edits:
        s = lines[ln - 1]
        cr = s.endswith(b'\r')
        body = s[:-1] if cr else s
        o = old.encode('utf-8'); nw = new.encode('utf-8')
        if body.count(o) != 1:
            print(f'NG {fn}:{ln} old found {body.count(o)}'); bad += 1; continue
        if b'\n' in nw: print('NG newline'); bad += 1; continue
        body = body.replace(o, nw)
        lines[ln - 1] = body + (b'\r' if cr else b'')
    assert len(lines) == n0
    open(p, 'wb').write(b'\n'.join(lines))
print('bad', bad)
sys.exit(1 if bad else 0)
