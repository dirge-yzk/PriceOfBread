# (1951) c277eq 工場の器の旗 4 本の焼き込み：SimCore の読み手の置き換え（バイトで読み書き・各 1 回だけ一致）
import sys, re
R = "PriceOfBread.SimCore/"
E = [
 (R+"FactoryEquipment.cs", "c.RecipeEquipment > 0 && !warmFrozen", "!warmFrozen", 1),
 (R+"FactoryEquipment.cs", "c.FactorySlots > 0 && c.RecipeEquipment > 0 && placed;", "placed;", 1),
 (R+"FactoryEquipment.cs", "if (!(c.FactorySlots > 0) || !(c.RecipeEquipment > 0)) return false;", "// (1951) 旗 FactorySlots・RecipeEquipment は焼き込んだ（旗 0 の門を消した）", 1),
 (R+"FactoryEquipment.cs", "placed && c.FactorySlots > 0 && c.RecipeEquipment > 0 && Eligible(p);", "placed && Eligible(p);", 1),
 (R+"FactoryEquipment.cs", "c.BuildSeesVacancy > 0 && SlotsActive(c, r);", "SlotsActive(c, r);", 1),
 (R+"EconomyStep.cs", "if (eqOn && coef.FactorySlots > 0) FactoryEquipment.PlaceSlots", "if (eqOn) FactoryEquipment.PlaceSlots", 1),
 (R+"EconomyStep.cs", "if (coef.SlotWear > 0 && FactoryEquipment.SlotsActive(coef, region)) FactoryEquipment.WearSlots", "if (FactoryEquipment.SlotsActive(coef, region)) FactoryEquipment.WearSlots", 1),
 (R+"EconomyStep.cs", "if (!(coef.FactorySlots > 0 && coef.RecipeEquipment > 0 && FactoryEquipment.Eligible(s)))", "if (!FactoryEquipment.Eligible(s))", 1),
 (R+"World.cs", "if (Coef.RecipeEquipment > 0 && FactoryEquipment.Eligible(p))", "if (FactoryEquipment.Eligible(p))", 1),
 (R+"World.cs", "if (!(Coef.SlotWear > 0) || !FactoryEquipment.SeatUnits(", "if (!FactoryEquipment.SeatUnits(", 1),
 (R+"SelfPlay.cs", "bool perGood = w.Coef.SlotWear > 0;", "// (1951) 旗 SlotWear は焼き込んだ（待ちのある州でも待ちのある財だけを外す）", 1),
 (R+"SelfPlay.cs", "if (!perGood) continue;", "// (1951) 待ちのある州を丸ごと外す旧の道は消した", 1),
 (R+"MultiNationSim.cs", "foreach (var n in Nations) if (n.World.Coef.FactorySlots > 0) foreach (var r in n.World.Regions)", "foreach (var n in Nations) foreach (var r in n.World.Regions)", 1),
 (R+"Instruments/InstrumentsFslot.cs", "if (r.SlotsPlaced && w.Coef.FactorySlots > 0 && w.Coef.RecipeEquipment > 0)", "if (r.SlotsPlaced)", 1),
 (R+"Instruments/InstrumentsRecipeout.cs", "if (!(c.FactorySlots > 0) || !(c.RecipeEquipment > 0) || !r.SlotsPlaced || w.WarmupFrozen)", "if (!r.SlotsPlaced || w.WarmupFrozen)", 2),
 (R+"Instruments/InstrumentsSinkgood.cs", "bool eqOn = c is not null && c.RecipeEquipment > 0;", "bool eqOn = c is not null;", 1),
]
# 欄の行：行ごと置き換える（行の数を保つ）
FIELDS = [
 (R+"Coefficients.p04_trade.cs", "    public double FactorySlots = 1;", "    // (1951) c277eq 旗 FactorySlots は焼き込んだ（既定 1 の道だけを残した・旧の旗 0 の道と欄を消した）。"),
 (R+"Coefficients.p04_trade.cs", "    public double SlotWear = 1;", "    // (1951) c277eq 旗 SlotWear は焼き込んだ（席は月 IndDepreciation で傷む・国営の席も・棟は四捨五入）。"),
 (R+"Coefficients.p04_trade.cs", "    public double BuildSeesVacancy = 1;", "    // (1951) c277eq 旗 BuildSeesVacancy は焼き込んだ（建設は工場の空きを見る）。"),
 (R+"Coefficients.p06_rank_discovery.cs", "    public double RecipeEquipment = 1;", "    // (1951) c277eq 旗 RecipeEquipment は焼き込んだ（レシピごとの設備の道だけ）。"),
]
def rw(p, f):
    b = open(p, 'rb').read(); n = f(b)
    open(p, 'wb').write(n)
for p, o, n, c in E:
    b = open(p, 'rb').read(); ob = o.encode(); k = b.count(ob)
    if k != c: print("NG", p, o[:50], k); sys.exit(1)
    open(p, 'wb').write(b.replace(ob, n.encode()))
for p, pre, cm in FIELDS:
    b = open(p, 'rb').read()
    lines = b.split(b'\n'); hit = [i for i, l in enumerate(lines) if l.decode().startswith(pre)]
    if len(hit) != 1: print("NG field", p, pre, len(hit)); sys.exit(1)
    i = hit[0]; cr = b'\r' if lines[i].endswith(b'\r') else b''
    lines[i] = cm.encode() + cr
    open(p, 'wb').write(b'\n'.join(lines))
# UnitSeats の 3 行
p = R+"FactoryEquipment.cs"; b = open(p, 'rb').read(); ls = b.split(b'\n')
i = [k for k, l in enumerate(ls) if l.decode().startswith("        double u = c.SlotWear > 0")]
assert len(i) == 1; i = i[0]
l1 = ls[i+1].decode().rstrip('\r'); l2 = ls[i+2].decode().rstrip('\r'); cr = b'\r' if ls[i].endswith(b'\r') else b''
assert l1.lstrip().startswith("? SeatsOfBundles(") and l2.lstrip().startswith(": Catalog.FactorySpec")
code, cmt = l1.split(")   // ", 1)
ls[i] = ("        double u = " + code.strip()[2:] + ");   // " + cmt).encode() + cr
ls[i+1] = "            // (1951) 旗 SlotWear は焼き込んだ（旧の式〈費用÷(B×束の参照×(1＋工賃の率))〉は消した）".encode() + cr
ls[i+2] = ("        // (1951) 旗 SlotWear は焼き込んだ").encode() + cr
open(p, 'wb').write(b'\n'.join(ls))
print("OK")
# 追加（ビルドの赤で見つけた World.cs の ceil の道＝旗 SlotWear 1 では常に偽）
p = R+"World.cs"; b = open(p, 'rb').read()
for o, n, c in [(b"FactoryEquipment.UnitSeats(p, c, placed), FactoryEquipment.SeatUnits(p, c, placed) && !(c.SlotWear > 0));", b"FactoryEquipment.UnitSeats(p, c, placed));", 2),
                (b"private static int UnitCount(double x, double unit, bool ceil)", b"private static int UnitCount(double x, double unit)", 1),
                (b"? (ceil ? (int)Math.Ceiling(x / unit - 1e-9) : (int)Math.Round(x / unit, MidpointRounding.AwayFromZero))", "? (int)Math.Round(x / unit, MidpointRounding.AwayFromZero)   // (1951) 旗 SlotWear 焼き込み：席の道の棟は四捨五入（切り上げの道は消した）".encode(), 1)]:
    assert b.count(o) == c, o; b = b.replace(o, n)
open(p, 'wb').write(b)
