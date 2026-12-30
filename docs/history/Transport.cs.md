# PriceOfBread.SimCore/Transport.cs の注（1cd66aae5 の時点・注を履歴へ移した記録）

見出しの数字は 1cd66aae5 の行番号。W＝行ぜんたいの注・T＝コードの後ろの注。

## L3-8 W 直後 `public static class Transport`
````
/// <summary>
/// 輸送容量（§5.1拡張）：鉄道（内陸→港）と海運（港→世界市場）の容量を、鉄道財/船財の投資で積む。
/// 投資家が国内市場から鉄道(線路+機関車)を、商人が船（帆船か汽船の、容量あたりの総費用が安い方）を買い→容量に変換（在庫消費＝非貨幣）。
/// 容量は毎期減耗し、維持に再投資が要る＝鉄道/船の持続需要を生む（史実：輸送財の需要増）。
/// 金は 買い手pop→生産者の④の持分（出力の割合で按分＝輸出代金と同じ売上の経路・InternationalMarket.PaySales）で移転＝保存（BaseMoney不変）。積んだ容量が交易量を律速する（<see cref="InternationalMarket"/>＝清算の本体は BilateralMarket.cs）。
/// </summary>
````

## L13 T `var rm = Instruments.On ? Instruments.RailMonthBegin(w, c) : null;`
````
// (1097) 計器（読むだけ・段 R の門 G2・G7＝敷きの前後の州の線路を計器が自分で読む）
````

## L15 T `{`
````
// ★(1097) 段 R：減耗は州の線路へ（国の欄は読まない・書かない）
````

## L18 T `else w.RailCapacity = System.Math.Max(0, w.RailCapacity * (1 - c.TransportDecay));`
````
// 減耗（鉄道は0スタート）
````

## L21-22 W 直後 `double railGate = Discovery.RailTransport(w.Discovered) ? 1.0 : 0.0;`
````
// 鉄道は発見で解禁（史実1820s〜）：機関車を見つけるまでは内陸輸送が道路/河川（基準値）のみ＝序盤の内陸交易は強く絞られる。船（帆船＝海運）は古来あり据え置き。
// ★鉄道輸送の門＝発見の表の「機関車」の行（2026-10-01 (150)・旧＝技術水準の時計の傾斜 RailGate(TechLevel)）。2値＝敷設の速さは容量を買う予算と財（市場）が持つ。
````

## L25-30 W 直後 `double era = c.EraFactor(w.WorldTechLevel, c.EraColonyCoal);`
````
// ★2026-09-27（回4-3 の再挑戦・作者裁定 2026-09-26 (3)「汽船の性能を上げるべき」）：汽船の性能を、植民地補給線と同じ機関の時代係数から導く。
//   era＝EraFactor(前線技術, EraColonyCoal)＝運賃革命のランプ（前線 1.7〜2.9）に沿って 1.0→0.5（複式機関1860年代→三段膨張1880年代・史実の石炭/馬力時は約4ポンド→1.5ポンド）。
//   ①汽船1単位の容量＝TransportCapPerUnit×ShipTier2CapMult×その州の汽船の解禁度（BuyToward の注記）÷era（解禁度1で 2.5→5.0）＝同時代の換算「汽船1トンは帆船3〜5トン分を運ぶ」
//     （速さ 8〜10ノット対 帆走の実効 4〜5ノット・天候に左右されない定期性・港の回転・スエズ1869を通れる・1880年代の鋼の船体の大型化。
//      英〜印の往復＝帆船のケープ回り年1回に対し、スエズ経由の汽船は年約3回）。②容量あたりの燃料＝ShipFuelRate×era（同じ石炭で2倍運ぶ）。
//   ⇒ 解禁度1の汽船1隻が月に焚く石炭（容量×燃料率）は era に依らない＝性能の上がった分だけ容量単価が下がる。新しい係数・状態は無い（era は補給線と同じ1本・解禁度は軍の装備と同じ1本を読むだけ）。
````

## L32 T `double shipBefore = w.ShipCapacity;`
````
// 減耗の後・購入の前の容量
````

## L34-37 W 直後 `if (shipAdd > 0)`
````
// 運用コスト監査2026-08-16 #3（汽船の運行燃料）：ShipCapacity は帆船と汽船の合算＝購入後に区別が消える。燃料需要＝ShipFuelRate×era×ShipCapacity×汽船の割合。
// ★2026-09-26（回4-3・項目8）：汽船の割合を平滑値（旧 ShipSteamShareSmoothing）でなく、容量の在庫に占める汽船の容量そのものにする
//   ＝（汽船の割合×購入前の容量＋今月の汽船の容量）÷購入後の容量。減耗（上）と戦災（Diplomacy の輸送容量の戦災）は帆船と汽船に同じ率で掛かる＝割合を変えない。
//   燃料の係数の門の外で常に更新する。Min(1) は丸めの守り（定義上1を超えない）。
````

## L41 T `w.ShipSteamShare = new Share(s >= 0 ? System.Math.Min(1.0, s) : 0.0);`
````
// NaN は帆走の側へ
````

