# (2161) c330r2 突然変異を使い捨ての木に当てる（事前登録 m2161 4 節・c329rs/mutate.py の形）。使い方: python -I -X utf8 mutate.py <木> <base|μ0|μ1|μ2|μ3|μ4|μ5|μ6|μ7> <旧の Catalog.cs の写し>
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
if mu == 'μ0':   # データを全て今の木（a6c524c5d）に戻す（新しい試験と書き換えた試験は残す）
    subprocess.check_call([sys.executable, '-I', '-X', 'utf8', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'apply.py'), tree, '--revert'])
elif mu == 'μ1':   # 加工肉〈既定〉の肉 0.5→0.6（両方の表）
    gj('加工肉', gid('肉'), '0.5', '0.6'); sub(cat, 'I(MeatId,0.5), I(FlourId,0.25)', 'I(MeatId,0.6), I(FlourId,0.25)')
elif mu == 'μ2':   # ChilledMeatColdInput 0.25→0.15
    sub(os.path.join(sc, 'Coefficients.p07_wiring_prewarm.cs'), 'public double ChilledMeatColdInput = 0.25;', 'public double ChilledMeatColdInput = 0.15;')
elif mu == 'μ3':   # 簡易世界の魚の缶詰の写し（AddAlternateRecipes の前の最初の出現）の錫鉱だけ 0.05 へ
    s = rd(sim); i0 = s.index('RecipeName = "魚の缶詰"'); assert i0 < s.index('void AddAlternateRecipes(')
    a = 'new Input(Catalog.TinOreId, 0.25)'; i = s.index(a, i0); assert i < s.index('producers.Add(', i0 + 10)
    wr(sim, s[:i] + 'new Input(Catalog.TinOreId, 0.05)' + s[i + len(a):])
elif mu == 'μ4':   # goods.json は新・Catalog.cs だけ旧
    wr(cat, open(sys.argv[3], 'rb').read().decode('utf-8'))
elif mu == 'μ5':   # 済んだ財の名簿から 新聞 を抜く（Done の表だけ）
    p = os.path.join(T, 'RecipeStepGridTests.cs'); s = rd(p)
    st = s.index('internal static readonly string[] Done'); en = s.index('];', st)
    blk = s[st:en]; assert blk.count('"新聞", ') == 1; wr(p, s[:st] + blk.replace('"新聞", ', '') + s[en:])
elif mu == 'μ6':   # 米の蒸留の米 0.75→0.5
    s = rd(sim); i0 = s.index('RecipeName = "米の蒸留"'); a = 'new Input(Catalog.RiceId, 0.75)'; i = s.index(a, i0); assert i - i0 < 800
    wr(sim, s[:i] + 'new Input(Catalog.RiceId, 0.5)' + s[i + len(a):])
elif mu == 'μ7':   # 期待の側を壊す：O3 の期待の順の表の酒の組〈ジャガイモ蒸留酒・米の蒸留〉を入れ替える
    sub(os.path.join(T, 'RecipeOrderLine2Tests.cs'), '("酒", ["", "ジャガイモ蒸留酒", "米の蒸留"]),', '("酒", ["", "米の蒸留", "ジャガイモ蒸留酒"]),')
elif mu != 'base':
    raise SystemExit('知らない突然変異 ' + mu)
print('当てた', mu)
