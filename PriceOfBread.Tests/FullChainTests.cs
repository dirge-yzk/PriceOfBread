using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

public class FullChainTests
{
    private static Scenario Full(ulong s) => new() { Seed = s, Kind = ScenarioKind.FullChain };

    private static double OutputOf(Region r, int goodId)
    {
        double o = 0;
        foreach (var p in r.Producers) if (p.GoodId == goodId) o += p.Output;
        return o;
    }

    [Fact]
    public void 全50財がロードされ放置で破綻せず基礎貨幣を保存する()
    {
        var sim = new Simulation(Full(1), new NullAgent());
        Assert.Equal(117, sim.World.Regions[0].Goods.Count);   // fx/tin 錫鉱を消して 118→117   // (2001) c288sk 119→118＝蒸留酒を酒へ畳んだ   // (1873) c258dg 121→119＝クロムとダイナマイトを消した（ダイナマイトは火薬の製法へ畳んだ）   // (1789) c235el 122→121＝送電網を消した（電化インフラは国家世界だけの役務＝小さい世界には元から無い）   // ★2026-10-25 (550)：121→122＝建造物を足した（作り手は旗 0 で置かない＝下の生産者の数は動かない）   // ★2026-10-23 (493)：120→121＝ソーダ灰を足した（化学薬品を硫酸とソーダ灰に割った）   // ★2026-09-30 (129)：119→120＝金鶏樹皮を戻した（作者裁定 2026-09-30）   // ★2026-09-30 段1（財の削減）：130→119＝11財を畳んだ（金鶏樹皮・茶葉・コーヒー豆・コークス・パルプ・機械部品・工具・発電機・包帯・精密工作機械・戦闘機）   // ★2026-09-04：129→130＝冷蔵庫（作者提案の冷蔵＝消費財かつ生肉の遠距離輸送を開く財）     // ＋1934拡張E2/E3の6財（飛行機・戦闘機・自動車・化学兵器・新聞・ラジオ＝2026-07-19）。上下水道/電化インフラはService＝国家世界のみ
        // ★2026-09-06：126→127＝E-13 再開で黄鉄鉱法（化学薬品の第2レシピ）を点火＝フルチェーンにも1件。代替レシピの注入は AddAlternateRecipes（構築経路）へ移した（同日）。
        Assert.Equal(128 + 1 + 11 + 5, sim.World.Regions[0].Producers.Count);   // fx/tin 129→128＝錫の鉱山を消した   // (2087) c309wp 128→129＝家内工業の紙を足した   // (2080) c308lm 127→128＝家内工業の製材を足した   // (2001) c288sk 129→127＝蒸留酒の既定の作り手と家内工業の行を消した（鍵つきの〈麦の蒸留〉は小さい世界の構築に入らない）   // (1873) c258dg 131→129＝クロムとダイナマイトの既定の作り手を消した（代わりの製法の 11 は、クロムなめしが消えて火薬〈ダイナマイト〉が入った＝同じ数）   // (1789) c235el 132→131＝送電網の既定の作り手を消した（財ごと消した・台帳 A070）   // (1251) +11＝植民地財 11 品目（茶・コーヒー・香辛料・アヘン・生ゴム・パーム油・象牙・サトウキビ・カカオ・グアノ・金鶏樹皮）の生産者（単一国も多国と同じ道＝代金なしの補充の枝は消した）   // 132 本（既定の行・並存レシピ・家内工業の行ほか）＋鋳鉄の機械 1 本（各州）＋建造物の作り手 5 本（旗 BuildingGoodBundle 既定 1＝木造〔既定〕＋煉瓦造・鋳鉄の骨組み・鋼の骨組み・鉄筋コンクリート造）。数の経緯（(169)(418)(493)(536)(555) ほか）は実装ログ。
        // (1251) 植民地財は品目ごとに生産者（投入は役務＝労働だけの一次産品）が 1 本ずつ＝旧の構築は 0 本で、在庫を代金なしに補充していた。
        int colonialGoods = 0;
        foreach (var g in sim.World.Regions[0].Goods)
        {
            if (g is null || !g.IsColonial) continue;
            colonialGoods++;
            int rgo = 0;
            foreach (var p in sim.World.Regions[0].Producers) if (p.GoodId == g.Id) { rgo++; Assert.All(p.Inputs, i => Assert.Equal(GoodTier.Service, Catalog.Goods[i.GoodId].Tier)); }
            Assert.Equal(1, rgo);
        }
        Assert.Equal(11, colonialGoods);

        double base0 = sim.World.BaseMoney.Value;
        var ex = Record.Exception(() => sim.Run(400));
        Assert.Null(ex);   // §11.6（保存・境界）が全ティックで保持
        // 基礎貨幣の変化＝累積貿易流入（植民地輸入の対外流出を含む）
        Assert.True(Math.Abs(sim.World.BaseMoney.Value - base0 - sim.World.CumulativeTradeFlow.Value - sim.World.CumulativeGoldMinted.Value - sim.World.CumulativeFiatIssued.Value) < 1e-3 * base0, "基礎貨幣保存の破れ");
    }