## L46-47 W 直後 `internal static double Target(World w, Coefficients c)`
````
/// <summary>★(1097) 輸送の目標容量（鉄道と船の買いの目標・旧＝Step の局所の式をそのまま純関数へ＝同じ式・同じ順）。人口×TransportTargetPerPop×(1＋脅威の項)×(1＋混雑の項)。
/// 読み手＝Step（鉄道の門を掛けて鉄道の目標・そのまま船の目標）と清算（段 R の φ の分母 need＝これ×州の取り分・門なし）。</summary>
````

## L50 T `double target = w.TotalPopulation * c.TransportTargetPerPop;`
````
// 経済規模に応じた目標容量
````

## L51-53 W 直後 `if (c.ThreatRailTargetWeight > 0 && w.SecurityThreatOwnMass > 1e-9)`
````
// ★安保doc手順3（2026-08-30点火＝既定1.0）：国防の目的関数＝受けている脅威が大きいほど目標容量を積む（戦略鉄道の一般化＝路線を1本も定義しない）。
//   脅威比＝前期の SecurityThreat/SecurityThreatOwnMass（無次元・★(155) 安全保障の不安＝届く敵意の養える軍÷自国の養える軍）。target×(1+k×脅威比)＝民間項（上）に**乗せるだけ**＝どの路線かは書かない。
//   ⚠正のフィードバック（鉄道→脅威→鉄道）は国庫の有限性だけが歯止め。0＝この分岐を通らない＝厳密恒等。
````

## L59-60 W 直後 `if (c.TransportCongestionWeight > 0)`
````
// 接3（監査2026-07-11・2026-07-25休眠配線・2026-07-27点火＝既定1.0）：混雑シグナル（輸送律速率）を目標へ接続＝交易集約の小国は容量を積み増し、
// 交易の乏しい人口大国は使わない容量へ資金を誤配分しない。混雑＝活動州の(1−律速率)平均（港湾の混雑ゲートと同じ状態量）。0＝不読＝厳密恒等。
````

## L70-70 W 直後 `internal static double RailTrackSum(World w)`
````
/// <summary>★(1097) 州の線路の和＝旗 RailByRegion＝1 の <see cref="World.RailCapacity"/> の読み口。</summary>
````

## L78-78 W 直後 `internal static double RailPhi(double track, double need)`
````
/// <summary>★(1097) 段 R の充足 φ＝min(1, T÷need)（陸の脚の荷のうち線路で運ぶ割合）。否定形の守り：need が正でない（0・NaN）なら T＞0 で 1・それ以外 0。NaN の比は 0。</summary>
````

## L86-86 W 直後 `internal static void WearRail(World w, double wear)`
````
/// <summary>★(1097) 戦災の鉄道の分（Diplomacy の輸送容量の戦災の 1 行）：旗 0＝国の容量に (1−率)・旗 1＝全ての州の線路に同じ率（交戦した州だけにはしない＝州ごとの前線の量が無い）。</summary>
````

## L91 T `if (Instruments.On) Instruments.RailWar(w, wear);`
````
// (1097) 計器（読むだけ・失いの記録）
````

## L97-98 W 直後 `internal static double TakeRailForMove(World from, Region r, double sh)`
````
/// <summary>★(1097) 割譲・建国で州が出ていくときの鉄道の移し（Territory.TransferRegion）：旗 0＝送り手の国の容量×取り分を引いて返す（受け手は Receive で足す・(118)）。
/// 旗 1＝線路は州の欄（Region.RailTrack）で州について行く＝国の容量は動かさず 0 を返す。計器は移しの頭と終わりで州の線路を自分で読む（門 G4）。</summary>
````

## L112-120 W 直後 `internal static double PreRailCapacity(World w, Coefficients c) => w.TotalPopulation * c.T`
````
/// <summary>★鉄道以前の陸の容量（道路・河川・運河＝国の値・2026-10-02 (166)）＝人口×<see cref="Coefficients.TransportTargetPerPop"/>（経済規模に応じた基礎の目標容量と同じ物差し）。
/// 清算（BilateralMarket の内陸の容量＝鉄道の容量＋これ）と画面（貿易タブの「基本輸送力」）が同じ1本を読む。
/// ⚠旧＝国ごとの定数 TransportBaseline 50（デンマークも清も同じ 50）＝分子と分母の非対称（潜在の交易は国の規模で増えるのに容量は国の数で決まる）
///   ＝鉄道の前の大国の内陸の州の通した割合が 0.26〜10%（1784 の5種の中央＝英 1.0%・仏 0.42%・清 0.26%・露 2.8%・墺 2.0%・普 6.6%・米 10%＝(166) の計器・(165) の木の5種）＝陸の運賃が天井（100）に張り付いた。
/// ★人口×基礎の目標（推奨で進めた）＝鉄道の前の通した割合 英 0.68・仏 0.36・普 0.71・墺 0.76・露 0.94・米 0.45・日 1.00・清 0.96・オスマン 0.69（同じ読み・10種の中央・1784）
///   ＝史実の向き（仏の内陸の輸送は悪い・英は運河と有料道路が混む・日は沿岸の海運）。鉄道の時代の基礎の目標（人口×TransportTargetPerPop）と同じ物差し＝新しい係数を置かない（TransportBaseline は削除）。
/// ⚠(167) 反証役の指摘＝同じ係数で2つの物理量（鉄道の容量の目標・鉄道以前の陸の容量）を読む隠れた結合＝鉄道÷鉄道以前の比は脅威の項と混雑の項だけで決まる。
///   (166) の量の錨（英の鉄道以前 2,376÷1913 の鉄道 約108,000＝2.2%・史実の内陸の貨物 5〜8%【推】）は英1国で、英の鉄道は脅威の項で×11〜31 に膨らんだ値に乗っている【推】
///   ＝脅威の項を直すと錨も動く。面積・距離の項は無い（露 0.94・清 0.96 はほぼ絞られない）。</summary>
````

