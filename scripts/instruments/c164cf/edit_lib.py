import sys
def rep(path, pairs):
    b = open(path, 'rb').read()
    for old, new in pairs:
        o = old.encode('utf-8'); n = new.encode('utf-8')
        c = b.count(o)
        if c != 1:
            print('NG', path, c, old[:70]); sys.exit(1)
        b = b.replace(o, n)
    open(path, 'wb').write(b)
    print('ok', path, len(pairs))
