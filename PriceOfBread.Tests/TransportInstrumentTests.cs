using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// ★(380) 輸送の段0 の計器（<c>trroute_s</c>・<c>trnation_s</c>・<c>trstat_s</c>・読むだけ）の番人。
/// ①運賃の払い手と受け手が閉じる：買い手の国が払った運賃の和（成約の位置で足した）＝世界の船腹の比で受け取った運賃の和（清算の終わりの位置で足した）＝別の経路で同じ量を数える。
/// ②分解が閉じる：経路ごとに〈海脚＋陸脚の換算 km ＝ 運賃の計算に使われた換算 km〉・〈運賃＝荷の値打ち×運賃率×換算 km÷1万 km〉（係数 FreightRatePer10Mm は Z の行から）・
///   〈運賃の陸脚の分÷運賃＝陸脚の換算 km ÷ 換算 km〉（陸直行は全部が陸脚）。期待値は列の別の組み合わせから書く（同じ式の写しにしない）。
/// ③帯が閉じる：距離の帯の中の重さ加重の平均の実 km は帯の境（テストが自分で持つ境）の内側・陸脚＋海脚＝合計・運賃＝陸脚の分＋海脚の分。
/// ④州の面積：全ての州の面積の和が陸地の面積の桁・同じ座標の州は等分・平均の運び距離＝(2/3)√(A/π)。州の断面の産出の和＝国の GdpPerMonth（別の経路）。
/// ⑤計器を切っている間は蓄えが作られない（hook が 1 命令も走らない）。
/// ⑥(385) 陸脚の売り手側・買い手側：和が元の陸脚の列に合う（3 つのファイルで）・海経由は〈売り手側の換算 km ＝ 売り手側の実 km × 地形の係数 × 陸÷海の比〉（別の列から再構成）・
///   陸直行は売り手側÷買い手側 ＝ 両端の（地形×比）の比・国の表の〈国の中の陸脚の運賃〉の和 ＝ 帯の表の陸脚の運賃の和（別のファイル）・〈戻る額〉は受け取った運賃を超えない。
///   対照＝越境の海経由で売り手側の陸脚の運賃が正の行がある。⑦(385) 州の面積の行が断面の年ごとに出て、その年の G 行の州の集合に合う。
/// 何もしない番人は必ず緑になる＝陸直行と海経由の両方・越境と国内の両方・陸脚の運賃が正の行が 1 つ以上あることを対照にする。軌道が計器で変わらないことは InstrumentsTests と成績表の全行一致が見る。
/// </summary>
[Collection("Instruments")]
public class TransportInstrumentTests
{
    private static MultiNationSim Make() => new([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria()], 1789UL, _ => new UtilityAgent());

