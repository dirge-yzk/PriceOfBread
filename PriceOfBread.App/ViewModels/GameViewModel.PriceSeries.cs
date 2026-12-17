// GameViewModel.PriceSeries.cs ＝ 財ごとの価格と、レシピごとの生産コストの推移（作者の指示 2026-12-05「財価格の遷移さえわかればよい」・「履歴はプレイヤー国家のみ記録」・12-15「レシピの価格グラフ」）。
// 四半期に 1 点、販売価格と世界価格と、自国のレシピごとの生産コストを、名前つきの系列の倉（_series）へ足す。本体には何も足さない（読むだけ）。
// 販売価格とレシピの生産コストは「採算」と同じ側で読む＝作り手の居る州の能力で重みを付けた市場価格と mc（ProductionDiag.ExplainRecipeCosts）を為替で £ に直した値。
//   作り手が居ない財の販売価格は首都の市場価格（為替で £）。⚠旧の「国内価格」（常に首都の価格）は、稼働率の採算と別の場所を読んで食い違ったので外した（作者 12-15「読み違いも修正」）。
// 観戦で国を替えると画面ごと作り直す＝その国の記録は 0 から始まる（main と合意 2026-12-05）。
using System;
using System.Collections.Generic;
using PriceOfBread.SimCore;

namespace PriceOfBread.App.ViewModels;

public partial class GameViewModel
{
    /// <summary>系列の名前（セーブの鍵＝改名しない）。財の番号で持つ。レシピはレシピの鍵（<see cref="ProductionDiag.RecipeCost.Key"/>）も付ける。</summary>
    internal static string SalePriceKey(int good) => $"price.sale.{good}";
    internal static string WorldPriceKey(int good) => $"price.world.{good}";
    internal static string RecipeCostKey(int good, string recipe) => $"cost.recipe.{good}.{recipe}";

    /// <summary>推移に 1 点足す（見えていない間も途切れさせない）。完了した四半期の数に点が足りない間だけ足す＝同じ四半期に何度呼んでも 1 点・ロード後も二重にならない。
    /// この系列を持たないセーブを読んだ直後や、途中で現れたレシピは、過ぎた四半期を数でない値で埋める（線は非有限の点を飛ばす＝今の値で平らな偽の線を作らない）。役務は価格の線を持たない。</summary>
    private void SamplePriceSeries()
    {
        // 点の数＝始めた月の 1 点＋過ぎた四半期の数（始めた直後から線が見える・2026-12-16 作者「選択財の価格グラフが見えていない」＝旧は最初の四半期が終わるまで 0 点だった）
        int quarters = (int)_simDays / Calendar.DaysPerQuarter + 1;
        double ex = _player.ExchangeRate;
        var wp = _sim.Market.Price;
        for (int g = 0; g < Catalog.Goods.Length; g++)
        {
            if (Catalog.Goods[g].Tier == GoodTier.Service) continue;
            var sale = _series.Of(SalePriceKey(g));
            if (!(sale.Count < quarters)) continue;
            var rc = ProductionDiag.ExplainRecipeCosts(_player, g);
            double s = SalePriceNow(g, rc);
            double w = g < wp.Count ? wp[g] : double.NaN;
            Push(sale, s > 1e-9 ? s : double.NaN, quarters);
            Push(_series.Of(WorldPriceKey(g)), w > 1e-9 ? w : double.NaN, quarters);
            foreach (var r in rc)
            {
                double c = r.Mc * ex;
                Push(_series.Of(RecipeCostKey(g, r.Key)), c > 1e-9 ? c : double.NaN, quarters);
            }
        }

        static void Push(List<double> l, double v, int quarters)
        {
            if (!(l.Count < quarters)) return;
            while (l.Count < quarters - 1) l.Add(double.NaN);
            l.Add(v);
        }
    }

    /// <summary>札の品名の右下の販売価格（£・作者 2026-12-17）＝財詳細の販売価格の推移の最後の有限な点（記録は四半期＝札の組み直しと同じ刻み）。記録が無い財は空。</summary>
    internal string SalePriceLast(int good)
    {
        if (good < 0 || good >= Catalog.Goods.Length || !_series.Contains(SalePriceKey(good))) return "";
        var l = _series.Of(SalePriceKey(good));
        for (int i = l.Count - 1; i >= 0; i--) if (double.IsFinite(l[i])) return Fmt.Of(PriceOfBread.SimCore.Display.Unit.PricePerUnit, l[i]);
        return "";
    }

    /// <summary>今の販売価格（£）＝作り手の居る州の能力で重みを付けた市場価格（能力が 0 なら素の平均）×為替。作り手が居なければ首都の市場価格×為替。</summary>
    private double SalePriceNow(int good, ProductionDiag.RecipeCost[] rc)
    {
        double ex = _player.ExchangeRate;
        double cap = 0, cp = 0, sum = 0;
        foreach (var r in rc) { cap += r.Capacity; cp += r.Capacity * r.Price; sum += r.Price; }
        if (rc.Length > 0) return (cap > 1e-9 ? cp / cap : sum / rc.Length) * ex;
        var cm = _player.Region.Markets;
        return good < cm.Length ? cm[good].Price * ex : double.NaN;
    }

    /// <summary>財の販売価格と世界価格の推移の写し（描画の線へ渡す＝参照を変えて描き直させる）。記録が無ければ空。</summary>
    internal (IReadOnlyList<double> Sale, IReadOnlyList<double> World) PriceHistoryOf(int good)
    {
        if (good < 0 || good >= Catalog.Goods.Length || !_series.Contains(SalePriceKey(good))) return (Array.Empty<double>(), Array.Empty<double>());
        return (_series.Of(SalePriceKey(good)).ToArray(), _series.Of(WorldPriceKey(good)).ToArray());
    }

    /// <summary>レシピ 1 本の生産コストの推移の写し。記録が無ければ空。作り手が居なくなって記録が止まったレシピは、販売価格の長さまで数でない値で埋める（横の目盛りを販売価格の線と揃える）。</summary>
    internal IReadOnlyList<double> RecipeCostHistoryOf(int good, string recipeKey)
    {
        string k = RecipeCostKey(good, recipeKey);
        if (!_series.Contains(k)) return Array.Empty<double>();
        var l = new List<double>(_series.Of(k));
        int len = _series.Contains(SalePriceKey(good)) ? _series.Of(SalePriceKey(good)).Count : l.Count;
        while (l.Count < len) l.Add(double.NaN);
        return l;
    }
}
