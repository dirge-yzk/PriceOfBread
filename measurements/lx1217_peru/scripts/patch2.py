#!/usr/bin/env python3
"""捨てる木の一時の書き換え。使い方：patch2.py <腕: probe|B|Bp|BBp> <SimCore のフォルダ>
probe＝ペルー州の月の行を POB_PERU_PROBE のファイルへ書くだけ（読むだけ・力学は不変）。B・Bp・BBp は probe も入れる。"""
import sys, os
arm, root = sys.argv[1], sys.argv[2]
def sub(fn, old, new):
    p = os.path.join(root, fn); s = open(p, encoding='utf-8').read()
    assert s.count(old) == 1, (fn, old[:70], s.count(old))
    open(p, 'w', encoding='utf-8').write(s.replace(old, new))
ES = 'EconomyStep.cs'
PROBE = r'''
        PeruProbe.Row(region, world, coef, produced, inputNeed, inputTrickle, ration, trickleFill, seatZero);
'''
sub(ES, "        // #6（B-A2）：輸入の消費分は国内生産者でなく商人", PROBE + "        // #6（B-A2）：輸入の消費分は国内生産者でなく商人")
probe_cls = r'''namespace PriceOfBread.SimCore;
internal static class PeruProbe
{
    static readonly object Lk = new();
    static System.IO.StreamWriter? W;
    static readonly string? Path = System.Environment.GetEnvironmentVariable("POB_PERU_PROBE");
    static readonly string RegName = System.Environment.GetEnvironmentVariable("POB_PERU_REGION") ?? "ペルー";
    static string F(double v) => v.ToString("G6", System.Globalization.CultureInfo.InvariantCulture);
    internal static void Row(Region region, World? world, Coefficients coef, double[] produced, double[] inputNeed, double[] inputTrickle, double[] ration, double[] trickleFill, double[] seatZero)
    {
        if (Path is null || world is null || region.Name != RegName) return;
        int fl = Catalog.FarmLaborId, lb = Catalog.LaborId, ag = Catalog.SilverId;
        var sb = new System.Text.StringBuilder();
        string Mk(int g) { var m = region.Markets[g]; return string.Join('\t', F(m.LastDemand), F(produced[g]), F(m.Stock), F(m.Price), F(ration[g]), F(inputNeed[g]), F(inputTrickle[g])); }
        double sz(int cls) { double t = 0; foreach (var p in region.Pops) if ((int)p.ClassId == cls) t += p.Size; return t; }
        int extOn = 0, ext = 0;
        foreach (var p in region.Producers) if (p.IsRgo) { ext++; if (p.Output > 0) extOn++; }
        string silver = "";
        for (int pi = 0; pi < region.Producers.Count; pi++)
        {
            var s = region.Producers[pi];
            if (s.GoodId != ag) continue;
            int oi = s.OwnerPopIndex;
            var o = oi >= 0 && oi < region.Pops.Count ? region.Pops[oi] : null;
            double order = 0; string ins = "";
            double rb = EconomyStep.ReignitionBase(s, pi < seatZero.Length ? seatZero[pi] : -1);
            foreach (var inp in s.Inputs) { order += System.Math.Max(0, coef.ReignitionDemandFrac.Value * rb - s.Output) * inp.QtyPerOutput * region.Markets[inp.GoodId].Price; ins += Catalog.Goods[inp.GoodId].Name + ":" + F(inp.QtyPerOutput) + " "; }
            silver = string.Join('\t', F(s.Output), F(s.DesiredOutput), F(rb), F(s.LastInputFill), F(s.Scale), s.Bankrupt ? "1" : "0", oi.ToString(), o is null ? "" : ((int)o.ClassId).ToString(), F(o?.Size ?? double.NaN), F(o?.RemainingBudget ?? double.NaN), F(o?.Savings.Value ?? double.NaN), F(order), F(trickleFill[pi]), ins.Trim());
            break;
        }
        lock (Lk)
        {
            if (W is null) { W = new System.IO.StreamWriter(Path, false, new System.Text.UTF8Encoding(false)) { AutoFlush = true };
                W.WriteLine("year\ttick\tnation\tflDemand\tflProduced\tflStock\tflPrice\tflRation\tflInputNeed\tflTrickle\tlbDemand\tlbProduced\tlbStock\tlbPrice\tlbRation\tlbInputNeed\tlbTrickle\tagOutput\tagDesired\tagReigBase\tagInputFill\tagScale\tagBankrupt\tagOwnerIdx\tagOwnerClass\tagOwnerSize\tagOwnerRemBudget\tagOwnerSavings\tagReigOrder\tagTrickleFillRate\tagInputs\tpeasantK\tworkerK\tbourgeoisK\tengineerK\textOn\textAll"); }
            W.WriteLine(string.Join('\t', world.Year.ToString(), world.Tick.ToString(), Instruments.NameOf(world), Mk(fl), Mk(lb), silver == "" ? "\t\t\t\t\t\t\t\t\t\t\t\t\t" : silver, F(sz(1)), F(sz(2)), F(sz(3)), F(sz(4)), extOn.ToString(), ext.ToString()));
        }
    }
}
'''
open(os.path.join(root, 'PeruProbe.cs'), 'w', encoding='utf-8').write(probe_cls)
if arm in ('B', 'BBp'):
    sub(ES, "double rationNow = coreDemand > 1e-12 ? coreSold / coreDemand : 0;",
            "double rationNow = coreDemand > 1e-12 ? coreSold / coreDemand : (available > 1e-12 ? 1.0 : 0);")
    sub(ES, "ration[gi] = totalDemand > 1e-12 ? Math.Min(1.0, sold / totalDemand) : 0;",
            "ration[gi] = totalDemand > 1e-12 ? Math.Min(1.0, sold / totalDemand) : (available > 1e-12 ? 1.0 : 0);")
if arm in ('Bp', 'BBp'):
    # B′：植民地の不在地主の産地（Colonial.AbsenteeRgo）の再点火の注文は、地代の受け手（首都の投資家）が払う。
    #   ① 注文の充足は持ち主（大きさ 0 の在地の資本家）の予算を見ずに 1 とする（額は小さい前提＝使い捨て）。
    #   ② 在地の持ち主が払った代金（trickleBill）は、不在地主へ送る地代の正味から差し引く＝赤字なら首都の投資家が在地へ埋める（既存の RemitAbsenteeRent の道・保存）。
    sub(ES, "var trickleFill = scratch.TrickleFill;", "var trickleFill = scratch.TrickleFill; var bpBill = new double[region.Producers.Count];")
    sub(ES, "            double fill = trickleFill[pi] > 0 && oi >= 0 && oi < region.Pops.Count ? trickleOwner[oi] : 0;\n",
            "            double fill = trickleFill[pi] > 0 && oi >= 0 && oi < region.Pops.Count ? trickleOwner[oi] : 0;\n"
            "            if (trickleFill[pi] > 0 && world is not null && Colonial.AbsenteeRgo(region, s) && Colonial.AbsenteeOwner(world, region) is not null) fill = 1.0;   // B′\n")
    sub(ES, "if (trickleBill > 0) region.Pops[s.OwnerPopIndex].PaidPerMonth += new MoneyPerMonth(trickleBill);",
            "if (trickleBill > 0) region.Pops[s.OwnerPopIndex].PaidPerMonth += new MoneyPerMonth(trickleBill); bpBill[pi] = trickleBill;   // B′")
    sub(ES, "absentee[s.OwnerPopIndex] += rent;", "absentee[s.OwnerPopIndex] += rent - bpBill[pi];   // B′")
print('patched', arm)