## L123-126 W 直後 `internal static (double Even, double TotalPot) ShareBasis(World w, Coefficients c)`
````
/// <summary>★州の取り分の規則の1本（2026-09-30 (118)）＝国の輸送の容量のうち州が使う割合の基底（国ごと）。
/// 清算（BilateralMarket の港と鉄道の容量）と州の移し替え（<see cref="Territory.TransferRegion"/>＝容量が州と一緒に移る）が同じ規則を読む。
/// 均等割り＝活動州の数の逆数・潜在量比例（旧の旗 TransportShareByPotential=1 は 2026-10-18 に焼き込み）・潜在量の和＝活動州の LastTradePotential（負は0・四半期の最初の清算が書いた値＝2026-09-30 (130)）。
/// 潜在量の和が痩せたら（開幕・実績なし）均等へ倒す＝<see cref="RegionShare"/> が読む。</summary>
````

## L136-137 W 直後 `internal static double RegionShare((double Even, double TotalPot) b, Region r)`
````
/// <summary>州の取り分＝州の潜在量÷潜在量の和（潜在量の和≦1e-9 なら均等）。基底は <see cref="ShareBasis"/>。
/// （旧の式 (1−k)×均等＋k×州の潜在量÷潜在量の和 は k=1 で (1−1)×均等＝0 を足していた〔均等が有限なら厳密恒等〕。）</summary>
````

## L141-142 W 直後 `internal static void Receive(World to, double rail, double ship, double steamShare)`
````
/// <summary>★移ってきた容量を受け取る（2026-09-30 (118)）＝割譲・再併合・建国で州と一緒に来た鉄道と船。汽船の割合は容量で加重して混ぜる
/// （汽船の割合は容量の在庫に占める汽船＝Step の注記と同じ定義）。</summary>
````

## L146 T `if (!(ship > 0)) return;`
````
// 否定形＝NaN も受け取らない
````

## L149 T `to.ShipSteamShare = new Share(s >= 0 ? System.Math.Min(1.0, s) : 0.0);`
````
// NaN は帆走の側へ（Step と同じ守り）
````

## L153-156 W 直後 `private static void BuyShipFuel(World w, Coefficients c, double era)`
````
// #3 汽船の運行燃料（運用コスト監査2026-08-16）：商人pop（船の買い手＝BuyToward と同じ選択）が地元市場から石炭（または重油＝
// Colonial B6 の二択・供給実在ガード込み）を買って焚く。決済は BuyToward の船購入と同一パターン（需要計上→在庫/財布律速→
// 生産者の持ち主へ出力の割合で支払い＝pop→pop 移転で保存・LastSold 計上で財収支を保つ）。呼び手が ShipFuelRate>0 でゲート済み。
// era＝機関の時代係数（Step の注記）＝容量あたりの燃料は era 倍（三段膨張の時代は半分）。
````

## L159-160 W 直後 `double totalWant = c.ShipFuelRate * era * (w.ShipCapacity - Colonial.OccupiedShipCapacity(`
````
// ★R4（2026-10-02 (173)）：植民地の補給線が占有している船腹（Colonial.OccupiedShipCapacity）の燃料は国庫が補給線として買う（Colonial.Step）＝商人は交易に使える容量の分だけ焚く
//   （旧＝商人が全ての船腹を焚き、国庫も補給線の石炭を別の物差し〔400×距離×質量〕で買った＝同じ船腹を2度焚いた・思想⑨）。
````

## L161 T `double totalWant = c.ShipFuelRate * era * (w.ShipCapacity - Colonial.OccupiedShipCapacity(`
````
// 帆走のみ（割合0）なら需要ゼロ
````

## L162 T `if (!(totalWant > 1e-9)) return;`
````
// 否定形＝NaNも不走行側へ
````

## L166 T `double per = totalWant / regCount;`
````
// BuyToward と同じ州按分（1州あたりの希望量）
````

## L169 T `int buyerIdx = r.MerchantPopIndex >= 0 ? r.MerchantPopIndex : r.InvestorPopIndex;`
````
// 船＝商人が負担（BuyToward と同一の選択）
````

## L172 T `var (fuelG, want) = Colonial.ChooseFuelGood(r, c, per);`
````
// 石炭→重油の二択（海軍・植民地補給線と同式）
````

## L173-175 W 直後 `InternationalMarket.Procure(w, r, fuelG, want, buyer);`
````
// 汽船が焚く＝市場の外の買い付けの1本（InternationalMarket.Procure・段4e K）＝需要の計上（在庫が無くても＝鶏卵回避）・買い手の貯蓄まで・販売（LastSold）・
//   代金は④の持分（★2026-09-26 回4-3・econ-12＝旧は最初の生産者の持ち主へ全額／★段3-1 C4＝地代・国営持分・賃金＝Earned を通す）。
//   生産者が居ない（在庫は輸入の在庫）なら在庫の持ち主＝捌き手の商人へ（段2-2 の A2 と同じ規則）。買い手が商人なら自分の在庫を使うだけ（払って受け取る＝純0）。
````