    [Fact]
    public void 基本消費財の連鎖は機能する()   // パン（麦→小麦粉→パン）と衣料（綿花→綿布→衣料）は生産される
    {
        var sim = new Simulation(Full(1), new NullAgent());
        sim.Run(400);
        var r = sim.World.Regions[0];
        Assert.True(OutputOf(r, Catalog.BreadId) > 0, "パンが生産されていない（麦→小麦粉→パンの連鎖が機能していない）");
        Assert.True(OutputOf(r, Catalog.ClothingId) > 0, "衣料が生産されていない（綿花→綿布→衣料の連鎖が機能していない）");
    }

    [Fact]
    public void 鋳造で基礎貨幣が増えても保存則は保たれる()   // #10 金鉱→貨幣供給：鋳造は CumulativeGoldMinted を介した正当な基礎貨幣の増加源
    {
        var sim = new Simulation(Full(1), new NullAgent());
        // ★(843) 造幣の旗 2 本（MintPriceFloorGate・StandardMetalMintGate）を焼き込んだ＝旧・産出比例経路の番人は**自由鋳造（床）の盤面**へ移した：
        //   既定の通貨制度は不換（造幣局は何も買わない）なので、金本位を置く＝造幣局が本位金属（金鉱）を買い、鋳造で基礎貨幣が増える。
        // (846) 鋳造の経路（変異で確かめた・measurements/m846_20261105/mut_summary.txt）：この盤面の鋳造は自由鋳造の床の枝（Simulation.MintGold の `m.Price > parity && !atMarket` を通る在庫の買い上げ）で起きている。
        //   市場買い（atMarket）の枝を外しても緑・床の枝を外すと赤（鋳造が一度も発生していない）・鋳造の記帳（World の Outside.Mint）を外すと赤（貨幣保存の破れ）。〈市場買いでしか起きていない〉疑い（(843) の反証役 ③）は当たらなかった。
        sim.World.MonetaryLaw = MonetaryStandardLaw.Gold;
        double base0 = sim.World.BaseMoney.Value;
        var ex = Record.Exception(() => sim.Run(400));
        Assert.Null(ex);   // §11.6（保存・境界）が鋳造を含めて全ティックで保持（GoodsBalance/MoneyConservation/NonNegative）
        // 基礎貨幣の変化＝累積貿易流入＋累積鋳造（鋳造が新たな増加源）
        Assert.True(Math.Abs(sim.World.BaseMoney.Value - base0 - sim.World.CumulativeTradeFlow.Value - sim.World.CumulativeGoldMinted.Value) < 1e-3 * Math.Max(1.0, base0), "鋳造込みの基礎貨幣保存の破れ");
        Assert.True(sim.World.CumulativeGoldMinted.Value > 0, "鋳造が一度も発生していない（金鉱の産出/在庫が無い？）");
    }

