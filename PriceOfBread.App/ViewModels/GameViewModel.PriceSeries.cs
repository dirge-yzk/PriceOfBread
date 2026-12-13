// GameViewModel.PriceSeries.cs ＝ 財ごとの価格の推移（作者の指示 2026-12-05「財価格の遷移さえわかればよい」・「履歴はプレイヤー国家のみ記録」）。
// 四半期に 1 点、自国の首都の価格（為替で £ に直す）と世界価格を、名前つきの系列の倉（_series）へ足す。本体には何も足さない（読むだけ）。
// 観戦で国を替えると画面ごと作り直す＝その国の記録は 0 から始まる（main と合意 2026-12-05）。
using System;
using System.Collections.Generic;
using PriceOfBread.SimCore;

namespace PriceOfBread.App.ViewModels;

public partial class GameViewModel
{
    /// <summary>系列の名前（セーブの鍵＝改名しない）。財の番号で持つ。</summary>
    internal static string DomesticPriceKey(int good) => $"price.domestic.{good}";
    internal static string WorldPriceKey(int good) => $"price.world.{good}";

    /// <summary>価格の推移に 1 点足す（見えていない間も途切れさせない）。完了した四半期の数に点が足りない間だけ足す＝同じ四半期に何度呼んでも 1 点・ロード後も二重にならない。
    /// この系列を持たないセーブを読んだ直後は、過ぎた四半期を数でない値で埋める（線は非有限の点を飛ばす＝今の値で平らな偽の線を作らない）。役務は価格の線を持たない。</summary>
    private void SamplePriceSeries()
    {
        int quarters = (int)_simDays / Calendar.DaysPerQuarter;
        if (quarters < 1) return;
        var cap = _player.Region;
        double ex = _player.ExchangeRate;
        var wp = _sim.Market.Price;
        for (int g = 0; g < Catalog.Goods.Length; g++)
        {
            if (Catalog.Goods[g].Tier == GoodTier.Service) continue;
            var dom = _series.Of(DomesticPriceKey(g));
            if (!(dom.Count < quarters)) continue;
            var wld = _series.Of(WorldPriceKey(g));
            while (dom.Count < quarters - 1) dom.Add(double.NaN);
            while (wld.Count < quarters - 1) wld.Add(double.NaN);
            double d = g < cap.Markets.Length ? cap.Markets[g].Price * ex : double.NaN;
            double w = g < wp.Count ? wp[g] : double.NaN;
            dom.Add(d > 1e-9 ? d : double.NaN);
            wld.Add(w > 1e-9 ? w : double.NaN);
        }
    }

    /// <summary>財の価格の推移の写し（描画の線へ渡す＝参照を変えて描き直させる）。記録が無ければ空。</summary>
    internal (IReadOnlyList<double> Domestic, IReadOnlyList<double> World) PriceHistoryOf(int good)
    {
        if (good < 0 || good >= Catalog.Goods.Length || !_series.Contains(DomesticPriceKey(good))) return (Array.Empty<double>(), Array.Empty<double>());
        return (_series.Of(DomesticPriceKey(good)).ToArray(), _series.Of(WorldPriceKey(good)).ToArray());
    }
}
