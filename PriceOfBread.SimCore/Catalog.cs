namespace PriceOfBread.SimCore;

public readonly record struct GoodDef(
    int Id, string Name, GoodTier Tier, double BaseNeed, double Elasticity, double Productivity, Input[] Inputs, bool IsColonial = false, bool NonTradeable = false, bool GrainChain = false,
    double Nutrition = -1,
    double WearRatePerMonth = double.NaN,
    GoodUse Use = GoodUse.Consumed,
    double DepositLaborMonths = 0,   // 1 つの州の鉱脈を技術 1・品位 1 で掘り尽くすのに要る延べ人手（千人月・鉱物だけ）：初めの量＝これ×作り手の生産性（Region.DepositInitial）。0＝尽きない（石灰石・珪砂・粘土）。鉱物でない財も 0（JSON に NaN を書けないので 0 で表す）
    string BaseRecipeName = "");   // 基本の作り方（鍵が空の作り手）の名＝表示の名の持ち主（(1991)）。製法の発見の行がある財（鋼・紙・キニーネ・肥料）は空＝口が行の名を返す

public enum GoodUse { Consumed, Held }

public static class Catalog
{
    private static Input I(int g, double q) => new(g, q);

    private static GoodDef[] LoadGoods()
    {
        var asm = typeof(Catalog).Assembly;
        string? name = System.Array.Find(asm.GetManifestResourceNames(), n => n.EndsWith("goods.json", System.StringComparison.Ordinal));
        if (name is null) return BuiltinGoods;
        using var s = asm.GetManifestResourceStream(name)!;
        return System.Text.Json.JsonSerializer.Deserialize<GoodDef[]>(s, WorldData.Options) ?? BuiltinGoods;
    }

    public static string Serialize() => System.Text.Json.JsonSerializer.Serialize(BuiltinGoods, WorldData.Options);

