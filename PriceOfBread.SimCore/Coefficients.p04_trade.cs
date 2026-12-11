using System.Collections.Generic;
using System.Linq;
namespace PriceOfBread.SimCore;

public sealed partial class Coefficients
{
    // === テーマI（国際貿易・植民地）===
    public double MonopolyRentPremium = 0.15;   // 伝統的独占(塩の王室のgabelle・茶の東インド会社)の買い手価格上乗せ率

    // --- 資本・建設（§2.4 拡張：地域集約の「工業化度」。投資＝機械・セメントを消費して積む）---
    public double IndDepreciation = 0.003;        // 工業資本の減価率
    public double DepressionScrapRate = 0.06;       // 閾値超ドローダウン1あたりの月次・追加工業化減価（0で無効）
    public Share DepressionScrapThreshold = new(0.20);  // これ未満のドローダウンでは資本廃棄なし（通常の景気循環では工場は壊さない・大恐慌のみ）
    public double LandedPowerCapitalization = 8000;   // 土地は政治力ではあるが流動的な購買力ではない
    public double PrivateAbsorptionBlend = 1.0;   // 0 超で民間の投資の伸びに技師と情報流通の吸収の因子を掛ける（TechEducation.AbsorptionOf）
    public double[] LiteracyOddsByClass = [0.85 / 0.15, 0.80 / 0.20, 0.08 / 0.92, 0.25 / 0.75, 0.60 / 0.40, 0.80 / 0.20, 0.85 / 0.15, 0.70 / 0.30, 0.45 / 0.55, 0.30 / 0.70];   // 階級ごとの識字のオッズ t/(1−t)（t＝0.85/0.80/0.08/0.25/0.60/0.80/0.85/0.70/0.45/0.30）
    public FractionPerMonth IndInvestmentFrac = new(0.05);       // 投資家（資本家）が貯蓄からこの割合まで投資に回せる（affordability 上限）
    public double IndInvestmentSpeed = 0.012;     // 投資の速さ（純収益→建設需要への換算）
    public double IndPerConstruction = 0.01;      // 建設1単位が工業化度を上げる量（要較正）
    public double IndCapitalOutputYears = 1.0;    // >0 で私的な建設 1 束が上げる工業化度が 1÷N（N＝これ×州の実質の年所得÷基準の束の費用）になる＝州の経済の大きさに比例した投資額
    public double FactorySlots = 1;               // (1602) c183fs 既定 1（波183）。(1587) c180fv 0＝旧の規則（工場の能力＝頭数×割り当て×Productivity・Scale は取り分）＝厳密恒等。正＝工場の Scale を席に替える（能力＝席の労働÷l×倍率・席の増え＝建設の量÷B・SlotWear 0 なら席は減価しない（(1606) で SlotWear が正なら席は月 IndDepreciation で傷む・(1625) 国営の席も）・1 棟＝国営の建設の費用分の席・頭数＝注入された人数・置きの 0 は倒産か門の閉じた工場だけ＝(1602)）。
    public double SlotCapitalYears = 1.5;         // (1587) 席 1 つの束の数 B＝これ×席の年の付加価値÷(束の参照の費用×(1＋工賃の率))＝固定資本÷工場の付加価値の年数（出典 1〜2 年・△）。FactorySlots が正の時だけ読む
    public double SlotWear = 1;                   // (1606) c184sb 既定 1（波184）。0＝(1602) の規則（席は減価しない・国営の 1 棟の席＝建設の費用÷(B×束の参照×(1＋工賃の率))）。正（FactorySlots も正・置き済みの州）＝席（(1625) 国営の席 BuiltScale も Scale と同じ率＝国営持分は保ち、傷んだ国営の棟は StepStateTargets が建て直す）を月 IndDepreciation で傷め（工業化度と同じ率・同じ段）、国営の 1 棟の席を民間と同じ〈建った束÷B〉の式（束＝FactoryMaterialFrac×費用÷束の参照）で数える。(1630) 正なら席の道の棟は四捨五入で数え、国営の目標は目標の席に近づく時だけ建てる・売る（World.StateStep）
    public double BuildSeesVacancy = 1;           // (1614) c186vb 既定 1（波186）。正（FactorySlots も正・置き済みの州）＝建設が工場の空きを見る：民間の望み（desiredGrowth）に州の埋まり o＝Σ注入された人数÷Σ席（Eligible・席が正・倒産していない・門が開いた工場）を掛け、建った束の席の配りの重みと AI・全国目標の選びの正の点数に工場ごとの埋まり（注入された人数÷席・(1621) 器の外の個体にも同じ埋まり＝棟×min(産出÷能力,1)÷棟・能力 0 は 0）を掛ける。0＝空きを見ない（(1606) の規則）
    public double FactoryBuildScale = 0.5;        // 離散工場1棟の建設で増える生産者のScale下限（工場容量＝Vic2型）
    public Share FactoryMaterialFrac = new(0.6);      // プレイヤーの工場建設費のうち材料（鋼・機械・セメント・製材）に充てる割合
    public double ConstructionLaborWageFrac = 0.67; // 投資家/国家の建設：材料費×これを工賃として工員へ（材料6:工賃4の比＝投資にも工賃が乗る）
    public double FactoryBuildPriceCeil = 2.5;   // 建設率の半減点：素材束価格/参照 がこの倍率で建設可能率=0.5（崖でなく中心）
    public double FactoryBuildAffordSteep = 4;   // 採算の逓減の急さ（大きいほど崖に近い・4 なら束比 3 倍でも進捗が細く残る）
    public double FactoryStartAffordFloor = 0.15; // 着工の採算の床（進捗側が同じ採算率で連続に絞るので低くてよい）
    public double FactoryMothballRate = 0.05;    // 建てた工場（倒産免除）の慢性赤字の垂れ流しを止める第4の動詞（施設は残る/倒産/休止/国有化）
    public double FactoryMothballMarginIn = 0.15; // 休止に入る慢性赤字の深さ（SmoothedMargin<−これ）
    public Share FactoryMothballCap = new(0.9);      // 休止できる床の上限割合（×民営持分。国営持分は休止しない＝国庫が支える既存設計の維持）
    public double FoodIncludesAnimalProtein = 0.0;   // 段1b：動物性タンパク（加工肉63/干物64・Nutrition=1）を食料に数え、交差弾力の食卓に参加させ、主食の必要量を AnimalNutritionNeedRatio で譲る（総食料需要は中立）
    public double StapleTwoTier = 1.0;   // (1714) 食の 2 段の段 1：主食の塊の頭で予算から好む食（今の籠）の割合 λ を解き、届かない量を同じ月の中で安い主食から買い直す（1＝新の道＝主食で交差の弾力・0.4〜1.4 の削り・繰り入れ・動物性の道を読まない）・空行に置いた＝後の行を動かさない
    public double StapleTwoTierStock = 1.0;   // (1718) 食の 2 段の段 1 の 2 回目（旗 StapleTwoTier＝1 の時だけ読む）：1＝安い食の費用を籠の財の在庫＋産出まで安い順に詰めた段の和で解き、2 回目の買いを州の残りの必要を安い順に詰めて届く財の残りの在庫の割合で配る（最も安い財には残りの必要の全てを 1 度だけ記す・(1723) POP の欲しい量は今の残りの必要まで・最後の財で届かなかった残りの代金を予算から留める）・0＝(1714) の形（M×最安の買い値・2 回目は安い順に 1 財ずつ）
    public double StapleTwoTierSpread = 1.0;   // (1734) c218so 食の 2 段の段 1 の 2 回目の配り（旗 StapleTwoTier と StapleTwoTierStock が 1 の時だけ読む）：1＝籠の全体で届かない残りの必要を籠の財へ州の市場の必要の和の割合で記す（最も安い 1 財へ全てを記さない＝記した需要の和は買えた量＋届かない残り）・配りの分母に 2 回目の初めの予算 0 の POP を入れない・0＝(1718)〜(1723) の形（最も安い財へ残りの全て）
    public double FactoryBuildAfford(double cpuNow, double cpuRef)   // 工場建設の採算：素材束の現在費用÷参照費用の比に対し建設可能率（0 より大きく 1 以下）を滑らかに返す（崖でなく漸減）
    {
        if (!(cpuRef > 1e-9) || !(FactoryBuildPriceCeil > 1e-9)) return 1.0;
        double ratio = cpuNow / cpuRef;
        if (!(ratio >= 0)) return 1.0;
        return 1.0 / (1.0 + DetMath.Pow(ratio / FactoryBuildPriceCeil, FactoryBuildAffordSteep));
    }
    public double FactoryBuildPriceGateScale = 1.0;   // 工事の進捗と素材需要の採算ゲートを軍需の PriceAfford と同じ式で混合（1＝旧恒等・0＝価格を見ずに工事が進み素材を相場で買う＝需要が立つので生産と輸入が応える）
    public double FactoryBuildProgress(double cpuNow, double cpuRef, double priceLevel)
    {
        double a = FactoryBuildAfford(cpuNow, cpuRef);
        return FactoryBuildPriceGateScale < 1.0 ? 1.0 - System.Math.Max(0, FactoryBuildPriceGateScale) * (1.0 - a) : a;
    }
    public double SoeSaleYears = 5.0;             // 国営工場の民間売却価格＝年間利益×これ（資本家の貯蓄が足りないと売れない＝レッセフェール移行のゲート）
    public double CreditRepayableYears = 5.0;     // 与信の上限の〈借り手の返せる額〉＝投資家の年間所得×これ（Credit.Step・A16）
    public double IndProductivityGain = 1.2;      // 低工業化度での生産性の伸び（飽和カーブの初期傾き）
    public double IndProductivityScale = 2.5;     // 生産性の逓減スケール（工業化度がこれを超えると伸びが鈍る）
    public double ScaleEconomyGain = 0.3;         // 規模ボーナスの最大上乗せ（飽和値。0で無効＝従来）
    public double ScaleEconomyHalf = 1.5;         // 規模ボーナスが半分に達する u（産出/自国需要）
    public double RefrigerationEffect = 0.7;      // 完全な冷蔵で生鮮の腐敗が下がる最大割合（0で無効）
    public double IndCapitalCost = 0.7;           // 投資の資本コスト
    public double ConsSteel = 1.0;   // 工場建設が食う束の鋼の量（鋼＋機械＋セメント＋製材）
    public double ConsMachine = 0.15;
    public double ConsCement = 0.4;
    public double ConsLumber = 0.5;
    public int SteelGoodId = Catalog.SteelId;                  // Catalog の id
    public int MachineGoodId = Catalog.MachineryId;
    public int CementGoodId = Catalog.CementId;
    public int LumberGoodId = Catalog.LumberId;
    public double BuildingGoodBundle = 1;   // 線 fb2 の採用で既定を 0→1 に倒した（旗 0 で従来の束へ戻せる）
    public double ConsBuilding = 2.3969;
    public int RailGoodId = Catalog.RailId;                   // 線路
    public int LocoGoodId = Catalog.LocomotiveId;                   // 機関車
    public double InfraMaintRate = 0.4;   // 敷設済みインフラの保守需要＝工業化度×これ

