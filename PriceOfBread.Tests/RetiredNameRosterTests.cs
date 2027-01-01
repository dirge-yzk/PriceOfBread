using System.Text.RegularExpressions;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★(1547) 線 c173zn：廃止した名の名簿の番人＝機構と不変条件。事前登録 measurements/m1547_20261202_prereg_zn.txt。裁定の台帳 A025（作者 2026-12-02「（廃止した名前の名簿を番人に）即やります」）。
/// 旧の 2 本（TechLevelRemovalTests の T0c・IndustrializationReaderTests の J1）の許可表を 1 本へ広げた。名簿の表は <see cref="Roster"/>（名・裁定の日と出どころ）と <see cref="Allowed"/>（名×プロジェクト×ファイルの許可の行の数）。
/// 走査の決まり（旧の 2 本と同じ）：非コメント行（最初の // 以降を除く）を 1 行ずつ数える。SimCore と Runner は許可と一致（増えても減っても赤＝表が嘘にならない）。
/// App と Display は〈増えたら赤〉だけ（別のセッションが画面の読み手を減らす時に、減ったら赤では合流が止まるため）。Tests は数えない。名を消す回は表の行を直す。</summary>
public class RetiredNameRosterTests
{
    /// <summary>名簿＝廃止した名（正規表現）と、作者の裁定の日・出どころ。日が分からない名は〈不明〉と書く。</summary>
    internal static readonly (string Name, Regex Rx, string Date, string Source)[] Roster =
    [
        ("DeletedSeaHaul", new Regex(@"\b(ShipTier2CapMult|ShipFuelRate|PortCapToThroughput|SteamRelief|seaCapEnd|seaCapPerMonth)\b", RegexOptions.Compiled), "2026-12-29", "線 fx/seahaul（〈AI の推奨・確認待ち〉・設計 root1229_seahaul.md 版 2 の段 3）：海の荷を重さ×（km÷速さ＋港の待ち）の時間で数え、汽船の固定の倍 2.5・容量あたりの燃料 0.0016・港の設備を容量へ足す 1.0・蒸気の割り引きを消した。計器の列は単位が船の時間に替わったので名も替えた（seaCapSailTimeEnd・seaCapSailTime）"),
        ("DeletedDoctorEffect", new Regex(@"\b(DoctorHealthcareSubstitute|HealthcareCapacityBonus)\b", RegexOptions.Compiled), "2026-12-29", "fx/doctor・設計 root1229_doctoreffect 版 2・名簿 134・163（〈AI の推奨・確認待ち〉）：どの時代の医者も扶養力を最大 0.6 押し上げる係数 2 本。値打ちは消えたのでなく、表 CareRecipes の消毒の診療の効き 0.6（発見〈細菌学〉の後だけ）へ付け替え＝扶養力を消す計画（9-2）で消す。"),
        ("DeletedVintage2386", new Regex(@"\b(OldVintageCapital|StrandedVintage|ProductiveIndustrialization|LaborFloorOffGate)\b", RegexOptions.Compiled), "2026-12-29", "(2386) c377dm 名簿 4 の残りと旗 LaborFloorOffGate（値 2.0・0 より大きいかだけを読む＝条件は常に真・作者 2026-10-20「理由のない底よりは、底なしの方が健全です。」で既定 2）。名簿 4 の残り（〈AI の推奨・確認待ち〉）：旧世代の設備の 2 欄と、それを足し引きする稼働の量。書き手は減価の 2 行だけで開幕から常に 0 だった＝欄・読み・画面の札ごと消した"),
        ("DeletedHc2385", new Regex(@"\bHealthcareRealGate\b", RegexOptions.Compiled), "2026-12-23", "台帳 A150・名簿 290・515・(2385) c377hc（〈AI の推奨・確認待ち〉）：医療の値から〈社会保障×支払い率〉の項と〈医者の役務÷0.5〉の頭打ちを係数ごと消した（医療の値＝0.5×医者の役務の充足の 1 行）。社会保障が医者の役務へ届くのは、給付と年金が手持ちを増やす道だけ（薬の保険は医薬品だけで、直には届かない）。"),
        ("DeletedShipBuyer", new Regex(@"\b(ShipWantPerRegion|ShipGoodWanted|ShipSellers?|ShipBuyer|shipBought(Own|Other)CapPerYear)\b", RegexOptions.Compiled), "2026-12-30", "線 fx/shipmarket（〈AI の推奨・確認待ち〉・設計 root1230_shipmarket.md 版 2）：商船の欲しい量を州の数で均等に割り、買い手の州ごとに安い売り手の順で在庫の残りを買い、買い切れない分を買い手の州の需要へ記す形を消した＝国の 1 つの注文を州の市場に立てる（Transport.PlanShips）。計器の列〈自分の州から〉〈ほかの州から〉は意味が無くなった"),
        ("DeletedShipShare", new Regex(@"\b(OpenShareBasis|seaCapSailTimeEnd)\b", RegexOptions.Compiled), "2026-12-29", "線 fx/shipshare（〈AI の推奨・確認待ち〉・設計 root1229_shipshare.md 版 2）：清算で国の船を州へ割る取り分（凍った州を除く和）を消した＝国の全ての港が国の船の 1 つの残りを使う。計器の列は州の海の容量が無くなったので、州の荷の時間 seaNeedSailTimeEnd へ替えた"),
        ("DeletedPortGate", new Regex(@"\b(PortBuildCostPerUnit|PortHelps|PortWaits|ShipsShort|PortInvestorGate|PortInvestorQuarter)\b", RegexOptions.Compiled), "2026-12-30", "線 fx/portprice（〈AI の推奨・確認待ち〉・設計 root1230_portgate.md 版 3）：港の手置きの建設費 40 と、〈国の船が尽きた時に国の全ての港が開く〉門を消した＝建設費は州の労働と製材の代金、建てるかは設備 1 の得と持つ費用の比べ（Transport.PortBillOf）"),
        ("DeletedPortCongestionTarget", new Regex(@"\b(PortCongestionTarget)\b", RegexOptions.Compiled), "2026-12-29", "線 fx/shipshare（〈AI の推奨・確認待ち〉・設計 root1229_shipshare.md §15）：港の投資の門の閾値（州の律速率 0.9 未満）を消した＝門は〈国の船が尽きて荷の通らない州が国に在る〉と〈この港に待つ荷が残る〉の 2 つ（Transport.PortHelps）"),
        ("DeletedWaterBudget", new Regex(@"\bInfraBudgetScale\b", RegexOptions.Compiled), "2026-12-29", "名簿 444・線 fx/waterbudget（設計 root1229_waterbudget 版 2・〈AI の推奨・確認待ち〉）：残りの歳入の 15% を人口の割合で州の水道へ配っていた係数。水の予算は、行政と同じ使えるお金から、必要 1 単位あたり同じ額で立てる（Fiscal.WaterBudget）。"),
        ("DeletedSupplyShip", new Regex(@"\b(ColonialShipBurden|OccupiedShipCapacity|LastColonialUpkeepPerMonth|ColonialUpkeep|claimColonialUpkeepPerMonth|LandBurdenEnd)\b|landShipBurdenAdded(Index|LandCount)\b|land(5y|20y|\{y\}y)ShipPerMonth\b", RegexOptions.Compiled), "2026-12-29", "線 fx/supplyship（〈AI の推奨・確認待ち〉・設計 root1229_seahaul.md 版 2 の段 1）：荷を積まない植民地の補給の船（負担が船の目標と使える船に掛かる）と、国庫が買う燃料・費目〈植民地の維持〉・計器の実の負担の列を消した＝本国と植民地の荷は清算がもう海の荷として船を使わせている。AI の土地の損得の見込み（Colonial.ShipBurdenOf）だけが残る"),
        ("DeletedOh2426", new Regex(@"\b(FinancialHeat|FinancialHeatHot|OverheatFragility|OverheatFragilityThreshold|HeatClampMax|PolicyRateHeatLow|PolicyRateAtHeatLow|PolicyRateHeatHigh|PolicyRateAtHeatHigh|HeatPeak|HeatPeakDecay|OverheatMark|OverheatDepressions|OverheatShare|_prevHeatHot|heatHot)\b|(?:\\t|\b)heatQ\b|\b(?:[bB]ank|dbank)[!?]?\.Heat\b", RegexOptions.Compiled), "2026-12-21", "台帳 A134・名簿 478・393・00一覧の 0 の 471・(2426) c387oh（〈AI の推奨・確認待ち〉）：金融の過熱度（貸し÷投資家の前の月の所得から出る上限）を欄・係数・AI の金利の直線・恐慌の原因の分け・計器の列・知らせごと消した＝所得の落ちは貸しの上限だけを通る"),
        ("DeletedRs2374", new Regex(@"\b(PreTightenHeatFrac|PreTighteningInterestRate|OverheatHeatThreshold|TighteningInterestRate|NeutralInterestRate)\b", RegexOptions.Compiled), "2026-12-28", "00一覧の 0 の 463・(2374) c374rs（〈AI の推奨・確認待ち〉）：AI の政策金利の目標を過熱度の境で 0.22→0.32→0.45 と跳ばせる段の定数と、予防の引き締めの割合の係数＝目標は過熱度に比例する 1 本の直線"),
        ("DeletedPanicBuy", new Regex(@"\b(PanicBuyWeight|SelfPanMax)\b", RegexOptions.Compiled), "2026-12-29", "線 fx/towngate3（〈AI の推奨・確認待ち〉・設計 root1228_towngate.md §14・腕 arms56）：棚が目標の 1/4 を切ると主食の欲しい量を最大 1.5 倍にする固定の倍（買い占め）を、係数・食の混ざりの頭の配列・計器の写しごと消した＝欲しい量は人数の必要だけから決まる。"),
        ("DeletedTownGate", new Regex(@"\b(FamineMigrationFillGate|MigrationTemperature|MigrationValues|MigrationValueRow)\b", RegexOptions.Compiled), "2026-12-28", "線 fx/towngate（〈AI の推奨・確認待ち〉・設計 root1228_towngate.md）：農村→町の移りの、食の充足 0.8 の門と、門の月に町から村へ戻す値打ちの式（現金＋自給−家賃）と、所得の差を割る名目の 0.15 を消した。町の人数の目標は、行きたい人数と、町の今月の稼ぎで養える人数の足りない側（PopDecision.MonthlyFlow）。"),
        ("DeletedPu2369", new Regex(@"\b(AutoEngineerInviteFrac|EstateRepay|EstDebtSettled|EstSettledSnap|_estRepay)\b|(?:\\t|\b)estateDebtSettledPerQuarter\b", RegexOptions.Compiled), "2026-12-28", "名簿 536（(2369) c373pu・〈AI の推奨・確認待ち〉）：近代化投資の率の先書き（AI の国は直後の DecideQuarter が書き直す）と、呼び手 0 の相続の返しの印と列 estateDebtSettledPerQuarter"),
        ("DeletedPu2364", new Regex(@"\b(DiagFoodRatio|DiagLandRoom|LandsaleGateTol|StProcPeek|ClsflowPeek|MarryinNatOf)\b|(?:\\t|\b)activeRegionsN\b|\\tactualStruct\b", RegexOptions.Compiled), "2026-12-28", "(2364) c372pu 一掃の束・名簿 488・537・読み手の無い診断の欄 DiagFoodRatio・DiagLandRoom（(2359) で消えた）・計器の列 activeRegionsN（regionsN と同じ）・actualStruct（newStruct と同じ・タブの後に続く見出しの字）・呼び手 0 の計器の口（〈AI の推奨・確認待ち〉）"),
        ("DeletedCg2348", new Regex(@"\b(OffGoldCapitalPenalty|CreditGoldTerm|goldTerm|creditGold)\b", RegexOptions.Compiled), "2026-12-27", "台帳 A150（作者 12-23「報道の自由が工業投資 →消す。似たようなものが他にもあれば消す。」）・名簿 202・(2348) c368cg：兌換していない国の、外国からの信用に掛けていた手置きの 0.5 倍を、係数・World の欄・画面の行〈兌換評点〉ごと消した＝信用が下がるのは為替が 1 を割った分だけ"),
        ("DeletedPr2341", new Regex(@"\bNewsConsciousnessFloor\b", RegexOptions.Compiled), "2026-12-27", "名簿 201（(2341) c367pr・作者 12-06「固定倍率は全て消す予定」・台帳 A149）：新聞が無くても法の段だけで意識を上げていた床 0.3。報道の法の効きは、届いた新聞のうち州の取り締まりを逃れて読める分から出す（Politics.PressBannedShare・RegionStateReach）。"),
        ("DeletedWelfareNeed2277", new Regex(@"\b(WelfareRevenueShare|WelfareCostRatePerMonth|PensionCostRatePerMonth|DiagSfPensionToSoldiersCum|pensionToSoldiersCum|BenefitClaim|OnWelfare|PensionerShare)\b", RegexOptions.Compiled), "2026-12-25", "(2277) fx/welfareneed・設計 root1225_welfareneed 版 3 §4-3：社会保障と年金の額を足りない分（食の代金−手持ち）から決める＝歳入の余りの 8 割で配る形と固定の月額の係数・兵士への年金の計器を消した（作者のセッション 12-25 の決め〈AI の推奨・確認待ち〉）"),
        ("DeletedPu2315", new Regex(@"\bFactionMutations\b|\bSecessionHold\b(?!\s*\()", RegexOptions.Compiled), "2026-12-26", "名簿 472 と名簿に行の無い死んだ欄（(2315) c361pu・〈AI の推奨・確認待ち〉）：World の診断の欄 SecessionHold（読み手は試験 1 本）と FactionMutations（書き手 0）。NationBrief.SecessionHold(…) は別物の関数（名の後ろに丸括弧が付く物は数えない）"),
        ("DeletedPu2310", new Regex(@"\bUseOf\b", RegexOptions.Compiled), "2026-12-26", "名簿 538 の残り（(2310) c360pu・〈AI の推奨・確認待ち〉）：試験だけが読んでいた財の使われ方を返す小さい関数 Catalog.UseOf を消した（財の欄 GoodDef.Use を直に読む）。"),
        ("DeletedPg2300", new Regex(@"\b(BattleLogEnabled|PerYearToPerDay|NearestParty|RequiresNameOf)\b", RegexOptions.Compiled), "2026-12-26", "名簿 535・538（(2300) c358pg・〈AI の推奨・確認待ち〉）：戦闘の年表の旗（既定 1 で条件を外した）と、試験だけが読んでいた小さい関数 3 本を消した。"),
        ("DeletedMerchEntry", new Regex(@"lockABlockedMerchant", RegexOptions.Compiled), "2026-12-26", "商人へ入る道の元手の門の直し（設計 root1224_merchentry.md の甲・形は〈AI の推奨・確認待ち〉・実装ログの番号は (2327)）：商人の入口の〈工場労働者の純資産が州の平均以上〉の門と、空の商人の例外と、それを写す計器の列を消した＝入りと出は Meritocracy.MerchantFlow の 1 本"),
        ("DeletedCoupleBirth", new Regex(@"\b(InitialFertileShare|FertileShareFloor|BirthWeight|massBirthWeight|massBirthKey|regBW)\b", RegexOptions.Compiled), "2026-12-25", "(2327) 出生を州の夫婦の数で決める線（台帳 A171・A152・形は〈AI の推奨・確認待ち〉）：開幕に凍らせた〈産める割合〉と下限 0.05・それで割る層の重み・その 2 組の鍵を消した＝出生は州の夫婦の数、子は父と母の階級へ半分ずつ"),
        ("DeletedInvestSignal", new Regex(@"\b(EquipmentReturnShare|StateInvestWeight|IndSaturation|InvestmentReturn|IndProductivityGain|IndProductivityScale|IndCapitalCost|CrowdingOutWeight|EquityHeatEuphoria|CrowdingPremium|CapitalIndTarget|IndustrializationRoomTarget|AbsorptionOf|EliteForFullTech|HdroomCount|HdroomRow)\b|\b(?:EconomyStep\.|double )ReturnShare\b|\bCapitalMarket\.Headroom\b|\b(?:r|rg|region|Region)\.FinancialHeat\b", RegexOptions.Compiled), "2026-12-26", "線 fx/investsignal（〈AI の推奨・確認待ち〉・設計 root1226_modernsignal.md）：AI の近代化と外国の資本の信号を、工業化度の飽和とハードルの式から工場の儲けへ替え、式・係数・州の写しの欄 2 つ・目盛りの 4.0（2 つ）・識字の吸収の倍を消した。国の金融の熱（World.FinancialHeat）は銀行・AI の金利・画面が読むので残る"),
        ("DeletedInvest", new Regex(@"\b(IndInvestmentSpeed|SeesVacancy|CapvanBudget|CapvanConsTerms|cnLostAbsorb|constructionMarginalGainMean|constructionHurdleMean|gainWithTechMean|crowdingPremiumMean|financialHeatMean|netReturnMean|absorbFactorMean)\b|\bFactoryEquipment\.Occupancy\b", RegexOptions.Compiled), "2026-12-26", "線 fx/invest（〈AI の推奨・確認待ち〉・設計 root1223_privinvest.md 版 4・root1226_idlelabor.md §3）：民間の建設の望みを工業化度の飽和の式×識字の吸収×州の埋まりから工場の儲けへ替え、投資の速さの係数・埋まりの掛け・その計器の列を消した。飽和とハードルの式は AI の信号の側だけに残る"),
        ("DeletedSd2277", new Regex(@"\b(EmptySeatIncome|_seatWorld|_seatPayRate)\b", RegexOptions.Compiled), "2026-12-25", "(2277) c354sd（台帳 A177・形は〈AI の推奨・確認待ち〉）：兵 0 の席だけの所得の式と、国の受け取りの比の控えを消した＝席の所得は SeatIncome の 1 本で、受け取りと働き手の分の比は州で人を動かす前に HoldSeat が 1 度だけ読む"),
        ("DeletedEduin", new Regex(@"\b(SchoolingConversion|convertNow)\b", RegexOptions.Compiled), "2026-12-24", "台帳 A149 の教育の行（〈AI の推奨・確認待ち〉）：受けた教育の中身を最初の政治の段で今の法の値に埋める道（−1 の印ごと）を消した＝中身は開幕の法の値で始まり、TechEducation.GrowLiteracy が読み手の人数の重みで動かす"),
        ("DeletedLolr", new Regex(@"\b(LolrHeatTrigger|LolrMinFunding|LolrReserveBoost|EffMaxLoans)\b", RegexOptions.Compiled), "2026-12-24", "〈AI の推奨・確認待ち〉恒等の線〈通らない道〉：最後の貸し手の準備の拡張を係数 3 本ごと消した＝広げた次の行で返せる額（裁定 A16）へ切り戻すので、基線 m2349 の種 1〜10 では返せる額が全ての日で縛り一度も効いていない（S11 の種 14 だけは効いていた＝ネーデルラントの 1791〜1813 年に、返せる額が縛らなかった日が 2,220 日）"),
        ("DeletedLx2242", new Regex(@"\b(LuxuryIncomeElasticity|DomesticServiceIncomeFactorExponent|DemandElasticityMaxLuxury|DistributeWorldRealIncome|LuxuryRatio\w*|LuxPopMonths|LuxNonPos\w*|LuxInvalidPopMonths)\b|(?i:worldRealIncomePerCapitaPerMonth)", RegexOptions.Compiled), "2026-12-24", "(2242) c347lx（〈AI の推奨・確認待ち〉）：贅沢と家事奉仕の量を〈世界の平均の所得との比の冪〉で決める式を、先月の手取りの残りの割り当て（LuxuryResidual）へ替えた＝所得の弾力 2 本・値段の下がった時の留め・世界の平均の配りと欄・計器 5 列・計算量の件数と単価の旧い名。名簿 311 の贅沢の分"),
        ("DeletedTariffFx", new Regex(@"\b(TariffRetaliationBias|TradePolicyReaction|TariffNote|AiTariffEmaRate|AiTariffRelaxation|AiTariffSurgeRatio|AiTariffImportFloorShare|TariffReactionMax|LosingImportShare|DomesticMarginNegative|_importEma|ReactProtectiveTariff)\b", RegexOptions.Compiled), "2026-12-24", "線 fx/tariff（〈AI の推奨・確認待ち〉）：AI の輸入の記憶と急増の線・緩め・輸入の床と、プレイヤーの目標にも黙って足された報復の偏りを消した。関税の目標は UtilityAgent.DecideTariff が今の盤面だけで決める"),
        ("DeletedFxArtisanGate", new Regex(@"\b(lockABlockedArtisan|PettyEntryRatePerQuarter|[lL]ockBOpen)\b", RegexOptions.Compiled), "2026-12-26", "台帳 A155（職人の条件は なし）・線 fx/artisangate：職人の入りの元手の門を消した＝門が開いているのに空の職人で止まる、を数える merch_s の列も消した。商人の側の門は線 fx/merchentry で先に消えているので、小商いの入りの率 PettyEntryRatePerQuarter と、門の開閉の列 lockBOpen も読み手が無くなり一緒に消した（〈AI の推奨・確認待ち〉）"),
        ("DeletedMn2237", new Regex(@"\bsc\.Bill\b|\bbool\[\]\??\s+Bill\b|\bImpOldBudget\b|importOldRuleBudgetStartPerQuarter", RegexOptions.Compiled), "2026-12-24", "(2237) c346mn（〈AI の推奨・確認待ち〉）：手形を切れる州の表 ClearScratch.Bill（〈商人の居る州〉と同じ意味になった）と、消えた旗の〈旧の規則の予算〉の写し（計器の欄と cearn_s の列）を消した"),
        ("DeletedRc2225", new Regex(@"\b(ModernizationFrac|ModernizationBudget|ApplyModernizationInvestment|ModernizeReturnShare|ModernizationToRecruit|ModernizationCostGdpShare|ModernizationOldGuardResist|OpeningModernizationFrac|AutoModernizationFrac|ModernizeInvestFrac|ModernizationText)\b|\bTreasuryCat\.Modernization\b", RegexOptions.Compiled), "2026-12-22", "台帳 A140（作者 12-22〈推奨でよい〉）・名簿 200・536・(2225) c343rc：近代化投資の残り物を技師の招聘の名へ（レバー・予算・費目・係数・設備の収益の信号）"),
        ("DeletedLd2232", new Regex(@"\b(GoldStandardRateDiscount|BondRateRepresentationDiscount|PolityBondDiscountText|BondConvMul|BondReprMul|BondRepr|BondGold|convDiscount|reprDiscount)\b", RegexOptions.Compiled), "2026-12-24", "台帳 A150（作者 12-23「報道の自由が工業投資 →消す。似たようなものが他にもあれば消す。」）・名簿 98・(2232) c345ld：国債の金利に掛けていた兌換の 4 割引と議会の 1 割引を、係数・計器の列・画面の読まれない欄ごと消し、水準を割引の後へ置き直した"),
        ("DeletedLi2228", new Regex(@"\b(PressFactor|CensorshipPressFactor|EliteMultiplier|EmergentElite|EliteBreakdownLine|Elite)\b", RegexOptions.Compiled), "2026-12-23", "台帳 A150（作者 12-23「報道の自由が工業投資 →消す。似たようなものが他にもあれば消す。」）・名簿 265・(2228) c344li：報道の法と教育の法が投資の吸収に掛かる倍率と、平均の識字の写しだった World の欄（書き手・建国の写し・報告の 2 行）を消した"),
        ("DeletedLf2220", new Regex(@"\b(SeizureChill|SeizureInvestmentChill|SeizureChillDecay|WomenEduLitBonus|WomenEducationLaw)\b", RegexOptions.Compiled), "2026-12-23", "台帳 A134・A150・名簿 485・447 の一部・(2220) c342lf：無補償で工場を取られた資本家の次の投資の予算を ×(1−恐れ) で減らす掛け算（状態・係数 2 つ）を消した。(2220) 続きの項 2：女性の教育権の段で母と女性の識字を 1.25 倍にする上乗せ（係数 WomenEduLitBonus と口 WomenEducationLaw）も消した"),
        ("DeletedLt2214", new Regex(@"\b(RevolutionTerror|TerrorPurgeCumulative|_prevTerror|ResolveRevolt)\b", RegexOptions.Compiled), "2026-12-23", "台帳 A150・名簿 220・(2214) c341lt：革命で失脚した層の人口・貯蓄・国債の 0.25 を奪う手置きの倍率を、関数・累計・知らせごと消した"),
        ("DeletedBdTradeWeight", new Regex(@"\b(TradeWeight|TradeWeightBase|TradeWeightGdpSlope|DefaultTradeWeightBase|UpdateTradeWeights)\b", RegexOptions.Compiled), "2026-12-24", "機能の台帳 S09-30・束 bd/trade（線 fx/trade と fx/tariff の合流）：国の交易比重（0.15＋0.10×取扱高の相対）は、交易の率と関税の報復の 2 つの読み手が両方の線で消えて読み手 0 になったので、欄・正規化・係数 2 本ごと消した（〈AI の推奨・確認待ち〉）"),
        ("DeletedFxTradeAccess", new Regex(@"\b(TradeAccess|ExternalTradeAccess|natAccess|OgAcc0)\b", RegexOptions.Compiled), "2026-12-24", "台帳 A146・名簿 354・492・線 fx/trade：国の交易の率（交戦の相手の比重を失う・下限 0.1）を消した＝戦時は敵の組の表（FillEnemyPairs）が売り買いを止める（〈AI の推奨・確認待ち〉）"),
        ("DeletedFxHegemon", new Regex(@"\b(HegemonContainmentTrade|HegemonContainmentMax|ApplyHegemonContainment|_hegemonContainLost)\b", RegexOptions.Compiled), "2026-12-24", "名簿 164・165・機能の台帳 S09-29〈消す〉・線 fx/trade：覇権国の交易の率を手置きの倍率と上限で直に削る封じ込めを、関数・欄・係数ごと消した（〈AI の推奨・確認待ち〉）"),
        ("DeletedEm2204", new Regex(@"\b(HasEmbargo|_embargo)\b", RegexOptions.Compiled), "2026-12-22", "台帳 A141 の 2・A142・(2204) c339em：禁輸の状態（挑発に付くだけの印）を消した＝（交易の率も後で消えた）"),
        ("DeletedDr2189", new Regex(@"\b(MiddleFallThreshold|MiddleFallRatePerQuarter|ArtisanDeclineRatePerQuarter|ClsRtArtisanDecline|ClsArtisanDeclineOut)\b", RegexOptions.Compiled), "2026-12-15", "台帳 A101・名簿 427・(2189) c336dr：中流の持ち金の転落の線と職人の衰えの道を消し、中流の出を 率×(1−稼ぎ÷点) の 1 本へ（率は MiddleExitRatePerQuarter へ名替え）"),
        ("PriceFactorMin", new Regex(@"\bPriceFactorMin\b", RegexOptions.Compiled), "2026-12-16", "(1939) c274pf 線ロ・名簿 210・台帳 A100：需要の値段の因子の下の留め 0.4 を係数ごと消した（11-11 問い 2〈作者「13 の問い→全て推奨でよい」〉）"),
        ("RebelArmsSpent", new Regex(@"\bRebelArmsSpent\b", RegexOptions.Compiled), "2026-12-17", "名簿 305・台帳（外部監査の確かめ）：反乱の側の武器の支出の累計＝(2184) c335pb で消した。民間の武器購入の法と旗は A079 で残す"),
        ("CumPrivateIndustrialization", new Regex(@"\bCumPrivateIndustrialization\b", RegexOptions.Compiled), "2026-12-17", "名簿 371・台帳（外部監査の確かめ）：廃止済みの工業化度の私的な累計＝(2184) c335pb で消した"),
        ("TechLevel", new Regex(@"\bTechLevel\b", RegexOptions.Compiled), "2026-10-16（09-29 の発言を採った）・2026-12-02", "記憶 pob-abstract-scalar-abolition-2026-10-16「技術水準 TechLevel→廃止」・台帳 A016"),
        ("WorldTechLevel", new Regex(@"\bWorldTechLevel\b", RegexOptions.Compiled), "2026-10-16・2026-12-02", "記憶 pob-abstract-scalar-abolition-2026-10-16（技術水準の廃止の一部）・台帳 A016"),
        ("Industrialization", new Regex(
            @"\b(TotalIndustrialization|MeanIndustrialization|IndustrialFrontier|UrbanIndSmoothed|IndustryInvestRegionCap|avgInd|indPopSum|indPopWeight)\b|\.Industrialization\b|\bIndustrialization\s*=|\bcfg\.Industrialization\b|\bc\.Industrialization\b",
            RegexOptions.Compiled), "2026-10-16（二重計上の裁定）・2026-12-02", "記憶 pob-abstract-scalar-abolition-2026-10-16（工業化度は既裁定）・台帳 A016"),
        ("WarExhaustion", new Regex(@"\bWarExhaustion\b", RegexOptions.Compiled), "2026-11-25（厭戦の 2 段の廃止）", "台帳 B014・記憶 pob-smoothing-units-quarterly-2026-11-25"),
        ("MilWar", new Regex(@"\bMilWar\b", RegexOptions.Compiled), "2026-10-16", "記憶 pob-abstract-scalar-abolition-2026-10-16「厭戦状態は戦争の傷により表現できるので二重計上」"),
        ("Satisfaction", new Regex(@"\b(Satisfaction|MeanSatisfaction)\b", RegexOptions.Compiled), "2026-11-25", "台帳 B018・記憶 pob-discontent-militancy-split-2026-11-25"),
        ("EffectiveCorruption", new Regex(@"\bEffectiveCorruption\b", RegexOptions.Compiled), "2026-09-08（10-16 に再確認）", "記憶 pob-abolish-corruption-and-decay-scalars・pob-abstract-scalar-abolition-2026-10-16"),
        ("LastBlockadeRisk", new Regex(@"\bLastBlockadeRisk\b", RegexOptions.Compiled), "2026-12-02", "台帳 A015「海上封鎖の危険の値 削除で」"),
        ("EraFactor", new Regex(@"\bEraFactor\b", RegexOptions.Compiled), "不明", "TechLevelRemovalTests 段4（時代係数・旗 EraOff は (843) で焼き込み）に出る名。作者の裁定の日は台帳・記憶に見つからない"),
        ("Megaproject", new Regex(@"\bMegaproject\b", RegexOptions.Compiled), "2026-11-12", "記憶 pob-delete-prestige-megaprojects-2026-11-12"),
        ("DeletedAc1742", new Regex(@"\b(AntiCorruption|EraMigrationScale|EraNavalFuel|ModernizerAgent|ArmyProfessionalism|BornOfSecession)\b", RegexOptions.Compiled), "2026-12-09", "台帳 A019・A024・作者 12-09〈威信など過去に廃止した値がソースコードに残っていれば、全部消してください〉(1742) c221ac（汚職の根絶の区分・時代の係数の 2 本・近代化の AI・軍の練度・分離の印）"),
        ("DeletedDx1566", new Regex(@"\b(UnionRepression|FloorOf|OpenForces)\b", RegexOptions.Compiled), "2026-12-03", "台帳 A019・A024（世界を変えない物は一回で修正・使わなくなった値は消す）(1566)"),
        ("DeletedMx1664", new Regex(@"\b(PopDebtLossShare|NavalFuelSortieFloor|ClosedWealthMultiple|WarCoercionDrain|LaborUnionToleratedOutputMul|LaborUnionControlledOutputMul|BracketOf|DiscFollowsOwnerAll|DiscoveredFollowsOwner)\b|\b(?:coef|Coef|c)\.UnionBargaining\b|\bdouble UnionBargaining\b", RegexOptions.Compiled), "2026-12-06", "台帳 A058・0 の㊸（休眠と 1.0 の倍率の名を消す・旗 UnionBargaining と DiscoveredFollowsOwner を焼き込む・作者「全て推奨で」で推奨を採った）(1664)"),
        ("DeletedP3_2179", new Regex(@"\b(NavalFuelPerGauge|NavalFuelFillSmoothing|NavalFuelFillEma|NavalFuelMul|NavalFuelStep|WarExitFromCapacity|ColonizeWillSuperiorityDiscount|DynMandateFoodWeight|FaminePushMaxFracBoost|UnificationV1Only)\b|\bPolitics\.WarCapacity\b", RegexOptions.Compiled), "2026-12-22", "(2179) c334p3 名簿 75・452・11・407・110・136・148・245（死んだ旗と値 1 の係数の焼き込み・作者 2026-12-09 ④「過去に廃止した値がソースコードに残っていれば、全部消してください」）"),
        ("DeletedPg2190", new Regex(@"\bIsolationExportWeight\b", RegexOptions.Compiled), "2026-12-22", "(2190) c336pg 名簿 184（値 1 の係数の焼き込み・作者 2026-12-09 ④「過去に廃止した値がソースコードに残っていれば、全部消してください」）"),
        ("DeletedFs1951", new Regex(@"\b(?:coef|Coef|c)\.(FactorySlots|SlotWear|BuildSeesVacancy|RecipeEquipment)\b|\bdouble (FactorySlots|SlotWear|BuildSeesVacancy|RecipeEquipment)\b", RegexOptions.Compiled), "2026-12-16", "00一覧 〈次の波〉線 6-1・(1951) c277eq 工場の器の旗 4 本（FactorySlots・SlotWear・BuildSeesVacancy・RecipeEquipment）の焼き込み（既定 1 の道だけを残し、旗 0 の道と欄を消した・欄の読み書きの形だけを数える）"),
        ("DeletedCp1663", new Regex(@"\b(PanicSensitivity|DrawdownPanic|DebtDeflationWeight|BankRunSensitivity|BankRunMax|FiscalDefaultPanic|LolrDrawdownTrigger|ConfidencePivot|LolrStrength)\b", RegexOptions.Compiled), "2026-12-06", "台帳 A058「固定倍率は全て消す予定だが、まだ残っている？見つけ次第、消してください」＝束 4 信用の恐慌の倍率 7 本と読み手が無くなった 2 本 (1663)"),
        ("DeletedSr1670", new Regex(@"\b(SatReadersToDiscontent|DiscontentRaw|DiscontentTerms)\b", RegexOptions.Compiled), "2026-12-06", "00一覧 0 の㊹・(1670) c199sr 旗 SatReadersToDiscontent の焼き込み（旗 0 の道と、その道だけが読む DiscontentRaw・DiscontentTerms を消した）"),
        ("DeletedSa1746", new Regex(@"\b(MeanSatisfactionPol|DominanceInstabilitySatisfaction|CoopPublicSatPivot|DynMandateSatWeight|DynMandateSatPivot|ScanMeanSatAndMandateBase|SatRecentMean|SatRecentSwing|SatRecentQuarters|JudgedSat|WorstSat|WorstSatNation|WorstSatDetail|WorstSatName|IsWarMauledRump|SpawnedDuringPlay|FoundingActiveProvinces|FoundingPopulation)\b", RegexOptions.Compiled), "2026-11-25（12-09 の (1746) で値を消した）", "台帳 B018「満足度(これは廃止できるか？）」「はい。不満度はあくまで政治アクションの値です」・(1746) c222sa（協力度・天命・一党支配の門・ハーネスの満足度の合格線とその材料・読み手が 0 になった建国時の欄と途中で生まれた印）"),
        ("DeletedDt1669", new Regex(@"\b(ProjectionRuleMin|ProjectionUsesLand|OriginNations)\b", RegexOptions.Compiled), "2026-12-06", "0 の㊷・機能の台帳 S27-H015〈消す（設計 §7〈消す（C′）〉）〉＝投射の起点の休眠の枝（届かない値 1.1）とその門（外交の組の並列・国の締めの並列）・作者「全て推奨で」で推奨を採った (1669)"),
        ("DeletedXp1743", new Regex(@"\b(ExternalPressure|ReformPressureBoost|ExternalPressureNationalism|ExternalPressureInlandFactor)\b", RegexOptions.Compiled), "2026-12-09", "(1743) c221xp 外圧と係数 3 本（台帳 A019・A024・作者 12-09「威信など過去に廃止した値がソースコードに残っていれば、全部消してください」）"),
        ("DeletedFb1673", new Regex(@"\b(NonElectiveSeatsEmpty|ParliamentSeatsWithoutGap|NationalismFromDispersion|UnificationWarWeary|UnificationSkipFormed|SpreadNeedFascismDecline|DiscoveryPriceInitFromCost|DependencyCycleBreak)\b", RegexOptions.Compiled), "2026-12-07", "00一覧 0 の㊻・(1673) c200fb 期限を過ぎた旗 8 本の焼き込み（旗 0 の道と定義を消した）・作者 2026-11-30「全て推奨で」で推奨を採った"),
        ("DeletedFc1677", new Regex(@"\b(StapleLedgerSum|HarvestShortfallToMarket|RecipeCostFollowsProductivity|ClearingIdleThrottledScan|ClearingIdlePotentialReweight|LordReligionStake|LordIntermediaryStake)\b", RegexOptions.Compiled), "2026-12-07", "00一覧 0 の㊻の続き・(1677) c201fc 期限を過ぎた旗の焼き込みの束 2（旗 0 の道と定義を消した）・作者 2026-11-30「全て推奨で」で推奨を採った"),
        ("DeletedFk1682", new Regex(@"\b(SubsistenceStage2|RailNeedByOutput|SoldierVacancyFromZero|TradeBuyBySupplyCurve|PaySalesToProducerBook|ArrearsBeyondOpenedRoom|RecruitDestByVacancy|SoldierToVacantSeat)\b", RegexOptions.Compiled), "2026-12-07", "00一覧 0 の㊻の続き・(1682) c202fk 期限を過ぎた旗の焼き込みの束 3（旗 0 の道と定義を消した）・作者 2026-11-30「全て推奨で」で推奨を採った"),
        ("DeletedFh1686", new Regex(@"\b(CapSkipSellerPotential|FamineGateReturnsRural|LawPrefSinglePeaked|DomesticStayFoodFill|DestFoodSymmetric|StateProcureAsSold|FactionFloorByRegion|FactionStrengthByMilitancy)\b", RegexOptions.Compiled), "2026-12-07", "00一覧・flag_life.tsv の期限（133〜156）を過ぎた旗 8 本の焼き込み（旗 0 の道と定義を消した）(1686) c203fh・作者 2026-11-30「全て推奨で」で推奨を採った"),
        ("DeletedFj1690", new Regex(@"\b(PriceSupplyImportOnce|PriceDemandExportOnce|PriceSupplyCapWithExport|TargetStockByDemand|DepositInitFromCapacity|EquipFillPeaceNeed|ConscriptTargetByEnvelope)\b", RegexOptions.Compiled), "2026-12-07", "00一覧・flag_life.tsv の期限（180〜199）を過ぎた旗 7 本の焼き込み（旗 0 の道と定義を消した）(1690) c204fj・作者 2026-11-30「全て推奨で」で推奨を採った"),
        ("DeletedFl1694", new Regex(@"\b(NextCapitalHomeFirst|NextCapitalCoreFirst|DiscoveryCarrierDownstream|ColonyLabelsFromData|MajorityLabelTierOrder)\b", RegexOptions.Compiled), "2026-12-07", "(1694) c205fl 期限を過ぎた旗 5 本の焼き込み（旗 0 の道は生きた台本に無い・旗ごと消した）。台帳 A019・A024（使わなくなった値は消す）"),
        ("DeletedDp1778", new Regex(@"\b(DepositYearsAtBirth|BonanzaDepositYears)\b", RegexOptions.Compiled), "2026-12-10", "(1778) c231dp 鉱物の埋蔵の年数を財のデータ GoodDef.DepositYears へ・鉱物ごとの鉱脈では大鉱床の足しが当たらないので消した（上書き 16 の列 ③・作者「全て推奨で」で推奨を採った）"),
        ("DeletedFxDeposit", new Regex(@"\b([dD]epositYears|MineralDepositInitial|MineralDeposit|EnsureMineralDeposits)\b", RegexOptions.Compiled), "2026-12-24", "fx/deposit 鉱脈の初めの量を〈最初に掘った月の目標×年数〉から〈財の延べ人手×生産性〉へ替え、年数の欄・初めの量と残りの配列・捕らえる段を消した（B12・AI の推奨・確認待ち）"),
        ("DeletedCs2165", new Regex(@"\b(ConscriptionExhaustionWeight|ConscriptionFrontStep|ConscriptionEnemyRatioWeight|ConscriptionFloorFraction)\b", RegexOptions.Compiled), "2026-11-11・2026-12-06", "(2165) c331pg 名簿 118〜120・固定の倍率は全て消す予定・徴兵の深さの塊は (1676) c201cd で本体から消えた"),
        ("DeletedDh1783", new Regex(@"\bDiscoveryOwnHalfShare\b", RegexOptions.Compiled), "2026-12-11", "(1783) c233dh 2 の 51・発見の自国の項の半分点の係数を消し、1÷その月の国の数（盤面）から導く（作者「全て推奨で」で推奨を採った）"),
        ("DeletedDc2070", new Regex(@"\b(DiscoveryClockStock|DiscoveryClockWorldPerMonth|DiscoveryOwnHalfPerMonth|ClockStage|OwnCapacity)\b", RegexOptions.Compiled), "2026-12-19", "(2070) c305dc A112 の旗 DiscoveryClockStock を焼き込み、旧の絶対量の時計の道（W0・Am・ClockStage・OwnCapacity）を同じ線で消した（台帳 A112・作者 2026-12-09 ④）"),
        ("DeletedMg1781", new Regex(@"\bMineralGradeFactor\b", RegexOptions.Compiled), "2026-12-11", "(1781) c232mg 0 の 77・鉱脈の品位の配列は残り÷初めの量と膝・床から導けるので消した（セーブに載る状態が 1 本減る・作者「全て推奨で」で推奨を採った）"),
        ("DeletedFk1699", new Regex(@"\b(CollapsePeaceOneShare|ImposeCrownFromLoser|SecessionTreasuryByMoney|CollapseReachPushShare)\b", RegexOptions.Compiled), "2026-12-08", "(1699) c206fk 期限を過ぎた旗 4 本の焼き込み（旗 0 の道は生きた台本に無い・旗ごと消した）。台帳 A019・A024（使わなくなった値は消す）"),
        ("DeletedFm1702", new Regex(@"\b(SummonByInterestShare|RailByRegion|TreatyPortHomeOnly)\b", RegexOptions.Compiled), "2026-12-08", "(1702) c207fm 期限を過ぎた旗 3 本の焼き込み（旗 0 の道は生きた台本に無い・旗ごと消した）。台帳 A019・A024（使わなくなった値は消す）"),
        ("DeletedTp1740", new Regex(@"\b(TreatyPortWinnerDistanceKm|TreatyPortLapseRatio|TreatyPortReparationMult|TreatyPortFadeSpeed|TreatyPortLapse|TreatyPortTariffScale|TreatyPortOpened|TreatyPortShare|CpTpMult|TpMultW|TreatyPortLike|TportTable)\b", RegexOptions.Compiled), "2026-12-09", "(1740) c220tp 条約港と不平等条約を州の外国の持分へ（距離の門・賠償の倍・風化の閾値と専用の速さ・年表の 2 つの型・計器 tport_s を消した）。作者 12-09「工業化度・技術水準・条約港は廃止済みです。改修の際に参照しないでください」・台帳 A005・B056"),
        ("UnequalTreatyRead", new Regex(@"\b(UnequalTreatyInForce|TreatyPortInForce)\b", RegexOptions.Compiled), "2026-12-09", "(1740) c220tp 条約港の真偽はシミュが読まない＝App の通知だけが読む（5 の束で消す）。作者 12-09「不平等条約についても、州の支配度で表現できる筈です。なので廃止」・台帳 A005"),
        ("DeletedLb1853", new Regex(@"\b(WartimeRationing|MilitaryExportBan|MilitaryExport|MilitaryExportAccess|MilitaryExportGoods|MilitaryExportTensionThreshold|MilitaryExportPrefScale|MilitaryExportAccessFloor|MilitaryOutputShare|MilExportAcc|milExportAcc|OgMil|SpecialistExitBan\w*|SpecialistExitLaw|LastSpecialistExit|GuildLaw\w*|GuildRent\w*|GuildShares|GuildDegree|GuildTargetFromBoard|guildRent|guildShare|guildDeg)\b", RegexOptions.Compiled), "2026-12-14", "(1853) c253lb 削除の束 β：戦時配給・軍需輸出の禁止・同業組合・技術者の出国禁止の法 4 本を、法の名・画面の行・議会と AI の手・好みの式・係数・効き（軍需財の売り手の届き・招聘の禁止の掛け算・買い手の楔の同業組合の項）と一緒に消した。台帳 A033・A079・上書き 20 (c) ③"),
        ("DeletedAl1849", new Regex(@"\b(OpiumPossession|OpiumExportBan|OpiumExport|OpiumAddiction\w*|ContrabandProductionFactor|OpiumGoodId|OpiumMiseryScale|OpiumLaborPenalty|OpiumBan\w*|OpiumExportPressure\w*|OpiumTradePrefScale|OpiumTension|NationalOpiumAddiction|OpiumOutputShare|StrikeProductionHit|StrikeMilitancyThreshold|HabitProfile|HabitLgStep|HabitlgTable|TheftPoolSum|TheftRecipientsEarnedSum|TensionReason\.Opium)\b", RegexOptions.Compiled), "2026-12-12", "(1849) c252al 台帳 A079（作者 2026-12-12 の答え）・名簿 82・232・233：阿片の専用の仕組み（依存の在庫・禁令の法 2 本・緊張の理由・闇栽培・密輸の漏れ）・罷業の減産・窃盗の流れを消した。阿片は普通の奢侈品の財（Catalog.OpiumId）として残す"),
        ("DeletedBx1846", new Regex(@"\b(Megaprojects?|DiscontentLawGap|MembershipContext|_pfTreatyPortInForce)\b", RegexOptions.Compiled), "2026-12-13", "(1846) c251bx 名簿 8・17・18・0 の 63 ③・巨大建造物の型と空の口と空の一覧・不満度の使わない引数と法の隔たりの係数・条約港の失効の通知の欄を消した。運河の門は CanalGate へ改名（式は同じ）。"),
        ("DeletedLr1854", new Regex(@"\b(LoanSpreadPerYear|PolicyRateLoanWeight|LoanRatePerYear|InvfinLoanRate|InterestCapitalization)\b", RegexOptions.Compiled), "2026-12-14", "(1854) c253lr 名簿 31・銀行の貸出の利払いの枝（既定 0 の係数 2 本でしか通らない）と計器の貸出金利の列を消した。World.cs・p03・p04 の他の名簿の値は別の機構の物＝触れない。"),
        ("DeletedSp1928", new Regex(@"\bSoldierPayMult\b", RegexOptions.Compiled), "2026-12-16", "(1928) c271sp 台帳 A058・兵の給与の倍率（値 1.0・読み手は全て ×1.0）を消した。給与は募集の 2 階級の労働の売れた量×州の労働の値段÷働き盛り"),
        ("DeletedBb1903", new Regex(@"\b(DesperationConsciousnessGate|SecessionHoldCoercion|CultureDistanceFromEthnic|SecessionHoldSharedArmy|SecessionHoldProjection|RuleOrderByRegion|FallAnchorCommonerMean|CurrencyMemoryFades|FactionMergeOnce|FactionMergeAbsorb)\b", RegexOptions.Compiled), "2026-12-15", "(1903) c265bb 焼き込みの束 B〈政治と社会〉の旗 10 本（旧の道が既定で死んでいた）を旗ごと消した"),
        ("DeletedPa1808", new Regex(@"\bPrivateAbsorptionBlend\b", RegexOptions.Compiled), "2026-12-12", "(1808) c240pa 名簿 211・民間の投資の吸収の門と係数（値 1.0・門は常に真）を消した。吸収の因子 CapitalCreditFloor と TechEducation.AbsorptionOf は残す"),
        ("DeletedRp1668", new Regex(@"\b(RegionalPriceLevelWeight|RegionalPriceLevelMin|RegionalPriceLevelMax|LocalPriceMultiplier)\b", RegexOptions.Compiled), "2026-12-06", "台帳 A058「固定倍率」の束 20（州の物価の乗数 3 本と欄 Region.LocalPriceMultiplier）・作者 2026-10-16「全てのバフ・デバフ(特に倍率を変更するもの）は全て削除したいです。」(1668)"),
        ("DeletedAb1739", new Regex(@"\b(ReligiousUnity|CulturalGoodId)\b", RegexOptions.Compiled), "2026-12-09", "(1739) c220ab 台帳 A019・A024・B057（作者 12-09「威信など過去に廃止した値がソースコードに残っていれば、全部消してください」）＝宗教統一度と象徴的主食の欄（読み手 0・world.json の鍵 37 行も消した）"),
        ("DeletedDk1719", new Regex(@"\bLandRejectKm\b", RegexOptions.Compiled), "2026-12-08", "(1719) c213dk 読み手 0 の定数 SeaGraph.LandRejectKm を消した。台帳 A019・A024（使わなくなった値は消す）"),
        ("DeletedSe1750", new Regex(@"\b(SteamBoost|ElecBoost|ElecLaborSave|ElecPerOutput|EnergyPerOutput|GridBuildRate|GridReplaceRate|ElecInfraGridBoost|ElecFill|SteamFill|EffectiveQty|GridCapacity|LastElecWant|ElecNeed|SteamNeed|PcEffQty)\b", RegexOptions.Compiled), "2026-12-10", "(1750) c223se 蒸気と電化の能力の倍・電化の省人を消し動力の効きを労働力の並存レシピだけにした（作者 10-16・11-11・11-30・plan.md §3〈蒸気・電化の倍〉・名簿 6・137・138・139・231）。送電網は案 (α) で読み手ごと消した"),
        ("DeletedEl1789", new Regex(@"\b(ElecInfraNeedPerUrban|ElecInfraBudgetScale|ElecInfraSanitationWeight|ElecInfraFill|ElecInfraBudget|ElecInfraId|GridId|claimElecInfraPerMonth|lockElec|CvLockElec)\b|送電網|電化インフラ|電灯網", RegexOptions.Compiled), "2026-12-10", "(1789) c235el 送電網と電化インフラを財ごと消した（衛生の上乗せ・国の調達の枠・都市の必要・作り方〈電灯網〉〈ガス灯〉・計器の列）。台帳 A070・作者 12-10 夕〈送電網と街灯は 2 段目と切り離して先に消してよい〉"),
        ("DeletedDy1756", new Regex(@"\b(SeedCompatRows|DifficultyOf|DiscoveryTechPerDecade|SyntheticDyeRow|Discovery\.Difficulty)\b", RegexOptions.Compiled), "2026-12-10", "(1756) c225dy 0 の 69・名簿 39 旗 0 の合成染料の互換解禁と、読み手の無い発見の難易度の値（台帳 A019・A024・使わなくなった値は消す）"),
        ("RenamedRa1772", new Regex(@"\b(InvadeCannedBase|InvadeCannedPerMilitary|InvadeCannedReq|InvCannedStock|InvCannedId)\b", RegexOptions.Compiled), "2026-12-10", "(1772) c229ra 侵略の糧食の門を糧食の名へ改めた（値は同じ・糧食は栄養を持つ取引できる財を遠征の月数の劣化で数える World.InvadeRations）。台帳 A071・作者 12-10 夕「兵站に劣化率を適用し、缶詰がより適しているものになるべき」"),
        ("DeletedOv1745", new Regex(@"\b(OversightV2|OversightPress|OversightMerit|OversightBudget|OversightFactorScale|OversightPressCensored|OversightMeritExam|EffWageMax)\b", RegexOptions.Compiled), "2026-12-09", "(1745) c222ov 台帳 A019・A024・作者 12-09〈威信など過去に廃止した値がソースコードに残っていれば、全部消してください〉（読み手 0 になった監視の値と 3 因子・係数 3 本・素通しの賃金の天井の関数）"),
        ("DeletedFc1791", new Regex(@"\bFleetContactPerGdp\b", RegexOptions.Compiled), "2026-12-11", "(1791) c235p3 名簿 156・艦隊の注意の重みの旗（0＝越境の交易額の絶対額）を焼き込み、常に開放度（交易額÷自国の年の名目GDP）で読む。"),
        ("DeletedFc1800", new Regex(@"\b(InsolventThreshold|BankruptcyFallRatePerQuarter)\b", RegexOptions.Compiled), "2026-12-12", "(1800) c238fc 転落の連続化（設計 skeleton_1209 乙・上書き 17 (b) ④）：破産の閾値 0.1 と破産の率 0.15 の跳びを消し、落ちる人数を通常の率×深さ×人数にした。"),
        ("DeletedSw1803", new Regex(@"\b(InfraMaintRate|MaintAdvLaborRate|MaintLaborRate|RailCoalRate|DepressionScrapRate|DepressionScrapThreshold|InfraMaintenance|railCoalGate|maintCostPerUnit|maintBudget)\b", RegexOptions.Compiled), "2026-12-12", "(1803) c239sw 席を減らす道を傷みと戦災だけにした（設計 skeleton_1209 丁・上書き 18 (b) ①）：インフラ保守の払い（係数 4 本と計器の枠）と大恐慌の廃棄（係数 2 本）を消した。名簿 130・131・178"),
        ("DeletedPt1840", new Regex(@"\b(PatentLaw|PatentInnovationBonus|PatentRow|GrowTech|WarmupTech|StartWarmupTechIterations|FrontierCapable|AdoptionCeiling|FrontierCeiling|TechGrowthRate|EliteForCatchup|CatchupFraction|CatchupFractionAdvanced|CatchupAbsorptionBlend|AdoptionRate|AdoptionRateAdvanced|InnovationRate|InnovationScale|FrontierFreedomThreshold|InnovationEliteSubstitute|TransportRevolutionOnset|TransportRevolutionSpan|TechGate)\b", RegexOptions.Compiled), "2026-12-13", "(1840) c249pt 台帳 A078「廃止でよい。」・名簿 1〜3・87〜89・103〜105・140・141・159・181・205・237・技術水準の計算 GrowTech と助走と特許の行を消した（12-09 作者〈技術水準は廃止済み・参照しない〉）"),
        ("DeletedCr1806", new Regex(@"\bCapitalRiseThreshold\b", RegexOptions.Compiled), "2026-12-12", "(1806) c240cr 昇格を〈持ち金の比〉で連続にした（設計 skeleton_1209 戊・上書き 18 (b) ②）：昇格の閾値の倍率 8 を消し、昇る人数を率×人数×x÷(1＋x) にした。"),
        ("DeletedSd1820", new Regex(@"\b(SubsidyDependence|SubsidyDependenceRatePerMonth|SubsidySoftBudgetDecay)\b", RegexOptions.Compiled), "2026-12-12", "(1820) c244sd 台帳 A075（作者 12-12「投資と同じ形にしても、そこまで影響がないのであれば、そちらと合流させてもよい。」）・一掃の名簿 57・234・235：補助への依存の記録と、能力を最大 4 割下げる倍率と、係数 2 本を消した（補助の払いは変えない）。"),
        ("DeletedTb1823", new Regex(@"\b(TradeBiasStrength|TradeCheapSellSubsidy|TryTradeBias)\b", RegexOptions.Compiled), "2026-12-12", "(1823) c245tb 台帳 A076（作者 12-12「廃止でよい」）：財ごとの売買方針〈高く買う〉〈安く売る〉の SimCore の効き（清算の楔・商人への払い・請求・〈安く売る〉の旗と枝・AI の判断）を消した。World の口 GoodTradeBias・TradeBiasOf・SetTradeBias は画面と Runner の口として残る（名簿に入れない）。"),
        ("DeletedTb1839", new Regex(@"\b(GoodTradeBias|TradeBiasOf|SetTradeBias|BuyDearOn|SellCheapOn|ToggleBuyDear|ToggleSellCheap)\b", RegexOptions.Compiled), "2026-12-13", "(1839) c249tb2 台帳 A076（作者 12-12「廃止でよい」）：財ごとの売買方針の World の口・保存の欄・生産の画面の釦 2 つと命令・Runner の bias の動詞を消した（(1823) で SimCore の読み手は 0）"),
        ("DeletedHe1843", new Regex(@"\b(HigherEduFill|HigherEduFunding|HigherEduNeedPerEducated|ModernizationToHigherEdu|ScholarshipTopStage|ScholarshipCover|UniversityProductivity|HigherEducationId|claimHigherEduPerMonth)\b|高等教育", RegexOptions.Compiled), "2026-12-13", "(1843) c250he 台帳 A081（作者 12-12「高等教育…」）：必要量の係数 0・3 つの買い手が全て 0・充足の読み手は補助の配分だけだった高等教育を、財（番号 125）・大学の作り手・奨学・国の学費補助・係数 4 本・欄 2 本・計器の請求の列ごと消した（財の番号は 126・127 を 1 つずつ詰めた・Meritocracy の higherEdu は中身の名 eliteEducationFill へ）。近代化の予算の招聘は残す"),
        ("DeletedGamma1873", new Regex(@"\b(MarinePremiumRate|PremRecv|Underwriters|CanalTollTrafficRate|CanalInvestReturns|InvestorShares|DistributeCanalDividend|DynamiteId|ChromeId)\b", RegexOptions.Compiled), "2026-12-14", "(1873) c258dg 台帳 A079・A081 削除の束 γ：海上保険の保険料（一律の率で荷主から引受の商人へ移すだけ・保険金は既に無い）・運河の通行料と配当（航路と建設は残す）を消し、財ダイナマイトを火薬の製法〈ダイナマイト〉へ畳み、財クロムをクロムなめしの製法ごと消した（財の番号を詰めた）"),
        ("DeletedFxTin", new Regex(@"\bTinOreId\b|錫鉱", RegexOptions.Compiled), "2026-12-24", "fx/tin 台帳 A172（作者 12-24「全て推奨でよい」）：買い手が缶詰だけで 10 種とも 1 度も使われず、本当の量（鉄の 1〜2%）が作り方の刻み 0.25 で書けない財 錫鉱（番号 105）を消し、106 以上の財の番号を 1 つずつ詰めた。リポジトリの根の古い goods.json も消した"),
        ("DeletedSk2001", new Regex(@"\b(BeerId|SpiritsId)\b", RegexOptions.Compiled), "2026-12-17", "(2001) c288sk 台帳 A108 ②（作者 12-17「2.よい」）：財ビールと蒸留酒を 1 つの財〈酒〉（LiquorId＝58）に畳んだ（蒸留酒の基本の作り方は鍵つきの〈麦の蒸留〉へ・金鶏樹皮の番号を 123→92 へ詰めた）"),
        ("DeletedSb2213", new Regex(@"\bEducationProducerIndex\b", RegexOptions.Compiled), "2026-12-23", "(2213) c341sb 台帳 A148（作者 12-23「教育方法(宗教・公教育)は、即座に全ての教育法を禁止する訳ではないようにしたい」）：州の教育の作り手 1 行を法が毎月差し替える形を消し、教師と聖職者の 2 行を並べた＝差し替える行の番号の欄は読み手が無い"),
        ("DeletedLg1878", new Regex(@"\bLawGap\b", RegexOptions.Compiled), "2026-12-14", "(1878) c259lg 名簿 97・法の隔たりの関数 LawGap（読み手は試験だけ）を試験ごと消した。陣営の余地は Pref と FactionSnapshot.Headroom を直に読む"),
        ("DeletedMp1850", new Regex(@"\bMilitaryPowerId\b", RegexOptions.Compiled),"2026-12-13", "(1850) c252mp 台帳 A081：兵士の給与が市場を通らず（(145) で兵力の市場は削除済み）どの製法の入力でもなかった財 兵力（番号 88）を消し、89 以上の財の番号を 1 つずつ詰めた（Validation.cs の飛ばす枝・ServiceRefPrice の項も消した）"),
        ("DeletedUa1879", new Regex(@"\b(FoodIncludesAnimalProtein|StapleTwoTierStock|StapleTwoTierSpread|AnimalNutritionNeedRatio|ComputeAnimalNutritionNeedRatio)\b", RegexOptions.Compiled), "2026-12-14", "(1879) c259ua 台帳 A087（旗は両方の道が本当に要る時だけ残す）・使途の区分の需要の線 A：動物性の補正・食の 2 段の 2 回目の旗 2 本を旧の道ごと消した"),
        ("DeletedFl1890", new Regex(@"\b(EliteCore|RevoltGrievanceWeight|FactionRejectionMutation)\b|\.Rejections\b", RegexOptions.Compiled), "2026-12-15", "(1890) c262fl 台帳 A085・A088 ④（作者 12-14 の決まり）・浮いた値の束 1：書くだけの EliteCore と係数 0 の怨嗟の項（拒否の数 Faction.Rejections・FactionRejectionMutation）を読み手ごと消した"),
        ("DeletedTt1881", new Regex(@"\b(ThreatRailTargetWeight|TransportCongestionWeight)\b", RegexOptions.Compiled), "2026-12-14", "(1881) c260tt 名簿 239・243・商船と鉄道の目標を州の取引の潜在量の和×(1＋植民地の船の負担)へ替え、脅威の掛け算と混雑の項を係数ごと消した（上書き 22 (c) ④・台帳 A074 ⑦・作者 12-11「推奨で」で推奨を採った）"),
        ("DeletedBc1910", new Regex(@"\b(NoContactCollapseBlank|CollapseEndsWar|CollapseLoserFullWeary|UnificationWarOutlook|WarGateSkipsThreat|UnificationPeaceAnnex|MediationSparesAlly|WantsUnifWar)\b", RegexOptions.Compiled), "2026-12-15", "(1910) c267bc 焼き込みの束 B：崩壊の講和と統一戦争まわりの旗 8 本を旧の道ごと消した（接触なしの白紙・崩壊で講和・崩壊の負け手の満額・統一戦争の見通し・脅威の分を除く開戦の門・統一の講和の併合・調停で同盟を拒まない・統一戦争を望む）。(1914) 番人の行を足した"),
        ("WorldPension", new Regex(@"\b(w|src|fr|_player)\.Pension\b", RegexOptions.Compiled), "2026-12-15", "上書き 24 (d) ⓪・(1919) c269pn 年金の写し World.Pension を消した＝読み手は SocialSecurityLaw を直に読む"),
        ("DeletedBd1915", new Regex(@"\b(ScarceMineralOnlySulfur|LandRouteEnabled|RailLayTerrain)\b", RegexOptions.Compiled), "2026-12-15", "(1915) c268bd 焼き込みの束：旗 3 本（希少鉱物は硫黄だけ・陸路の直行・線路を敷く量に地形）を旧の道ごと消した。(1929) 番人の行を足した"),
        ("AiDevelopmentalSubsidy", new Regex(@"\bAiDevelopmentalSubsidy\b", RegexOptions.Compiled), "2026-12-15", "(1918) c269sb 発展の補助の枝と旗を消した（補助は売上の上乗せの 1 本）。(1929) 番人の行を足した"),
        ("DeletedJs1931", new Regex(@"\b(JointStockInvestBonus|DiscoveryNeedHalfInstitution|JointStock|JointStockRow)\b|\bDiscoveryField\.Institution\b", RegexOptions.Compiled), "2026-12-12（台帳 A078〈特許〉〈株式会社〉の行を両方廃止）・2026-12-06（名簿 185「固定倍率は全て消す予定」）", "(1931) c272js 株式会社の行と倍率 JointStockInvestBonus（1.6）と制度の分野を消した（World.JointStock・Discovery.JointStockRow・半分点 DiscoveryNeedHalfInstitution ごと）"),
        ("DeletedCb1970", new Regex(@"\b(PrevForeignDebt|AdjustClaims)\b", RegexOptions.Compiled), "2026-12-17", "(1970) c282cb 線 B（名簿 338・339）：債権の差分の配り CapitalMarket.AdjustClaims と前の四半期の外債の写し World.PrevForeignDebt を消した＝債権は四半期の末の合わせ CapitalMarket.AlignClaims の 1 本（作者「全て推奨で」で推奨を採った）"),
        ("DeletedMc1982", new Regex(@"\b(MonthsPerClearing|ClearingsPerYear|_worldImpByGood)\b", RegexOptions.Compiled), "2026-12-17", "(1982) c284dn 上書き 27 (b) ⑤：いつも 1 の単位の助け 2 つと App の書くだけの欄を消した（清算 1 回＝1 か月・年換算は Calendar.MonthsPerYear）。LastTariffRevenuePerClearing は別の名＝単語の境で当たらない"),
        ("DeletedHc2023", new Regex(@"\b(RevoltIgnitionIntensity|RevoltVoiceFloor|ReactionFromLoss|SerfGateCoversPool|AssimilationRevival)\b", RegexOptions.Compiled), "2026-12-18", "(2023) c292hc 名簿 40・302・上書き 29 (a)③：点火の予定が無く既定 0 の器 5 本（蜂起の点火の示強量・発言権の床・反動を地位の喪失から・農奴の門をプールへ・民族の復興）を旗ごと消した"),
        ("DeletedEp2027", new Regex(@"\bEduProducersCoexist\b", RegexOptions.Compiled), "2026-12-18", "(2027) c293ep 洗い出し 1212 の 26 番の残り・教区学校と公立学校の並置の器（既定 0）を旗ごと消した（上書き 29 (a)③）"),
        ("DeletedMl1981", new Regex(@"\bSoeSaleMilitancyCeil\b", RegexOptions.Compiled), "2026-12-17", "(1981) c284ml 名簿 303・係数 0 で一度も評価されなかった国営工場の売却の門（資本家の闘争度が高いと売れない）を門ごと消した"),
        ("DeletedCr1989", new Regex(@"\bCurrencyReformCooldown(Months)?\b", RegexOptions.Compiled), "2026-12-17", "(1989) c286cr 名簿 46・278・台帳 S21-23・上書き 28 (d)①：通貨改革の 120 か月の待ち（欄 World.CurrencyReformCooldown と係数 CurrencyReformCooldownMonths）を消した（作者の決まり〈クールダウン禁止〉）"),
        ("DeletedM2_1984", new Regex(@"\b(PoliticalDistanceWeight|OpenBallotReality|PaperFranchiseReality|EffectiveVoice|PoliticalTerm|LawDistance|AxisDistance|CededColonyMilitancy|ColonialUnrestHomeWeight|PrivilegeStripMilitancy|ConscriptGrievanceRate|PushUnrestWeight|MilVoice|MilNation)\b", RegexOptions.Compiled), "2026-12-16（台帳 A103）・2026-12-17", "(1984) c285m2 闘争度の線 2（上書き 27 (c)・名簿 106・117・212・277・279）：法の隔たりの項と係数・関数・直の足し込みの係数・移りの押しの係数・欄 MilVoice と MilNation（MilLoss へ）を消した（作者 12-16「権力の喪失と飢えの 2 つだけ」）"),
        ("DeletedSr2047", new Regex(@"\bSilverRushEnabled\b", RegexOptions.Compiled), "2026-12-18", "(2047) c299sr A112 旗の寿命の表の 1 件・既定 0 で銀の産地の行を置く道が死んでいた器を旗ごと消し、表のコムストックの銀の行も消した（上書き 30 (c)⑥）"),
        ("DeletedCd2050", new Regex(@"\bOpeningColonyDominanceFull\b", RegexOptions.Compiled), "2026-12-18", "(2050) c300cd A112 旗の寿命の表の 1 件・既定 1 で旧の道〈開幕の植民地格の州の支配度を 0 から〉が死んでいた旗を旗ごと焼き込んだ（上書き 30 (c)⑥）"),
        ("DeletedRd2055", new Regex(@"\bReturnedDominanceFull\b", RegexOptions.Compiled), "2026-12-18", "(2055) c301rd A112 旗の寿命の表の 1 件・既定 1 で旧の道〈内戦の鎮定で返った州の支配度に分離の時の値を持ち越す〉が死んでいた旗を旗ごと焼き込んだ（上書き 31 (c)②）"),
        ("DeletedIa2058", new Regex(@"\bInvadeSparesAlly\b", RegexOptions.Compiled), "2026-12-19", "(2058) c302ia A112 旗の寿命の表の 1 件・既定 1 で旧の道〈侵略の門が同盟の相手を見ない〉が死んでいた旗を旗ごと焼き込んだ（上書き 31 (c)②）"),
        ("DeletedGs2062", new Regex(@"\bFactoryBuildPriceGateScale\b", RegexOptions.Compiled), "2026-12-19", "(2062) c303gs A112 旗の寿命の表の 1 件・既定 1 で本体に 0 の道を読む所が無かった工事の価格の門の混ぜを旗ごと焼き込んだ（上書き 31 (c)②）"),
        ("DeletedFp2069", new Regex(@"\bFactoryBuildProgress\b", RegexOptions.Compiled), "2026-12-19", "(2069) c305fp 名簿 0 の 162・(2062) c303gs の申し送り：価格水準の引数を読まず FactoryBuildAfford をそのまま返すだけだった工事の進捗の採算の窓口を畳んだ（呼び手は FactoryBuildAfford を直に呼ぶ）"),
        ("DeletedBg2092", new Regex(@"\bBuildingGoodBundle\b", RegexOptions.Compiled), "2026-12-19", "(2092) c310bg A112 旗の寿命の表の 1 件・既定 1 で旧の鋼の束を旗で選ぶ道が死んでいた建設の束の旗を旗ごと焼き込んだ（上書き 32 (c)③・最小の世界の鋼の組と ConsSteel ほかは残す）"),
        ("DeletedSs2104", new Regex(@"\b(SubsistenceBasis|SubsistenceBasisKind|PeasantSubsistence|peasantSubsistence|FarmUnemploymentStage2|UnsoldFarmCapacity|StapleEffTech)\b", RegexOptions.Compiled), "2026-12-20", "(2104) c315ss 台帳 A114〈自給を先に〉：割合の基準（Pop の欄 SubsistenceBasis と種類・国の値 PeasantSubsistence と world.json の peasantSubsistence・植民の 0.5）と段 2 の道（失業の段 2・売れ残りの能力・技術の比）を同じ線で消した（A087・旗は足さない）"),
        ("DeletedSd2133", new Regex(@"\b(salesplit_s|Salesplit\w*|SurplusShare)\b", RegexOptions.Compiled), "2026-12-21", "(2133) c322sd 2 の 90：売上の分けを作った量が 0 より大きい作り手だけにし（誰も作らなかった月の売上は商人へ）、2 つの道を数えた計器 salesplit_s と、比の関数へ畳んだ余りの比 SurplusShare を消した（作者「全て推奨で」で推奨を採った）"),
        ("DeletedFk2078", new Regex(@"\bFactoryBankruptcyEnabled\b", RegexOptions.Compiled), "2026-12-19", "(2078) c307fk A112 旗の寿命の表の 1 件・既定 true で本体に旗 0 の道を読む所が無かった倒産の機構の旗を旗ごと焼き込んだ（上書き 32 (c)③・倒産の機構そのものは残す）"),
        ("DeletedP22169", new Regex(@"\b(PopDebtDriven|DebtRepayFrac|DebtRuinRatio|HouseholdCreditMonths|EmptyPopDebtFirst|RepayHouseholdDebt|HouseholdLoanVisible)\b", RegexOptions.Compiled), "2026-12-22", "(2169) c332p2 一掃の名簿の束 2・名簿 41・453・454・作者 12-14（A087）：既定 0 で死んでいた家計と空の層の借りの旗 5 本（PopDebtDriven・DebtRepayFrac・DebtRuinRatio・HouseholdCreditMonths・EmptyPopDebtFirst）と、その枝・返済の関数・画面の口（RepayHouseholdDebt・HouseholdLoanVisible）を旗ごと消した。Pop.Debt の欄は商人の手形と資本の与信が書くので残す"),
        ("DeletedDv2175", new Regex(@"\b(DevaluationCapFracPerMonth|DevaluationAllowed)\b", RegexOptions.Compiled), "2026-12-21", "(2175) c333tx 税の時の段 1 の前半（C の 1・台帳 A124・設計 root1221_taxtiming.md）：切り下げの月の上限（貯蓄の和×0.05）と関数 Fiscal.DevaluationAllowed と計器 devcap_s を消した（作者 12-14「0 で入れて後で点けるをやめる」・門は貯蓄の和が正なら余地のまま・でなければ 0）"),
        ("DeletedLp2175", new Regex(@"\b(LandTaxPhiMove|MoveLandTaxPhi|LandTaxBasisPhi)\b", RegexOptions.Compiled), "2026-12-21", "(2175) c333tx 税の時の段 1 の前半（C の 2・台帳 A124・一掃の名簿の凍結の行）：土地の元の凍結の度合い（動かす道の旗 LandTaxPhiMove＝0 とその動かす関数と欄 LandTaxBasisPhi）を消し、LandTaxBasisFixed は自動の bool に戻した"),
        ("DeletedPl2175", new Regex(@"\b(PrivilegeLedgerEnabled|PrivilegeMonopolyInLedger|PrivilegeFromCrownShare|CrownShareForPrivilege|PrivilegeTakeMonth|PrivilegeHeldYears|PrivilegeTakeYear|PrivilegeLastActive|DominanceMatureYears)\b", RegexOptions.Compiled), "2026-12-21", "(2175) c333tx 税の時の段 1 の前半（C の 4・名簿 132・束 1 の 78・304・428・455・作者 12-14 とその推奨〈段 1 で消す〉・AI の推奨・確認待ち）：特権の台帳の死んだ道（旗 3 本・記帳の呼び・器 Privileges.Record・StepMonth・Strength と World の 4 欄・王の取り分の引数・それだけが読んでいた係数 DominanceMatureYears＝特権の保有年数の世代長）を消した。免税の度合いは政体の段だけ"),
        ("DeletedOm2144", new Regex(@"\bOilMachineryInput\b", RegexOptions.Compiled), "2026-12-21", "(2144) c324rs 作り方の量の 0.25 刻みの線 1（台帳 A119・A120）・設計 root1221_recipestep.md 問い 2 の推奨〈AI の推奨・確認待ち〉：原油の採油の機械の投入 0.05 を外し係数ごと消した（原油は他の一次産品と同じく農業労働だけ）"),
        ("DeletedLg2174", new Regex(@"\b(DefaultLegitimacyHit|CurrencyReformLegitimacyHit|DefeatShockLegitWeight|RevoltSuppressLegitCost|AISubmitLegitCost|VictoryLegitBoost|TensionPoliticsScale|WarFeverWeakness|TensionPolitics|PreviewTensionPolitics|TensionPoliticsPreview|TensionPoliticsKind)\b", RegexOptions.Compiled), "2026-12-22", "(2174) c333lg 一掃の名簿の束〈出来事の一回の加算（問1b）〉のうち正統性へ書く 7 行（名簿 86・125・128・129・219・249・322）を書き手・係数・画面の予告ごと組で消した。挑発と宥和の見積もりの関数だけが読んでいた弱腰の増幅（名簿 260）も同じ線で消えた"),
        ("DeletedDm2195", new Regex(@"\bDismantle\b", RegexOptions.Compiled), "2026-12-22", "(2195) c337pu 名簿 451・呼び手が試験だけだった FactoryEquipment.Dismantle（国営の休止中の設備の廃棄で Scale を引く関数）を専用の試験ごと消した（台帳 A019・A024・使わなくなった値は消す）"),
        ("DeletedWe2193", new Regex(@"\b(ExpansionWill|TickExpansionWill|WarFever|WarFeverPublicSphere|MilitaryBudgetShare|InvadeWillCost|ExpansionCostFor|InterventionWillCost|ColonizeWillCost|NeedMen|AttentionColSumMax|AiColonizeMinProjection|WarFeverMilitancy|WarFeverMilitancyGate|WarFeverMilitarism|WarFeverMilSpend|WarFeverNoble|WarFeverSoldier|WarFeverThreat|WarFeverThreshold|ExpansionWillGrowth|ExpansionWillCap|ExpansionWillBourgeois|InvadeMilitaryFactor|ColonizeSubmitFloorMilitary)\b", RegexOptions.Compiled), "2026-12-22", "(2193) c337we 戦争の入口を 1 本の門へ（台帳 A134・設計 root1222_warentry3.md 版 5）：貯める膨張の意欲と戦争熱・意欲の値段・兵力の比 1.2・屈服線の床 0.05・AI だけの投射 0.2 の線と、読み手 0 の診断の欄 NeedMen・AttentionColSumMax を消し、四半期ごとの陸の余りと標的の抵抗（軍＋住民を抑える兵）の 1 本の門に替えた"),
        ("DeletedMd2198", new Regex(@"\b(CrimePushWeight|AvgRegionDiscontent)\b", RegexOptions.Compiled), "2026-12-22", "(2198) c338md 移住の式から不満度と犯罪を消した（台帳 A138・名簿 121・作者 12-22「不満度で住人を移動させると、人口減で不満が戻り、蜂起が起きなくなる可能性が高い。」）：犯罪の押しの重みと、移りの押しだけが読んでいた州の不満度の平均の関数"),
        ("DeletedFxPlayer", new Regex(@"\bDeclareUnificationWarOn\b", RegexOptions.Compiled), "2026-12-24", "プレイヤーの統一の宣戦を押した時に起こす口。宣戦は予定（PlanInvade）を四半期の外交の歩が AI と同じ 1 回だけ使う形へ替えた"),
        ("DeletedSb2203", new Regex(@"\bFactoryStartAffordFloor\b", RegexOptions.Compiled), "2026-12-23", "(2203) c339sb 国営の着工の床（建材の採算率 0.15 未満は着工 0）を門ごと消した（台帳 A141 の 1・A138 の 2・名簿 500）。建材が高い時は工事の進みが採算率（World.ConstructionAfford の 1 本）で遅くなるだけ"),
        ("DeletedDm2295", new Regex(@"\b(CntScopeRows|CntScopeFallbacks|CntScopeWalk|CntRowSkipNeed|CntRowSkipRef|CntRowSkipDead|CntRowSkipBudget|CntCutLp|CntWedgeSkips|TimeListsTicks|TimeClearTicks|ThrottleBinding|RolesOf|ArgCountOf)\b|\bIdeologies\.Support\b|\bdouble Support\(|\bImprovement\.(ColumnCount|ColumnName)\b|\bstring ColumnName\(int|\bint ColumnCount\s*=>", RegexOptions.Compiled), "2026-12-26", "(2295) c357dm 名簿 537 の一部（〈AI の推奨・確認待ち〉）：読まれない診断と関数を消した＝清算の数え器 9 本と時計 2 本・思想の Support・改良の列の名・文の型の関数 2 本・使わない列挙。ColumnCount は画面（PageGrid.cs）に同じ名の別の関数 ColumnCount( があるので、本体の宣言の形 int ColumnCount => だけを足した（(2325) c363sm・画面の関数は括弧つきで当たらない）。Lp は短くて誤って当たるので入れない"),
        ("DeletedPr2205", new Regex(@"\bUnrestSatisfactionThreshold\b", RegexOptions.Compiled), "2026-11-25", "名簿 14 の残りの名・台帳 B018（満足度の廃止）・(2205) c339pr：不満度の門 0.62 の定数の名から廃止した満足度の字を消した（UnrestDiscontentGate・値は同じ）"),
        ("DeletedIdeoVoice", new Regex(@"\bIdeologyVoiceFloor\b", RegexOptions.Compiled), "2026-12-23", "(2227) c344iv 国の思想の集計と権力の割合の重みから、投票の資格による声の倍（0.7＋0.3×票の声）を消した（台帳 A149・設計 root1223_lawtarget1.md の線 3）。得票と議席は Parliament が別に数える"),
        ("DeletedLt2233", new Regex(@"\b(SellerReach|IsolationExportFactor)\b", RegexOptions.Compiled), "2026-12-23", "台帳 A150（作者 12-23「似たようなものが他にもあれば消す。」）・名簿 492 の一部と 184・(2233) c345lt：自国の関税の 2 乗が自国の売りの届きを成約ごとに減らす因子を消した。輸入の着値・税収・報復は残る"),
        ("DeletedPc2259", new Regex(@"\b(PowerCenter|CenterFold|CenterClose)\b", RegexOptions.Compiled), "2026-12-25", "名簿 475・台帳 A134・A067・(2259) c350pc（〈AI の推奨・確認待ち〉）：本体の読み手が無い権力の中心の影の計器（純関数 PowerCenter・計器 CenterFold と表 center_s）を消した。作り直し（王権と議会）は ver2.0 の後"),
        ("DeletedPm2280", new Regex(@"\bUniversalConscriptionFactor\b", RegexOptions.Compiled), "2026-12-25", "起票 5-9・名簿 B125・B199・(2280) c354pm（〈AI の推奨・確認待ち〉）：画面の兵の目標だけが読んでいた皆兵の 2.5 倍の係数を、画面が本体の口 Military.SeatsTotal を読む形にして係数ごと消した"),
        ("DeletedPu2305", new Regex(@"\b(FoodOutputAnchorProduction|IndCapitalOutputYears)\b", RegexOptions.Compiled), "2026-12-26", "(2305) c359pu 名簿 158・170（作者 12-06「固定倍率は全て消す予定」）：既定 1.0 で掛けるだけだった食の採れ高の錨の混ぜと工業化度の資本の年数（κ）を係数ごと消した。式は 1.0 倍を外しただけ"),
        ("DeletedRs2333", new Regex(@"\b(ResearcherFrac|ResearcherPopIndex|PopClass\.Researcher)\b|研究者", RegexOptions.Compiled), "2026-12-27", "(2333) c365rs 休眠の束 1・台帳 A136：研究者の層（割合 ResearcherFrac・州の添字 ResearcherPopIndex・階級番号 13 PopClass.Researcher）を消した。開幕の表でも財の表でも全て 0 で、どの州にも居なかった。発見は技師の層が担う"),
        ("DeletedHl2340", new Regex(@"\b(TechProductivity|LaborFatigueExp|LaborFatiguePenalty)\b", RegexOptions.Compiled), "2026-12-27", "(2340) c367hl 台帳 A143・A145（作者 12-22）：国の実の労働時間から全ての能力（畑・鉱山・工場・工房）に掛けていた倍の関数 World.TechProductivity と係数 2 本を消した。労働時間の法は工場の労働力の財だけに、届いた割合で掛かる（LaborSupply.LawHoursOutput・〈AI の推奨・確認待ち〉）"),
        ("DeletedPdh2417", new Regex(@"\b(WorkHoursValue|WorkHoursCapacity|OverworkHealthSlope|OverworkMortalityWeight)\b", RegexOptions.Compiled), "2026-12-30", "(2417) c385pdh 台帳 A184（作者 12-30「労働時間の直しは、無償労働と賃金労働を分けるようにしてほしい。」）・名簿 59・203：労働時間の法の健康の得を国の全員の扶養力へ掛けていた項を、実の労働時間の欄・関数・係数 2 本ごと消した。法が掛かるのは工場の働き手だけ（LaborSupply.LawHoursOutput・〈AI の推奨・確認待ち〉）"),
        ("DeletedLc2373Drug", new Regex(@"\bMedicalWelfareBoost\b|\b(?:r|rg|region|Region)\.SocialSecurity\b", RegexOptions.Compiled), "2026-12-23", "台帳 A150・A079・名簿 193・(2373) c374lc（〈AI の推奨・確認待ち〉）：薬の 1 人あたりの必要を社会保障の段で最大 3 倍にする倍と、それだけが読んでいた州の写し Region.SocialSecurity を消した（法から薬への道は保険の肩代わりの 1 本）。国の World.SocialSecurity は残る。"),
        ("DeletedLc2373Care", new Regex(@"\bHealthFillCapacityBonus\b", RegexOptions.Compiled), "2026-12-12", "台帳 A079・A150・名簿 162・(2373) c374lc（〈AI の推奨・確認待ち〉）：扶養力の括弧へ医者の役務を 2 度目に足す 0.05 の項を消した（医療の値の中の 0.5×充足〔重み 1.2〕が同じ量を数えている）。"),
        ("DeletedOverbuy", new Regex(@"\b(BuyPriceQty|powLp2|GoodsYAmp|AmpOf)\b", RegexOptions.Compiled), "2026-12-29", "線 fx/overbuy（〈AI の推奨・確認待ち〉）：買い手の量の〈値段は着値の単価で止まる〉と置いた式を消し、売る月の値段の先読み（MarketFlow.Ahead）へ替えた・値段の歩みの書き直しで使わなくなった関数 2 つ"),
        ("DeletedPu2379", new Regex(@"\b(CreditRating|CreditDebtTerm|CreditFxTerm|CreditBondTerm)\b", RegexOptions.Compiled), "2026-12-29", "名簿 477（〈AI の推奨・確認待ち〉）・(2379) c375pu：World に写していた外資信用の評点と内訳の 4 欄＝盤から CapitalMarket.CreditOf で読む（状態を持たない）"),
        ("DeletedLf2378", new Regex(@"\b(TransportTargetPerPop|PreRailCapacity|InlandRailAfterDecay|NearestPortDistanceKm|LastTransportCap|LandFreightPrice|LandFreightServed|RailCostIndex|PortHaulKm)\b", RegexOptions.Compiled), "2026-12-06", "名簿 495・244（作者 12-06「固定倍率は全て消す予定」・ほかは〈AI の推奨・確認待ち〉）・(2378) c375lf：船の容量は海の荷だけを縛る。人口×0.08 の陸の容量・港までの距離の割り引き・通る割合から作る陸の運賃の値段・港までの距離の控えと、陸の荷も縛っていた州の容量の欄を消した。陸の荷は LastLandPotential・LastLandHaul"),
        ("DeletedPu2427Mil", new Regex(@"\b(MilLoss|MilFamine)\b", RegexOptions.Compiled), "2026-12-21", "名簿 473・(2427) c387pu：闘争度の目標の内訳の写し Pop の 2 欄を消した＝読み手は Politics.MilitancyTargetTerms を今の盤面で呼ぶ。"),
        ("DeletedPu2427Sat", new Regex(@"\b(FarmerSatisfaction|WorkerSatisfaction)\b", RegexOptions.Compiled), "2026-11-25", "名簿 14・台帳 B018・(2427) c387pu：四半期の記録 TurnSnapshot の満足度の名の 2 欄を消した（読み手は試験の記録の行だけ）。"),
        ("DeletedCl2431", new Regex(@"\bCompostLivestockInput\b", RegexOptions.Compiled), "2027-01-01", "(2431) c388rfp 台帳 A128（〈AI の推奨・確認待ち〉）：堆肥の畜産の量を Catalog.OpenRecipes の堆肥の行（1.25）へ一本化し、係数を消した＝作り手も参照の値段の式も表を読む"),
    ];