## L180-197 W 直後 `private static (double Total, double Steam) BuyToward(World w, Coefficients c, int[] goods`
````
// 目標容量へ向けて鉄道/船を国内市場から購入→容量を積む。**鉄道＝投資家（資本家）・船＝商人**が負担：
// 商人は貿易と流通で稼ぎ、商船を買って海運を支える（交易↑→商人が富む→商船↑→さらに交易↑の自己強化）。
// 在庫が無くても希望量を需要に計上＝生産を立ち上げる（鶏卵回避）。買えた分だけ容量に変換（在庫消費＝非貨幣）。金は買い手pop→生産者の持ち主で保存。
// ★2026-09-26（回4-3・項目8・econ-12）：船は州ごとに「容量1あたりの総費用」が安い1財だけを欲しがる（旧＝帆船と汽船を同じ単位数ずつ・値段を見ない）。
//   帆船＝値段÷TransportCapPerUnit。汽船＝値段÷(TransportCapPerUnit×汽船の容量倍)＋寿命（1÷TransportDecay か月）の間に焚く燃料の代金
//   （ShipFuelRate×era×燃料の値段÷TransportDecay・燃料は石炭か重油の安い方＝Colonial.ChooseFuelGood と同じ二択）。
//   汽船の容量倍＝ShipTier2CapMult×その州の汽船の解禁度（Discovery.GoodGate＝製法の発見ゲート・発見の唯一の読み口）÷era（Step の注記）。
//   ★2026-09-27（回4-3 の再挑戦）：解禁度は「その州で汽船を外洋で使いこなせる度合い」＝（当時は技術水準 0.5→1.5 で 0→1・今は発見の門 Discovery.GoodGate が持つ）（英は1810年代の沿岸の外輪船→1838年のシリウス・グレート・ウェスタン号の大西洋横断→1840年のキュナード）。
//   ⇒ 燃料が高い州・時代は帆船に戻る（転換は費用で起きる）。
//   汽船は、その州で汽船が発見済み（解禁度＞0）で、かつ供給が実在するとき（在庫があるか、今月の生産か輸入が正）だけ候補に入る（ChooseFuelGood の供給の確かめと同じ作法）
//   ＝作れない時代に汽船の幻の需要は立たない（⚠在庫だけでは足りない＝全州が開幕に汽船200単位を持つ・Simulation.CatalogEconomy の一律の初期在庫）。
//   同値は帆船（先に並ぶ方）。鉄道（線路と機関車）は補完財なので両方を同じ単位数ずつ（今のまま・era は読まない）。
//   量＝州の不足の容量を、選んだ財の1単位の容量で割った単位数。
// 戻り値＝今月積んだ容量の（合計, うち汽船tier2分）。Step が汽船の割合（World.ShipSteamShare）を更新する。
// ★(1097) 段 R（旗 RailByRegion＝1・鉄道だけ）：州 r の投資家が、その州の不足へ買って州の線路 T_r に積む（送電網の州の在庫と同じ形）。
//   欲しい容量＝TransportBuildRate×max(0, need_r−T_r)＋TransportDecay×min(T_r, need_r)（置換は need の分まで＝need が下がれば余りは減耗で落ちる・片方向の錠を作らない）・
//   need_r＝target（鉄道の門を掛けた物）×州の取り分（RegionShare）。欲しい単位（財ごと）＝欲しい容量÷TransportCapPerUnit×地形_r÷財の数・積む＝買えた単位×TransportCapPerUnit÷地形_r
//   （地形_r＝TerrainRailCost＝山の州は同じ買いで短い・RailLayTerrain＝0 なら 1）。買い付けは今の Procure の 1 行（同じ買い手・同じ市場）。
````

## L202 T `double perGood = default;`
````
// 0.0（数字で書くと財の番号の番人 GoodIdGuardTests が財の id の代入と読む）
````

## L206 T `if (!(target > 0)) return (0, 0);`
````
// 否定形＝門が閉じている（未発見）・NaN は買わない
````

## L212 T `double gapUnits = (target - cap) * c.TransportBuildRate / c.TransportCapPerUnit;`
````
// 今月詰めたい総単位数（1単位＝TransportCapPerUnit の容量で数える）
````

## L217 T `perGood = rail ? gapUnits / regCount / goods.Length : gapUnits / regCount;`
````
// 1州1財あたりの希望単位（船は選んだ1財だけ）
````

## L226 T `double tPre = r.RailTrack;`
````
// 減耗の後・買う前
````

## L232 T `if (!(terrLay > 0)) terrLay = 1.0;`
````
// 否定形＝0・NaN の表は地形なしへ（0 で割らない）
````

## L236 T `if (!(perGood > 1e-9)) { rm?.Post(r, 0.0); continue; }`
````
// 否定形＝NaN も買わない
````

## L240 T `double steamGate = rail ? 0.0 : Discovery.GoodGate(r, c.ShipTier2GoodId);`
````
// 汽船の解禁度（0..1・NaN は0）
````