    // --- 輸送・物流（§5.1拡張：港・鉄道・船。世界市場は港州のみ、内陸は鉄道で港経由。容量不足→購入量限界縮小→価格上昇）---
    public double TransportDecay = 0.02;            // 鉄道/船容量の月次減耗（維持に投資が要る＝持続需要）
    public double TransportTargetPerPop = 0.08;     // 目標容量＝人口×これ（必要数を増やし鉄道供給網の構築を要求）
    public double TransportCapPerUnit = 30.0;       // 鉄道/船 1単位の購入が積む容量
    public double TransportBuildRate = 0.15;        // 容量ギャップを毎月詰める速さ（投資の上限割合）
    public double RailLayTerrain = 1.0;
    public int[] ShipGoodIds = [Catalog.SailingShipId, Catalog.SteamshipId];            // 帆船(tier1)・汽船(tier2)
    public int ShipTier2GoodId = Catalog.SteamshipId;                // 汽船＝tier2輸送船（蒸気船）
    public double ShipTier2CapMult = 2.5;           // tier2輸送船は1単位あたり容量が大（蒸気船は帆船より高速・大容量＝海運の革命）

    // --- 移民の機会と着地（国家間移民の行き先の機会＝Territory.Opportunity。★回1-2・2026-09-27：ゲーム外からの国際移民＝世界プールは削除＝MigrationStayHome も削除）---
    public double OpportunityWageWeight = 0.2;       // 州の労働価格プレミアム（1人あたり月次所得の対国平均比＝Region.WagePremium）1あたり移民機会の上乗せ（Opportunity ×(1+これ×(premium−1))）