    /// <summary>名×プロジェクト（SimCore・Runner・App・Display）×ファイル（プロジェクトからの相対・Coefficients.* は 1 つの持ち主）→許可の行の数。
    /// 残るのは段 5〜7 まで技術水準・工業化度を読む行と段 10〜12 まで残る投資の核・画面（App・Display）の読み手など。段で名を消した回に、その行を直す。</summary>
    internal static readonly (string Name, string Project, string File, int Lines)[] Allowed =
    [



        ("Industrialization", "SimCore", "EconomyStep.cs", 3),   // (2386) c377dm 旧世代の減価の行を消した（4→3）・ (1803) c239sw 保守の行を消した（6→5）・線 fx/investsignal AI の信号の式を消した（5→4）
        ("Industrialization", "SimCore", "Instruments/Instruments.cs", 1),
        ("Industrialization", "SimCore", "Instruments/InstrumentsCapacity.cs", 1),
        ("Industrialization", "SimCore", "Instruments/InstrumentsFslot.cs", 1),   // (1586) 計器 fslot_s の列 industrialization（表 cons と同じ読み・計器の読みだけ）
        ("Industrialization", "SimCore", "Instruments/InstrumentsLawGate.cs", 1),
        ("Industrialization", "SimCore", "Instruments/InstrumentsScore.cs", 1),
        ("Industrialization", "SimCore", "Model.cs", 1),   // (2386) c377dm 旧世代の 2 欄と稼働の量を消した（4→1・残りは TotalIndustrialization の別名）
        ("Industrialization", "SimCore", "NationConfig.cs", 1),
        ("Industrialization", "SimCore", "Simulation.cs", 3),   // (1803) c239sw 大恐慌の廃棄の 3 行を消した（6→3）
        ("Industrialization", "SimCore", "Territory.cs", 1),
        ("Industrialization", "SimCore", "World.cs", 3),
        ("Industrialization", "App", "ViewModels/GameViewModel.Diplomacy.cs", 1),
        ("Industrialization", "App", "ViewModels/GameViewModel.Header.cs", 2),
        ("Industrialization", "App", "ViewModels/GameViewModel.Map.cs", 2),
        ("Industrialization", "App", "ViewModels/GameViewModel.Production.cs", 3),

        ("WarExhaustion", "SimCore", "Diplomacy.cs", 20),   // (1685) c203cl 19→20：崩壊の講和の負け手に満額の崩壊 1.0 を置く行（事前登録 measurements/m1685_20261207_prereg_cl.txt [1]-5 の予言）
        ("WarExhaustion", "SimCore", "Formations.cs", 1),
        ("WarExhaustion", "SimCore", "Instruments/InstrumentsCwend.cs", 3),
        ("WarExhaustion", "SimCore", "Instruments/InstrumentsScalars.cs", 1),
        ("WarExhaustion", "SimCore", "Instruments/InstrumentsUnif.cs", 3),
        ("WarExhaustion", "SimCore", "Instruments/InstrumentsWexit.cs", 5),
        ("WarExhaustion", "SimCore", "MultiNationSim.cs", 1),
        ("WarExhaustion", "Runner", "PlayHarness.cs", 1),
        ("WarExhaustion", "App", "ViewModels/GameViewModel.Refresh.cs", 2),   // uifix3：調停の理由「厭戦」に自国の値を添える（作者の指摘 20・2026-12）＝旗 WarExitFromCapacity 0 の間だけ読む






    ];

