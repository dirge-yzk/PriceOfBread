# (2173) c333r3 突然変異を使い捨ての木に当てる（事前登録 m2173 4 節・c330r2/mutate.py の形）。使い方: python -I -X utf8 mutate.py <木> <base|μ0|μ1|μ2|μ3|μ4|μ5|μ6> <旧の Catalog.cs の写し>
import os, re, sys, subprocess
tree, mu = sys.argv[1], sys.argv[2]
sc = os.path.join(tree, 'PriceOfBread.SimCore'); T = os.path.join(tree, 'PriceOfBread.Tests')
def rd(p): return open(p, 'rb').read().decode('utf-8')
def wr(p, s): open(p, 'wb').write(s.encode('utf-8'))
def sub(p, a, c, n=1):
    s = rd(p); assert s.count(a) == n, (p, a[:60], s.count(a)); wr(p, s.replace(a, c))
def gj(name, gid, old, new):
    p = os.path.join(sc, 'goods.json'); s = rd(p)
    st = s.index(f'"name": "{name}"'); en = s.index('"baseRecipeName"', st); blk = s[st:en]
    pat = re.compile(r'("goodId": %d,\s*"qtyPerOutput": )%s\b' % (gid, re.escape(old)))
    assert len(pat.findall(blk)) == 1, (name, gid, old)
    wr(p, s[:st] + pat.sub(lambda m: m.group(1) + new, blk) + s[en:])
def gid(name):
    import json
    return next(g['id'] for g in json.load(open(os.path.join(sc, 'goods.json'), encoding='utf-8-sig')) if g['name'] == name)
cat = os.path.join(sc, 'Catalog.cs'); sim = os.path.join(sc, 'Simulation.cs')
if mu == 'μ0':   # データを全て今の木（116fee857）に戻す（新しい試験と書き換えた試験は残す）
    subprocess.check_call([sys.executable, '-I', '-X', 'utf8', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'apply.py'), tree, '--revert'])
elif mu == 'μ1':   # 電化製品の機械 0.25→0.363（両方の表）
    gj('電化製品', gid('機械'), '0.25', '0.363'); sub(cat, 'I(ElectricityId,0.5), I(MachineryId,0.25), I(CopperId,0.25)', 'I(ElectricityId,0.5), I(MachineryId,0.363), I(CopperId,0.25)')
elif mu == 'μ2':   # goods.json は新・Catalog.cs だけ旧
    wr(cat, open(sys.argv[3], 'rb').read().decode('utf-8'))
elif mu == 'μ3':   # 鋳鉄砲の製材 0.25→0.3（Simulation.cs だけ）
    sub(sim, 'new Input(Catalog.IronId, 1.25), new Input(Catalog.LumberId, 0.25)', 'new Input(Catalog.IronId, 1.25), new Input(Catalog.LumberId, 0.3)')
elif mu == 'μ4':   # 名指しの表に無い 0.125（ガラスの珪砂 0.75→0.125・両方の表）
    gj('ガラス', gid('珪砂'), '0.75', '0.125'); sub(cat, 'I(SilicaSandId,0.75)', 'I(SilicaSandId,0.125)')
elif mu == 'μ5':   # WeaponStrengthArtillery 4→1
    import glob
    hit = [f for f in glob.glob(os.path.join(sc, 'Coefficients*.cs')) if 'public double WeaponStrengthArtillery = 4.0;' in rd(f)]; assert len(hit) == 1, hit
    sub(hit[0], 'public double WeaponStrengthArtillery = 4.0;', 'public double WeaponStrengthArtillery = 1.0;')
elif mu == 'μ6':   # 期待の側を壊す：O4 の小銃の組を入れ替える
    sub(os.path.join(T, 'RecipeOrderLine3Tests.cs'), '(Catalog.RifleId, ["", "マスケット"])', '(Catalog.RifleId, ["マスケット", ""])')
elif mu != 'base':
    sys.exit('未知の突然変異 ' + mu)
print('当てた', mu)