    private static (string[] Header, List<string[]> Rows) Table(string path)
    {
        var lines = System.IO.File.ReadAllLines(path);
        return (lines[0].Split('\t'), lines.Skip(1).Select(l => l.Split('\t')).ToList());
    }
    private static double Col(string[] h, string[] r, string name)
    {
        int i = Array.IndexOf(h, name); Assert.True(i >= 0, "列が無い " + name);
        return r[i] switch { "nan" => double.NaN, "" => double.NaN, "inf" => double.PositiveInfinity, "-inf" => double.NegativeInfinity, var s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture) };
    }
    private static string Str(string[] h, string[] r, string name) { int i = Array.IndexOf(h, name); Assert.True(i >= 0, "列が無い " + name); return r[i]; }
    private static void Near(double expect, double actual, double rel = 1e-8) => Assert.True(Math.Abs(expect - actual) <= rel * Math.Max(1.0, Math.Abs(expect)), $"期待 {expect}・実際 {actual}");

    /// <summary>6 年（24 四半期）回して表を書く。経路と州の断面の行は毎年の終わりに出す（既定は 10 年ごと）。</summary>
    private static (string dir, MultiNationSim sim, Action restore) Run(int quarters = 24, bool isolate = true, Action<MultiNationSim, int>? afterStep = null)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_tr_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        int snap = Instruments.TrSnapEveryYears; Instruments.TrSnapEveryYears = 1;
        var sim = Make();
        // ★(393) 隔離：この番人が測るのは運賃の記帳の閉じ方であって政治ではない。年の途中で州の持ち主が替わる首都の蜂起（内戦）・戦争の割譲が立つと軌道が動き、④の船腹の比の突き合わせ（5%）が外れる。
        //   ★(427) 越境の印が 0.006%（内戦）・0.03%（割譲）ずれた根は直した（TrPair の鍵に成約時の国名を含める）＝その閉じ方は隔離しない別の番人（越境の印は年の途中で…）が見る。
        //   ここの隔離は船腹の比の突き合わせのためだけに残る（首都の蜂起が立たないよう拮抗の帯を 0 にして即時の政変に倒し、外交を止める）。
        if (isolate) foreach (var n in sim.Nations) n.World.Coef.CivilWarLandslideRatio = 0;
        if (isolate) sim.DiplomacyFrozen = true;   // ★(416) 同じ隔離：戦争による割譲が動くと年の途中で州の持ち主が変わる
        Instruments.Phase(sim, 1789UL, "open");
        sim.StartWarmup();
        Instruments.Phase(sim, 1789UL, "warm");
        try { for (int q = 0; q < quarters; q++) { sim.StepQuarter(); afterStep?.Invoke(sim, q); Instruments.Quarter(sim, 1789UL, q); } }
        finally { Instruments.Close(sim); }
        return (dir, sim, () => { Instruments.TrSnapEveryYears = snap; Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } });
    }

    [Fact]
    public void 運賃の払い手と受け手が別の経路で閉じ_分解が列の別の組み合わせと合う()
    {
        var (dir, sim, restore) = Run();
        try
        {
            string P(string f) => System.IO.Path.Combine(dir, f + "_s1789.tsv");
            var (rh, rr) = Table(P("trroute"));
            var (nh, nr) = Table(P("trnation"));
            var (sh, sr) = Table(P("trstat"));
            Assert.All(rr, r => Assert.Equal(rh.Length, r.Length));
            Assert.All(nr, r => Assert.Equal(nh.Length, r.Length));
            Assert.All(sr, r => Assert.Equal(sh.Length, r.Length));

            // ---- ① 払い手の和＝受け手の和（年ごと）。成約の位置で足した額と、清算の終わりに船腹の比で配った額は別の経路。
            var paid = new Dictionary<string, double>(); var recv = new Dictionary<string, double>();
            foreach (var r in nr)
            {
                string y = Str(nh, r, "year");
                paid[y] = paid.GetValueOrDefault(y) + Col(nh, r, "freightPaidGoldPerYear"); recv[y] = recv.GetValueOrDefault(y) + Col(nh, r, "freightReceivedGoldPerYear");
                double p = Col(nh, r, "freightPaidGoldPerYear");
                Assert.True(Col(nh, r, "freightPaidLandPartGoldPerYear") <= p * (1 + 1e-9) + 1e-12 && Col(nh, r, "freightPaidDomesticGoldPerYear") <= p * (1 + 1e-9) + 1e-12);
                Assert.True(Col(nh, r, "freightPaidLandPartDomesticGoldPerYear") <= Col(nh, r, "freightPaidDomesticGoldPerYear") * (1 + 1e-9) + 1e-12);
            }
            Assert.True(paid.Count >= 5, $"年の行が少ない {paid.Count}");
            double paidAll = 0, landAll = 0;
            foreach (var y in paid.Keys) { Near(paid[y], recv[y], 1e-6); paidAll += paid[y]; }
            Assert.True(paidAll > 0, "運賃が 1 件も払われていない＝計器が空");
            // 陸脚の運賃（世界の船の持ち主へ行った分）が正＝§2-7 の不具合の大きさ
            foreach (var r in nr) landAll += Col(nh, r, "freightPaidLandPartGoldPerYear");
            Assert.True(landAll > 0, "陸脚の運賃が 0＝陸脚の分け方が空");

            // ---- ② 経路ごと：分解が運賃の計算に使われた換算 km に合う・運賃＝値打ち×率×換算 km÷1万 km・陸脚の分の比
            double rate = 0, norm = 0;
            foreach (var r in sr) if (Str(sh, r, "scope") == "Z") { string nm = Str(sh, r, "name"); if (nm == "FreightRatePer10Mm") rate = Col(sh, r, "value"); if (nm == "DistanceNormKm") norm = Col(sh, r, "value"); }
            Assert.True(rate > 0 && norm > 0, "Z の行から運賃率と距離の物差しが読めない");
            int checkedPairs = 0, withLandLeg = 0, seaPairs = 0, landPairs = 0, crossSellerLeg = 0, singleDealPairs = 0;
            foreach (var r in rr)
            {
                if (Str(rh, r, "sellerRegion").StartsWith("(")) continue;
                double eqSea = Col(rh, r, "eqSeaKm"), eqLand = Col(rh, r, "eqLandKm"), book = Col(rh, r, "eqBookKm");
                Near(book, eqSea + eqLand, 1e-9);                     // 最後の成約の経路：海脚＋陸脚の換算 km ＝ 運賃の計算に使われた換算 km
                double fr = Col(rh, r, "freightGoldPerYear"), frL = Col(rh, r, "freightLandPartGoldPerYear");
                double vb = Col(rh, r, "valueTimesEqBookKmGoldPerYear"), vs = Col(rh, r, "valueTimesEqSeaKmGoldPerYear"), vl = Col(rh, r, "valueTimesEqLandKmGoldPerYear");
                Near(vb, vs + vl, 1e-9);                              // 全ての成約で（額の重み付き）：海脚＋陸脚の換算 km ＝ 運賃の計算に使われた換算 km
                Near(rate * vb / norm, fr, 1e-6);                     // 運賃率×（荷の値打ち×換算 km）÷距離の物差し＝払われた運賃
                Near(rate * vl / norm, frL, 1e-6);                    // 陸脚の分＝運賃率×（荷の値打ち×陸脚の換算 km）÷距離の物差し
                if ((int)Col(rh, r, "routeCode") == 0) { Assert.Equal(0.0, eqSea, 9); landPairs++; } else { Assert.True(Col(rh, r, "realSeaKm") > 0); seaPairs++; }
                if (frL > 0) withLandLeg++;
                // (385) 陸脚の売り手側・買い手側：和が合う・海経由の（最後の成約の）売り手側の換算 km ＝ 売り手側の実 km × 地形の係数 × 陸÷海の比（別の列から再構成）
                double rls = Col(rh, r, "realLandSellerSideKm"), rlb = Col(rh, r, "realLandBuyerSideKm"), els = Col(rh, r, "eqLandSellerSideKm"), elb = Col(rh, r, "eqLandBuyerSideKm");
                double ts = Col(rh, r, "terrainCostSeller"), tb = Col(rh, r, "terrainCostBuyer"), ks = Col(rh, r, "landSeaRatioSeller"), kb = Col(rh, r, "landSeaRatioBuyer");
                Near(Col(rh, r, "realLandKm"), rls + rlb, 1e-9); Near(eqLand, els + elb, 1e-9);
                Near(frL, Col(rh, r, "freightLandSellerSidePartGoldPerYear") + Col(rh, r, "freightLandBuyerSidePartGoldPerYear"), 1e-6);
                Near(vl, Col(rh, r, "valueTimesEqLandSellerSideKmGoldPerYear") + Col(rh, r, "valueTimesEqLandBuyerSideKmGoldPerYear"), 1e-9);
                if ((int)Col(rh, r, "routeCode") == 1) { Near(rls * ts * ks, els, 1e-9); Near(rlb * tb * kb, elb, 1e-9); }
                else { Near(rls, rlb, 1e-9); Near(rls * ts * ks, els, 1e-9); Near(rlb * tb * kb, elb, 1e-9); }   // 陸直行：実 km は半分ずつ・換算は各端の係数
                if ((int)Col(rh, r, "routeCode") == 1 && Col(rh, r, "valueSeaRouteGoldPerYear") >= Col(rh, r, "valueGoldPerYear") * (1 - 1e-9))
                {   // 全ての成約が海経由の組：売り手側÷買い手側の運賃 ＝ 両端の（実 km×地形×比）の比（売り手側の分だけが正の組もある＝0 除け）
                    double fs = Col(rh, r, "freightLandSellerSidePartGoldPerYear"), fb = Col(rh, r, "freightLandBuyerSidePartGoldPerYear");
                    // ★(423) 直し：旧の assert は〈売り手側÷買い手側の運賃＝最後の成約の換算 km の比〉だった。同じ組の成約が複数の経路〔別の港〕を通ると、最後の成約の比と運賃の合計の比は一致しない
                    //   〔AiLawGateFromBoard の点火で最初の24四半期の軌道が動き、期待 0.63・実際 1.13 で当たった＝旧の盤面では経路が1本だった偶然〕。いつでも成り立つ別の列の組み合わせへ換えた＝運賃は〈運賃率×荷の値打ち×換算 km÷距離の物差し〉で、売り手側・買い手側それぞれにも成り立つ。
                    double vls = Col(rh, r, "valueTimesEqLandSellerSideKmGoldPerYear"), vlb = Col(rh, r, "valueTimesEqLandBuyerSideKmGoldPerYear");
                    Near(rate * vls / norm, fs, 1e-6); Near(rate * vlb / norm, fb, 1e-6);
                    // ★(428) 合流（反証役 lt〔bv〕低#5）：成約が 1 件の組は経路も 1 本＝旧の比の assert〈売り手側÷買い手側の運賃＝最後の成約の換算 km の比〉が一般に成り立つ。売り手側と買い手側の分け方の取り違えはこの比でしか捕まらない＝1 件の組に限って戻した。
                    if ((long)Col(rh, r, "dealsCountPerYear") == 1 && els > 0 && elb > 0 && fb > 0) { Near(els / elb, fs / fb, 1e-6); singleDealPairs++; }
                    if (fs > 0 && Str(rh, r, "sellerNation") != Str(rh, r, "buyerNation")) crossSellerLeg++;
                }
                // 陸脚の換算 km ≧ 陸脚の実 km ×（地形の係数の最小 0.15）×（陸÷海の比の最小）
                Assert.True(eqLand + 1e-9 >= Col(rh, r, "realLandKm") * 0.15 * Math.Min(Col(rh, r, "landSeaRatioSeller"), Col(rh, r, "landSeaRatioBuyer")) * (1 - 1e-9) || Col(rh, r, "realLandKm") == 0);
                checkedPairs++;
            }
            Assert.True(checkedPairs >= 50, $"経路の行が少ない {checkedPairs}");
            Assert.True(singleDealPairs > 0, "成約が 1 件の海経由の組が 1 つも無い＝比の assert が空回り（対照）");
            Assert.True(landPairs > 0 && seaPairs > 0 && withLandLeg > 0, $"陸直行 {landPairs}・海経由 {seaPairs}・陸脚の運賃が正 {withLandLeg}");
            Assert.True(crossSellerLeg > 0, "越境の海経由で売り手側の陸脚の運賃が正の組が 1 つも無い（対照）");

            // ---- ⑥ (385) 国の表：国の中の陸脚の運賃（売り手側は売り手の国・買い手側は買い手の国）の和 ＝ 帯の表の陸脚の運賃の和（別のファイル・年ごと）。戻る額は国の中の陸脚の運賃・受け取った運賃を超えない。
            double toOwnAll = 0, inAll = 0, recvAll = 0;
            foreach (var r in nr)
            {
                double sIn = Col(nh, r, "freightLandSellerSideInNationGoldPerYear"), bIn = Col(nh, r, "freightLandBuyerSideInNationGoldPerYear"), own = Col(nh, r, "freightLandInNationToOwnCarriersGoldPerYear");
                Assert.True(own <= sIn + bIn + 1e-9 * Math.Max(1.0, sIn + bIn), "戻る額が国の中の陸脚の運賃を超えた");
                Assert.True(own <= Col(nh, r, "freightReceivedGoldPerYear") * (1 + 1e-9) + 1e-12, "戻る額が受け取った運賃を超えた（戻る額は受け取りの一部のはず）");
                Assert.True(Col(nh, r, "freightPaidLandPartDomesticGoldPerYear") <= sIn + bIn + 1e-9 * Math.Max(1.0, sIn + bIn), "国内の成約の陸脚の運賃は国の中の陸脚の運賃に含まれる");
                toOwnAll += own; inAll += sIn + bIn; recvAll += Col(nh, r, "freightReceivedGoldPerYear");
            }
            Assert.True(toOwnAll > 0 && toOwnAll < inAll, $"戻る額 {toOwnAll}・国の中の陸脚の運賃 {inAll}（4 国の試験では 0 < 戻る額 < 国の中の運賃）");
            Assert.True(toOwnAll < recvAll, "戻る額は受け取った運賃の和より小さい");
            // 国ごと（線 fx/shipbuy3 で書き直した）：海の荷の運賃は運んだ国の船主へ直に渡る＝〈戻る額÷国の中の陸脚の運賃〉は、世界の受け取りの比で重みづけた値（旧の配り方なら一致した列）と一致しない。見るのは、どちらも正で、海の荷の受け取りが受け取りの全部を超えない事だけ。
            //   売り手と買い手の比の取り違えは、合成の盤（ShipShareTests の S28＝どの国も自分の船が運んだ荷の運賃だけを受け取る）が見る。
            var inBy = new Dictionary<string, double>(); var ownBy = new Dictionary<string, double>(); var recvBy = new Dictionary<string, double>();
            foreach (var r in nr)
            {
                string nm = Str(nh, r, "nation");
                inBy[nm] = inBy.GetValueOrDefault(nm) + Col(nh, r, "freightLandSellerSideInNationGoldPerYear") + Col(nh, r, "freightLandBuyerSideInNationGoldPerYear");
                ownBy[nm] = ownBy.GetValueOrDefault(nm) + Col(nh, r, "freightLandInNationToOwnCarriersGoldPerYear");
                recvBy[nm] = recvBy.GetValueOrDefault(nm) + Col(nh, r, "freightReceivedGoldPerYear");
            }
            double recvTot = recvBy.Values.Sum(); int shareChecked = 0, shareOff = 0; var shareMsg = new List<string>();
            // (1924) c270tr：戻る額を、清算ごとの受け取りの比（計器が配りの額から組む別の経路）で重みづけた国の中の陸脚の運賃の和と比べる。
            //   旧の（1725）の段〈年ごとの比の平均と 5% の幅〉は、月の中で比が動く分の差で mt の木のプロイセンが外れた（−5.75%）ので消した。母集合（sh0 が 3% 以上の国）・Assert の文は前のまま。
            var mwBy = new Dictionary<string, double>();
            foreach (var r in nr) { string nm0 = Str(nh, r, "nation"); mwBy[nm0] = mwBy.GetValueOrDefault(nm0) + Col(nh, r, "freightLandInNationMonthShareWeightedGoldPerYear"); }
            foreach (var nm in inBy.Keys)
            {
                double sh0 = recvBy[nm] / recvTot;
                if (!(inBy[nm] > 0) || sh0 < 0.03) continue;
                double mw = mwBy.GetValueOrDefault(nm);
                double ratio = ownBy[nm] / inBy[nm]; shareMsg.Add($"{nm} 戻る/国の中={ratio:F4}・月の重み/国の中={mw / inBy[nm]:F4}・受取の割合（6 年の和）={sh0:F4}");
                double sea = nr.Where(r => Str(nh, r, "nation") == nm).Sum(r => Col(nh, r, "freightReceivedSeaGoldPerYear")); if (!(ownBy[nm] > 0 && mw > 0 && sea > 0 && sea <= recvBy[nm] * (1 + 1e-9))) shareOff++;
                shareChecked++;
            }
            Assert.True(shareChecked >= 2, "船腹の比が 3% 以上で陸脚の運賃のある国が 2 つ未満＝比の突き合わせが空: " + string.Join(" ／ ", shareMsg));
            Assert.True(shareOff == 0, "自国の船主へ戻る額か、海の荷の受け取りが、範囲の外の国がある：" + string.Join(" ／ ", shareMsg));
        }
        finally { restore(); }
    }

    /// <summary>
    /// ★(427)(962) 越境の印の番人を (1560) で <c>trroute_s</c> だけで書き直した（帯の表 <c>trbin_s</c> は (1554) で消えたので、帯の越境の印との和の突き合わせはできない）。
    /// 経路の行の鍵は成約時の売り手と買い手の国名を含む＝年の途中で州の持ち主が替わっても、旧い持ち主の組と新しい持ち主の組が別の行になる。
    /// 盤面は試験の中で置く：年の途中（q==5・q==13）でイギリスの本土格の州（首都以外・人口の大きい順）をフランスへ移す。外交の割譲に頼らない。
    /// 確かめる物＝①移した州の経路の行の国名が、移した年より前はイギリス・移した年の翌年の次（y＞移した年＋1）以後はフランス（持ち主の替わりに追随する・移した年の見出しの行は前の持ち主（英）だけ・旧い持ち主と新しい持ち主の行が混ざるのは移した年の翌年だけ＝(2325)。数は移した州ごとに数え、州ごとに 0 より大きい）②移した州の鍵が年の中で国の組を 2 つ以上持つ（対照）
    /// ③同じ（年・売り手の州・買い手の州・売り手の国・買い手の国）の行が重ならない（鍵に国名を含める）④越境と国内の行が両方あり、行の運賃は正で有限。
    /// 突然変異＝<c>TrPair</c> の鍵から成約時の国名を外す→②③が赤／行の国名を持ち主の替わりの前の名で固定する→①が赤。
    /// </summary>
    [Fact]
    public void 経路の行の国名は年の途中で州の持ち主が替わっても持ち主の替わりに追随し鍵は国の組で割れる()
    {
        var moved = new List<(string Region, int Year)>();
        string ukName = "", frName = "";
        var (dir, sim, restore) = Run(60, isolate: false, afterStep: (s, q) =>
        {
            if (q != 5 && q != 13) return;
            var uk = s.Nations.Single(n => n.World.SelfPower?.BaseName == "イギリス" || n.World.SelfPower?.Name == "イギリス").World;
            var fr = s.Nations.Single(n => n.World.SelfPower?.BaseName == "フランス" || n.World.SelfPower?.Name == "フランス").World;
            ukName = Instruments.NameOf(uk); frName = Instruments.NameOf(fr);
            var pick = uk.Regions.Where(r => r.Id != 0 && r.Tier == RegionTier.Core).OrderByDescending(r => r.SumPopulation()).First();
            moved.Add((pick.Name, uk.Year));
            // (2312) ②の対照の前提は盤に直に置く：同じ相手（フランスの首都）からの小さい成約を、移す直前と直後に 1 件ずつ計器の口へ渡す（計器だけが読む＝軌道は動かない）。
            //   前は〈移す前と後の両方で、たまたま同じ相手と売り買いした〉という軌道に頼っていた。
            var rt = new Instruments.TrRoute { Sea = true, RealSeaKm = 100, EqSea = 100, EqBook = 100 };
            void Deal(World buyer) => Instruments.TradeDeal(s.Market, buyer, fr, fr.Regions[0], pick, 1.0, 1.0, 1.0, 0.01, rt, !ReferenceEquals(buyer, fr), 0.0, 0.0, uk.Coef.RailGoodId);
            Deal(uk);
            Territory.TransferRegion(uk, fr, pick, Territory.Rehoming.Ceded);
            Deal(fr);
        });
        try
        {
            var (rh, rr) = Table(System.IO.Path.Combine(dir, "trroute_s1789.tsv"));
            Assert.Equal(2, moved.Select(m => m.Region).Distinct().Count());
            var seenKeys = new Dictionary<(string, string, string), HashSet<(string, string)>>();
            var rowKeys = new HashSet<(string, string, string, string, string)>();
            int cross = 0, dom = 0;
            var before = new Dictionary<string, int>(); var after = new Dictionary<string, int>(); var beforeMoveYear = new Dictionary<string, int>();   // (2328) 移した州ごとの行数。移す前（before）だけは 2 州の和で見る（ダブリンは最初の年に移すので前の行が 0）。移した年と移した後は州ごとに見る（和だと片方が 0 でも緑になる）
            void Bump(Dictionary<string, int> d, string key) => d[key] = d.GetValueOrDefault(key) + 1;
            var frAfterMove = new HashSet<string>();   // (2320) 移した年の翌年に仏の名の行が在った州
            foreach (var r in rr)
            {
                string sr = Str(rh, r, "sellerRegion"), br = Str(rh, r, "buyerRegion"), sn = Str(rh, r, "sellerNation"), bn = Str(rh, r, "buyerNation");
                Assert.False(sr.StartsWith("("), "上位 3000 組の外の行が出た＝4 国の試験では起きないはず");
                int y = int.Parse(Str(rh, r, "year"), System.Globalization.CultureInfo.InvariantCulture);
                double f = Col(rh, r, "freightGoldPerYear"); Assert.True(f > 0 && f < double.PositiveInfinity, "経路の行の運賃が正で有限でない");
                if (sn != bn) cross++; else dom++;
                var k = (Str(rh, r, "year"), sr, br);
                if (!seenKeys.TryGetValue(k, out var set)) seenKeys[k] = set = new();
                set.Add((sn, bn));
                Assert.True(rowKeys.Add((Str(rh, r, "year"), sr, br, sn, bn)), $"同じ鍵の行が重なった {k} {sn}→{bn}");   // ③
                foreach (var (m, my) in moved)
                {
                    if (sr != m && br != m) continue;
                    string side = sr == m ? sn : bn;
                    if (y < my) { Assert.True(side == ukName, $"移す前の年 {y}（移した年 {my}）の {m} の国名が {side}（期待 {ukName}）"); Bump(before, m); }
                    else if (y > my + 1) { Assert.True(side == frName, $"移した後の年 {y}（移した年 {my}）の {m} の国名が {side}（期待 {frName}）"); Bump(after, m); }
                    else if (y == my)   // (2325) 移した年の見出しの行は前の年の蓄え（年の終わりの書き出しの時に暦の年が 1 つ進んでいる＝見出し y の行は y−1 年の成約）＝移す前の持ち主（英）だけ
                    {
                        Assert.True(side == ukName, $"移した年 {y} の見出しの行の {m} の国名が {side}（期待 {ukName} だけ＝見出し y は y−1 年の成約で、移したのは y 年の途中）");
                        Bump(beforeMoveYear, m);
                    }
                    else   // (2320) 翌年（移した年の成約）＝旧い持ち主と新しい持ち主の行が混ざる年。国名は英か仏のどちらか（第三の名・空は持ち主の替わりの取り違え）
                    {
                        Assert.True(side == ukName || side == frName, $"移した年の翌年の年 {y}（移した年 {my}）の {m} の国名が {side}（期待 {ukName} か {frName}）");
                        if (side == frName) frAfterMove.Add(m);
                    }
                }
            }
            Assert.True(cross > 0 && dom > 0, $"越境 {cross}・国内 {dom}＝どちらかの行が無い（対照）");
            foreach (var m in moved.Select(x => x.Region).Distinct())   // (2320) 移した年の翌年にも、新しい持ち主（仏）の名の行が在る＝旧い持ち主の名のままの行だけではない
                Assert.True(frAfterMove.Contains(m), $"移した州 {m} の移した年の翌年に仏（{frName}）の名の行が無い");
            // (2328) 〈移す前〉の行は州ごとには数えない：1 つ目の州（ダブリン）は最初の年（1784）に移すので、見出し 1783 以前の行が本当に 0＝閾値は元のまま（2 つの州の和 ＞ 0）。
            Assert.True(before.Values.Sum() > 0, $"移した州の経路の行が移す前 {before.Values.Sum()}＝持ち主の替わりへの追随を見ていない（対照）");   // ①
            foreach (var m in moved.Select(x => x.Region).Distinct())   // (2328) 州ごとに数える
            {
                Assert.True(beforeMoveYear.GetValueOrDefault(m) > 0, $"移した州 {m} の移した年の見出しの行（英だけ）が無い＝(2325) の断定が空");
                Assert.True(after.GetValueOrDefault(m) > 0, $"移した州 {m} の経路の行が移した後に無い（移した後 {after.GetValueOrDefault(m)}）＝持ち主の替わりへの追随を見ていない（対照）");   // ①（州ごと）
            }
            foreach (var m in moved.Select(x => x.Region).Distinct())   // ②
            {
                var keys = seenKeys.Where(kv => (kv.Key.Item2 == m || kv.Key.Item3 == m) && kv.Value.Count > 1).ToList();
                Assert.True(keys.Count > 0, $"移した州 {m} の経路の鍵が年の中で国の組を替えていない（対照）");
            }
        }
        finally { restore(); }
    }

    /// <summary>★2026-10-17（開発の高速化）：州の面積の近傍探索（緯度の順に並べて外へ広げる）が、旧の総当たり（番号の順に狭義の &lt; で最初の最小）とビットまで同じ面積を出す。
    /// 点は同じ緯度の組（距離の同点）・同じ座標・日付変更線の両側・(0,0) を混ぜる。</summary>
    [Fact]
    public void 州の面積の近傍探索は総当たりと同じ面積を出す()
    {
        ulong x = 0x9E3779B97F4A7C15UL;
        double Next() { x ^= x << 13; x ^= x >> 7; x ^= x << 17; return (x >> 11) * (1.0 / (1UL << 53)); }
        var pts = new List<(double Lat, double Lon)>();
        for (int i = 0; i < 220; i++) pts.Add((Math.Round(-55 + 130 * Next(), 1), Math.Round(-180 + 360 * Next(), 1)));
        for (int i = 0; i < 30; i++) { var q = pts[i * 5]; pts.Add((q.Lat, Math.Round(q.Lon + 2.0 * (Next() - 0.5), 1))); }   // 同じ緯度
        pts.Add(pts[3]); pts.Add(pts[17]);                    // 同じ座標
        pts.Add((10.1, 179.9)); pts.Add((10.1, -179.9));      // 日付変更線の両側
        pts.Add((0.0, 0.0));
        var arr = pts.ToArray();
        var (all, near) = Instruments.TrAreas(arr);
        var (rAll, rNear) = BruteAreas(arr);
        for (int i = 0; i < arr.Length; i++)
        {
            Assert.True(BitConverter.DoubleToInt64Bits(all[i]) == BitConverter.DoubleToInt64Bits(rAll[i]), $"面積が総当たりと違う：{i} {arr[i]} {all[i]} ≠ {rAll[i]}");
            Assert.True(BitConverter.DoubleToInt64Bits(near[i]) == BitConverter.DoubleToInt64Bits(rNear[i]), $"1000 km 以内の面積が総当たりと違う：{i} {arr[i]} {near[i]} ≠ {rNear[i]}");
        }
    }

    /// <summary>旧の総当たり（2026-10-17 以前の Instruments.TrAreas の本体そのまま・計器の定数も同じ値）。</summary>
    static (double[] All, double[] Near) BruteAreas((double Lat, double Lon)[] pts)
    {
        const double step = 0.2, nearKm = 1000.0, latMin = -60.0, latMax = 80.0, kmPerDeg = 111.195;
        var uniq = new List<(double Lat, double Lon)>(); var uid = new int[pts.Length]; var members = new List<int>();
        var seen = new Dictionary<(double, double), int>();
        for (int i = 0; i < pts.Length; i++)
        {
            if (pts[i].Lat == 0 && pts[i].Lon == 0) { uid[i] = -1; continue; }
            if (!seen.TryGetValue(pts[i], out int u)) { u = uniq.Count; seen[pts[i]] = u; uniq.Add(pts[i]); members.Add(0); }
            uid[i] = u; members[u]++;
        }
        var ua = new double[uniq.Count]; var un = new double[uniq.Count];
        int nx = (int)Math.Round(360.0 / step), ny = (int)Math.Round(180.0 / step);
        for (int yi = 0; yi < ny; yi++)
        {
            double lat = 90.0 - (yi + 0.5) * step;
            if (lat < latMin || lat > latMax) continue;
            double cosLat = DetMath.Cos(lat * Math.PI / 180.0);   // (1618) エンジンの TrAreas と同じ関数（参照の実装の盤面を揃える）
            double cellKm2 = step * kmPerDeg * step * kmPerDeg * cosLat;
            for (int xi = 0; xi < nx; xi++)
            {
                double lon = -180.0 + (xi + 0.5) * step;
                if (!Landmask.IsLandForRoads(lat, lon)) continue;
                int best = -1; double bd = double.MaxValue;
                for (int u = 0; u < uniq.Count; u++)
                {
                    double dl = Math.Abs(lon - uniq[u].Lon); if (dl > 180.0) dl = 360.0 - dl;
                    double dy = lat - uniq[u].Lat, dx = dl * cosLat;
                    double d2 = dy * dy + dx * dx;
                    if (d2 < bd) { bd = d2; best = u; }
                }
                if (best < 0) continue;
                ua[best] += cellKm2;
                if (Math.Sqrt(bd) * kmPerDeg <= nearKm) un[best] += cellKm2;
            }
        }
        var all = new double[pts.Length]; var near = new double[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            if (uid[i] < 0) { all[i] = near[i] = double.NaN; continue; }
            all[i] = ua[uid[i]] / members[uid[i]]; near[i] = un[uid[i]] / members[uid[i]];
        }
        return (all, near);
    }

    [Fact]
    public void 州の面積は陸地を分け合い平均の運び距離は幾何の式に合い_州の断面の産出が国のGDPに合う()
    {
        // ---- 面積：1 点なら帯の陸地の全部・同じ座標の 2 点は等分・遠い 2 点は合計が変わらない（分け合う）
        var one = Instruments.TrAreas([(48.85, 2.35)]);
        double land = one.All[0];
        Assert.InRange(land, 80e6, 150e6);   // 緯度 −60〜80 度の陸地（km²）の桁
        var dup = Instruments.TrAreas([(48.85, 2.35), (48.85, 2.35)]);
        Near(land / 2, dup.All[0], 1e-9); Near(land / 2, dup.All[1], 1e-9);
        var two = Instruments.TrAreas([(48.85, 2.35), (35.68, 139.69)]);
        Near(land, two.All[0] + two.All[1], 1e-9);
        Assert.True(two.All[0] > 10e6 && two.All[1] > 10e6, "遠い 2 点のどちらかの面積が小さすぎる");
        Assert.True(two.Near[0] < two.All[0] && two.Near[0] > 0, "1000 km 以内の面積は全体の内側");
        var none = Instruments.TrAreas([(0.0, 0.0), (48.85, 2.35)]);
        Assert.True(double.IsNaN(none.All[0]), "座標が (0,0) の州は NaN");
        Near(land, none.All[1], 1e-9);

        var (dir, sim, restore) = Run();
        try
        {
            string P(string f) => System.IO.Path.Combine(dir, f + "_s1789.tsv");
            var (sh, sr) = Table(P("trstat"));
            int aRows = 0; var areaSumByYear = new Dictionary<string, double>(); var aSet = new Dictionary<string, HashSet<string>>(); var gSet = new Dictionary<string, HashSet<string>>();
            foreach (var r in sr.Where(r => Str(sh, r, "scope") == "A"))
            {
                aRows++;
                string ay = Str(sh, r, "year");
                if (!aSet.TryGetValue(ay, out var asx)) aSet[ay] = asx = new HashSet<string>();
                asx.Add(Str(sh, r, "nation") + "/" + Str(sh, r, "region"));
                double a = Col(sh, r, "areaKm2"), n = Col(sh, r, "areaWithin1000KmKm2");
                if (!double.IsNaN(a))
                {
                    areaSumByYear[ay] = areaSumByYear.GetValueOrDefault(ay) + a;
                    Assert.True(n <= a * (1 + 1e-12));
                    Near(2.0 / 3.0 * Math.Sqrt(a / Math.PI), Col(sh, r, "meanHaulKm"), 1e-8);
                }
            }
            Assert.True(aRows >= 50, $"面積の行が少ない {aRows}");
            foreach (var kv in areaSumByYear) Assert.InRange(kv.Value, 80e6, 150e6);   // 年ごと（旧は全部の和＝年を数えなかった）
            // (385) 面積の行が断面の年（G 行のある年）ごとに出て、その年の G 行の州の集合に合う（A がその年の州に従う）。開幕の 1 回の年も 1 組ある。
            foreach (var r in sr.Where(r => Str(sh, r, "scope") == "G"))
            {
                string gy = Str(sh, r, "year");
                if (!gSet.TryGetValue(gy, out var gsx)) gSet[gy] = gsx = new HashSet<string>();
                gsx.Add(Str(sh, r, "nation") + "/" + Str(sh, r, "region"));
            }
            Assert.True(gSet.Count >= 5, $"断面の年が少ない {gSet.Count}");
            foreach (var kv in gSet) { Assert.True(aSet.ContainsKey(kv.Key), $"断面の年 {kv.Key} に面積の行が無い"); Assert.True(kv.Value.SetEquals(aSet[kv.Key]), $"断面の年 {kv.Key} の面積の行の州の集合が G 行の州の集合と違う"); }
            Assert.True(aSet.Count == gSet.Count + 1, $"面積の行の年 {aSet.Count}（断面の年 {gSet.Count} ＋ 開幕の 1 回のはず）");
            // 州の断面：国ごとの（工場＋採取場）の産出の和 ＝ World.GdpPerMonth（別の経路）・都市人口 ≦ 人口
            var perNation = new Dictionary<string, double>(); string lastYear = "";
            foreach (var r in sr.Where(r => Str(sh, r, "scope") == "G")) lastYear = Str(sh, r, "year");
            Assert.True(lastYear.Length > 0, "州の断面の行が無い");
            int gRows = 0, mountain = 0, plain = 0;
            foreach (var r in sr.Where(r => Str(sh, r, "scope") == "G" && Str(sh, r, "year") == lastYear))
            {
                gRows++;
                string nat = Str(sh, r, "nation");
                perNation[nat] = perNation.GetValueOrDefault(nat) + Col(sh, r, "factoryOutputValuePerMonth") + Col(sh, r, "gatherOutputValuePerMonth");
                Assert.True(Col(sh, r, "urbanPopulationK") <= Col(sh, r, "populationK") * (1 + 1e-9) + 1e-12);
                int terr = (int)Col(sh, r, "terrainCode"); if (terr == (int)Terrain.Mountain) mountain++; if (terr == (int)Terrain.Plain) plain++;
            }
            Assert.True(gRows >= 30 && plain > 0, $"断面の州 {gRows}・平地 {plain}");
            foreach (var n in sim.Nations)
            {
                string name = Instruments.NameOf(n.World);
                if (!perNation.TryGetValue(name, out double sum)) continue;
                double gdp = n.World.GdpPerMonth.Value;
                Assert.True(Math.Abs(sum - gdp) <= 1e-6 * Math.Max(1.0, gdp), $"{name}：州の断面の産出の和 {sum} が GdpPerMonth {gdp} に合わない");
            }
            Assert.True(perNation.Count >= 3);
            // 世界の値段：各財の行が年ごとにある・値が正・参照価格が正
            var prices = sr.Where(r => Str(sh, r, "scope") == "P").ToList();
            Assert.True(prices.Count >= 14 * 5, $"値段の行が少ない {prices.Count}");
            foreach (var r in prices.Where(r => Str(sh, r, "name") is "馬" or "労働力")) Assert.True(Col(sh, r, "value") > 0 && Col(sh, r, "refValue") > 0, "馬か労働の値段が正でない");
        }
        finally { restore(); }
    }

    private static (long Moves, long Viol) G4Of(Region r)
    {
        var m = typeof(Instruments).GetMethod("RailOf", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var a = (Instruments.RailAcc)m.Invoke(null, new object[] { r })!;
        return (a.G4Moves, a.G4Viol);
    }

    /// <summary>
    /// (1140) 項6 G4（移した州の線路は受け手の次の月の頭までビットで変わらない）を赤にする機構の試験。手で置いた盤面＝実走の移しの件数に頼らない（★(1136)）。
    /// 盤面：移す側の世界の州 r の線路を手で置き、割譲の頭（RailMoveBegin）の後、受け手の次の月の輸送の頭（RailMonthBegin）を呼ぶ。
    /// ①移したまま変えない＝G4Moves が 1 件（下限＞0）・G4Viol 0。②受け手の頭の前に線路を 1 ulp 動かす＝G4Viol 1（ビット比較が働く）。
    /// ③戦災（RailWar）は控えを同じ式で追う＝戦災の後も G4Viol 0。
    /// </summary>
    [Fact]
    public void 移した州の線路は受け手の月の頭で読み直され_動けば赤になる()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_g4_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var sim = Make();
            var from = sim.Nations[0].World; var to = sim.Nations[1].World;
            var r = to.Regions[0];
            r.RailTrack = 12.5;
            Instruments.RailMoveBegin(from, r);
            Assert.NotNull(Instruments.RailMonthBegin(to, to.Coef));
            var (mv, vi) = G4Of(r);
            Assert.True(mv > 0, "手で置いた移しが読まれない＝受け手の頭が G4 を数えていない");
            Assert.Equal(0L, vi);

            // ② 動かす＝赤
            var r2 = to.Regions[1];
            r2.RailTrack = 7.25;
            Instruments.RailMoveBegin(from, r2);
            r2.RailTrack = Math.BitIncrement(r2.RailTrack);
            Instruments.RailMonthBegin(to, to.Coef);
            Assert.Equal(1L, G4Of(r2).Viol);

            // ③ 戦災はエンジンと同じ式で追う
            var r3 = to.Regions[2];
            r3.RailTrack = 9.0;
            Instruments.RailMoveBegin(from, r3);
            double wear = 0.1;
            Instruments.RailWar(to, wear);
            r3.RailTrack *= 1.0 - wear;
            Instruments.RailMonthBegin(to, to.Coef);
            Assert.Equal(0L, G4Of(r3).Viol);
            Assert.True(G4Of(r3).Moves > 0);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>
    /// (1146) G4 の呼び口（Transport.NoteRailMove の RailMoveBegin・Transport.Step の頭の RailMonthBegin）をエンジンの道で通す。
    /// 上の試験は計器を直接呼ぶので、呼び口を消す突然変異では緑のまま（measurements/m1146_20261115_mutations.txt の M7・M8）。
    /// 手で置いた盤面：受け手の州に線路を置き、移す側の控え（NoteRailMove）→ 受け手の月の輸送（Step）の順。移していない州は対照＝G4Moves 0。
    /// </summary>
    [Fact]
    public void 移した州の線路はエンジンの呼び口を通って控えられ_受け手の月の頭で読まれる()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_g4e_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var sim = Make();
            var from = sim.Nations[0].World; var to = sim.Nations[1].World;
            var moved = to.Regions[0]; var control = to.Regions[1];
            moved.RailTrack = 12.5; control.RailTrack = 7.25;
            Transport.NoteRailMove(from, moved);   // 州の線路は割合で割らない（控えるだけ）
            Transport.Step(to, to.Coef);
            var (mv, vi) = G4Of(moved);
            Assert.True(mv > 0, "移した州が受け手の月の頭で読まれていない＝呼び口が働いていない");
            Assert.Equal(0L, vi);
            var (mc, vc) = G4Of(control);
            Assert.Equal(0L, mc); Assert.Equal(0L, vc);   // 移していない州は G4 に数えない
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void 計器を切っている間は蓄えが作られない()
    {
        Instruments.Configure(null, null);
        Assert.False(Instruments.On);
        var sim = Make();
        sim.StartWarmup();
        for (int q = 0; q < 4; q++) sim.StepQuarter();
        Assert.False(Instruments.TrAccExists(sim), "計器を切っているのに蓄えが作られた＝hook が On の外で走っている");
    }

    /// <summary>
    /// (1477) c160tw：trrail_s の門の写し（needEnd・needUsedShareEnd・gnOutViol）はエンジンの買う門（Transport.RailBuyGate＝旗 RailBuyGateWorld）を読む。
    /// 盤面：最初の四半期の後から、仏の機関車の行を未発見・英を発見済みに置く（世界の和は発見済み）。旗 1＝仏の行に needEnd＞0・敷きの月のある行の gnOutViol の和 0。
    /// trnation_s の railGateFlag（自国）と railGateWorldFlag（エンジンの門）・年の終わりの在庫の列は、試験が盤面から自分で数える。
    /// (1485) c161tb：旗 RailBuyGateWorld を焼き込んだ＝旗 0 の行（仏の needEnd は全て 0）は消した。
    /// </summary>
    [Fact]
    public void 線路の門の写しはエンジンの買う門を読み_自国が未発見でも世界が発見済みなら需要が出る()
    {
        int loco = Discovery.LocomotiveRow;
        void Force(MultiNationSim s, int q)
        {
            foreach (var n in s.Nations)
            {
                n.World.Discovered[loco] = Instruments.NameOf(n.World) == "イギリス";
                if (n.World.WorldDiscovered is { } wd) wd[loco] = true;
            }
        }
        var (dir, sim, restore) = Run(quarters: 4, afterStep: Force);
        try
        {
            string P(string f) => System.IO.Path.Combine(dir, f + "_s1789.tsv");
            // 突然変異 μ3 の材料（scripts/instruments/c160tw/mut.py）：口 POB_TW_KEEP があれば、旗 1 の盤面の 2 表を判定の前に写す（無ければ何もしない）
            if (Environment.GetEnvironmentVariable("POB_TW_KEEP") is { Length: > 0 } keep)
            {
                System.IO.Directory.CreateDirectory(keep);
                foreach (string f in new[] { "trrail", "trnation" }) System.IO.File.Copy(P(f), System.IO.Path.Combine(keep, f + "_s1789.tsv"), true);
            }
            var (rh, rr) = Table(P("trrail"));
            var (nh, nr) = Table(P("trnation"));
            int lastYear = rr.Max(r => (int)Col(rh, r, "year"));
            var fr = rr.Where(r => Str(rh, r, "nation") == "フランス" && (int)Col(rh, r, "year") == lastYear).ToList();
            Assert.True(fr.Count > 3, $"対照：仏の行が少ない（{fr.Count}）");
            var frW = sim.Nations.First(n => Instruments.NameOf(n.World) == "フランス").World;
            Assert.False(frW.Discovered[loco]);
            double needSum = fr.Sum(r => Col(rh, r, "needEnd"));
            var nrow = nr.Single(r => Str(nh, r, "nation") == "フランス" && (int)Col(nh, r, "year") == lastYear);
            var urow = nr.Single(r => Str(nh, r, "nation") == "イギリス" && (int)Col(nh, r, "year") == lastYear);
            Assert.Equal("0", Str(nh, nrow, "railGateFlag"));
            Assert.Equal("1", Str(nh, urow, "railGateFlag"));
            Assert.True(needSum > 0, "自国が未発見・世界が発見済みの仏の needEnd が全て 0（門の写しが自国の発見を読んでいる）");
            var laid = fr.Where(r => Col(rh, r, "monthsCount") > 0).ToList();
            Assert.True(laid.Count > 0, "対照：仏に敷きの月のある州が無い（エンジンの門が開いていない）");
            Assert.Equal(0.0, laid.Sum(r => Col(rh, r, "gnOutViol")));
            Assert.Contains(laid, r => double.IsFinite(Col(rh, r, "needUsedShareEnd")) && Col(rh, r, "needUsedShareEnd") > 0);
            Assert.Equal("1", Str(nh, nrow, "railGateWorldFlag"));
            Assert.Equal("1", Str(nh, urow, "railGateWorldFlag"));
            // 年の終わりの在庫の列＝走らせた後の盤面の州の在庫の和（試験が自分で足す）
            var c = frW.Coef; double sr = 0, sl = 0;
            foreach (var r in frW.Regions) { sr += r.Markets[c.RailGoodId].Stock; sl += r.Markets[c.LocoGoodId].Stock; }
            Near(sr, Col(nh, nrow, "railGoodStockEnd")); Near(sl, Col(nh, nrow, "locoStockEnd"));
            Assert.True(sr + sl > 0, "対照：仏の線路の財と機関車の在庫が 0");
            // 商船の注文と買い：欲しい量＝買えた量＋金が足りない＋州に在庫が無い・買えた量＝帆船＋汽船
            Assert.All(nr, r =>
            {
                double Ship(string k) => Col(nh, r, k);
                double got = Ship("shipReservedCapPerYear"), want = Ship("shipWantCapPerYear");
                Assert.True(Math.Abs(got + Ship("shipShortMoneyCapPerYear") + Ship("shipShortStockCapPerYear") - want) <= 1e-6 * Math.Max(1.0, want), $"船の買いの行き先の和が欲しい量 {want} に合わない");
                Assert.True(Math.Abs(Ship("shipBoughtSailCapPerYear") + Ship("shipBoughtSteamCapPerYear") - got) <= 1e-6 * Math.Max(1.0, got), $"帆船と汽船の和が買えた量 {got} に合わない");
            });
            Assert.Contains(nr, r => Col(nh, r, "shipReservedCapPerYear") > 0);
            Assert.All(nr, r => { Assert.True(Col(nh, r, "railGoodProducedQtyPerYear") >= 0); Assert.True(Col(nh, r, "locoImportQtyPerYear") >= 0); });
            Assert.Equal(new[] { "railGateWorldFlag", "railGoodProducedQtyPerYear", "locoImportQtyPerYear", "railGoodStockEnd", "locoStockEnd", "shipCapacityEnd", "shipFillShare", "inlandPotentialShare", "targetMonthMinMaxShare", "throttleMeanShare", "portGateOpenCount", "throttleInlandMeanShare", "throttlePortMeanShare", "shipTargetIndex", "landHaulKmIndex", "freightLandInNationMonthShareWeightedGoldPerYear", "shipWantCapPerYear", "shipOrderCapPerYear", "shipReservedCapPerYear", "shipShortMoneyCapPerYear", "shipShortStockCapPerYear", "shipBoughtSailCapPerYear", "shipBoughtSteamCapPerYear", "shipPowerSailTimeEnd", "shipSteamMultEnd", "seaPotentialWeightEnd", "seaHaulKmIndex", "seaPortWaitShareEnd", "shipPaidPerYear", "sailInlandRegionMonths", "sailInlandLowRegionMonths", "sailInlandHighRegionMonths", "sailPortRegionMonths", "sailPortLowRegionMonths", "sailPortHighRegionMonths", "sailFellRegionMonths", "sailFellOrderPerStockSum", "crewWantLaborPerYear", "crewGotLaborPerYear", "crewPaidPerYear", "crewFillShareEnd", "freightReceivedSeaGoldPerYear" }, nh[^42..]);   // (1716) c212ts 末に海運の 2 列を足した・(1881) c260tt 末に目標の機構の 4 列を足した
        }
        finally { restore(); }
    }

    /// <summary>
    /// (1489) c162tr：門の写し 3 か所（trnation_s の railGateWorldFlag・trrail_s の needEnd・RailMonth の目標）は、世界の発見の和も未発見なら閉じる。
    /// (1485) で旗 0 の行を消した後、写しを "1" に固定しても全ての試験が緑だった穴の番人。事前登録 measurements/m1489_20261201_prereg_tr.txt。
    /// 盤面：毎四半期の後に全ての国の機関車の行を未発見に置き、世界の和の行を worldKnows に置く（偽＝門は閉じる・真＝対照）。期待は置いた盤面の字で、計器の関数を呼び直さない。
    /// RailMonth の目標は外から読めない＝走らせた後の盤面で作り、need 0 の Pre を呼んで NeedUsedShare（目標 0 なら NaN・目標＞0 なら 0）と gnOutViol を読む。
    /// 突然変異 μ1・μ2・μ2b（scripts/instruments/c162tr/mut.py）：写しを開いた側に固定 → 赤。
    /// </summary>
    [Fact]
    public void 線路の門の写しは世界の和も未発見なら閉じ_対照の世界の和が発見済みなら開く()
    {
        int loco = Discovery.LocomotiveRow;
        foreach (bool worldKnows in new[] { false, true })
        {
            void Force(MultiNationSim s, int q)
            {
                foreach (var n in s.Nations)
                {
                    n.World.Discovered[loco] = false;
                    if (n.World.WorldDiscovered is { } wd) wd[loco] = worldKnows;
                }
            }
            var (dir, sim, restore) = Run(quarters: 4, afterStep: Force);
            try
            {
                string P(string f) => System.IO.Path.Combine(dir, f + "_s1789.tsv");
                var (rh, rr) = Table(P("trrail"));
                var (nh, nr) = Table(P("trnation"));
                int lastYear = rr.Max(r => (int)Col(rh, r, "year"));
                var rail = rr.Where(r => (int)Col(rh, r, "year") == lastYear).ToList();
                var nat = nr.Where(r => (int)Col(nh, r, "year") == lastYear).ToList();
                Assert.True(nat.Count >= 4 && rail.Count > 12, $"対照：行が少ない（国 {nat.Count}・州 {rail.Count}）");
                foreach (var n in sim.Nations) { Assert.False(n.World.Discovered[loco]); Assert.NotNull(n.World.WorldDiscovered); Assert.Equal(worldKnows, n.World.WorldDiscovered![loco]); }
                Assert.All(nat, r => Assert.Equal("0", Str(nh, r, "railGateFlag")));   // 自国の発見は両方の盤面で未発見
                Assert.All(nat, r => Assert.Equal(worldKnows ? "1" : "0", Str(nh, r, "railGateWorldFlag")));
                double needSum = rail.Sum(r => Col(rh, r, "needEnd"));
                if (worldKnows) Assert.True(needSum > 0, "対照：世界の和が発見済みなのに needEnd が全て 0");
                else Assert.All(rail, r => Assert.Equal(0.0, Col(rh, r, "needEnd")));
                var frW = sim.Nations.First(n => Instruments.NameOf(n.World) == "フランス").World;
                var rm = new Instruments.RailMonth(frW, frW.Coef);
                long viol = 0; int seen = 0;
                foreach (var r in frW.Regions)
                {
                    var a = Instruments.RailOf(r); a.Clear();
                    rm.Pre(r, 0.0);
                    Assert.True(a.Months == 1, "対照：Pre が走っていない");
                    if (worldKnows) Assert.Equal(0.0, a.NeedUsedShare);
                    else Assert.True(double.IsNaN(a.NeedUsedShare), $"世界の和も未発見なのに RailMonth の目標が正（NeedUsedShare {a.NeedUsedShare:R}・州 {r.Name}）");
                    viol += a.GnOutViol; seen++;
                    a.Clear();
                }
                Assert.True(seen > 3, $"対照：仏の州が少ない（{seen}）");
                if (worldKnows) Assert.True(viol > 0, "対照：目標が正なら need 0 は〈目標×産出の比〉と合わない州がある");
                else Assert.Equal(0L, viol);
            }
            finally { restore(); }
        }
    }

    /// <summary>
    /// (1485) c161tb：portch_s の陸の倍率（fareLandNewIndex÷landKmNew）は、州の線路の道（旗 RailByRegion は (1702) で焼き込み済み）では清算と同じ州の線路の率 φ を読む（自国の発見の門は読まない）。
    /// 盤面：年の終わりの四半期の書き出しの前に、仏の機関車の行を未発見・英を発見済みに置き、仏の内陸の 1 州（水の地形でない）に線路を need より十分多く置き、他の全ての州の線路を 0 に置く。
    /// 期待は試験が係数から自分で数える：線路 0 の州＝馬の地形の費用（水は水の費用）×LandSeaCostRatio（英の州も＝発見済みでも線路が無ければ馬）・
    /// 線路を置いた州＝線路の地形の費用×RailCostFraction×LandSeaCostRatio（自国が未発見でも線路があれば線路の率）。2 列（旧の港・使う港）は同じ倍率。
    /// 突然変異 μ4（scripts/instruments/c161tb/mut.py）：写しを旧の式（自国の発見）へ戻す → 赤。口 POB_TB_KEEP があれば表を判定の前に写す（検算の台本の材料）。
    /// </summary>
    [Fact]
    public void portch_sの陸の倍率は州の線路の率を読み_自国の発見では下がらない()
    {
        int loco = Discovery.LocomotiveRow;
        string? railed = null;
        void Force(MultiNationSim s, int q)
        {
            if (q != 3) return;
            foreach (var n in s.Nations)
            {
                var w = n.World; string nat = Instruments.NameOf(w);
                w.Discovered[loco] = nat == "イギリス";
                foreach (var r in w.Regions) r.RailTrack = 0;
                if (nat != "フランス") continue;
                foreach (var r in w.Regions)
                {
                    if (r.IsPort || r.Terrain == Terrain.WaterMajor || r.Terrain == Terrain.WaterMinor) continue;
                    var cc = Climate.CityCoord(r.Name);
                    if (cc.Lat == 0 && cc.Lon == 0) continue;
                    railed = r.Name; r.RailTrack = 1e15; break;
                }
            }
        }
        static double Horse(Coefficients c, Region r)
        {
            int ti = (int)r.Terrain;
            if (r.Terrain == Terrain.WaterMajor && c.TerrainWaterMajorCost > 0) return c.TerrainWaterMajorCost;
            if (r.Terrain == Terrain.WaterMinor && c.TerrainWaterMinorCost > 0) return c.TerrainWaterMinorCost;
            return c.TerrainHorseCost[ti];
        }
        var (dir, sim, restore) = Run(quarters: 4, afterStep: Force);
        try
        {
            string P(string f) => System.IO.Path.Combine(dir, f + "_s1789.tsv");
            if (Environment.GetEnvironmentVariable("POB_TB_KEEP") is { Length: > 0 } keep)
            {
                System.IO.Directory.CreateDirectory(keep);
                foreach (string f in new[] { "portch", "trrail", "trnation" }) System.IO.File.Copy(P(f), System.IO.Path.Combine(keep, f + "_s1789.tsv"), true);
            }
            Assert.NotNull(railed);
            var (h, rows) = Table(P("portch"));
            int lastYear = rows.Max(r => (int)Col(h, r, "year"));
            int zeroFr = 0, zeroUk = 0, railedRows = 0;
            foreach (var row in rows.Where(r => (int)Col(h, r, "year") == lastYear))
            {
                string nat = Str(h, row, "nation");
                if (nat != "フランス" && nat != "イギリス") continue;
                var w = sim.Nations.First(n => Instruments.NameOf(n.World) == nat).World; var c = w.Coef;
                var reg = w.Regions.First(x => x.Name == Str(h, row, "region"));
                double km = Col(h, row, "landKmNew");
                if (!(km > 0) || !double.IsFinite(km)) continue;
                double k = Col(h, row, "fareLandNewIndex") / km;
                if (nat == "フランス" && reg.Name == railed)
                {
                    Assert.False(w.Discovered[loco]);
                    Near(c.TerrainRailCost[(int)reg.Terrain] * c.RailCostFraction * c.LandSeaCostRatio, k);
                    railedRows++;
                }
                else
                {
                    Assert.Equal(0.0, reg.RailTrack);
                    Near(Horse(c, reg) * c.LandSeaCostRatio, k);
                    if (nat == "イギリス") { Assert.True(w.Discovered[loco]); zeroUk++; } else zeroFr++;
                }
                double kmOld = Col(h, row, "landKmOld");
                if (kmOld > 0 && double.IsFinite(kmOld)) Near(k, Col(h, row, "fareLandOldIndex") / kmOld);
            }
            Assert.Equal(1, railedRows);
            Assert.True(zeroFr >= 2 && zeroUk >= 2, $"対照：線路 0 の州の行が少ない（仏 {zeroFr}・英 {zeroUk}）");
        }
        finally { restore(); }
    }

    /// <summary>(1477) railGoodProducedQtyPerYear の蓄え＝月の輸送の段の頭で読んだ、国の全ての州の線路の財の LastProduced の和（手で置いた値・2 か月ぶん）。</summary>
    [Fact]
    public void 線路の財の産出の蓄えは月の頭の州の欄の和を月ごとに足す()
    {
        var sim = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World; var c = w.Coef;
        Assert.True(w.Regions.Count >= 2);
        foreach (var r in w.Regions) r.Markets[c.RailGoodId].LastProduced = 0;
        w.Regions[0].Markets[c.RailGoodId].LastProduced = 3; w.Regions[1].Markets[c.RailGoodId].LastProduced = 4;
        w.Regions[0].Markets[c.LocoGoodId].LastProduced = 100;   // 別の財は数えない
        Assert.Equal(0.0, Instruments.RailGoodProducedAcc(w));
        Instruments.RailMonthBegin(w, c);
        w.Regions[1].Markets[c.RailGoodId].LastProduced = 10;
        Instruments.RailMonthBegin(w, c);
        Assert.Equal(3.0 + 4.0 + 3.0 + 10.0, Instruments.RailGoodProducedAcc(w), 12);
    }

    /// <summary>(1477) locoImportQtyPerYear の蓄え＝越境の機関車の成約の量だけ（国内の機関車・越境の別の財は数えない）。成約の受け口を手で 3 回呼ぶ。</summary>
    [Fact]
    public void 機関車の輸入の蓄えは越境の機関車の成約の量だけを足す()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World; var c = fr.Coef;
        var rt = default(Instruments.TrRoute);
        string name = Instruments.NameOf(fr);
        Assert.Equal(0.0, Instruments.LocoImportAcc(sim.Market, name));
        Instruments.TradeDeal(sim.Market, fr, uk, uk.Regions[0], fr.Regions[0], 1.0, 5.0, 10.0, 0.0, rt, true, 0.0, 0.0, c.LocoGoodId);    // 越境の機関車
        Instruments.TradeDeal(sim.Market, fr, fr, fr.Regions[1], fr.Regions[0], 1.0, 7.0, 10.0, 0.0, rt, false, 0.0, 0.0, c.LocoGoodId);   // 国内の機関車
        Instruments.TradeDeal(sim.Market, fr, uk, uk.Regions[0], fr.Regions[0], 1.0, 9.0, 10.0, 0.0, rt, true, 0.0, 0.0, c.RailGoodId);    // 越境の線路の財
        Assert.Equal(5.0, Instruments.LocoImportAcc(sim.Market, name), 12);
        Assert.Equal(0.0, Instruments.LocoImportAcc(sim.Market, Instruments.NameOf(uk)), 12);
    }
}
