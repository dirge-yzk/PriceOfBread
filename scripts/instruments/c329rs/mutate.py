# (2159) c329rs 突然変異を使い捨ての木に当てる（事前登録 m2159 4 節・c324rs/mutate.py の写しに μ8 を足した）。使い方: python -I -X utf8 mutate.py <木> <μ0|μ1|μ2|μ3|μ5|μ6|μ7|μ8> <旧の Catalog.cs の写し>
import os, re, sys, subprocess
tree, mu = sys.argv[1], sys.argv[2]
sc = os.path.join(tree, 'PriceOfBread.SimCore')
def rd(p): return open(p, 'rb').read().decode('utf-8')
def wr(p, s): open(p, 'wb').write(s.encode('utf-8'))
def sub(p, a, c, n=1):
    s = rd(p); assert s.count(a) == n, (p, a[:60], s.count(a)); wr(p, s.replace(a, c, 1) if n == 1 else s.replace(a, c))
def gj(name, gid, old, new):
    p = os.path.join(sc, 'goods.json'); s = rd(p)
    st = s.index(f'"name": "{name}"'); en = s.index('"baseRecipeName"', st); blk = s[st:en]
    pat = re.compile(r'("goodId": %d,\s*"qtyPerOutput": )%s' % (gid, re.escape(old)))
    assert len(pat.findall(blk)) == 1, (name, gid, old)
    wr(p, s[:st] + pat.sub(lambda m: m.group(1) + new, blk) + s[en:])
cat = os.path.join(sc, 'Catalog.cs'); sim = os.path.join(sc, 'Simulation.cs')
if mu == 'μ0':
    subprocess.check_call([sys.executable, '-I', '-X', 'utf8', os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'c324rs', 'apply.py'), tree, '--revert'])
    sub(os.path.join(sc, 'Coefficients.p04_trade.cs'), 'public double SteamTurbineCoalInput = 0.25;', 'public double SteamTurbineCoalInput = 0.28;')
    sub(os.path.join(sc, 'Coefficients.p08_audit_soldiers.cs'), 'public double CompostLivestockInput = 1.25;', 'public double CompostLivestockInput = 1.0;')
elif mu == 'μ1':   # 鉄の石炭 0.75→0.824（両方の表）
    gj('鉄', 1, '0.75', '0.824'); sub(cat, 'I(IronOreId,1.0), I(CoalId,0.75)', 'I(IronOreId,1.0), I(CoalId,0.824)')
elif mu == 'μ2':   # ガラスの珪砂 0.75→0.125（名指しに無い）
    gj('ガラス', 8, '0.75', '0.125'); sub(cat, 'I(SilicaSandId,0.75)', 'I(SilicaSandId,0.125)')
elif mu == 'μ3':   # goods.json は新・Catalog.cs だけ旧
    wr(cat, open(sys.argv[3], 'rb').read().decode('utf-8'))
elif mu == 'μ5':   # 簡易世界の写しの水力発電の機械だけ 0.302 へ（最初の出現＝簡易世界 :429）
    s = rd(sim); a = 'new Input(Catalog.MachineryId, 0.375)'; i = s.index(a); assert i < s.index('void AddAlternateRecipes(')
    wr(sim, s[:i] + 'new Input(Catalog.MachineryId, 0.302)' + s[i + len(a):])
elif mu == 'μ6':   # 済んだ財の名簿から ガス を抜く（Done の表だけ）
    p = os.path.join(tree, 'PriceOfBread.Tests', 'RecipeStepGridTests.cs'); s = rd(p)
    st = s.index('internal static readonly string[] Done'); en = s.index('];', st)
    blk = s[st:en]; assert blk.count('"ガス", ') == 1; wr(p, s[:st] + blk.replace('"ガス", ', '') + s[en:])
elif mu == 'μ7':   # ソルベー法の石灰石 0.25→0.5
    sub(sim, 'AddSodaAsh("ソルベー法", (Catalog.SaltId, 0.5), (Catalog.LimestoneId, 0.25)', 'AddSodaAsh("ソルベー法", (Catalog.SaltId, 0.5), (Catalog.LimestoneId, 0.5)')
elif mu == 'μ8':   # (2159) 期待の側を壊す：O1 の期待の順の表 Strict のソーダ灰の組〈ソルベー法・電解〉を入れ替える
    sub(os.path.join(tree, 'PriceOfBread.Tests', 'RecipeOrderLine1Tests.cs'), '("ソーダ灰", ["ソルベー法", "電解",', '("ソーダ灰", ["電解", "ソルベー法",')
elif mu != 'base':
    raise SystemExit('知らない突然変異 ' + mu)
print('当てた', mu)