## L241 T `double steamMult = c.ShipTier2CapMult * steamGate / era;`
````
// 汽船1単位の容量倍（era≥0.05＝EraFactor の床で有限）
````

## L242 T `int pick = -1;`
````
// 船：この州で容量あたりの総費用が最も安い財
````

## L251 T `if (steam && !(steamGate > 0 && (mg.Stock > 1e-9 || mg.LastProduced + mg.LastImport > 0)))`
````
// 未発見か、汽船の供給が実在しない州では候補にしない
````

## L255 T `var (fuelG, fuelQty) = Colonial.ChooseFuelGood(r, c, 1.0);`
````
// 石炭1の熱量あたりの燃料（重油なら1/比）
````

## L266 T `double mult = (!rail && gi == c.ShipTier2GoodId) ? steamMult : 1.0;`
````
// 汽船=tier2＝1単位あたり容量が大（蒸気船の革命・時代とともに伸びる）
````

## L267 T `double want = perGood / mult;`
````
// 同じ容量に要る単位数（汽船は1/steamMult）
````

## L268-269 W 直後 `double buy = InternationalMarket.Procure(w, r, gi, want, investor);`
````
// 買い付けは燃料と同じ1本（InternationalMarket.Procure・段4e K）＝需要の計上（在庫が無くても＝生産を駆動＝鉄道/船の需要が上がる＝史実・ブートストラップ）・
//   買い手の貯蓄まで・販売（LastSold＝在庫減を販売として記録し§11.6財収支を保つ）・代金は④の持分（econ-12・段3-1 の C4）。
````

## L273 T `if (byReg) { r.RailTrack += add / terrLay; boughtUnits += buy; }`
````
// ★(1097) 段 R：州の線路へ（地形の分だけ短い）
````

## L276 T `if (!rail && gi == c.ShipTier2GoodId) addSteam += add;`
````
// 汽船の割合（容量加重）の分子
````


## (1485) c161tb
- RailBuyGate の引数 c を外した（旗 RailBuyGateWorld の焼き込み）。BuyToward の州の線路の枝は旗 RailPairedBuy を読まない（焼き込み）。財ごとの道の中の byReg の枝は届かない（次の波で消す候補）。
- 計算量の台帳の数え CostLedger.TransportBuyScans（件数だけ・単価 0）を BuyToward の州の輪に足した。LandMul を internal にした（計器 portch_s が読む）。

## (1489) c162tr
- BuyToward の財ごとの道（船と RailByRegion 0 の線路）から、届かない byReg の行を消した：Procured の呼び・国の中の買い（ProcureNational の呼びと NatPre・NatPost）・州の線路へ足す側・Post の呼び・局所 boughtUnits と stk0・pr0。届かない理由＝州の線路は上の BuyPaired で買って continue する。
- ProcureNational はエンジンの呼び手が無くなった＝試験の口として残した（呼び手は RailProcureNationalTests だけ・中身は NationalSource と ProcureNationalFrom の 1 行）。旗 RailProcureNational は BuyPaired が読む（焼き込みは別の題）。

## (1493) c163pn
- 旗 RailProcureNational（旧 1.0・(1407) c150rp・Coefficients.p04_trade.cs）を焼き込んで消した：BuyPaired の局所 nationalOn を外し、州の在庫で足りない分は必ず同じ国の他の州から買う（NationalSource と ProcureNationalFrom）。2026-11-27 に 1（腕 B の木）だった。
- 試験の口 ProcureNational（エンジンの呼び手 0）を消した。機構の説明の注は ProcureNationalFrom へ移し、ProcureNationalFrom を internal にした（試験が NationalSource と並べて直に呼ぶ・中身は同じ）。番人 RailProcureNationalTests（T1 の旗 0 の対照は試験が自分で数える前提へ）。

## (2100) c313ds 船と線路の買いの塵の桁の崖（線 塵の 3 回目）
- ShipWantPerRegion の〈1 単位の数が 1e-9 以下なら 0〉を〈0 以下なら 0〉へ、BuyToward の船の枝の〈買えた量が 1e-9 以下なら容量に足さない〉を〈0 以下なら足さない〉へ、BuyPaired の財ごとの買えた量と ProcureNationalFrom の買えた量の 1e-9 を〈0 以下〉へ。注 :126・:151 を合わせた。
- 残した同じ型の境界（:72・:81・:95・:170・:214-215・:235・:260・:263・:292・:319・:330）は設計の外（事前登録の式の端の表）。:270 は残る境界の下では塵の量が届かない（形を :322 と揃えただけ）。材料は (2086) c309ds の 97548b970・機構の盤 PriceOfBread.Tests/DustBoundaryTests.cs（D3・D4・D5）・事前登録 measurements/m2100_20261220_prereg_ds.txt。