    /// <summary>厳しい側（増えても減っても赤）＝SimCore と Runner。緩い側（増えたら赤）＝App と Display。</summary>
    internal static bool IsStrict(string project) => project is "SimCore" or "Runner";

    /// <summary>数えた表（キー＝名|プロジェクト|ファイル）と許可の表を比べ、赤の文の一覧を返す。</summary>
    internal static List<string> Judge(IReadOnlyDictionary<string, int> counts, IEnumerable<(string Name, string Project, string File, int Lines)> allowed)
    {
        var allow = allowed.ToDictionary(x => x.Name + "|" + x.Project + "|" + x.File, x => x.Lines);
        var bad = new List<string>();
        foreach (var (key, n) in counts)
        {
            int a = allow.GetValueOrDefault(key);
            if (n > a) bad.Add($"{key}: {n} 行（許可 {a}）＝増えた。廃止した名を読まず盤面の量を読むこと");
            else if (n < a && IsStrict(key.Split('|')[1])) bad.Add($"{key}: {n} 行（許可 {a}）＝減った。許可表を直すこと");
        }
        foreach (var (key, a) in allow)
            if (!counts.ContainsKey(key) && IsStrict(key.Split('|')[1])) bad.Add($"{key}: 0 行（許可 {a}）＝減った。許可表を直すこと");
        return bad;
    }