    // --- 外交・戦争（§6.1 国際層）---
    public double HighTensionBand = 100.0;   // 高緊張帯の下限（これ未満だけ緊張が薄れる）
    public double TensionDecay = 0.42;            // 平時の緊張の自然減（月）
    public double FriendlyTensionMax = 20;        // これ未満＝友好（同盟の条件）
    public double RivalTensionThreshold = 40;     // これ超＝ライバル（共通の敵）
    public int WarTriggerMonths = 6;              // 緊張100以上がこれだけ続くと開戦（攻守区別なし）
    public double AllyJoinTension = 40;           // 同盟国が参戦する敵への緊張（参加義務なし＝利害一致時のみ）
    public int MaxAlliances = 2;                  // 1国の同盟数の上限（全員同盟を防ぐ）
    public double HegemonThreatMin = 0.3;         // 覇権と見なす最低脅威超過（GDP×0.6＋植民地×0.4 の平均超過分）
    public int AntiHegemonExtraAlliances = 1;     // 覇権に対抗する時だけ同盟上限を+これ（三国協商＝三極以上の合従を許す）
    public double AntiHegemonJoinFactor = 0.6;    // 敵が覇権のとき同盟国の参戦閾値をこの倍率に下げる（皆で覇権に雪崩れ込む）
    public double HegemonContainmentTrade = 0.40; // 封じ込めで覇権国が失う交易アクセス＝これ×脅威超過（0で無効）
    public double HegemonContainmentMax = 0.55;   // その上限（交易アクセス floor 0.1 まで落とさず・最大でも交易の約半分まで）
    public double PromotionGateOwnSchooling = 0.15;   // 昇進の門の教育＝max(高等教育の充足, これ×本人の学校の充足)（0 で高等教育だけ）
    public double ImmigrationAbsorbExponent = 2.0;   // 受け入れ能力＝(食の充足×住居の充足)^これ（0 以下で 1＝絞らない）
    public double ScarceMineralOnlySulfur = 1.0;   // 1で硫黄5のみを対象にする
    public double SulfurFromPyriteProductivity = 0.7;   // 硫黄法比の生産性（黄鉄鉱法は歩留まりが低い＝高コスト）
    public double SilverRushEnabled = 0.0;   // 0＝表の銀の行を置かない（西部の銀は非産地の0.4のまま）＝旧と同じ
    public double MineralCostFollowsGrade = 0.0;         // 0＝鉱脈で割らない（自己費用＝MarginalCost×自己費用の物価水準×州の乗数のまま）＝厳密恒等
    public double EndowmentCostFollowsAbundance = 0.0;   // 賦存倍率>1 の州：自己費用÷倍率^これ（0＝割らない＝厳密恒等／1＝完全に「同一費用あたりの産出能力」）
    public double EndowmentCostFollowsScarcity = 0.0;    // 賦存倍率<1（非産地 0.4）の州：自己費用÷倍率^これ＝費用が上がる（0＝上げない＝厳密恒等）
    public double SteamTurbineCoalInput = 0.28;     // 石炭火力0.9に対し熱効率で0.6。(1789) c235el 火力 3 本を同じ比 0.467 で縮めた（石炭火力 0.42・これ 0.28・石油火力 0.28＝習熟のある世界の平均・台帳 A072）
    public double SteamTurbineProductivity = 1.25;  // 石炭火力比
    public double OilMachineryInput = 0.05;         // 原油1単位あたりの機械投入（RefPrice 4.39×0.05≈+0.22＝原油0.54→0.76）
    public RatePerMonth ArmsWearRatePerMonth = new(0.02);            // 平時の月次摩耗率（定常で 目標×これ ＝ 現行の平時フローに一致するよう逆算）
    public double ArmsWarWearScale = 1.0;         // 戦闘消耗＝摩耗に (warMult−1)×これ を上乗せ（1.0＝9倍戦時は摩耗9倍）
    public double TrenchDefenseWeight = 0.5;   // 塹壕の防御の重み（装備が戦場に残る ArmsStock と対で意味を持つ）
    public FractionPerMonth WarPushSpeed = new(0.10);            // 戦争スコアの押し合い速度（月・押しの割合1あたり・(1408) 項 4 で型を付けた＝読み手は Close(押しの割合)）
    public double SeaInvasionControlMin = 0.65;   // 海戦で閾値に勝たない限り上陸できない（陸戦は起きるが被害は民間に出ない）
    public double WarDeclareTension = 140.0;      // 宣戦の水準の緊張（一方的な組合せは屈服で折れるので互角の対立だけが戦争へ進む）
    public Share MobilizationConscriptFrac = new(0.22);   // 総動員の時の徴兵の割合（働き盛りの男の 22%）
    public double ConcedeTensionTarget = 110.0;   // 最後通牒で「要求を受け入れる」＝緊張をこの値へ下げて開戦を回避（WarDeclareTension=140未満）
    public double TensionPopupThreshold = 70.0;   // 緊張ポップアップを出す内部緊張の閾値（同ランク列強と）＝宣戦閾値の半分（WarDeclareTension=140）
    public RatePerMonth WarExhaustionRatePerMonth = new(0.03);       // 総動員の上限（MobilizationConscriptFrac＝働き盛りの男の22%）まで動員した国の月の基礎
    public double WarExhaustionEcon = 0.10;       // ＋経済悪化（1人あたりの落ち込み GdpPcDrawdown・2026-09-29＝領土を失った総額の落ち込みは数えない）に比例して厭戦が増す（月）
    public double WarExhaustionCasualty = 0.6;    // ＋戦死（兵士に対する戦死率）に比例して厭戦が増す
    public double WarFeverMilitancy = 0.6;     // 闘争度→戦争熱：大衆の闘争度が戦争熱を押し上げる（外征で内憂をそらす）
    public double WarFeverMilitancyGate = 0.5; // その出口は好戦世論の公共圏に比例して開く加点（将校貴族 trad と合算しClampで上限1）
    public double WarWearyThreshold = 0.5;        // 疲弊がこれ超なら新たな戦争に入らない（講和後も数年は減衰中の厭戦が再戦を抑える＝休戦の仕組みの代わり・Q9）
    public double UnificationWarOutlook = 1.0;    // (1681) 旗：統一の宣戦の門（Formations.UnificationWarBlock）に緊張の道と同じ勝ち目の判定（WarOutlook の WinShare＞0.5 かつ WorthFighting）を掛ける（0＝旧の門）
    public double WarExitFromCapacity = 0.0;      // 段 2 の器（既定 0＝今の厭戦の規則）。1＝戦争の出口・調停・動員の深さ・開戦の門を厭戦でなく体制の持ちこたえる力（強制力÷(強制力＋挑戦)）と国難＝内戦だけで読む
    public double WarPeaceExhaustion = 0.9;       // 双方がこれ超なら早期講和（疲れ果てて手打ち）
    public double NoContactCollapseBlank = 1.0;   // (1429) 旗：崩壊の側がいて累計の押しが両側 0（一度も接触なし）の戦争はその月に白紙で講和（0＝旧の形・接触なしの崩壊の戦争は Score 0 のまま続く）
    public double CollapseEndsWar = 1.0;          // (1667) 旗：崩壊の側（厭戦が切り目以上）がいる戦争はその月に上書きした戦勝点（±1.5×届き）で講和（0＝旧の形・届き＜2/3 の崩壊の戦争は続く）
    public double CollapseLoserFullWeary = 1.0;   // (1685) 旗：崩壊の講和で負けた側（崩壊の書き換えの負け手・接触なしの白紙と内戦を除く）の厭戦を、その月の歩の後に満額の崩壊 1.0（尺度の端）に置く（0＝旧の形・講和は厭戦に触れない）
    public double PostWarTension = 38;            // 講和後の緊張の置き直し値
    public Share ReparationGdpFraction = new(0.2);    // 賠償金＝敗者GDP×戦勝点×これ