## (2268) c352rb 鉄道の買いを国の全ての州で一度に行う B83・B181（枝 fx/railbuy・AI の推奨・確認待ち）
- 旧：BuyToward が州の並びの順に BuyPaired を呼び、州ごとに自州の在庫と、着値が一番安い 1 州（NationalSource）の在庫をその場で引いた＝前の州が後の州の在庫まで先に取り、最安の州の在庫がわずかなら他に在庫があっても買えなかった。敷いた線路もその場で足したので、後の州の運賃は前の州の敷きを読んだ。
- 新：BuyRail が国の全ての州を一度に扱う。①自州の在庫だけでそろう対を先に買う。②残りは回に分け、売り手の在庫が注文の和に足りなければ同じ比で縮める。尽きた売り手の次は、着値が次に安い州（NationalSources の並び）へ進む。線路は全ての州が買い終えてから足し、貯蓄は月の初めの額で読む。
- BuyToward は船だけになった。貯蓄で買える量を区分の中で解く式（折れ目の並び）は、回ごとに売り手が財に 1 つだけなので要らなくなり、BuyPaired と一緒に消した。
- 計器 trrail_s の買えた量（procureGotRail・procureGotLoco・paired・unpaired）は、在庫の差でなくエンジンが渡す量から数える（州が同時に買うので、在庫の差から州ごとの量は読めない）。国の在庫の減りとの一致は試験 RailBuyShareTests が見る。natCalls の 3 列は回ごとの買いの数になる。同じ呼びで足す natInvestorSavingsSumPhiLow（貯蓄の和）と natInvestorSavingsZeroCallsPhiLow（貯蓄 0 の数）も、州×財×月ごとでなく回ごとの和と数になる。natNoSellerStockGoodMonths は売り手を選んだ後だけ数えるので旧は 0・新もほぼ 0（同じ回の前の買い手が在庫を塵まで引いた時に立つ＝探りの盤の種 1 で 1 回）。procureGotUnitsPerYear は旧も新も自州の在庫から買えた分だけ（他州の分は natGot の 3 列・全部は procureGotRail＋procureGotLoco）。procureSavingsBind は、貯蓄のほかに、対の相手の財の不足とほかの州の買いで削れた月も数える。procureStockZeroGoodMonths は、旧は〈その州の番が来た時の自州の在庫〉（前の州に取られた後の 0 も数えた）・新は〈月の買いの頭の在庫〉＝基線と比べない列（natCalls の 3 列・procureSavingsBind・natInvestorSavings の 2 列と同じ）。
- ProcureNationalFrom の〈買う量が 1e-9 以下なら 0〉は〈0 以下なら 0〉へ（分け合いで小さくなった量で対の片方だけが残らないように）。

## (fx/shipbuy) 船を同じ国の一番安い造船の州から買う（枝 fx/shipbuy・設計 root1229_ships.md 版 2 の形オ・AI の推奨・確認待ち）
- 旧：BuyToward が、投資家の居る州ごとに、自分の州の在庫だけから、自分の州の値段と石炭で選んだ 1 つの財（ShipPick）を買った＝在庫のある造船の州には、その州の割り前だけが届いた。
- 新：BuyShips が国の全ての買い手を一度に扱う。売り手（ShipSellers）は国の中の船の在庫のある州を 1 容量あたりの費用の安い順に並べた 1 本で、全ての買い手で同じ＝線路の買いのような〈回〉は要らない。汽船の燃料の費用（ShipFuelCost）は、燃料を実際に買う州の平均で国に 1 つ。
- 港までの脚（SeaPortKm）は、直前の清算が使った港（Region.LastTransitPortName、無ければ自国の港）を読む。運賃と払い先は線路の買いと同じ ProcureNationalFrom（買い手の側の陸の倍率は 0）。
- 残りの需要の財と、開幕の在庫を置く財は同じ関数（ShipGoodWanted）。開幕の合計と均等の置き方は変えていない。
- 計数 TransportBuyScans は、船の側だけ〈州×財〉と〈訪ねた売り手×買い手〉を数える（旧＝買い手の州×2 財）。1 種 40 四半期で 73,830→470,917 件（最初の枝だけの木の値。main へ入った合わせた木は 427,104 件）＝事前登録の予言 15 万〜30 万を超えた（船の足りない国の買い手が、在庫のある州をほぼ全部訪ねるため〈推測〉）。単価は 0 のまま＝推定の計算量に入らない。

## (fx/supplyship) 船の目標から植民地の船の負担を外す（AI の推奨・確認待ち・2026-12-29）
- Target＝海の潜在量の和（旧＝×(1＋負担)）。清算と運賃の配りは国の船腹の全部を読む（旧＝÷(1＋負担)）＝使える船の目標は変わらない。ShipFuelPerRegion は船腹の全部の汽船の分（旧＝塞がった船腹の分を除く）。開幕の船（ShipFixedPoint）は Target を読むので、そのまま引き直される。訳と旧の式は Colonial.cs.md の末尾。

