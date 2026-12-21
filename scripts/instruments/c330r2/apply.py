# (2161) c330r2 事前登録の値の表（l2_paper.py の PATCH）を木のソースへ当てる道具（c324rs/apply.py の写しを線 2 へ・バイトで読み書き＝CR と BOM を保つ）。
# 使い方: python -I -X utf8 apply.py <木> [--revert]   --revert＝新→旧（突然変異 μ0 の木を作る）
import os, re, sys, importlib.util
HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location('l2', os.path.join(HERE, 'l2_paper.py'))
l2 = importlib.util.module_from_spec(spec); spec.loader.exec_module(l2)
l1 = l2.l1

def rd(p): return open(p, 'rb').read().decode('utf-8')
def wr(p, s): open(p, 'wb').write(s.encode('utf-8'))

COEF = {('加工肉', '冷蔵の加工肉', '冷蔵庫'): ('Coefficients.p07_wiring_prewarm.cs', 'ChilledMeatColdInput')}
TWICE = {'魚の缶詰'}   # 簡易世界の写し（AddAlternateRecipes の前）と国の世界の行

def main(tree, revert):
    sc = os.path.join(tree, 'PriceOfBread.SimCore')
    goods, alts, coef, cat = l1.load_tree(tree)
    names = {g['id']: g['name'] for g in goods}; ids = {v: k for k, v in names.items()}
    const = {int(m[1]): m[0] for m in re.findall(r'public const int (\w+)Id = (\d+);', cat)}
    rows = [(g, r, i, (n if revert else o), (o if revert else n)) for g, r, i, o, n in l2.PATCH]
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
    cp = os.path.join(sc, 'Catalog.cs'); lines = rd(cp).split('\n')
    for g, r, i, a, b in rows:
        if r: continue
        k = [n for n, l in enumerate(lines) if re.search(r'new\(%sId, "%s",' % (const[ids[g]], g), l)]; assert len(k) == 1, (g, k)
        l = lines[k[0]]; pat = re.compile(r'I\(%sId,([0-9.]+)\)' % const[ids[i]]); m = pat.search(l)
        assert m and abs(float(m.group(1)) - a) < 1e-12, (g, i, m and m.group(1), a)
        lines[k[0]] = l[:m.start(1)] + repr(float(b)) + l[m.end(1):]
    wr(cp, '\n'.join(lines))
    sp = os.path.join(sc, 'Simulation.cs'); lines = rd(sp).split('\n')
    for g, r, i, a, b in rows:
        if not r: continue
        if (g, r, i) in COEF:
            f, nm = COEF[(g, r, i)]; p = os.path.join(sc, f); t = rd(p)
            old = f'public double {nm} = {a!r};'; assert t.count(old) == 1, (f, old)
            wr(p, t.replace(old, f'public double {nm} = {b!r};')); continue
        hits = [n for n, l in enumerate(lines) if f'RecipeName = "{r}"' in l]
        done = 0
        for h in hits:
            for n in range(h, min(h + 4, len(lines))):
                m = re.search(r'Catalog\.%sId, ?([0-9.]+)\)' % const[ids[i]], lines[n])
                if m and abs(float(m.group(1)) - a) < 1e-12:
                    lines[n] = lines[n][:m.start(1)] + repr(float(b)) + lines[n][m.end(1):]; done += 1; break
        want = 2 if r in TWICE else 1
        assert done == want, (g, r, i, done, want)
    wr(sp, '\n'.join(lines))

if __name__ == '__main__':
    main(sys.argv[1], '--revert' in sys.argv)