    /// <summary>リポジトリを走査して名×プロジェクト×ファイルの行の数を出す。Tests・obj・bin は数えない。</summary>
    internal static SortedDictionary<string, int> Scan(string root)
    {
        var counts = new SortedDictionary<string, int>();
        foreach (var projectDir in new[] { "PriceOfBread.SimCore", "PriceOfBread.Runner", "PriceOfBread.App", "PriceOfBread.Display" })
        {
            string project = projectDir["PriceOfBread.".Length..];
            string dir = Path.Combine(root, projectDir);
            var files = Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories).AsEnumerable();
            if (!IsStrict(project)) files = files.Concat(Directory.GetFiles(dir, "*.axaml", SearchOption.AllDirectories));
            foreach (var f in files)
            {
                string rel = f.Replace('\\', '/');
                if (rel.Contains("/obj/") || rel.Contains("/bin/")) continue;
                string file = rel[(rel.IndexOf("/PriceOfBread." + project + "/", StringComparison.Ordinal) + ("/PriceOfBread." + project + "/").Length)..];
                if (project == "SimCore" && file.StartsWith("Coefficients.") && !file.Contains('/')) file = "Coefficients.cs";   // 係数の部品は 1 つの持ち主として数える
                foreach (var line in File.ReadAllLines(f))
                {
                    int c = line.IndexOf("//", StringComparison.Ordinal);
                    string code = c >= 0 ? line[..c] : line;
                    foreach (var r in Roster)
                        if (r.Rx.IsMatch(code))
                        {
                            string key = r.Name + "|" + project + "|" + file;
                            counts[key] = counts.GetValueOrDefault(key) + 1;
                        }
                }
            }
        }
        return counts;
    }

    [Fact]
    public void 廃止した名を読む行の数は名簿の許可表のとおり()
    {
        var bad = Judge(Scan(GoodIdGuardTests.RepoRoot()), Allowed);
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }

    /// <summary>判定の関数の向き：SimCore は増えても減っても赤・App は増えたら赤で減っても緑・許可に無いファイルの新しい行は赤・消えた行は SimCore だけ赤。
    /// 突然変異＝Judge の厳しい側と緩い側を入れ替える／減ったの分岐を消す→赤。</summary>
    [Fact]
    public void 判定は_SimCoreとRunnerは増減とも赤_AppとDisplayは増えたときだけ赤()
    {
        var allowed = new (string, string, string, int)[] { ("MilWar", "SimCore", "A.cs", 2), ("MilWar", "App", "B.cs", 2), ("Satisfaction", "Runner", "C.cs", 1), ("Satisfaction", "Display", "D.cs", 1) };
        Dictionary<string, int> At(int a, int b, int c, int d) => new Dictionary<string, int>
        {
            ["MilWar|SimCore|A.cs"] = a, ["MilWar|App|B.cs"] = b, ["Satisfaction|Runner|C.cs"] = c, ["Satisfaction|Display|D.cs"] = d,
        }.Where(kv => kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value);
        Assert.Empty(Judge(At(2, 2, 1, 1), allowed));                   // 一致は緑
        Assert.Single(Judge(At(3, 2, 1, 1), allowed));                  // SimCore が増えた
        Assert.Single(Judge(At(1, 2, 1, 1), allowed));                  // SimCore が減った
        Assert.Single(Judge(At(0, 2, 1, 1), allowed));                  // SimCore の行が 0 になった
        Assert.Single(Judge(At(2, 2, 2, 1), allowed));                  // Runner が増えた
        Assert.Single(Judge(At(2, 2, 0, 1), allowed));                  // Runner の行が 0 になった
        Assert.Single(Judge(At(2, 3, 1, 1), allowed));                  // App が増えた
        Assert.Empty(Judge(At(2, 1, 1, 1), allowed));                   // App が減っても緑
        Assert.Empty(Judge(At(2, 0, 1, 0), allowed));                   // App と Display が 0 になっても緑
        Assert.Single(Judge(new Dictionary<string, int> { ["MilWar|SimCore|Z.cs"] = 1, ["MilWar|SimCore|A.cs"] = 2, ["MilWar|App|B.cs"] = 2, ["Satisfaction|Runner|C.cs"] = 1, ["Satisfaction|Display|D.cs"] = 1 }, allowed));   // 許可に無いファイル
    }

    /// <summary>名簿の各行に、名・正規表現・裁定の日・出どころがあり、名が重ならず、許可表の名が名簿にある（日が分からない名は〈不明〉と書く）。</summary>
    [Fact]
    public void 名簿の各行は日と出どころを持ち_許可表の名は名簿にある()
    {
        Assert.Equal(Roster.Length, Roster.Select(r => r.Name).Distinct().Count());
        foreach (var r in Roster)
        {
            Assert.False(string.IsNullOrWhiteSpace(r.Date), r.Name + " の日が空");
            Assert.False(string.IsNullOrWhiteSpace(r.Source), r.Name + " の出どころが空");
        }
        var names = Roster.Select(r => r.Name).ToHashSet();
        foreach (var a in Allowed) Assert.Contains(a.Name, names);
        Assert.Equal(Allowed.Length, Allowed.Select(a => a.Name + "|" + a.Project + "|" + a.File).Distinct().Count());
        foreach (var a in Allowed) Assert.True(a.Lines > 0, $"{a.Name}|{a.Project}|{a.File} の許可が 0（行ごと消す）");
    }

    /// <summary>(1739) world.json に廃止した欄 culturalGoodId の鍵が残っていない。読み込みは未知の鍵で落ちない作りなので、この見張りが唯一。突然変異＝鍵を 1 行戻す→赤。</summary>
    [Fact]
    public void 世界データに廃止した欄の鍵が残っていない()
    {
        string json = File.ReadAllText(Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore", "world.json"));
        Assert.True(json.Length > 10000, "world.json を読めていない");
        Assert.DoesNotContain("culturalGoodId", json);
    }

    /// <summary>(1795) c236rx 名簿の正規表現に制御文字（0x00〜0x1F）が無い。`\b` を 0x08 と書き間違えると番人が何にも当たらなくなる（(1781)(1789)(1772) の 3 本が実際にそうだった）。</summary>
    [Fact]
    public void 名簿の正規表現に制御文字が無い()
    {
        Assert.True(Roster.Length > 30, "名簿を読めていない");
        foreach (var r in Roster)
            foreach (char c in r.Rx.ToString())
                Assert.False(c < 0x20, r.Name + " の正規表現に制御文字 0x" + ((int)c).ToString("X2"));
    }
    /// <summary>(1929) c271tq 0 の 116：World に Pension の名の欄・性質・メソッドが無い（年金の写し World.Pension は (1919) で消した＝読み手は SocialSecurityLaw を直に読む）。名簿の行 WorldPension は w.Pension などの綴りだけを見る＝別の名の変数（x.Pension）で戻っても拾えない所を、型の側から見張る。</summary>
    [Fact]
    public void Worldに年金の写しの欄が戻っていない()
    {
        Assert.Empty(typeof(PriceOfBread.SimCore.World).GetMember("Pension", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static));
    }
    /// <summary>(1931) c272js 門 G3：World に JointStock の名の欄・性質が無く、Coefficients に JointStockInvestBonus と DiscoveryNeedHalfInstitution の欄が無く、Discovery に JointStockRow が無い（反射）。
    /// 走査の番人はコメントを除いた行の名を数えるだけ＝反射で型の側からも見る。突然変異 μ3＝Coefficients に JointStockInvestBonus を戻す → 赤。</summary>
    [Fact]
    public void 株式会社の倍率と行と制度の半分点の名が型に戻っていない()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        Assert.Empty(typeof(PriceOfBread.SimCore.World).GetMember("JointStock", all));
        Assert.Empty(typeof(PriceOfBread.SimCore.Coefficients).GetMember("JointStockInvestBonus", all));
        Assert.Empty(typeof(PriceOfBread.SimCore.Coefficients).GetMember("DiscoveryNeedHalfInstitution", all));
        Assert.Empty(typeof(PriceOfBread.SimCore.Discovery).GetMember("JointStockRow", all));
        Assert.NotEmpty(typeof(PriceOfBread.SimCore.Coefficients).GetMember("DiscoveryNeedHalfIdea", all));   // 対照：反射が欄を見つけられる
    }
    /// <summary>(2228) c344li 門 G5：投資の吸収から外した報道と教育の法の表と、平均の識字の写しだった World の欄が型に戻っていない。突然変異 mu9＝World に Elite を戻す → 赤。</summary>
    [Fact]
    public void 投資の吸収の法の表とエリートの欄が型に戻っていない()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        Assert.Empty(typeof(PriceOfBread.SimCore.World).GetMember("Elite", all));
        foreach (var n in new[] { "PressFactor", "CensorshipPressFactor", "EliteMultiplier", "EmergentElite" }) Assert.Empty(typeof(PriceOfBread.SimCore.TechEducation).GetMember(n, all));
        Assert.NotEmpty(typeof(PriceOfBread.SimCore.TechEducation).GetMember("GrowLiteracy", all));   // 対照：反射が名を見つけられる（旧の対照 AbsorptionOf は線 fx/investsignal で消えた）
    }
    /// <summary>(1935) c273ff：食の混ざりで消した λ の作業欄 F2Lam と市場の必要の和の重み F2Mn が EconomyStep の作業欄（Scratch）に戻っていない。
    /// 突然変異＝Scratch に F2Lam を戻す → 赤。対照＝同じ型に F2Rj（新しい重み）が見つかる。</summary>
    [Fact]
    public void 食のλと市場の必要の和の作業欄が戻っていない()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        var sc = typeof(PriceOfBread.SimCore.EconomyStep).GetNestedType("Scratch", all)!;
        Assert.NotNull(sc);
        Assert.Empty(sc.GetMember("F2Lam", all));
        Assert.Empty(sc.GetMember("F2Mn", all));
        Assert.NotEmpty(sc.GetMember("F2Rj", all));   // 対照：反射が欄を見つけられる
    }
    /// <summary>枝 fx/goodsbuy：取り置き側の必要の別の式 ReserveNonFood と、使う時に求めていた買い値と値段の因子の写し ResBp・ResPf が戻っていない（買う所と取り置きは月の頭の表と HouseholdNeed・HouseholdWant を読む）。
    /// 突然変異＝Scratch に ResBp を戻す → 赤。対照＝同じ型に BuyBp・HouseholdNeed が見つかる。</summary>
    [Fact]
    public void 取り置き側の必要の別の式と買い値の写しが戻っていない()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        var step = typeof(PriceOfBread.SimCore.EconomyStep); var sc = step.GetNestedType("Scratch", all)!;
        Assert.Empty(step.GetMember("ReserveNonFood", all)); Assert.Empty(sc.GetMember("ResBp", all)); Assert.Empty(sc.GetMember("ResPf", all));
        Assert.NotEmpty(sc.GetMember("BuyBp", all)); Assert.NotEmpty(step.GetMember("HouseholdNeed", all));   // 対照：反射が名を見つけられる
    }
    /// <summary>(2104) c315ss S14：割合の基準の自給と段 2 の道の名が型と world.json に戻っていない（走査は .cs だけなので反射とデータの文字列で見る）。
    /// 突然変異 M14＝Model.cs の Pop に SubsistenceBasis を戻す → 赤。対照＝同じ型に SubsistenceShare（作業の欄）が見つかる。</summary>
    [Fact]
    public void 自給の割合の基準と段2の名が型とデータに戻っていない()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        Assert.Empty(typeof(PriceOfBread.SimCore.Pop).GetMember("SubsistenceBasis", all));
        Assert.Empty(typeof(PriceOfBread.SimCore.Pop).GetMember("SubsistenceBasisKind", all));
        Assert.Null(typeof(PriceOfBread.SimCore.Pop).Assembly.GetType("PriceOfBread.SimCore.SubsistenceBasisKind"));
        Assert.Empty(typeof(PriceOfBread.SimCore.NationConfig).GetMember("PeasantSubsistence", all));
        foreach (var n in new[] { "FarmUnemploymentStage2", "UnsoldFarmCapacity", "StapleEffTech", "HumanFarmLabor" })
            Assert.Empty(typeof(PriceOfBread.SimCore.EconomyStep).GetMember(n, all));
        string json = File.ReadAllText(Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore", "world.json"));
        Assert.DoesNotContain("peasantSubsistence", json);
        Assert.NotEmpty(typeof(PriceOfBread.SimCore.Pop).GetMember("SubsistenceShare", all));   // 対照：反射が欄を見つけられる
    }
    /// <summary>(2242) c347lx：贅沢の所得の弾力・世界の平均の所得・計器の 5 列が型と nation_s の列に戻っていない。
    /// 突然変異 M19＝係数・World の欄・列を戻す → 赤。対照＝新しい割り当て・残した留め・残した列が見つかる。</summary>
    [Fact]
    public void 贅沢の所得の弾力と世界の平均の所得が型と計器の列に戻っていない()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        foreach (var n in new[] { "LuxuryIncomeElasticity", "DomesticServiceIncomeFactorExponent", "DemandElasticityMaxLuxury" }) Assert.Empty(typeof(PriceOfBread.SimCore.Coefficients).GetMember(n, all));
        Assert.Empty(typeof(PriceOfBread.SimCore.World).GetMember("WorldRealIncomePerCapitaPerMonth", all));
        Assert.Empty(typeof(PriceOfBread.SimCore.MultiNationSim).GetMember("DistributeWorldRealIncome", all));
        Assert.Empty(typeof(PriceOfBread.SimCore.Instruments).GetMember("LuxuryRatioDiag", all));
        foreach (var n in new[] { "LuxuryRatioPops", "LuxuryRatioUnitMicros" }) Assert.Empty(typeof(PriceOfBread.SimCore.CostLedger).GetMember(n, all));
        var w = new PriceOfBread.SimCore.Simulation(PriceOfBread.SimCore.NationConfig.Britain().ToScenario(41), new PriceOfBread.SimCore.NullAgent()).World;
        var cols = PriceOfBread.SimCore.Instruments.Extras329(w).Select(c => c.Name).ToArray();
        Assert.DoesNotContain(cols, c => c.StartsWith("luxuryRatio") || c == "worldRealIncomePerCapitaPerMonth");
        Assert.Contains("luxuryExportsPerClearing", cols);   // 対照
        Assert.NotEmpty(typeof(PriceOfBread.SimCore.LuxuryResidual).GetMember("Lambda", all)); Assert.NotEmpty(typeof(PriceOfBread.SimCore.CostLedger).GetMember("LuxuryAllotPops", all)); Assert.NotEmpty(typeof(PriceOfBread.SimCore.Coefficients).GetMember("DemandElasticityMaxDaily", all));
    }
    /// <summary>(2237) c346mn G12：手形を切れる州の表 Bill・旧の規則の予算 ImpOldBudget・cearn_s の列 importOldRuleBudgetStartPerQuarter が型と見出しに戻っていない。
    /// 突然変異＝作業欄 Bill を戻す・計器の欄と列を戻す → 赤。対照＝同じ型と見出しに今の枠（Budget・ImpBudget・importBudgetStartPerQuarter）が見つかる。</summary>
    [Fact]
    public void 手形の州の表と旧の規則の予算の欄と列が戻っていない()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        var sc = typeof(PriceOfBread.SimCore.InternationalMarket).GetNestedType("ClearScratch", all)!;
        Assert.NotNull(sc);
        var acc = typeof(PriceOfBread.SimCore.Instruments).GetNestedType("CearnAcc", all)!;
        Assert.NotNull(acc);
        string[] h = PriceOfBread.SimCore.Instruments.CearnHeaderText.Split('\t');
        Assert.Empty(sc.GetMember("Bill", all)); Assert.Empty(acc.GetMember("ImpOldBudget", all)); Assert.DoesNotContain("importOldRuleBudgetStartPerQuarter", h);
        Assert.NotEmpty(sc.GetMember("Budget", all)); Assert.NotEmpty(acc.GetMember("ImpBudget", all)); Assert.Contains("importBudgetStartPerQuarter", h);   // 対照
    }
    /// <summary>(2342) c367pu 名簿 537 の残り：開かない到達性の診断 TradeReachDiag の型と、読み手の無い TradeGravityHalfKm・係数 RegionalDistanceHalf が戻っていない。
    /// 突然変異＝消した型・口・係数を本体へ戻す → 赤。対照＝並列の条件を持つ InternationalMarket と、今も在る口 Coef を持つ MultiNationSim が見つかる。</summary>
    [Fact]
    public void 到達性の診断と交易重力の半減距離の口が戻っていない()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        var asm = typeof(PriceOfBread.SimCore.Coefficients).Assembly;
        Assert.Null(asm.GetType("PriceOfBread.SimCore.TradeReachDiag"));
        Assert.Empty(typeof(PriceOfBread.SimCore.MultiNationSim).GetMember("TradeGravityHalfKm", all));
        Assert.Empty(typeof(PriceOfBread.SimCore.Coefficients).GetMember("RegionalDistanceHalf", all));
        Assert.NotNull(asm.GetType("PriceOfBread.SimCore.InternationalMarket"));   // 対照
        Assert.NotEmpty(typeof(PriceOfBread.SimCore.MultiNationSim).GetMember("Coef", all));
    }
    /// <summary>(2352) c369sm 消す名の行：試験だけが呼んでいた政体の控え GovernanceSnapshot の型が戻っていない（書き手の数の表の行と符号 5 の復元の口を持っていた）。突然変異＝空のクラスを戻す→赤。対照＝残した NationPolicy.CopyFrom。</summary>
    [Fact]
    public void 政体の控えGovernanceSnapshotが戻っていない()
    {
        var asm = typeof(PriceOfBread.SimCore.Coefficients).Assembly;
        Assert.Null(asm.GetType("PriceOfBread.SimCore.GovernanceSnapshot"));
        Assert.NotNull(typeof(PriceOfBread.SimCore.NationPolicy).GetMethod("CopyFrom"));   // 対照
    }
}