    [Fact]
    public void 蒸気機関のレシピは発見で開き未発見なら石炭を焚かず保存則を保つ()   // 蒸気＝労働力の並存レシピ「蒸気機関」：未発見の国は石炭を焚かない（1789年の時代錯誤を解消）、発見の後も保存則
    {
        // (1750) c223se 工場の蒸気動力の倍（EnergyPerOutput・SteamBoost）を消した＝蒸気動力は労働力の並存レシピ「蒸気機関」（蒸気機関の財と石炭を投入に持つ）だけ。
        //   旧の〈発見の後は石炭の総需要が上がる〉は倍が払う石炭の量だった（採算は並存レシピの値段の比べで決まる＝発見の後に必ず上がるとは言えない）ので、
        //   〈未発見なら蒸気機関のレシピは能力も産出も 0＝石炭を焚かない〉と〈発見の後も保存則〉の 2 つへ書き換えた。
        // 蒸気機関が未発見（★2026-10-01 (150)：蒸気動力の門＝発見の表の「蒸気機関」の行・旧＝技術水準の時計 SteamTechOnset）
        //   （単独の世界も四半期末に判定する＝製法の必要性の半分点を無限にして開かない盤面にする）
        //   全 50 財の盤面（FullChain）には労働力の並存レシピが無い＝門の 2 つの盤面は仏の盤面で見る（8 四半期）。保存則は従来どおり全 50 財の盤面で 200 四半期。
        var lockedSim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent());
        lockedSim.World.Discovered[Discovery.SteamRow] = false;   // 蒸気機関が未発見
        lockedSim.World.Coef.DiscoveryNeedHalfProcess = double.PositiveInfinity;   // 単独の世界の四半期の判定でも開かない（製法の必要性0＝技術力だけでは門に届かない）
        lockedSim.Run(8);
        var lockedSteam = lockedSim.World.Regions.SelectMany(r => r.Producers).Where(p => p.GoodId == Catalog.LaborId && p.RecipeName == "蒸気機関").ToList();
        Assert.NotEmpty(lockedSteam);
        Assert.All(lockedSteam, p => Assert.True(p.Output == 0 && p.Capacity == 0, $"未発見なのに蒸気機関のレシピが動いた（産出 {p.Output}・能力 {p.Capacity}）"));

