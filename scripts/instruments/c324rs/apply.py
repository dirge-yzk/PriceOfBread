# (2144) c324rs 事前登録の値の表（l1_paper.py の PATCH）を木のソースへ当てる道具（バイトで読み書き＝CR と BOM を保つ）。
# 使い方: python -I -X utf8 apply.py <木> [--revert]   --revert＝新→旧（突然変異 μ0 の木を作る）
import os, re, sys, importlib.util
HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location('l1', os.path.join(HERE, 'l1_paper.py'))
l1 = importlib.util.module_from_spec(spec); spec.loader.exec_module(l1)

def rd(p): return open(p, 'rb').read().decode('utf-8')
def wr(p, s): open(p, 'wb').write(s.encode('utf-8'))
def fmt(x):
    s = repr(float(x))
    return s

def main(tree, revert):
    sc = os.path.join(tree, 'PriceOfBread.SimCore')
    goods, alts, coef, cat = l1.load_tree(tree)
    names = {g['id']: g['name'] for g in goods}; ids = {v: k for k, v in names.items()}
    const = {int(m[1]): m[0] for m in re.findall(r'public const int (\w+)Id = (\d+);', cat)}
    rows = [(g, r, i, (n if revert else o), (o if revert else n)) for g, r, i, o, n in l1.PATCH if n is not None]
    # goods.json：財の塊の中で goodId の次の qtyPerOutput を書き換える
    gp = os.path.join(sc, 'goods.json'); s = rd(gp)
    for g, r, i, a, b in rows:
        if r: continue
        st = s.index(f'"name": "{g}"'); en = s.index('"baseRecipeName"', st)
        blk = s[st:en]
        pat = re.compile(r'("goodId": %d,\s*"qtyPerOutput": )([0-9.]+)' % ids[i])
        m = pat.search(blk); assert m and abs(float(m.group(2)) - a) < 1e-12, (g, i, m and m.group(2), a)
        lit = ('%g' % b) if b != int(b) else str(int(b))
        blk = blk[:m.start(2)] + lit + blk[m.end(2):]
        s = s[:st] + blk + s[en:]
    wr(gp, s)
    # Catalog.cs：その財の行の I(<名>Id,<値>)
    cp = os.path.join(sc, 'Catalog.cs'); s = rd(cp); lines = s.split('\n')
    for g, r, i, a, b in rows:
        if r: continue
        k = [n for n, l in enumerate(lines) if re.search(r'new\(%sId, "%s",' % (const[ids[g]], g), l)]; assert len(k) == 1, (g, k)
        l = lines[k[0]]; pat = re.compile(r'I\(%sId,([0-9.]+)\)' % const[ids[i]]); m = pat.search(l)
        assert m and abs(float(m.group(1)) - a) < 1e-12, (g, i, m and m.group(1), a)
        lit = repr(float(b)); lines[k[0]] = l[:m.start(1)] + lit + l[m.end(1):]
    wr(cp, '\n'.join(lines))
    # Simulation.cs：作り方の名の行から 3 行の内の最初の Catalog.<投入>Id, <値>
    sp = os.path.join(sc, 'Simulation.cs'); lines = rd(sp).split('\n')
    for g, r, i, a, b in rows:
        if not r or (g, r, i) in (('電力', '蒸気タービン', '石炭'), ('肥料', '堆肥', '畜産')): continue
        hits = [n for n, l in enumerate(lines) if f'"{r}"' in l and ('RecipeName' in l or 'AddBuilding(' in l or 'AddSodaAsh(' in l)]
        done = 0
        for h in hits:
            for n in range(h, min(h + 4, len(lines))):
                pat = re.compile(r'Catalog\.%sId, ?([0-9.]+)\)' % const[ids[i]]); m = pat.search(lines[n])
                if m and abs(float(m.group(1)) - a) < 1e-12:
                    lines[n] = lines[n][:m.start(1)] + repr(float(b)) + lines[n][m.end(1):]; done += 1; break
        want = 2 if r in ('石油火力', '水力発電') else 1
        assert done == want, (g, r, i, done, want)
    wr(sp, '\n'.join(lines))

if __name__ == '__main__':
    main(sys.argv[1], '--revert' in sys.argv)
