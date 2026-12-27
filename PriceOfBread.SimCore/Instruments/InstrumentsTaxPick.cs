namespace PriceOfBread.SimCore;

// 税の選びの表 taxpick_s（読むだけ・AI の全ての国×四半期・決めの度に 1 行）。助走の決めは書かない。額は 1 か月・自国の通貨。
//   spendNetPerMonth・spendGrossPerMonth＝先月の支出（国営の損益と貢納を差し引いた額・入りを引かない総額）。addLinePerMonth・dropLinePerMonth＝足す線・外す線。
//   revenueNowBefore・revenueGoalBefore＝決めの前の〈今〉と〈目標〉の歳入の見込み（…After＝決めの後）。monopolyBefore＝決めの前に選んでいる専売の入りの見込み。
//   goodsAdded・goodsDropped＝足した・外した専売の財（番号を , で並べる）。lawsUp・lawsDown＝目標を 1 段動かした税（軸の名）。goodsOn＝決めの後に専売にしている財の数。
public static partial class Instruments
{
    internal const string TaxPickHeaderText = "quarter\tyear\tnation\tplayerFlag\tmobilizedFlag\ttreasuryStock\tspendNetPerMonth\tspendGrossPerMonth\taddLinePerMonth\tdropLinePerMonth\trevenueNowBefore\trevenueGoalBefore\trevenueNowAfter\trevenueGoalAfter\tmonopolyBefore\tmonopolyAfter\tgoodsAdded\tgoodsDropped\tlawsUp\tlawsDown\tgoodsOn\tincomeTaxTargetShare\tprogressiveTaxTargetShare\tpollTaxTargetShare\tlandTaxTargetShare\ttariffTargetShare\tincomeTaxShare\tprogressiveTaxShare\tpollTaxShare\tlandTaxShare\ttariffShare";

    /// <summary>決めの終わり（<see cref="AiTax.Decide"/>）：動かした候補の番号 <paramref name="changed"/>（0〜3＝税の法・4＝関税・5＝相続税・6 から＝専売の財）を 1 行にして控える。</summary>
    internal static void TaxPick(World w, double net, double gross, double add, double drop, double now0, double plan0, double now, double plan, double mono0, double mono1, List<int> changed, bool up)
    {
        if (w.WarmupFrozen || !Wants("taxpick_s")) return;
        string[] laws = ["IncomeTax", "ProgressiveTax", "PollTax", "LandTax", "Tariff", "Inheritance"];
        string goods = string.Join(',', changed.Where(x => x >= laws.Length).Select(x => PxI(AiTax.Goods[x - laws.Length]))), law = string.Join(',', changed.Where(x => x < laws.Length).Select(x => laws[x]));
        int on = 0; foreach (int g in AiTax.Goods) if (w.StateMonopolyMargins[g] > 1e-9) on++;
        var p = w.Policy;
        S(w).TaxPickRow = string.Join('\t', F(w.Year), NameOf(w), w.SelfPower?.IsPlayer == true ? "1" : "0", w.Mobilized ? "1" : "0", F(w.Treasury.Value), F(net), F(gross), F(add), F(drop), F(now0), F(plan0), F(now), F(plan), F(mono0), F(mono1),
            up ? goods : "", up ? "" : goods, up ? law : "", up ? "" : law, PxI(on), F(p.IncomeTaxTarget), F(p.ProgressiveTaxTarget), F(p.PollTaxTarget), F(p.LandTaxTarget), F(p.TariffTarget), F(w.TaxRate.Value), F(w.ProgressiveTax), F(w.PollTax), F(w.LandTax), F(w.Tariff));
    }

    static void TaxPickFold(Sink sk, ulong seed, World w, WState st, int q)
    {
        if (st.TaxPickRow is not { } row) return;
        st.TaxPickRow = null;
        if (sk.TaxPick is null) { sk.TaxPick = Open("taxpick", seed); sk.TaxPick.WriteLine(TaxPickHeaderText); }
        sk.TaxPick.WriteLine(PxI(q) + "\t" + row);
    }
}