        // 蒸気機関を発見済み（技術水準に依らない＝NullAgentで技術が伸びなくても開く）：蒸気機関のレシピの門が開き、保存則を保つ
        var steamSim = new Simulation(Full(1), new NullAgent());
        steamSim.World.Discovered[Discovery.SteamRow] = true;   // 蒸気機関を発見済み
        double base0 = steamSim.World.BaseMoney.Value;
        var ex = Record.Exception(() => steamSim.Run(200));
        Assert.Null(ex);   // §11.6（保存・境界）が全ティックで保持
        Assert.True(Math.Abs(steamSim.World.BaseMoney.Value - base0 - steamSim.World.CumulativeTradeFlow.Value - steamSim.World.CumulativeGoldMinted.Value) < 1e-3 * Math.Max(1.0, base0), "蒸気機関の発見済みの全 50 財の盤面で基礎貨幣保存の破れ");
        var openSim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent());
        openSim.World.Discovered[Discovery.SteamRow] = true;
        var openEx = Record.Exception(() => openSim.Run(8));
        Assert.Null(openEx);   // 蒸気機関のレシピが開いた盤面でも §11.6（保存・境界）が全ティックで保持
        var openSteam = openSim.World.Regions.SelectMany(r => r.Producers).Where(p => p.GoodId == Catalog.LaborId && p.RecipeName == "蒸気機関").ToList();
        Assert.Contains(openSteam, p => p.Capacity > 0);   // 発見で門が開く（採算の比べで産出するかは値段しだい）
    }

    [Fact]
    public void 同一シードで全50財チェーンは決定論的()
    {
        var a = new Simulation(Full(2), new NullAgent());
        var b = new Simulation(Full(2), new NullAgent());
        a.Run(200);
        b.Run(200);
        Assert.Equal(a.World.Regions[0].Markets[Catalog.IronId].Price, b.World.Regions[0].Markets[Catalog.IronId].Price);
        Assert.Equal(a.World.TotalMoney, b.World.TotalMoney);
    }

    // ★2026-09-30 段1（財の削減＝設計 docs/202609/20260928/20260928_財の削減_連鎖の深さの撤去_設計 §3・作者裁定 2026-09-28／09-29）の番人。
    [Fact]
    public void 畳んだ財はカタログに無く畳み先が引き継ぐ()
    {
        string[] folded = ["茶葉", "コーヒー豆", "コークス", "パルプ", "機械部品", "工具", "発電機", "包帯", "精密工作機械", "飛行機", "戦闘機"];   // ★2026-09-30 (129)：金鶏樹皮は戻した（下の番人）
        foreach (var n in folded) Assert.DoesNotContain(Catalog.Goods, g => g.Name == n);
        for (int i = 0; i < Catalog.Goods.Length; i++) Assert.Equal(i, Catalog.Goods[i].Id);   // 墓石でなく詰めた（作者裁定 Q7）＝id は 0..n−1
        foreach (int g in new[] { Catalog.TeaId, Catalog.CoffeeId })       // 採取の財へ畳んだ2財＝投入なし・植民地の気候ゲート（★2026-09-30 (129)：キニーネは本国の工場へ戻した）
        {
            Assert.Empty(Catalog.Goods[g].Inputs);
            Assert.True(Catalog.IsColonial(g) && Catalog.Goods[g].IsColonial, $"{Catalog.Goods[g].Name} が植民地の採取になっていない");
        }
        Assert.Equal("軍用機", Catalog.Goods[Catalog.MilitaryAircraftId].Name);
        // 残した財（作者裁定 2026-09-29「加工は畳まない」・Q4 蒸気機関・型の違う送電網ほか＝実装ログ (123)）
        foreach (var n in new[] { "サトウキビ", "葉煙草", "生ゴム", "金鶏樹皮", "羊毛", "銅鉱", "鉛鉱", "小麦粉", "飼料", "蒸気機関" })   // (1789) c235el 送電網は消した（台帳 A070・消えの番人は ElecInfraRemovalHydroTests の G1）
            Assert.Contains(Catalog.Goods, g => g.Name == n);
    }

    /// <summary>採取の財へ畳んだ2財の賦存は、畳む前の原料の賦存と同じ数（設計 §7 組2 の番人）。★2026-09-30 (129)：戻した金鶏樹皮は畳む前と同じ5か所。</summary>
    [Fact]
    public void 畳んだ採取の財の賦存は畳む前と同じ数()
    {
        static int Count(int gid)
        {
            int n = 0;
            foreach (var c in WorldData.Nations())
            {
                foreach (var p in c.Provinces) if (System.Array.IndexOf(p.Resources, gid) >= 0) n++;
                foreach (var col in c.InitialColonies) if (System.Array.IndexOf(col.Resources, gid) >= 0) n++;
            }
            return n;
        }
        Assert.Equal(8, Count(Catalog.TeaId));       // 旧 茶葉＝州5・初期の植民地3
        Assert.Equal(10, Count(Catalog.CoffeeId));   // 旧 コーヒー豆＝州2・初期の植民地8
        Assert.Equal(5, Count(Catalog.CinchonaBarkId));   // 金鶏樹皮＝初期の植民地5（★2026-09-30 (129)：(123) でキニーネの採取へ移した5か所を樹皮へ戻した）
        Assert.Equal(0, Count(Catalog.QuinineId));        // キニーネは採らない（本国の工場で樹皮から作る）
    }

    /// <summary>畳んだ中間財の下流は参照価格を保つ（コスト中立の換算＝作者方針 2026-08-01「既存の較正済み量に絡める」）。
    /// 値＝畳む前（2026-09-30 の goods.json）の参照価格。±0.5%（量の丸め3桁）。</summary>
    [Fact]
    public void 畳んだ中間財の下流は参照価格を保つ()
    {
        (int Id, double Rp)[] pins =
        [
            (Catalog.IronId, 1.4300), (Catalog.SteelId, 2.1760), (Catalog.MachineryId, 4.3150), (Catalog.SteamEngineId, 3.8963),
            (Catalog.PaperId, 1.3248), (Catalog.BreadId, 0.9770), (Catalog.PreservedMeatId, 2.1080), (Catalog.ApplianceId, 2.4122),   // パンと加工肉は (1569) S2a のデータの値（粉ひき・パン焼き・挽き 1.3＝紙の台本 c177s2/refprice_paper.py）・加工肉は (1917) c269mt の肉の値段のデータ（旧 0.9588＝紙の台本 c269mt/refprice_paper_mt.py）・畳みのコスト中立は他の財で見る
            (Catalog.ArtilleryId, 4.0965), (Catalog.ElectricityId, 1.2394), (Catalog.WatchId, 1.6748),   // (1789) c235el 火力の燃料を 0.47 倍にした＝電力 1.5721→1.3116・電化製品 3.1444→3.0147・ラジオ 2.8504→2.7720
            (Catalog.MachineGunId, 4.7188), (Catalog.DreadnoughtId, 12.1173), (Catalog.CombustionEngineId, 4.7325), (Catalog.HorseId, 0.8940),
            (Catalog.BicycleId, 2.7475), (Catalog.NewspaperId, 2.0671), (Catalog.RadioId, 2.6108), (Catalog.RefrigeratorId, 2.8885),
            // (2144) c324rs 作り方の量の 0.25 刻み（線 1）で費用中立の換算をやめた（設計 root1221_recipestep.md 3-10）＝外れた行は直した道具 c185s2/refprice_paper.py の値：鉄 1.4700→1.4300・機械 4.3948→4.3150・蒸気機関 3.7950→3.8963・紙 1.2000→1.3248・電化製品 3.0147→2.9645・電力 1.3116→1.2394・時計 1.8176→1.7933・機関銃 4.3110→4.2657・内燃機関 5.0348→4.7325・新聞 1.2055→1.2762・ラジオ 2.7720→2.7304・冷蔵庫 2.5627→2.5294
            // (2161) c330r2 線 2 の 0.25 刻みで外れた行（同じ道具の値）：パン 1.0040→0.9770・加工肉 2.2272→2.1080・時計 1.7933→1.6748・馬 0.9100→0.8940・新聞 1.2762→2.0671
            // (2173) c333r3 線 3 の 0.25 刻みで外れた行（同じ道具の値）：電化製品 2.9645→2.4122・機関銃 4.2657→4.7188・弩級戦艦 12.7277→12.1173・自転車 2.6629→2.7475・ラジオ 2.7304→2.6108・冷蔵庫 2.5294→2.8885
        ];
        var stage1 = Catalog.ComputeRefPrices(Catalog.Goods, []);   // (2431) 量の設計（手の順と手の比）は既定の作り方の鎖の上で書いた物＝作り方の表を空で渡した 1 段目で見る。1783 年の生きた順は RefPriceOpenRecipeTests
        foreach (var (id, rp) in pins)
            Assert.True(System.Math.Abs(stage1[id] / rp - 1.0) <= 0.005, $"{Catalog.Goods[id].Name}：参照価格（1 段目）{stage1[id]:F4}（畳む前 {rp:F4}）＝コスト中立が崩れた");
    }

    // ★2026-09-30 (129) 金鶏樹皮を戻す（作者裁定 2026-09-30＝財の削減 (123) で畳んだのを戻す・元の裁定 2026-09-29
    //   「加工は畳まない。植民地材→本国に輸送→加工の行程を飛ばすべきではない」）の番人。
    /// <summary>樹皮は植民地で採り（投入なし・気候ゲート）、キニーネは本国の工場で樹皮と化学薬品から作る（単離＝解禁の表の既定の行）。</summary>
    [Fact]
    public void 金鶏樹皮は植民地で採りキニーネは本国の工場で作る()
    {
        var bark = Catalog.Goods[Catalog.CinchonaBarkId];
        Assert.Empty(bark.Inputs);
        Assert.True(Catalog.IsColonial(Catalog.CinchonaBarkId) && bark.IsColonial, "金鶏樹皮が植民地の採取になっていない");
        Assert.Equal(-1, Catalog.DiscoveryRowOf(Catalog.CinchonaBarkId, ""));   // 樹皮を剥ぐのに発見は要らない（17世紀から）＝発見の表に行が無い
        var q = Catalog.Goods[Catalog.QuinineId];
        Assert.False(Catalog.IsColonial(Catalog.QuinineId) || q.IsColonial, "キニーネが植民地の採取に残っている（工程を飛ばす）");
        Assert.Contains(q.Inputs, i => i.GoodId == Catalog.CinchonaBarkId && i.QtyPerOutput > 0);
        Assert.Contains(q.Inputs, i => i.GoodId == Catalog.SulfuricAcidId && i.QtyPerOutput > 0);   // 単離＝酸とアルコールで抽出する化学の工程（製品は硫酸キニーネ＝酸）
        int iso = Catalog.DiscoveryRowOf(Catalog.QuinineId, "");   // 単離（ペルティエとカヴァントゥ 1820）＝(123) の R8 を工場のレシピへ戻した＝発見の表の既定の行（2026-10-01 段2A）
        Assert.True(iso >= 0 && Catalog.Discoveries[iso].Decade == 1820 && Catalog.Discoveries[iso].Field == DiscoveryField.Process, "キニーネの単離が発見の表の1820年代の製法でない");
    }

    /// <summary>単離の前は「樹皮の粉末」が橋になる（早期の橋＝解禁の門なし・化学薬品を使わない・同じ防護に単離より多くの樹皮）。
    /// 単離の後は参照価格で粉末が単離に負ける（史実＝単離の後20年ほどで硫酸キニーネが薬局から粉末を駆逐した）。</summary>
    [Fact]
    public void 単離の前は樹皮の粉末が橋になり単離の後は参照価格で負ける()
    {
        var sim = new MultiNationSim([NationConfig.Britain()], seed: 1);
        var r = sim.Nations[0].World.Regions[0];
        Producer? iso = null, powder = null;
        foreach (var p in r.Producers)
        {
            if (p.GoodId != Catalog.QuinineId) continue;
            if (p.RecipeName == "樹皮の粉末") powder = p; else if (string.IsNullOrEmpty(p.RecipeName)) iso = p;
        }
        Assert.NotNull(iso);
        Assert.NotNull(powder);
        Assert.Equal(Catalog.DiscoveryRowOf(Catalog.QuinineId, ""), iso!.DiscoveryRow);   // 単離は発見の門の後（2026-10-01 段2A＝発見の表の行）
        Assert.True(iso.DiscoveryRow >= 0, "単離に発見の門が無い");
        Assert.True(powder!.DiscoveryRow < 0, "樹皮の粉末に発見の門がある（単離の前の橋にならない）");
        Assert.DoesNotContain(powder.Inputs, i => i.GoodId == Catalog.SulfuricAcidId || i.GoodId == Catalog.SodaAshId);
        double BarkOf(Producer p) { double b = 0; foreach (var i in p.Inputs) if (i.GoodId == Catalog.CinchonaBarkId) b += i.QtyPerOutput; return b; }
        Assert.True(BarkOf(powder) > BarkOf(iso), $"粉末の樹皮 {BarkOf(powder)} が単離 {BarkOf(iso)} 以下＝効き目の低さが無い");
        // (2431) キニーネの参照は 1783 年に開いた粉末の費用そのものになった＝比べる相手は単離（既定）の作り方の費用
        double UnitOf(Producer p) { double u = Catalog.FactoryVa; foreach (var i in p.Inputs) u += i.QtyPerOutput * Catalog.RefPrices[i.GoodId]; return u; }
        double unit = UnitOf(powder), isoUnit = UnitOf(iso);
        Assert.True(unit > isoUnit, $"樹皮の粉末の単位費用 {unit:F3} が単離の単位費用 {isoUnit:F3} 以下＝単離の後も粉末が勝つ");
    }
}