## (fx/seahaul) 海の荷に距離と港の待ちを持たせる（枝 fx/seahaul・設計 root1229_seahaul.md 版 2 の段 3・AI の推奨・確認待ち・2026-12-29）
- 旧：海の荷は重さだけで船を使った。船の目標＝州の海の潜在量の和、州の海の容量＝船腹×重さの取り分＋港の設備、汽船は 1 単位で容量 30×2.5、石炭は 0.0016×容量×汽船の割合。距離はどこにも入らなかった。
- 新：荷は重さ×（海の km÷速さ＋港の待ち×港の月）だけ船をふさぐ。国の仕事の量は SeaWork（海の運びの和・港で待つ重さの和・潜在量の和）の 3 つで持ち、帆船の時間・汽船の時間・汽船の倍・海にいる割合を全てそこから出す（州ごとの時間を足さない＝足す数が少なく、整数の盤なら州の並びに依らない）。
- 港の設備は容量へ足さず、待つ重さ（潜在量−設備）を減らす。帆船も汽船も同じ割合で減る＝設備は荷の扱いを速くする物で、船の種類を選ばない。
- 船腹 ShipCapacity は積める重さの和に替わった（帆船も汽船も 1 隻 55）。買いの欲しい量は船の力（帆船の時間）で数えるので、汽船は倍の分だけ少ない隻数で足りる。
- CarryWeight（AI の土地の損得だけ）は、今の船が運べる重さ＝船の力÷荷 1 あたりの時間。船腹で読むと、国の荷が遠いほど見込みが上がり、消したはずの距離の 2 度掛けが残る。隻数は旧の 1 隻 30 で数えたまま（帆船だけの国では旧と同じ式）。汽船の混ざった国では、旧は〈蒸気の割り引き〉と〈1 単位の容量 75〉で 2.5 を 2 度割っていた。今は 1 度。
- 海の残りの塵（反証への直し）：成約が残りを使い切った時、割って掛けた丸めで 1e-12 ほどが残ることがある。海が開いているか（SeaOpen）は重さで割り、運べる量（SeaRoom）は時間で割るので、1 単位の時間が重さより長い遠い荷では〈開いているのに運べる量は 0〉になり、売り手が陸へ替わらず、通らなかった荷にも立たずに外れた。量を決めた端の残りは 0 と書く（SeaLeft）。重さだけで割っていた前の式には無かった穴。

## (fx/shipshare) 国の船を、国の中の全ての港で一緒に使う（枝 fx/shipshare・設計 root1229_shipshare.md 版 2・AI の推奨・確認待ち・2026-12-29）
- 旧：州の海の容量＝国の船の力×(州の前の四半期の荷の時間÷凍っていない州の和)（OpenShareBasis・SeaShare）。残りをほかの州へ回さなかった。荷は四半期ごとに別の州へ移るので、船が余るのに詰まる州が出た（イギリスの実測の荷で、通らない荷 0.287、国で 1 つなら 0.039〔計算〕）。前の荷が 0 の州は、船が余っても海で運べなかった。律速率＝州の容量÷望んだ時間で、休みの行の荷を 4 倍で数えるため、1 つも切られていなくても 1 を割った。
- 新：清算の海の残りは国ごとに 1 つ（BilateralMarket.cs の seaLeft・組 TrEntry の欄 pool が番号。港が凍った州は、いつも 0 の余分の 1 つを指す）。国をまたぐ荷は両方の国から端ごと、国内の荷は両端の時間の和を 1 度で引く（2 度に分けると丸めの塵が残る）。売り手の国が尽きたら、その国の全ての売り手を陸へ替える（成約した売り手の品が同時に売り切れた時も）。
- 律速率＝(望んだ時間−通らなかった時間)÷望んだ時間。通らなかった荷は〈重さの和〉と〈運びの和〉の 2 本で持ち、望んだ荷へ足す物と同じ値を同じ順で足す。時間へ直すのは最後に 1 度。荷ごとに時間へ直して 1 本で足すと、全部切られた州の 66% で 0 にならず、33% で負になった（乱数の盤 2 万個）。2 本なら、全部切られた州は差がちょうど 0、一部だけ通った州も負にならない（足す物は 0 以上で、通らなかった側は望んだ側の一部を同じ順で足した物＝丸めた足し算は大小を保つ）ので、0 と 1 で切らない。
- 船が足りない四半期は、財の並び（値段÷重さの大きい順・同じ値は財の番号の順）の後ろから切られる〔例外 比率 台帳番号待ち〕。並びは変えていない。70〜92 番目の 23 財（麦・野菜・ジャガイモ・トウモロコシを含む）と 101〜110 番目の 10 財（鉄鉱石・石炭・木を含む）は同じ値＝番号の順。全ての荷を同じ比で通す形は、海で通らない主食が約 2 倍になる（0.030→0.061・1836〜72 年・9 国〔計算〕）ので採らなかった。船が足りないと運賃が上がり、払える荷が乗る形ができたら、並びの順は消える。
- 律速率の訳（反証への直し）：売り手の側の通らなかった荷は、買い手の国の船だけが尽きた時も売り手の州に立つ（船の目標が読む）。それをそのまま律速率へ入れると、船の余る国の港が詰まったと読まれ、港の投資・休みの行・画面が外れた（直す前の種 901・イギリスの港の行の 55%〔測〕）。律速率へは、売り手の国の残りが閉じていた分だけを、締めの同じ比で足す。
- 港の投資の門：州の律速率 0.9 未満（係数 PortCongestionTarget）を消し、〈国の船が足りない〉と〈この港に待つ荷が残る〉へ（PortHelps）。船は国の全ての港が一緒に使うので、切られていない港の待ちを減らしても、別の港の荷が通る。船の費用と建設費を比べる形は採れなかった：設備 1 が空ける船（0.01 隻）の費用は月 0.000325、設備 1 の費用は月 0.107＝約 330 倍で、どこも開かない〔計算〕。船が余る国は建てない。