    private static readonly GoodDef[] BuiltinGoods =
    [
        new(IronOreId, "鉄鉱石",   GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 1000000),
        new(CoalId, "石炭",     GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 1000000),
        new(CopperOreId, "銅鉱",     GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 50000),
        new(LeadOreId, "鉛鉱",     GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 5000),
        new(GoldOreId, "金",       GoodTier.Intermediate, 0.0, 0.5, 2.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 5000),
        new(SulfurId, "硫黄",     GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 5000),
        new(SaltId, "塩",       GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.005),
        new(LimestoneId, "石灰石",   GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 0),
        new(SilicaSandId, "珪砂",     GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 0),
        new(ClayId, "粘土",     GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 0),
        new(CrudeOilId, "原油",     GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 50000),
        new(TimberId, "木",       GoodTier.Intermediate, 0.0, 0.5, 3.0, [], WearRatePerMonth: 0.03),
        new(CottonId, "綿花",     GoodTier.Intermediate, 0.0, 0.5, 2.6, [], WearRatePerMonth: 0.02),
        new(HempId, "麻",       GoodTier.Intermediate, 0.0, 0.5, 2.6, [], WearRatePerMonth: 0.02),
        new(SilkId, "生糸",     GoodTier.Intermediate, 0.0, 0.5, 2.2, [], WearRatePerMonth: 0.03),
        new(WheatId, "麦",       GoodTier.Intermediate, 0.0, 0.4, 2.6, [], GrainChain: true, WearRatePerMonth: 0.06),
        new(FruitId, "果実",     GoodTier.Intermediate, 0.0, 0.6, 2.4, [], WearRatePerMonth: 0.2),
        new(DyeId, "染料",     GoodTier.Intermediate, 0.0, 0.5, 2.5, [], WearRatePerMonth: 0.02),
        new(TobaccoLeafId, "葉煙草",   GoodTier.Intermediate, 0.0, 0.7, 2.3, [], WearRatePerMonth: 0.06),
        new(LivestockId, "畜産",     GoodTier.Intermediate, 0.0, 0.5, 2.4, [], WearRatePerMonth: 0.15),
        new(FishId, "漁獲",     GoodTier.Intermediate, 0.0, 0.6, 2.4, [], WearRatePerMonth: 0.2),

        new(RawRubberId, "生ゴム",   GoodTier.Intermediate, 0.0,  0.5, 2.2, [], true, WearRatePerMonth: 0.02),
        new(PalmOilId, "パーム油", GoodTier.Intermediate, 0.0,  0.5, 2.2, [], true, WearRatePerMonth: 0.03),
        new(IvoryId, "象牙",     GoodTier.Intermediate, 0.0,  0.9, 1.8, [], true, WearRatePerMonth: 0.005),
        new(SugarCaneId, "サトウキビ", GoodTier.Intermediate, 0.0, 0.6, 2.4, [], true, WearRatePerMonth: 0.1),
        new(CocoaId, "カカオ",   GoodTier.Intermediate, 0.0,  0.8, 2.0, [], true, WearRatePerMonth: 0.03),
        new(SpiceId, "香辛料",   GoodTier.Luxury,       0.05, 0.9, 2.0, [], true, WearRatePerMonth: 0.005),

        new(IronId, "鉄",       GoodTier.Intermediate, 0.0, 0.4, 2.0, [I(IronOreId,1.0), I(CoalId,0.75), I(LimestoneId,0.25)], WearRatePerMonth: 0.005, BaseRecipeName: "コークス製鉄"),
        new(SteelId, "鋼",       GoodTier.Intermediate, 0.0, 0.4, 1.9, [I(IronId,1.0), I(CoalId,0.75)], WearRatePerMonth: 0.005),
        new(CopperId, "銅",       GoodTier.Intermediate, 0.0, 0.4, 2.0, [I(CopperOreId,1.0), I(CoalId,0.75)], WearRatePerMonth: 0.005, BaseRecipeName: "石炭製銅"),
        new(LeadId, "鉛",       GoodTier.Intermediate, 0.0, 0.4, 2.0, [I(LeadOreId,1.0), I(CoalId,0.75)], WearRatePerMonth: 0.005, BaseRecipeName: "石炭製鉛"),
        new(CementId, "セメント", GoodTier.Intermediate, 0.0, 0.4, 2.2, [I(LimestoneId,0.75), I(ClayId,0.25), I(CoalId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "セメント窯"),
        new(GlassId, "ガラス",   GoodTier.Intermediate, 0.0, 0.4, 2.0, [I(SilicaSandId,0.75), I(LimestoneId,0.25), I(SodaAshId,0.25)], WearRatePerMonth: 0.005, BaseRecipeName: "ソーダガラス"),
        new(SulfuricAcidId, "硫酸", GoodTier.Intermediate, 0.0, 0.4, 1.8, [I(SulfurId,0.75), I(SaltpeterId,0.25), I(CoalId,0.5)], WearRatePerMonth: 0.03, BaseRecipeName: "鉛室法"),
        new(GunpowderId, "火薬",     GoodTier.Intermediate, 0.0, 0.4, 1.8, [I(SaltpeterId,0.75), I(SulfurId,0.25), I(TimberId,0.25)], WearRatePerMonth: 0.03, BaseRecipeName: "黒色火薬"),
        new(LumberId, "製材",     GoodTier.Intermediate, 0.0, 0.4, 2.2, [I(TimberId,1.0)], WearRatePerMonth: 0.02, BaseRecipeName: "製材所"),
        new(CottonClothId, "綿布",     GoodTier.Intermediate, 0.0, 0.4, 1.9, [I(CottonId,1.0)], WearRatePerMonth: 0.02, BaseRecipeName: "綿紡織"),
        new(CanvasId, "帆布",     GoodTier.Intermediate, 0.0, 0.4, 1.9, [I(HempId,1.0)], WearRatePerMonth: 0.02, BaseRecipeName: "麻紡織"),
        new(WoolId, "羊毛",     GoodTier.Intermediate, 0.0, 0.4, 2.2, [I(LivestockId,0.5)], WearRatePerMonth: 0.02, BaseRecipeName: "剪毛"),
        new(WoolenClothId, "毛織物",   GoodTier.Intermediate, 0.0, 0.4, 1.9, [I(WoolId,1.0)], WearRatePerMonth: 0.02, BaseRecipeName: "毛紡織"),
        new(SilkClothId, "絹織物",   GoodTier.Intermediate, 0.0, 0.4, 1.7, [I(SilkId,1.0)], WearRatePerMonth: 0.02, BaseRecipeName: "絹織り"),
        new(LeatherId, "革",       GoodTier.Intermediate, 0.0, 0.4, 2.0, [I(LivestockId,0.5), I(TimberId,0.25)], WearRatePerMonth: 0.02, BaseRecipeName: "なめし"),
        new(FlourId, "小麦粉",   GoodTier.Intermediate, 0.0, 0.4, 2.4, [I(WheatId,1.25)], GrainChain: true, WearRatePerMonth: 0.06, BaseRecipeName: "製粉"),
        new(MeatId, "肉",       GoodTier.Intermediate, 0.0, 0.4, 2.2, [I(LivestockId,2.25)], NonTradeable: true, WearRatePerMonth: 0.15, BaseRecipeName: "屠畜"),   // (1917) c269mt 歩留まり：生きた家畜から骨を除いた食べられる肉は 4〜4.5 割〈記憶：畜産の一般の値〉＝熱量の単位で 1÷0.45≒2.2（A095 ①②）・(2161) c330r2 0.25 刻みで 2.25
        new(SugarId, "砂糖",     GoodTier.Intermediate, 0.0, 0.4, 2.2, [I(SugarCaneId,1.0)], WearRatePerMonth: 0.02, BaseRecipeName: "甘蔗糖"),
        new(RubberId, "ゴム",     GoodTier.Intermediate, 0.0, 0.4, 1.8, [I(RawRubberId,1.0), I(SulfurId,0.25)], WearRatePerMonth: 0.02, BaseRecipeName: "加硫ゴム"),

        new(MachineryId, "機械",     GoodTier.Producer,     0.0, 0.4, 1.4, [I(SteelId,1.5), I(CopperId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "鋼の機械"),
        new(SteamEngineId, "蒸気機関", GoodTier.Producer,     0.0, 0.4, 1.4, [I(MachineryId,0.75), I(CoalId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "機械製の機関"),
        new(RailId, "線路",     GoodTier.Producer,     0.0, 0.4, 1.8, [I(SteelId,1.0)], WearRatePerMonth: 0.005, BaseRecipeName: "鋼レール"),

        new(ClothingId, "衣料",     GoodTier.Daily,        0.30, 0.6, 1.8, [I(CottonClothId,0.5), I(DyeId,0.25)], WearRatePerMonth: 0.02, BaseRecipeName: "綿衣料"),
        new(LuxuryClothingId, "高級衣料", GoodTier.Luxury,       0.10, 0.9, 1.5, [I(SilkClothId,0.5), I(WoolenClothId,0.25), I(FurId,0.25)], WearRatePerMonth: 0.02, BaseRecipeName: "仕立て"),
        new(FurnitureId, "家具",     GoodTier.Daily,        0.16, 0.6, 1.7, [I(LumberId,0.5), I(LeatherId,0.25)], WearRatePerMonth: 0.005, Use: GoodUse.Held, BaseRecipeName: "機械木工"),
        new(LuxuryFurnitureId, "高級家具", GoodTier.Luxury,       0.10, 0.9, 1.5, [I(LumberId,0.5), I(SilkClothId,0.25), I(FurId,0.25)], WearRatePerMonth: 0.005, Use: GoodUse.Held, BaseRecipeName: "布張り家具"),
        new(PaperId, "紙",       GoodTier.Daily,        0.10, 0.6, 1.8, [I(TimberId,1.25), I(SulfuricAcidId,0.125), I(SodaAshId,0.125)], WearRatePerMonth: 0.02),
        new(BreadId, "パン",     GoodTier.Staple,       0.55, 0.3, 2.0, [I(FlourId,1.0)], Nutrition: 1.0, WearRatePerMonth: 0.25, BaseRecipeName: "製パン"),
        new(PreservedMeatId, "加工肉",   GoodTier.Daily,        0.12, 0.5, 1.8, [I(MeatId,0.5), I(FlourId,0.25), I(SaltId,0.125)], Nutrition: 1.0, WearRatePerMonth: 0.06, BaseRecipeName: "塩漬け"),
        new(DriedFishId, "干物",     GoodTier.Daily,        0.10, 0.5, 1.9, [I(FishId,2.25), I(SaltId,0.125)], Nutrition: 1.0, WearRatePerMonth: 0.03, BaseRecipeName: "塩干し"),   // (1917) c269mt 歩留まり：丸の鱈から頭・内臓・骨を除いた身は 4〜5 割〈記憶：水産の一般の値〉＝漁獲 2.2（A095 ①②）・(2161) c330r2 0.25 刻みで 2.25
        new(CannedFoodId, "缶詰",     GoodTier.Daily,        0.10, 0.6, 1.7, [I(MeatId,0.5), I(IronId,0.25), I(SaltId,0.25)], Nutrition: 1.0, WearRatePerMonth: 0.005, BaseRecipeName: "肉の缶詰"),   // (1772) c229ra 作者 12-10 夕「缶詰にも栄養を加えよう」
        new(LiquorId, "酒",     GoodTier.Daily,        0.17, 0.67, 1.9, [I(WheatId,0.5)], WearRatePerMonth: 0.044, BaseRecipeName: "醸造所"),   // (2001) c288sk ビールと蒸留酒を畳んだ（台帳 A108 ②）：必要 0.12＋0.05・弾力と傷みは必要の重みの平均（0.6706・0.0438）・麦の蒸留は鍵つきの作り手へ
        new(WineId, "ワイン",   GoodTier.Luxury,       0.12, 0.9, 1.6, [I(FruitId,0.5), I(GlassId,0.25)], WearRatePerMonth: 0.005, BaseRecipeName: "ワイン醸造"),
        new(LampOilId, "灯油",     GoodTier.Daily,        0.10, 0.6, 1.9, [I(FishId,0.75)], WearRatePerMonth: 0.005, BaseRecipeName: "鯨油"),
        new(TobaccoId, "煙草",     GoodTier.Daily,        0.08, 0.7, 1.9, [I(TobaccoLeafId,1.0)], WearRatePerMonth: 0.03, BaseRecipeName: "刻み煙草"),
        new(LeatherGoodsId, "革製品",   GoodTier.Daily,        0.08, 0.6, 1.7, [I(LeatherId,0.5), I(FurId,0.25), I(DyeId,0.25)], WearRatePerMonth: 0.005, BaseRecipeName: "革細工"),
        new(PorcelainId, "陶磁器",   GoodTier.Daily,        0.07, 0.6, 1.7, [I(ClayId,0.5), I(SilicaSandId,0.25)], WearRatePerMonth: 0.005, BaseRecipeName: "窯業"),
        new(SoapId, "石鹸",     GoodTier.Daily,        0.08, 0.6, 1.8, [I(PalmOilId,0.5), I(SodaAshId,0.25)], WearRatePerMonth: 0.005, BaseRecipeName: "パーム油石鹸"),
        new(ChocolateId, "チョコレート", GoodTier.Luxury,   0.05, 0.9, 1.5, [I(CocoaId,0.5), I(SugarId,0.5)], WearRatePerMonth: 0.03, BaseRecipeName: "製菓"),
        new(TeaId, "茶",       GoodTier.Daily,        0.07, 0.8, 2.2, [], true, WearRatePerMonth: 0.03),
        new(CoffeeId, "コーヒー", GoodTier.Daily,        0.07, 0.8, 2.2, [], true, WearRatePerMonth: 0.03),
        new(WaterproofClothId, "防水布",   GoodTier.Daily,        0.05, 0.7, 1.6, [I(RubberId,0.5), I(CottonClothId,0.5)], WearRatePerMonth: 0.02, BaseRecipeName: "ゴム引き"),
        new(MedicineId, "医薬品",   GoodTier.Daily,        0.108, 0.6, 1.6, [I(FruitId,0.25)], WearRatePerMonth: 0.03, BaseRecipeName: "生薬"),   // (2119) c318md 生薬＝果実だけ・(2132) c322mf 果実の量は物の量 0.25（旧の作り方〈製薬〉の果実 0.3 を台帳 A120 の 0.25 刻みへ寄せた・化学の分の値打ちは受け継がない＝費用を変えない置き換え 1.3741 をやめた・MedicineHerbalRecipeTests.A2 が量と値段の式を番する）
        new(QuinineId, "キニーネ", GoodTier.Daily,        0.04, 0.7, 1.6, [I(CinchonaBarkId,0.5), I(SulfuricAcidId,0.25)], WearRatePerMonth: 0.03),
        new(ApplianceId, "電化製品", GoodTier.Luxury,       0.10, 0.9, 1.3, [I(ElectricityId,0.5), I(MachineryId,0.25), I(CopperId,0.25)], WearRatePerMonth: 0.005, Use: GoodUse.Held, BaseRecipeName: "電機組立"),

        new(ArtilleryId, "火砲",     GoodTier.Producer,     0.0,  0.4, 1.3, [I(SteelId,1.0), I(MachineryId,0.363)], WearRatePerMonth: 0.005, BaseRecipeName: "鋼の砲"),
        new(RifleId, "小銃",     GoodTier.Producer,     0.0,  0.4, 1.4, [I(SteelId,0.6), I(LumberId,0.4)], WearRatePerMonth: 0.005, BaseRecipeName: "後装銃"),
        new(AmmunitionId, "弾薬",     GoodTier.Producer,     0.0,  0.4, 1.5, [I(GunpowderId,0.5), I(LeadId,0.25), I(CopperId,0.25)], WearRatePerMonth: 0.005, BaseRecipeName: "薬莢詰め"),
        new(SailingShipId, "帆船",     GoodTier.Producer,     0.0,  0.4, 1.4, [I(LumberId,1.0), I(CanvasId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "木造船"),
        new(SteamshipId, "汽船",     GoodTier.Producer,     0.0,  0.4, 1.3, [I(SteamEngineId,0.5), I(LumberId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "蒸気造船"),
        new(WarshipId, "軍艦",     GoodTier.Producer,     0.0,  0.4, 1.2, [I(SailingShipId,1.0), I(ArtilleryId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "帆走軍艦"),
        new(ElectricityId, "電力",     GoodTier.Producer,     0.0,  0.4, 1.4, [I(MachineryId,0.125), I(CoalId,0.5)], NonTradeable: true, WearRatePerMonth: 1.0, BaseRecipeName: "石炭火力"),   // (1789) c235el 石炭 0.9→0.42（火力 3 本を同じ比 0.467 で縮めた・習熟のある世界の平均＝台帳 A072）
        new(LocomotiveId, "機関車",   GoodTier.Producer,     0.0,  0.4, 1.3, [I(SteamEngineId,0.5), I(SteelId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "蒸気機関車"),
        new(JewelryId, "宝飾",     GoodTier.Luxury,       0.09, 1.0, 1.4, [I(GoldOreId,0.25), I(SilverId,0.25), I(GlassId,0.25)], WearRatePerMonth: 0.005, Use: GoodUse.Held, BaseRecipeName: "金銀細工"),
        new(WatchId, "時計",     GoodTier.Luxury,       0.09, 1.0, 1.4, [I(GoldOreId,0.25), I(SilverId,0.25), I(MachineryId,0.25)], WearRatePerMonth: 0.005, Use: GoodUse.Held, BaseRecipeName: "時計製造"),
        new(InstrumentId, "楽器",     GoodTier.Luxury,       0.04, 1.0, 1.4, [I(LumberId,0.5), I(IvoryId,0.25)], WearRatePerMonth: 0.005, Use: GoodUse.Held, BaseRecipeName: "楽器製作"),
        new(OpiumId, "アヘン",   GoodTier.Luxury,       0.02, 0.8, 2.0, [], true, WearRatePerMonth: 0.005),

        new(LaborId, "労働力",   GoodTier.Service,      0.0,  0.5, 1.0, [],          NonTradeable: true, WearRatePerMonth: 1.0, BaseRecipeName: "人力"),
        new(EducationId, "教育",     GoodTier.Service,      0.06, 0.8, 2.0, [I(PaperId,0.05)], NonTradeable: true, WearRatePerMonth: 1.0),
        new(HealthcareId, "医療",     GoodTier.Service,      0.05, 0.8, 3.0, [I(MedicineId,0.10)], NonTradeable: true, WearRatePerMonth: 1.0),   // 石鹸は要らない＝消毒の前の診療に石鹸は無い（石鹸の棚が空だと薬が在っても診療が止まっていた）
        new(AdminId, "行政",     GoodTier.Service,      0.0,  0.5, 3.0, [I(PaperId,0.10)], NonTradeable: true, WearRatePerMonth: 1.0),

        new(SodaAshId, "ソーダ灰", GoodTier.Intermediate, 0.0, 0.4, 1.8, [I(TimberId,2.0)], WearRatePerMonth: 0.03, BaseRecipeName: "草木灰"),

        new(AdvLaborId, "高度労働力", GoodTier.Service,   0.0,  0.5, 1.0, [],          NonTradeable: true, WearRatePerMonth: 1.0),
        new(FarmLaborId, "農業労働力", GoodTier.Service,   0.0,  0.5, 1.0, [],          NonTradeable: true, WearRatePerMonth: 1.0),

        new(RiceId, "米",      GoodTier.Staple,       0.20, 0.4, 2.6, [], Nutrition: 1.0, WearRatePerMonth: 0.06),
        new(CinchonaBarkId, "金鶏樹皮", GoodTier.Intermediate, 0.0,  0.6, 2.0, [], true, WearRatePerMonth: 0.03),   // (2001) c288sk 蒸留酒の空けた 92 へ末尾から移した

        new(MachineGunId, "機関銃",  GoodTier.Producer,     0.0,  0.4, 1.2, [I(SteelId,0.5), I(MachineryId,0.75)], WearRatePerMonth: 0.005, BaseRecipeName: "機関銃製造"),
        new(IroncladId, "装甲艦",  GoodTier.Producer,     0.0,  0.4, 1.1, [I(SteamshipId,1.0), I(SteelId,1.0), I(ArtilleryId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "装甲艦建造"),
        new(CheeseId, "チーズ",   GoodTier.Daily,        0.06, 0.6, 1.8, [I(LivestockId,0.5)], WearRatePerMonth: 0.03, BaseRecipeName: "チーズ作り"),

        new(VegetableId, "野菜",     GoodTier.Staple,       0.25, 0.4, 3.0, [], Nutrition: 1.0, WearRatePerMonth: 0.2),   // (1917) c269mt 雑穀・豆・根菜を含む安い主食（A095 ④・名は変えない）

        new(FertilizerId, "肥料",     GoodTier.Intermediate, 0.0, 0.4, 1.9, [I(SulfuricAcidId,0.25), I(LivestockId,0.5)], WearRatePerMonth: 0.005),
        new(FodderId, "飼料",     GoodTier.Intermediate, 0.0, 0.4, 2.2, [I(WheatId,0.5)], WearRatePerMonth: 0.06, BaseRecipeName: "麦の飼料"),
        new(InfrastructureId, "上下水道", GoodTier.Service,      0.0,  0.4, 2.5, [I(CementId,0.4), I(SteelId,0.2)], NonTradeable: true, WearRatePerMonth: 0.005),
        new(BookId, "書籍",     GoodTier.Daily,        0.02, 0.6, 2.6, [I(PaperId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "活版印刷"),
        new(GasId, "ガス",     GoodTier.Daily,        0.03, 0.6, 2.2, [I(CoalId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "石炭ガス"),
        new(BuildingId, "建造物", GoodTier.Intermediate, 0.0, 0.4, 2.2, [I(LumberId,1.0), I(LimestoneId,0.25)], NonTradeable: true, WearRatePerMonth: 0.00168, BaseRecipeName: "木造"),

        new(PotatoId, "ジャガイモ", GoodTier.Staple, 0.06, 0.4, 3.2, [], Nutrition: 1.0, WearRatePerMonth: 0.2),
        new(MaizeId, "トウモロコシ", GoodTier.Staple, 0.04, 0.4, 2.8, [], Nutrition: 1.0, WearRatePerMonth: 0.06),
        new(SaltpeterId, "硝石",     GoodTier.Intermediate, 0.0, 0.5, 2.8, [], WearRatePerMonth: 0.005, DepositLaborMonths: 5000),
        new(FurId, "毛皮",     GoodTier.Intermediate, 0.0, 0.5, 2.0, [], WearRatePerMonth: 0.02),
        new(SilverId, "銀",       GoodTier.Intermediate, 0.0, 0.5, 2.0, [], WearRatePerMonth: 0.005, DepositLaborMonths: 5000),
        new(GuanoId, "グアノ",   GoodTier.Intermediate, 0.0, 0.6, 2.2, [], true, WearRatePerMonth: 0.03),
        new(TankId, "戦車",     GoodTier.Producer, 0.0, 0.4, 1.1, [I(SteelId,1.0), I(CombustionEngineId,0.5), I(ArtilleryId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "戦車製造"),
        new(DreadnoughtId, "弩級戦艦", GoodTier.Producer, 0.0, 0.4, 1.0, [I(IroncladId,1.0), I(SteelId,1.0), I(MachineryId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "弩級艦建造"),
        new(DomesticServiceId, "家事奉仕", GoodTier.Service, 0.06, 0.7, 1.0, [], NonTradeable: true, WearRatePerMonth: 1.0),
        new(CombustionEngineId, "内燃機関", GoodTier.Producer, 0.0, 0.4, 1.1, [I(SteelId,1.0), I(MachineryId,0.5)], WearRatePerMonth: 0.005, BaseRecipeName: "エンジン製造"),
        new(HousingId, "住居", GoodTier.Daily, 0.0, 0.4, 1.2, [I(LumberId,0.5), I(LimestoneId,0.25)], NonTradeable: true, WearRatePerMonth: 0.005, BaseRecipeName: "木造家屋"),
        new(HorseId, "馬",       GoodTier.Intermediate, 0.0, 0.5, 1.6, [I(LivestockId,0.5), I(FodderId,0.5)], WearRatePerMonth: 0.04, BaseRecipeName: "繁殖"),
        new(BicycleId, "自転車",   GoodTier.Daily, 0.04, 0.5, 1.2, [I(SteelId,0.5), I(RubberId,0.25), I(MachineryId,0.25)], WearRatePerMonth: 0.005, Use: GoodUse.Held, BaseRecipeName: "自転車製造"),
        new(MilitaryAircraftId, "軍用機",   GoodTier.Producer, 0.0, 0.4, 1.16, [I(CombustionEngineId,0.5), I(LumberId,0.25), I(WaterproofClothId,0.25), I(MachineGunId,0.25)], WearRatePerMonth: 0.005, BaseRecipeName: "航空機製造"),
        new(AutomobileId, "自動車",   GoodTier.Luxury, 0.05, 0.9, 1.2, [I(CombustionEngineId,0.5), I(SteelId,0.5), I(RubberId,0.25)], WearRatePerMonth: 0.005, Use: GoodUse.Held, BaseRecipeName: "自動車組立"),
        new(ChemicalWeaponId, "化学兵器", GoodTier.Producer, 0.0, 0.4, 1.2, [I(SaltId,0.75), I(ElectricityId,0.25), I(SaltpeterId,0.25)], WearRatePerMonth: 0.005, BaseRecipeName: "塩の電解"),
        new(NewspaperId, "新聞",     GoodTier.Daily, 0.06, 0.6, 1.8, [I(PaperId,0.5), I(MachineryId,0.25)], WearRatePerMonth: 0.005, BaseRecipeName: "新聞印刷"),
        new(RadioId, "ラジオ",   GoodTier.Daily, 0.03, 0.6, 1.4, [I(ApplianceId,0.5), I(MachineryId,0.25)], WearRatePerMonth: 0.005, Use: GoodUse.Held, BaseRecipeName: "ラジオ組立"),
        new(RefrigeratorId, "冷蔵庫",   GoodTier.Luxury, 0.06, 0.9, 1.3, [I(MachineryId,0.5), I(CoalId,0.75)], WearRatePerMonth: 0.005, Use: GoodUse.Held, BaseRecipeName: "冷凍機"),
    ];

    public static readonly GoodDef[] Goods = LoadGoods();

    public static int[] RgoBoosterGoods(int id) => id switch
    {
        CottonId or HempId or WheatId or FruitId or DyeId or TobaccoLeafId or RiceId or VegetableId or PotatoId or MaizeId => [FertilizerId, HorseId],
        FishId => [SailingShipId],
        LivestockId => [FodderId],
        IronOreId or CoalId or CopperOreId or LeadOreId or GoldOreId or SulfurId or LimestoneId or SilicaSandId or ClayId or CrudeOilId or SaltpeterId or SilverId => [IronId, GunpowderId],
        _ => [],
    };

    public static double WeatherExposure(int id) => id switch
    {
        CottonId or HempId or WheatId or FruitId or DyeId or TobaccoLeafId or RiceId or VegetableId or PotatoId or MaizeId => 1.0,
        SugarCaneId or CocoaId or TeaId or CoffeeId or OpiumId => 0.8,
        RawRubberId or PalmOilId => 0.6,
        LivestockId => 0.45,
        FishId or FurId => 0.35,
        _ => 0.0,
    };

    public static bool IsUbiquitousMineral(int id)
        => id is LimestoneId or SilicaSandId or ClayId;
    /// <summary>希少鉱物＝産地でしか採れない財＝硫黄だけ（(1915) 旗 ScarceMineralOnlySulfur は焼き込んだ＝値 2・3・4 の段と 5 財の道は消した）。</summary>
    public static bool IsScarceMineral(int id) => id == SulfurId;

    public static bool IsMineral(int id) => id is IronOreId or CoalId or CopperOreId or LeadOreId or GoldOreId or SulfurId or LimestoneId or SilicaSandId or ClayId or CrudeOilId or SaltpeterId or SilverId;

    /// <summary>作り方の表示の名の読み口（(1991)）。鍵が空でなければ鍵（代わりの作り方と原料の施設の名）。空なら、その財の基本の発見が製法の行（Recipe が空の Process 行）ならその行の名、でなければ <see cref="GoodDef.BaseRecipeName"/>。</summary>
    public static string RecipeLabel(int good, string key)
    {
        if (key.Length > 0) return key;
        foreach (var d in Discoveries)
            if (d.Good == good && d.Field == DiscoveryField.Process && d.Recipe.Length == 0) return d.Name;
        return Goods[good].BaseRecipeName;
    }

    public static string RgoFacilityName(int id) => id switch
    {
        SaltId => "製塩場",
        CrudeOilId => "油井",   // 原油は IsMineral に入る＝鉱物の腕より前に置く（(2022) c292rk・台帳 A109）
        _ when IsMineral(id) => "鉱山",
        GuanoId => "採掘場",
        LivestockId => "牧場",
        FishId => "漁場",
        FurId or IvoryId => "猟場",
        TimberId => "伐採場",
        SilkId => "養蚕場",
        _ => "農場",
    };


    /// <summary>(2224) 作物＝投入の無い財で、施設の名が〈農場〉で、役務（Service）でない財（19 財）。木・生糸・牧畜・漁・猟は施設の名が別＝入らない。読み手は計器 farmslot_s と試験だけ。</summary>
    public static bool IsCrop(int id) => Goods[id].Inputs.Length == 0 && RgoFacilityName(id) == "農場" && Goods[id].Tier != GoodTier.Service;

    public static bool IsColonial(int id) => id is RawRubberId or PalmOilId or IvoryId or SugarCaneId or CocoaId or SpiceId or OpiumId or GuanoId or TeaId or CoffeeId or CinchonaBarkId;

    public const int LaborId = 84;
    public const int EducationId = 85;
    public const int HealthcareId = 86;
    public const int AdminId = 87;
    public const int InfrastructureId = 99;
    public const int BookId = 100;
    public const int GasId = 101;
    public const int HousingId = 113;
    public const int NewspaperId = 119;
    public const int RadioId = 120;
    public const int AdvLaborId = 89;
    public const int FarmLaborId = 90;
    public static bool IsLaborGood(int gid) => gid == LaborId || gid == AdvLaborId || gid == FarmLaborId;
    public const int ElectricityId = 78;
    public const int GoldOreId = 4;
    public const int SilverId = 107;
    public const int CoalId = 1;
    public const int DomesticServiceId = 111;
    public const int LivestockId = 19;
    public const int FishId = 20;
    public const int TimberId = 11;
    public const int SilkId = 14;
    public const int IvoryId = 23;
    public const int GuanoId = 108;
    public const int FurId = 106;
    public const int SaltId = 6;
    public const int TeaId = 66;
    public const int SulfuricAcidId = 33;
    public const int CrudeOilId = 10;
    public const int WheatId = 15;
    public const int RailId = 48;
    public const int CannedFoodId = 57;
    public const int QuinineId = 70;
    public const int SailingShipId = 75;
    public const int SteamshipId = 76;
    public const int LocomotiveId = 79;
    public const int RiceId = 91;
    public const int VegetableId = 96;
    public const int FertilizerId = 97;
    public const int PotatoId = 103;
    public const int MaizeId = 104;
    public const int HorseId = 114;
    public const int IronOreId = 0;
    public const int CopperOreId = 2;
    public const int LeadOreId = 3;
    public const int SulfurId = 5;
    public const int LimestoneId = 7;
    public const int SilicaSandId = 8;
    public const int ClayId = 9;
    public const int CottonId = 12;
    public const int HempId = 13;
    public const int FruitId = 16;
    public const int DyeId = 17;
    public const int TobaccoLeafId = 18;
    public const int RawRubberId = 21;
    public const int PalmOilId = 22;
    public const int SugarCaneId = 24;
    public const int CocoaId = 25;
    public const int SpiceId = 26;
    public const int IronId = 27;
    public const int SteelId = 28;
    public const int CopperId = 29;
    public const int LeadId = 30;
    public const int CementId = 31;
    public const int GlassId = 32;
    public const int GunpowderId = 34;
    public const int LumberId = 35;
    public const int CottonClothId = 36;
    public const int CanvasId = 37;
    public const int WoolId = 38;
    public const int WoolenClothId = 39;
    public const int SilkClothId = 40;
    public const int LeatherId = 41;
    public const int FlourId = 42;
    public const int MeatId = 43;
    public const int SugarId = 44;
    public const int RubberId = 45;
    public const int MachineryId = 46;
    public const int SteamEngineId = 47;
    public const int ClothingId = 49;
    public const int LuxuryClothingId = 50;
    public const int FurnitureId = 51;
    public const int LuxuryFurnitureId = 52;
    public const int PaperId = 53;
    public const int BreadId = 54;
    public const int PreservedMeatId = 55;
    public const int DriedFishId = 56;
    public const int LiquorId = 58;
    public const int WineId = 59;
    public const int LampOilId = 60;
    public const int TobaccoId = 61;
    public const int LeatherGoodsId = 62;
    public const int PorcelainId = 63;
    public const int SoapId = 64;
    public const int ChocolateId = 65;
    public const int CoffeeId = 67;
    public const int WaterproofClothId = 68;
    public const int MedicineId = 69;
    public const int ApplianceId = 71;
    public const int ArtilleryId = 72;
    public const int RifleId = 73;
    public const int AmmunitionId = 74;
    public const int WarshipId = 77;
    public const int JewelryId = 80;
    public const int WatchId = 81;
    public const int InstrumentId = 82;
    public const int OpiumId = 83;
    public const int MachineGunId = 93;
    public const int IroncladId = 94;
    public const int CheeseId = 95;
    public const int FodderId = 98;
    public const int SaltpeterId = 105;
    public const int TankId = 109;
    public const int DreadnoughtId = 110;
    public const int CombustionEngineId = 112;
    public const int BicycleId = 115;
    public const int MilitaryAircraftId = 116;
    public const int AutomobileId = 117;
    public const int ChemicalWeaponId = 118;
    public const int RefrigeratorId = 121;
    public const int SodaAshId = 88;
    public const int BuildingId = 102;
    public const int CinchonaBarkId = 92;   // (2001) c288sk 123→92（蒸留酒の空けた番号へ）

    public static double ServiceRefPrice(int id) => id switch
    {
        LaborId or FarmLaborId => 0.5,
        AdvLaborId => 0.8,
        _ => 0.6,
    };

    public static double AdvLaborPerOutput(int id) => id switch
    {
        ElectricityId => 0.15,
        MachineryId or SteamEngineId or ApplianceId or SteamshipId or WarshipId or LocomotiveId or MachineGunId or IroncladId or TankId or DreadnoughtId or CombustionEngineId => 0.10,
        IronId or SteelId or CopperId or LeadId or CementId or GlassId or SulfuricAcidId or SodaAshId or GunpowderId => 0.05,
        _ => 0.02,
    };

    /// 工場の産出 1 単位あたりの労働力投入（財ごとの口）。粉ひき 0.05・パン焼き 0.25（(1569) S2a のデータ・出典は measurements/m1569_20261203_prereg_s2.txt）・他は 0.5。
    /// (1917) c269mt 加工肉 2.0・干物 1.3＝塩漬け・割き・塩・干し場の手間（台帳 A095 ①・measurements/m1917_20261215_prereg_mt.txt）。
    ///   量は史料の値でなく、肉の熱量あたりの値段をパンの 2〜3 倍に届かせる差から決めた〈推〉。熱量あたりの値段の比（肉÷パン 2〜4・塩干しの魚÷パン 1.5〜3）の出典〈記憶〉：
    ///   R. C. Allen 2001・Allen／Bassino／Ma／Moll-Murata／van Zanden 2011・J. Burnett 1966・C.-E. Labrousse 1933。
    ///   食の財の 1 単位＝熱量の等しい量（A095 ②）。家内工業の行も同じ手間を農の口で買う（下の口と同じ値）。
    public static double LaborPerOutputOf(int id) => id switch { FlourId => 0.05, BreadId => 0.25, PreservedMeatId => 2.0, DriedFishId => 1.3, _ => 0.5 };

    /// 自家農家・RGO の産出 1 単位あたりの農業労働力（財ごとの口）。米 0.88＝籾から精米の歩留まりと水田の手間（(1569) S2a）・他は 0.4。
    /// (1917) c269mt 加工肉 2.0・干物 1.3＝工場の口と同じ加工の手間（この口を加工肉・干物について読むのは家内工業の行 Simulation.AddHouseholdProducers だけ）。
    public static double FarmLaborPerOutputOf(int id) => id switch { RiceId => 0.88, PreservedMeatId => 2.0, DriedFishId => 1.3, _ => 0.4 };
    public const double FactoryVa = 0.06;
    public const double RgoVa = 0.34;

    private const int ChainRelaxIterations = 24;

    public static bool IsRefrigerable(int id) => id is FruitId or LivestockId or FishId or MeatId or PreservedMeatId;

    public static double WearRatePerMonthOf(int id) => Goods[id].WearRatePerMonth;

    public static double DurabilityOf(int id) => 1.0 - Goods[id].WearRatePerMonth;

    public static double TransportWeight(int id) => id switch
    {
        RailId or LocomotiveId or SailingShipId or SteamshipId or WarshipId or IroncladId or DreadnoughtId => 6.0,
        MachineryId or SteamEngineId or ArtilleryId or MachineGunId or TankId or CombustionEngineId => 3.0,
        IronOreId or CoalId or CopperOreId or LeadOreId or LimestoneId or ClayId or CrudeOilId or TimberId or IronId or SteelId or CopperId or LeadId or CementId or LumberId or FertilizerId or SaltpeterId or GuanoId => 2.5,
        GoldOreId or SilkId or DyeId or SpiceId or GunpowderId or SilkClothId or MedicineId or QuinineId or SilverId => 0.4,
        _ => 1.0,
    };

    /// <summary>海の道で運び手の船の力を使う重さ。船（商船と軍艦の類）は海では荷でなく自分で走る＝0。陸の道・内陸の脚・清算の財の並びは TransportWeight のまま。</summary>
    public static double SeaWeight(int id) => id is SailingShipId or SteamshipId or WarshipId or IroncladId or DreadnoughtId ? 0.0 : TransportWeight(id);

    public static (string Category, double Cost, int Quarters) FactorySpec(int id) => id switch
    {
        DreadnoughtId => ("超重軍需", 320_000, 28),
        TankId => ("超重軍需", 200_000, 16),
        IroncladId => ("先端軍需", 240_000, 22),
        MachineGunId => ("高級軍需", 150_000, 12),
        ElectricityId or ApplianceId or LocomotiveId or SteamshipId or WarshipId => ("先端", 180_000, 20),
        MachineryId or SteamEngineId or RailId or CombustionEngineId => ("機械", 110_000, 12),
        ArtilleryId or RifleId or AmmunitionId or SailingShipId             => ("軍需", 90_000,  8),
        IronId or SteelId or CopperId or LeadId or CementId or GlassId or SulfuricAcidId or SodaAshId or GunpowderId => ("重工業", 70_000, 8),
        _ => ("軽工業", 30_000, 4),
    };

    public const int ReplacesOwn = -1, LandFreight = -2;
    public const int DiscoveryBaseDecade = 1780;
    public static readonly DiscoveryRow[] Discoveries =
    [
        new("蒸気機関", LaborId, "蒸気機関", DiscoveryField.Process, 1780),
        new("甜菜糖", SugarId, "甜菜糖", DiscoveryField.Process, 1800),
        new("魚の缶詰", CannedFoodId, "魚の缶詰", DiscoveryField.Process, 1810),
        new("キニーネの単離", QuinineId, "", DiscoveryField.Process, 1820),
        new("黄鉄鉱法", SulfuricAcidId, "黄鉄鉱法", DiscoveryField.Process, 1830),
        new("木材パルプ製紙", PaperId, "", DiscoveryField.Process, 1840),
        new("過リン酸石灰", FertilizerId, "", DiscoveryField.Process, 1840),
        new("転炉鋼", SteelId, "", DiscoveryField.Process, 1850),
        new("石油ケロシン", LampOilId, "石油ケロシン", DiscoveryField.Process, 1850),
        new("鉄筋コンクリート", HousingId, "鉄筋コンクリート", DiscoveryField.Process, 1860),
        new("無煙火薬", GunpowderId, "無煙火薬", DiscoveryField.Process, 1880),
        new("水力発電", ElectricityId, "水力発電", DiscoveryField.Process, 1880),
        new("蒸気タービン", ElectricityId, "蒸気タービン", DiscoveryField.Process, 1880),
        new("電動機", LaborId, "電動", DiscoveryField.Process, 1880, ByBook: true),
        new("人絹", SilkClothId, "人絹", DiscoveryField.Process, 1890),
        new("石油火力", ElectricityId, "石油火力", DiscoveryField.Process, 1900),
        new("窒素固定", FertilizerId, "ハーバーボッシュ", DiscoveryField.Process, 1910),
        new("合成ゴム", RubberId, "合成ゴム", DiscoveryField.Process, 1910),
        new("ガス灯", GasId, "", DiscoveryField.Product, 1810, Replaces: LampOilId),
        new("缶詰", CannedFoodId, "", DiscoveryField.Product, 1810, Replaces: PreservedMeatId),
        new("汽船", SteamshipId, "", DiscoveryField.Product, 1820, Replaces: SailingShipId),
        new("機関車", LocomotiveId, "", DiscoveryField.Product, 1820, Replaces: LandFreight),
        new("加硫ゴム", RubberId, "", DiscoveryField.Product, 1830, Replaces: LeatherId),
        new("ダイナマイト", GunpowderId, "ダイナマイト", DiscoveryField.Process, 1860),   // (1873) c258dg 財ダイナマイトを火薬の製法へ畳んだ＝製品の発見→火薬の製法の発見（行の名は同じ＝パナマ運河の requires は名で引く・前のクロムなめしの行を消したので位置は 1 つ詰まる）
        new("冷蔵", RefrigeratorId, "", DiscoveryField.Product, 1870, Replaces: PreservedMeatId),
        new("石炭火力", ElectricityId, "", DiscoveryField.Product, 1880, Replaces: GasId),
        new("電化製品", ApplianceId, "", DiscoveryField.Product, 1880, Replaces: DomesticServiceId),
        new("自転車", BicycleId, "", DiscoveryField.Product, 1880, Replaces: HorseId, After: "加硫ゴム"),
        new("内燃機関", CombustionEngineId, "", DiscoveryField.Product, 1880, Replaces: SteamEngineId, After: "蒸気機関"),
        new("自動車", AutomobileId, "", DiscoveryField.Product, 1890, Replaces: HorseId, After: "内燃機関"),
        new("ラジオ", RadioId, "", DiscoveryField.Product, 1920, Replaces: NewspaperId, After: "電化製品"),
        new("装甲艦", IroncladId, "", DiscoveryField.Weapon, 1850, WarDomain.Sea, After: "汽船"),
        new("機関銃", MachineGunId, "", DiscoveryField.Weapon, 1880, WarDomain.Land),
        new("弩級戦艦", DreadnoughtId, "", DiscoveryField.Weapon, 1900, WarDomain.Sea, After: "装甲艦"),
        new("戦車", TankId, "", DiscoveryField.Weapon, 1910, WarDomain.Land, After: "内燃機関"),
        new("軍用機", MilitaryAircraftId, "", DiscoveryField.Weapon, 1910, WarDomain.Air, After: "内燃機関"),
        new("化学兵器", ChemicalWeaponId, "", DiscoveryField.Weapon, 1910, WarDomain.Land),
        new("社会主義", NoGood, "", DiscoveryField.Idea, 1830),
        new("共産主義", NoGood, "", DiscoveryField.Idea, 1840, After: "社会主義"),
        new("帝国主義", NoGood, "", DiscoveryField.Idea, 1860),
        new("ファシズム", NoGood, "", DiscoveryField.Idea, 1920),
        new("合成染料", DyeId, "合成染料", DiscoveryField.Process, 1850),
        new("ルブラン法", SodaAshId, "ルブラン法", DiscoveryField.Process, 1790),
        new("ソルベー法", SodaAshId, "ソルベー法", DiscoveryField.Process, 1860),
        new("電解", SodaAshId, "電解", DiscoveryField.Process, 1890, After: "石炭火力"),
        new("鋳鉄の骨組み", BuildingId, "鋳鉄の骨組み", DiscoveryField.Process, 1790),
        new("細菌学", HealthcareId, "消毒の診療", DiscoveryField.Process, 1880, ByBook: true),   // 昔の診療を退かせる（Retirements）。効きは CareRecipes
    ];
    public const int NoGood = -1;

    private static readonly (int Good, string Recipe, int SuccessorGood, string SuccessorRecipe)[] Retirements =
    [
        (SteamEngineId, "鋳鉄の機関", SteelId, ""),
        (HealthcareId, "", HealthcareId, "消毒の診療"),   // 昔の診療と消毒の診療の門は同時に開かない＝医者を 2 度数えない
    ];

    private static readonly int[] WeaponSuccessorGoods = [RifleId, ArtilleryId];

    /// <summary>
    /// (2180) 1783 年に開いている代わりの作り方（門の行が無い・Simulation.cs が作る）の材料の量。労働と高度労働の 2 行は持たない（作り手が末尾に足す）。
    /// Simulation.cs はこの表から材料を読む（量を 2 か所に持たない）。番人 OpenRecipeTableTests が作り手との一致を見張る。
    /// 参照の値段の式（ComputeRefPrices の 2 段目）もこの表を読む。
    /// </summary>
    public static readonly (int Good, string Recipe, Input[] Materials)[] OpenRecipes =
    [
        (SteelId, "坩堝鋼", [I(IronId, 2.25), I(CoalId, 2.0)]),
        (RailId, "錬鉄レール", [I(IronId, 1.25)]),
        (RifleId, "マスケット", [I(IronId, 1.0), I(LumberId, 0.5)]),
        (ArtilleryId, "鋳鉄砲", [I(IronId, 1.25), I(LumberId, 0.25)]),
        (SteamEngineId, "鋳鉄の機関", [I(IronId, 2.0), I(CopperId, 0.5), I(CoalId, 0.5)]),
        (MachineryId, "鋳鉄の機械", [I(IronId, 2.5), I(CopperId, 0.5)]),
        (BuildingId, "煉瓦造", [I(ClayId, 0.75), I(CoalId, 0.5), I(LumberId, 0.5)]),
        (SoapId, "獣脂石鹸", [I(LivestockId, 1.0), I(SodaAshId, 0.25)]),
        (ClothingId, "毛織衣料", [I(WoolenClothId, 0.75), I(DyeId, 0.25)]),
        (LiquorId, "麦の蒸留", [I(WheatId, 0.5)]),
        (LiquorId, "ジャガイモ蒸留酒", [I(PotatoId, 0.75)]),
        (FodderId, "トウモロコシ飼料", [I(MaizeId, 0.5)]),
        (LiquorId, "米の蒸留", [I(RiceId, 0.75)]),
        (FertilizerId, "グアノ肥料", [I(GuanoId, 0.5), I(SulfuricAcidId, 0.125)]),
        (FertilizerId, "堆肥", [I(LivestockId, 1.25)]),
        (PaperId, "ぼろ布製紙", [I(HempId, 1.0)]),
        (QuinineId, "樹皮の粉末", [I(CinchonaBarkId, 1.5)]),
        (IronId, "木炭製鉄", [I(IronOreId, 1.0), I(TimberId, 0.75), I(LimestoneId, 0.25)]),
        (CopperId, "木炭製銅", [I(CopperOreId, 1.0), I(TimberId, 0.75)]),
        (LeadId, "木炭製鉛", [I(LeadOreId, 1.0), I(TimberId, 0.75)]),
        (ClothingId, "亜麻衣料", [I(CanvasId, 0.5), I(DyeId, 0.25)]),
    ];

    /// <summary>表の行の材料（財と作り方の名で引く）。無い名は例外＝表の外の作り方を Simulation.cs が作れない。</summary>
    public static Input[] OpenRecipeMaterials(int good, string recipe)
    {
        foreach (var r in OpenRecipes) if (r.Good == good && r.Recipe == recipe) return r.Materials;
        throw new System.ArgumentException($"開いた作り方の表に無い：{good}/{recipe}");
    }

    /// <summary>参照の値段。発見の表・WeaponSuccessorGoods・OpenRecipes より下に置く（静的な初期化は書いた順）。</summary>
    public static readonly double[] RefPrices = ComputeRefPrices(Goods, OpenRecipes);

    /// <summary>発見で開く診療の作り方：材料と、扶養力へ足す分 CapacityGain（全ての住民が必要を満たした時の割合）。作り手の材料もこの表から読む（量を 2 か所に持たない）。
    /// 表に無い作り方＝昔の診療の効きは 0（細菌学の前の医者は、死をほとんど減らさなかった）。0.6 は、消した係数 1.2×0.5 をそのまま移した数＝扶養力を消す計画と一緒に消す。〔設計 root1229_doctoreffect〈AI の推奨・確認待ち〉〕</summary>
    public static readonly (string Recipe, Input[] Materials, double CapacityGain)[] CareRecipes =
    [
        ("消毒の診療", [I(MedicineId, 0.10), I(SoapId, 0.05)], 0.6),
    ];

    /// <summary>CareRecipes の行ごとの発見の行（−1＝発見の要らない作り方）。</summary>
    public static readonly int[] CareDiscoveryRows = System.Array.ConvertAll(CareRecipes, r => DiscoveryRowOf(HealthcareId, r.Recipe));

    public static double CareCapacityGain(string recipe)
    {
        foreach (var r in CareRecipes) if (r.Recipe == recipe) return r.CapacityGain;
        return 0;
    }

    public static readonly int[] DiscoveryAfter = BuildDiscoveryAfter();
    private static int[] BuildDiscoveryAfter()
    {
        var res = new int[Discoveries.Length];
        for (int i = 0; i < Discoveries.Length; i++)
        {
            string a = Discoveries[i].After;
            if (a.Length == 0) { res[i] = -1; continue; }
            int j = System.Array.FindIndex(Discoveries, x => x.Name == a);
            if (j < 0 || j == i) throw new System.InvalidOperationException($"発見の表の行〈{Discoveries[i].Name}〉の前提〈{a}〉が表に無いか自分自身");
            res[i] = j;
        }
        for (int i = 0; i < res.Length; i++)
        {
            int k = i, steps = 0;
            while (res[k] >= 0) { k = res[k]; if (++steps > res.Length) throw new System.InvalidOperationException($"発見の表の前提に輪がある（{Discoveries[i].Name} から）"); }
        }
        return res;
    }
    public static int DiscoveryTier(int row)
    {
        int t = 1;
        while (DiscoveryAfter[row] >= 0) { row = DiscoveryAfter[row]; t++; }
        return t;
    }
    public static int DiscoveryLine(int row)
    {
        while (DiscoveryAfter[row] >= 0) row = DiscoveryAfter[row];
        return row;
    }

    public static int DiscoveryRowOf(int good, string recipe)
    {
        if (good < 0) return -1;
        for (int i = 0; i < Discoveries.Length; i++) if (Discoveries[i].Good == good && Discoveries[i].Recipe == recipe) return i;
        return -1;
    }

    public static int DefaultDiscoveryRowOf(int good)
    {
        var t = _defaultRowOfGood ??= BuildDefaultRows();
        return (uint)good < (uint)t.Length ? t[good] : DiscoveryRowOf(good, "");
    }
    private static int[]? _defaultRowOfGood;
    private static int[] BuildDefaultRows()
    {
        var t = new int[Goods.Length];
        for (int g = 0; g < t.Length; g++) t[g] = DiscoveryRowOf(g, "");
        return t;
    }

    public static int DiscoveryRowNamed(string name) => System.Array.FindIndex(Discoveries, d => d.Name == name);

    public static int RetiredByRowOf(int good, string recipe)
    {
        foreach (var (g, r, sg, sr) in Retirements) if (g == good && r == recipe) return DiscoveryRowOf(sg, sr);
        return -1;
    }

    public static int OpenedByRowOf(int good)
        => System.Array.IndexOf(WeaponSuccessorGoods, good) >= 0 ? DiscoveryRowOf(SteelId, "") : -1;

    public enum SiteKind { Deposit, Plantation }
    public readonly record struct SiteRow(string Name, string Place, int Good, int Decade, SiteKind Kind);
    public static readonly SiteRow[] Sites =
    [
        new("カリフォルニアの金", "アルタ=カリフォルニア", GoldOreId, 1840, SiteKind.Deposit),
        new("ヴィクトリアの金", "オーストラリア", GoldOreId, 1850, SiteKind.Deposit),
        new("ラントの金", "南アフリカ", GoldOreId, 1880, SiteKind.Deposit),
        new("クロンダイクの金", "フォートユーコン", GoldOreId, 1890, SiteKind.Deposit),
        new("ルイジアナの硫黄", "西部", SulfurId, 1890, SiteKind.Deposit),
        new("九州の硫黄", "北九州", SulfurId, 1880, SiteKind.Deposit),
        new("ジャワのキナ", "バタヴィア", CinchonaBarkId, 1850, SiteKind.Plantation),
        new("ニルギリのキナ", "マドラス", CinchonaBarkId, 1860, SiteKind.Plantation),
        new("セイロンのキナ", "セイロン", CinchonaBarkId, 1860, SiteKind.Plantation),
    ];

    public static int SiteRowOf(string place, int good)
    {
        for (int i = 0; i < Sites.Length; i++) if (Sites[i].Good == good && Sites[i].Place == place) return i;
        return -1;
    }

    /// <summary>参照の値段＝1783 年の名目の物差し（起動の時に 1 回だけ解く表。走りの中では変えない）。
    /// 1 段目：全ての財を既定の作り方で解く。
    /// 2 段目：1783 年に開いた作り方を持つ財は、その中で費用が最も小さい物で解く。持たない財（開幕に誰も作れない）は 1 段目の値。
    /// 国ごとの既知は読まない＝どの国も同じ値。初めの値・足す順・回数は 1 段目と同じ＝上流も動かない財はビット単位で同じ。
    /// 作り方の表を空で渡すと 1 段目そのもの。〔設計 root1221_refprice・A128〕</summary>
    internal static double[] ComputeRefPrices(GoodDef[] goods, (int Good, string Recipe, Input[] Materials)[] openRecipes)
    {
        var rp = new double[goods.Length];
        foreach (var g in goods)
            rp[g.Id] = g.Tier == GoodTier.Service ? ServiceRefPrice(g.Id)
                     : g.Inputs.Length == 0 ? RgoVa + FarmLaborPerOutputOf(g.Id) * ServiceRefPrice(FarmLaborId)
                     : FactoryVa;
        var live = (double[])rp.Clone();
        for (int iter = 0; iter < ChainRelaxIterations; iter++)
            foreach (var g in goods)
                if (IsMade(g)) rp[g.Id] = RecipeRefCost(g.Id, g.Inputs, rp);

        var open = OpenGoods1783(goods, openRecipes);
        foreach (var g in goods) if (!open[g.Id]) live[g.Id] = rp[g.Id];
        for (int iter = 0; iter < ChainRelaxIterations; iter++)
            foreach (var g in goods)
            {
                if (!IsMade(g) || !open[g.Id]) continue;
                double best = double.NaN;
                if (DefaultOpen1783(g.Id) && MaterialsOpen(g.Inputs, open)) best = RecipeRefCost(g.Id, g.Inputs, live);
                foreach (var r in openRecipes)
                {
                    if (r.Good != g.Id || DiscoveryRowOf(r.Good, r.Recipe) >= 0 || !MaterialsOpen(r.Materials, open)) continue;
                    double c = RecipeRefCost(g.Id, r.Materials, live);
                    if (double.IsNaN(best) || c < best) best = c;   // 〔例外 決まり4 A128〕開いた作り方の中の最小（同点は既定を残す）
                }
                live[g.Id] = best;
            }
        return live;
    }

    private static bool IsMade(GoodDef g) => g.Tier != GoodTier.Service && g.Inputs.Length > 0;

    private static double RecipeRefCost(int id, Input[] materials, double[] rp)
    {
        double c = FactoryVa + LaborPerOutputOf(id) * ServiceRefPrice(LaborId) + AdvLaborPerOutput(id) * ServiceRefPrice(AdvLaborId);
        foreach (var inp in materials) if (inp.GoodId >= 0 && inp.GoodId < rp.Length) c += inp.QtyPerOutput * rp[inp.GoodId];
        return c;
    }

    private static bool DefaultOpen1783(int good) => DefaultDiscoveryRowOf(good) < 0 && OpenedByRowOf(good) < 0;

    private static bool MaterialsOpen(Input[] materials, bool[] open)
    {
        foreach (var inp in materials) if (inp.GoodId >= 0 && inp.GoodId < open.Length && !open[inp.GoodId]) return false;
        return true;
    }

    /// <summary>1783 年に作れる財＝役務・材料の無い財・開いた作り方（門の行が無く、材料が全て作れる財）を持つ財。増えなくなるまで回す。</summary>
    private static bool[] OpenGoods1783(GoodDef[] goods, (int Good, string Recipe, Input[] Materials)[] openRecipes)
    {
        var open = new bool[goods.Length];
        foreach (var g in goods) open[g.Id] = !IsMade(g);
        for (bool grew = true; grew;)
        {
            grew = false;
            foreach (var g in goods)
            {
                if (open[g.Id]) continue;
                bool any = DefaultOpen1783(g.Id) && MaterialsOpen(g.Inputs, open);
                foreach (var r in openRecipes)
                    any |= r.Good == g.Id && DiscoveryRowOf(r.Good, r.Recipe) < 0 && MaterialsOpen(r.Materials, open);
                if (any) { open[g.Id] = true; grew = true; }
            }
        }
        return open;
    }
}