    // --- 戦争熱／膨張意欲（植民地獲得を許容する国内世論） ---
    public double WarFeverMilitarism = 0.4;   // ×好戦世論の公共圏（報道自由度×識字×都市化×対外屈辱∈[0,1]）
    public double WarFeverMilSpend   = 0.5;   // ×軍事費(0..1)
    public double WarFeverNoble      = 0.3;   // ×伝統支配層の力（将校貴族＝旧支配層ブロック）
    public double WarFeverSoldier    = 4.0 / Military.WorkingMenStdShare;   // ×兵士人口比（兵役の母数を働き盛りの男 Military.WorkingMenStdShare で読む）
    public double WarFeverThreat     = 0.3;   // ×外的脅威(MaxTension/100)＝脅威下では軍が発言力を得る
    public double WarFeverThreshold  = 0.5;   // これを超えた分だけ膨張意欲が貯まる（中立＝0.5前後）
    public double ExpansionWillGrowth   = 0.5;   // 四半期あたりの累積率 ×(戦争熱-閾値)
    public double ExpansionWillCap      = 10.0;  // 膨張意欲の貯蓄上限（連続侵略の原資上限）

    // --- 能動侵略の要件 ---
    public double InvadeShipsBase         = 60.0;  // 遠征に要る船（帆船+汽船）の基礎在庫
    public double InvadeMilitaryFactor    = 1.2;   // 自軍の実効戦力が標的軍事力×これ以上で挑める
    public double InvadeRationBase        = 20.0;  // 遠征軍の携行糧食の基礎の要る量（栄養の単位）＝全侵略で必須（兵站）。(1772) c229ra 旧名 InvadeCannedBase（値は同じ）＝糧食は栄養を持つ取引できる食べ物を遠征の月数の劣化で数える（World.InvadeRations）
    public double InvadeRationPerMilitary = 20.0;  // ＋標的の軍事力に比例（大遠征ほど多く食う）。(1772) 旧名 InvadeCannedPerMilitary（値は同じ）
    public double InvadeMarchKmPerMonth   = 450.0;  // (1772) 陸続きの遠征の行軍の速さ（km/月・物理の定数＝倍率でない）。出どころ：ナポレオン期〜19 世紀の歩兵の行軍は休みを含めて 1 日 15〜25 km＝下の側 15 km×30 日
    public double InvadeSailKmPerMonth    = 3500.0; // (1772) 海越えの遠征の航行の速さ（km/月・物理の定数）。出どころ：18 世紀末〜19 世紀前半の東インド会社の船の英→インド（喜望峰回り 約 2 万 km）が 5〜6 か月＝1 か月 約 3,300〜4,000 km の下の側
    public double ProximityTensionRange   = 3000.0; // この距離(km)内の列強が反応（隣接で最大、距離に比例して減衰）
    public double ProximityTensionMax     = 35.0;   // 隣接(距離0)時の緊張上乗せ
    public double OpiumExportPressureTension = 40.0;    // 「緊張が高い」とみなす閾値
    public double OpiumExportPressureThreshold = 1.2;   // 外圧の合計がこれを超えたら輸出を禁じる（TradeWeight の和＝交易上の重み）
    public Share InterestCapitalization = new(0.0);   // 未払い利息を残高へ繰り入れる比率
    public RatePerQuarter CanalInvestFrac = new(0.03);      // 運河へ毎四半期投じる投資家貯蓄の割合（全経済国が拠出＝集合投資。スエズは欧州全体の利益）
    public double WarGateSkipsThreat = 1;   // (1697) c206gt 旗：1＝開戦の門（Diplomacy.WarGateOpen）の緊張の比べで、内訳の Threat（大きい国であることから来る緊張）の分を除いた値も WarDeclareTension 以上を求める。0＝緊張の値だけ
}