## (fx/shipmarket) 商船の注文を州の市場に立てる（枝 fx/shipmarket・設計 root1230_shipmarket.md 版 2・AI の推奨・確認待ち・2026-12-30）
- 旧：BuyShips が州の月の後に、投資家の居る州の数で均等に割った欲しい量（ShipWantPerRegion）を、船の在庫のある州の安い順（ShipSellers）に買った。漁と軍艦が取った後の残りしか無く、植民地の商人が払えない割り前は消え、買い切れない残りは買い手の州の需要へ均等に載った（ShipGoodWanted）。品切れ（LastShortage）には載らず、四半期の 2・3 か月目の貿易は探さなかった。
- 新：PlanShips が月の初めに、国で 1 つの欲しい量（ShipWant）を財と州の注文に割る。EconomyStep.Run の引数 shipOrder が、軍艦の材と同じ段の注文の和に足す。届いた分は在庫に取り置き（売れた量に入れない）、州の月の後に BuyShips が国の商人の全員の貯蓄の比で払う。
- 財の割りに〈作れる量〉を使わない訳：安い汽船の造船所が材料の届かない時、注文だけが汽船へ流れて届かず、船腹÷目標が 0.98→0.77 に落ちた〔机の盤・計算〕。州の割りに〈在庫＋先月の作り〉を使わない訳：止まった造船所に二度と注文が届かない（0.76）。〈能力〉だけにしない訳：材料の届かない大きな造船所が注文を吸い取る（0.43）。
- 造船所の〈作れる量〉は、州の月の前に読む＝前の月の能力×前の月の材料の届き。倒産した造船所は能力の欄が最後に動いた月の値のまま残るので、注文が立ち、品切れで再開する。未発見の製法は数えない。
- 陸の運賃の率は注文を割った時の線路で読む（旧＝月の減りの後）。運賃の払いは PayLandFreight に分け、線路の買いと同じ 1 本を使う。
- 開幕の在庫（Simulation.SolveOpeningTransport）も PlanShips の注文の覆いで置く。注文の立たない州と、目標が 0 の国の船の在庫は触らない（旧＝目標 0 の国でも投資家の居る州の在庫を 0 に置いた）。

## (fx/portprice) 港を建てる門（枝 fx/portprice・設計 root1230_portgate.md 版 3・AI の推奨・確認待ち・2026-12-30）
- 旧：国の船が尽きた四半期（ShipsShort）に、待つ荷の残る全ての港（PortWaits）が開き、投資家の貯蓄の 4% と国庫の予算の全部を払った（PortHelps）。得も費用も読まず、要る量で止まらない＝要る設備の 1.4〜1.7 倍まで建てた〔測〕。建設費 40 は物の値段の約 40〜400 倍の手置き。
- 新：設備 1 の月の得 PortGain（空く船の月×船を持つ費用）と、持つ費用 PortKeepCost（建設費×(減り＋利回り)）を比べ、PortWant が〈減った分＋足りない分×min(1, 3 か月の得の超え÷建設費)〉を返す。船の買い（沈んだ分＋足りない分×速さ）と同じ形。
- 比べて落とした形〔机の盤〕：〈超えたら足りない分×0.386〉は荷の山に張り付いて 1.2〜1.6 倍に建て過ぎる。〈潜在量×得÷(得＋費用)〉は得が費用に届かない所でも損をして建て続ける。減った分の埋めを落とす形は、減りを 2 度効かせて途中で止まる。
- 〈超えた分と同じ率で詰める〉は形の置きで、史料からではない。得が費用の 1.2 倍のあたりでは、荷の半分に届くまで約 60 年かかる。
- 船の値段は ShipPrice（在庫＋先月の作り の重みの平均）＝商船の注文の財の選びと同じ値。設計の字は〈国の売り手の一番安い値段〉だったが、底の 0.01 へ跳ぶのと、同じ船を 2 通りに数えるのを避けた。

## (fx/portprice) 商船の乗組と、開幕の港（枝 fx/portprice・設計 root1230_portgate.md 版 3 の §5-2・§5-3・§5-10・AI の推奨・確認待ち・2026-12-30）
- 旧：船の費用は代金と石炭だけ。1 隻は重さ 55 を積み、乗組は居なかった。
- 新：ShipOrders の Crew が州ごとの乗組の労働を持ち、州の月（EconomyStep.Run の引数 shipOrder の末尾）で軍艦の材と同じ段の注文に立つ。輪の財へ先に売る比 r1 の分母にも入れる。届いた労働はその月に働いた物＝売れた量に残し（在庫へ取り置かない＝失業の数えに〈売れ残り〉と出ない）、賃金だけを州の月の後の PayCrew が払う。
- 船の力 ShipPower に CrewFill を掛ける。前の月の労働の配り率を読む＝新しい状態は無い。払い手の貯蓄は清算の時の額で、次の 1 か月の乗組を雇えるかを見る。
- 目標（Target）と AI の見込み（CarryWeight）は CrewFill を読まない：読むと、人の足りない国が船を買い増す。
- 乗組の代金を先に取り置き、残りの貯蓄で船を注文する：今ある船を動かす費用が、新しい船の代金より先。
- 開幕の港 OpenPorts：門を長く続けた時に行き着く所（得が費用を超えれば潜在量・でなければ 0）。その待ちで船腹を解く（Simulation.SolveOpeningTransport の頭）。造船所は新しい式を置かない：助走の間の注文に頭数が付き、助走の終わりに席になる。
