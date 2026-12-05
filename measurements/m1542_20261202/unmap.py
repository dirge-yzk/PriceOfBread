import sys, csv, importlib.util
repo, icp, c0, c1 = sys.argv[1:5]; files = sys.argv[5:]
spec = importlib.util.spec_from_file_location('ic', icp); ic = importlib.util.module_from_spec(spec); spec.loader.exec_module(ic)
ic.CEARN.update(root=repo, base=c0, tree=None, arm_commit=c1, maps={}, paths=None, known={})
csv.field_size_limit(1 << 30)
for f in files:
    routes = {}
    with open(f, encoding='utf-8', newline='') as fa:
        r = csv.reader(fa, delimiter='\t'); h = next(r)
        rc = [i for i, c in enumerate(h) if c in ic.CEARN_ROUTE_COLS + ic.CPOP_ROUTE_COLS]
        for x in r:
            for i in rc:
                if i < len(x): routes[x[i]] = routes.get(x[i], 0) + 1
    moved = bad = 0
    for s, n in sorted(routes.items()):
        t = ic._cearn_remap(s)
        if t.endswith('?'):
            bad += 1; print('写せない', s, n, 'sameline=', ic._cearn_sameline(s))
        elif t != s: moved += 1
    print(f, '経路', len(routes), '動いた', moved, '写せない', bad)
