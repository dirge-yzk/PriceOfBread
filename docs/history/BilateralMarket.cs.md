# PriceOfBread.SimCore/BilateralMarket.cs の注（1cd66aae5 の時点・注を履歴へ移した記録）

見出しの数字は 1cd66aae5 の行番号。W＝行ぜんたいの注・T＝コードの後ろの注。

## L5-13 W 直後 `public sealed partial class InternationalMarket`
````
/// <summary>二国間交易（作者裁定2026-08-11／設計＝docs/202608/二国間交易への置換_設計_完了.md【完了】.md）。
///
/// 旧＝各州が「世界の交易重心」までの距離でマージンを負い、1つの池（世界価格）に対して売買していた
/// ＝取引の相手が存在せず、輸入元を答えられなかった。
/// 新＝**州と州**が実経路（陸→最寄り港→海盆→港→陸）で結ばれ、買い手は「自分のところまで最も安く着く売り手」を選ぶ。
///
/// 保存則は旧と同型＝買い手が払い、売り手が受け取り、運賃だけが海運プールへ回る（leakhunt が検証）。
/// 変えたのは**相手と価格の決まり方**だけで、金の流れ方の骨格は変えていない。
/// </summary>
````

## L16-18 W 直後 `internal static long TimeListsTicks, TimeClearTicks;   // 財ごとの (a)平均+売買リスト構築 (b)買い手清算ループ の`
````
// ★発見・段7（2026-08-31）：四半期のペア貿易額 [売り手国][買い手国]（純記帳＝力学の読者は MultiNationSim.StepDiffusion のみ・四半期消費でゼロ化）。
//   ⚠SaveGame は2次元配列を往復できない（Arr は1次元前提）＝**ジャグ配列**で持つ。DiffusionWeight=0 では一度も確保されない＝恒等。
// ★清算内部の計器（2026-09-01・POB_TIME=1 のみ・純カウンタ＝挙動非接触。timeprobe が末尾で読む）
````

## L19 T `internal static long TimeListsTicks, TimeClearTicks;`
````
// 財ごとの (a)平均+売買リスト構築 (b)買い手清算ループ の累計（Stopwatch の刻み。⚠2026-09-26 是正＝旧は財ごとに ElapsedMilliseconds を足して端数を捨てていた＝1財1ms未満の清算がほぼ0に丸められ、高速化の後は「清算ループ」が実時間の数分の1しか数えなかった）
````

## L21-21 W 直後 `internal static long CntIdleSkips, CntScopeRows, CntScopeFallbacks, CntScopeWalk;   // ★(4`
````
// ★無効な売り手を訪ねない（2026-09-26・高速化・厳密恒等）の計器：1a＝行ごと飛ばした買い手行（条件別）／1b＝自州価格 lp で打ち切った回数／1c＝国境の楔の下界で飛ばした売り手
````

## L22 T `internal static long CntIdleSkips, CntScopeRows, CntScopeFallbacks, CntScopeWalk;`
````
// ★(403) 係数 ClearingIdleSearchQuarters／ClearingPartnerScope の計器（POB_TIME のみ・純カウンタ）：番でなくて飛ばした行・覚えで絞った行・覚えが尽きて全ての売り手を探し直した回数
````

## L24-25 W 直後 `[System.NonSerialized] private long[]? _cost;`
````
// ★計算量の台帳（2026-09-30・<see cref="CostLedger"/>）＝清算が見た件数（買い手行・着値の充填）。⚠作業領域＝セーブに載らない（[NonSerialized]）・シミュの値はこれを1つも読まない。
//   インスタンスのフィールド＝バッチで並列に回る別の試合と混ざらない（上の static の計器は POB_TIME の単独実行専用）。
````

## L29-30 W 直後 `internal static bool DealConstAlwaysStale;`
````
/// <summary>★(335) 番人用（テストだけが書く）：真なら成約の反復ごとに〈反復不変の値〉（単価・最良の売り手・運賃・関税・港湾料・払い手の1単位の支払い・価格静止の冪ほか）を求め直す
/// ＝使い回す前の形。既定 false。<c>TradeClearingTests</c> が使い回し（既定）と求め直しの清算を同じ盤面で比べる（全ての量がビット単位で同じ）。</summary>
````

## L33-34 W 直後 `internal static double InlandRailAfterDecay(double railToPort, double nearestPortKm)`
````
/// <summary>★(804) 内陸州の鉄道の容量の減衰＝鉄道の容量 ÷（1＋最寄りの港までの距離 km ÷ <see cref="Diplomacy.DistanceNormKm"/>）。旧の係数 InlandPortDistanceDecay（既定 1.0）の×1.0 を除いた形＝結果は同じ double。
/// 純関数に括り出したのは試験の入口のため（呼び手の門 `!r.IsPort && NearestPortDistanceKm > 1e-9` は呼び手に残る）。</summary>
````

## L38-38 W 直後 `private static double IsolationExportFactor(double tariff, Coefficients c)`
````
/// <summary>鎖国の対称化（高関税レジーム＝輸出側も閉じる）の売りの比の掛け率＝max(0, 1−IsolationExportWeight×関税率²)。売り手の国の関税率（負は0）。買い手側の走査と売り手側の走査が同じ1本を読む。</summary>
````

## L41 T `private const int RolloverGuardMax = 400;`
````
// ロールオーバー反復の停止保証（X は成約ごとに厳密に減る＝通常は数回で終わる。届いたら諦めるだけ＝破綻しない）
````

## L43 T `public double[][]? LastPairFlow;`
````
// ★段7：直近に消費した四半期のペア行列（純テレメトリ＝pairprobe/診断が読む。StepDiffusion がスワップ退避）
````

## L44-46 W 直後 `public double[]? DiscoveryGoodFlowQ;`
````
/// <summary>★発見の伝わり（段2A・2026-10-01・設計 §1A-7＝距離でなく取引量・Q15 (a)＝財の次元の記帳）：国境を越えた成約1件ごとに
/// ①世界のその財の取引額（金建て・四半期）と ②その財を運び手に持つ行のうち、売り手の国が解禁済みで買い手の国がまだの行へ買い手の記帳（<see cref="World.DiscoveryImportQ"/>）。
/// 四半期末の共有層（MultiNationSim の発見の段）が接触＝②÷その行の運び手の財の①の和 に直して0へ戻す。</summary>
````

## L48 T `[System.NonSerialized] private int[][]? _discCarriers, _discRowsByCarrier;`
````
// 作業領域（財とレシピの定義から導く・セーブに載らない＝ロード後に同じ表を作り直す）
````

## L55-55 W 直後 `_discCarriers = Discovery.CarriersByRow(ws, c.DiscoveryCarrierDownstream > 0);   // ★(360)`
````
// ⚠表は最初の呼び手の係数で一度だけ作る（国ごとの Coef が別インスタンスで DiscoveryCarrierDownstream の値が違うと呼ぶ順で変わる）＝POB_COEF の全体指定では全ての国が同じ値で起きない（measurements/bk_20261017_prereg.txt [1]）
````

## L56 T `_discCarriers = Discovery.CarriersByRow(ws, c.DiscoveryCarrierDownstream > 0);`
````
// ★(360) 既定1（(388) 採用）＝運び手の財を投入に持つ資本財を足した表・0は旧と同じ表
````

## L74 T `if (Instruments.On) Instruments.DiscoveryContact(wb, nations[seller].World, r, g, value);`
````
// (328) 接触の内訳（読むだけ）
````

## L82 T `for (int i2 = 0; i2 < n; i2++) PairFlowQ[i2] = new double[n];`
````
// 建国で国数が変わったら作り直し（四半期テレメトリ＝失って良い）
````

## L87-87 W 直後 `[System.NonSerialized] private int _scopeStamp;   // ★(403) 係数 ClearingPartnerScope：財の清算ごと`
````
/// <summary>売り手候補1件（財ごとに作り直す小さな配列＝毎月の割り当てを避けるため上限で確保して使い回す）。</summary>
````

## L88 T `[System.NonSerialized] private int _scopeStamp;`
````
// ★(403) 係数 ClearingPartnerScope：財の清算ごとの通し番号（Region.ClearSellerStamp と照らす・結果に効かない）
````

## L89-90 W 直後 `internal static double PairKmCore(TrEntry[] tr, int[] seaNodeOf, double[] seaHalf, bool[] `
````
/// <summary>(1071) 対ごとの実距離（換算 km）の純関数の口＝清算の局所関数 PairKm の式を逐語で移した物（清算の外から呼べる・状態を持たない・陸の印は out で返す）。
/// 引数の配列は州の表 tr と同じ添字（tr[i] の seaOk・lat・lon・landKm・nation）。向きは a＝売り手・b＝買い手（鏡像は同じ値と限らない＝ビット単位で非対称）。</summary>
````

## L96 T `double sea = SeaGraph.SeaDistanceKmFromNodes(seaNodeOf[a], seaNodeOf[b], seaHalf[a] + seaH`
````
// ★(335) Geo.SeaDistanceKm と同じ値（最寄りの海ノードと接ぎ木の片側は州ごとに求めた物）
````

## L97 T `viaSea = sea + tr[a].landKm * terrCost[a] * landRatio[a] + tr[b].landKm * terrCost[b] * la`
````
// ★(3)＋鉄道低下：陸脚＝地形×実効比
````

## L99 T `land = false;`
````
// ★既定＝海（下の陸直行が勝ったときだけ true）
````

## L100 T `if (!(landRouteEnabled > 0)) return viaSea;`
````
// 否定形＝NaNも従来側。⚠休眠時は seaOk==linked なので両者とも真＝従来と厳密同値
````

## L101-102 W 直後 `int na = landNode[a], nb = landNode[b];`
````
// ★(1.5) 陸直行：州自身の座標どうしを陸グラフの最短路で結ぶ。別陸塊なら +∞ ＝ 自動的に海が選ばれる。
//   ⚠全点対の行列を引くだけ（PathGraph.LandMatrix）＝州の二乗のループでも Dijkstra を回さない。
````

## L107-107 W 直後 `double viaLand = (raw + landGraft[a] + landGraft[b]) * 0.5 * (terrCost[a] * landRatio[a] +`
````
// ★(3)＋鉄道低下：陸直行にも両端の地形係数と実効比（経路の中間はタグを見ない＝粗いコア・思想⑧）
````

## L109 T `land = viaLand < viaSea;`
````
// ★純テレメトリ（戻り値・算術は不変）
````

## L113-113 W 直後 `internal const byte KmStDone = 1, KmStSea = 2, KmStLand = 4;`
````
/// <summary>(1097) 距離の表の成分の状態の印（KmScratch.St）：0＝まだ引いていない・Done＝引いた・Sea＝両端とも海に出られる（海の km を持つ）・Land＝陸直行の道がある（陸の半分の km を持つ）。</summary>
````

## L116-117 W 直後 `internal static byte PairKmParts(TrEntry[] tr, int[] seaNodeOf, double[] seaHalf, bool[] s`
````
/// <summary>(1097) 対ごとの距離の成分＝<see cref="PairKmCore"/> の式のうち、費用（州の landKm・terrCost・landRatio）に依らない部分（海の km と陸直行の ((raw＋接ぎ木a)＋接ぎ木b)×0.5）。
/// 費用の入力が動いても成分は変わらない＝清算の距離の表は、費用だけが動いた州の対を <see cref="ComposeKm"/> で組み直す（素の計算をしない）。戻り値＝状態の印。</summary>
````

## L123 T `sea = SeaGraph.SeaDistanceKmFromNodes(seaNodeOf[a], seaNodeOf[b], seaHalf[a] + seaHalf[b],`
````
// PairKmCore と同じ式
````

## L126 T `if (!(landRouteEnabled > 0)) return st;`
````
// 否定形＝NaN も陸なし（PairKmCore と同じ）
````

## L131 T `landHalf = (raw + landGraft[a] + landGraft[b]) * 0.5;`
````
// PairKmCore の ((raw＋ga)＋gb)×0.5（結合の順は同じ）
````

## L135-136 W 直後 `internal static double ComposeKm(byte st, double sea, double landHalf, double ea, double e`
````
/// <summary>(1097) 成分と州の費用（E＝landKm×terrCost×landRatio・K＝terrCost×landRatio）から換算 km を組む＝<see cref="PairKmCore"/> と同じ値・同じ結合の順
/// （viaSea＝(海＋E_a)＋E_b・viaLand＝陸の半分×(K_a＋K_b)・陸の印＝viaLand＜viaSea・値＝Math.Min）。番人＝KmComponentTests（全ての組でビット一致）。</summary>
````

## L147-147 W 直後 `[System.NonSerialized] internal int ClearingSerial;`
````
/// <summary>(1097) 清算の通し番号（計器が清算ごとの値をまとめて引くため・結果に効かない・セーブに載らない）。</summary>
````

## L150-153 W 直後 `private static double PayRailFreight(IReadOnlyList<Simulation> nations, TrEntry[] tr, int `
````
/// <summary>★(1097) 段 R の運賃の線路の分の払い（作者「しばらくの間、全て推奨で」で推奨を採った＝§0-2 ★(1096) ④）：州 r の受け皿（金建て）を、
/// 外国 f の取り分 x_f（Region.ForeignShares・和が 1 を超えれば和で割る）の分は f の全ての州の投資家 POP へ（頭数）、残りは州 r の投資家 POP（線路を買った者）へ。
/// 受け手の居ない外国（国が無い・投資家が居ない）の分は州 r の投資家へ戻す。州 r に投資家 POP が無ければ州の全ての POP へ。
/// 払いは船の持ち主の運賃と同じ型（世界の外→受け手・÷受け手の国の為替・OtherIn・income: true・為替の換算の台帳 fxIntended に足す）。0 の払いは飛ばす。</summary>
````

## L157 T `double back = 0;`
````
// 受け手が 1 人も居なかった分（金建て）＝呼び手が船の持ち主の運賃の池へ戻す
````

## L190 T `if (!(sz > 1e-9)) continue;`
````
// 受け手の居ない外国の分は州 r の投資家へ
````

## L202 T `if (rec is null) { back += dom; continue; }`
````
// 州に人が居ない＝船の持ち主へ戻す（片側の記帳を作らない）
````

## L211 T `private bool LastPairWasLand;`
````
//★陸路可視化：直近 PairKm の勝者が陸直行か（Step 内でのみ読み書き・純テレメトリ）
````

## L215 T `public readonly int Node = node;`
````
// tr 内の添字
````

## L216 T `public readonly double Price = price;`
````
// 金建ての局所価格（＝この売り手のFOB）
````

## L217 T `public readonly double Stock = stock;`
````
// 出せる量＝在庫−地元1ヶ月分（これ以上は売れない）
````

## L220-220 W 直後 `private static void RecordPartner(string[]? slot, int g, string name, double value, double`
````
/// <summary>材ごとの「最大額の相手」を更新する（同額は先着＝走査順が決定論なので再現する）。</summary>
````

## L227-228 W 直後 `private sealed class KmScratch`
````
/// <summary>距離の表の持ち越し（2026-09-29 高速化の段 S2）の作業領域＝スレッドごと（selfplay-batch は試合ごとにスレッド）。
/// 表の値は署名（Sig）の純関数＝どの試合が残した表でも署名が同じなら同じ値。静的＝セーブに載らない（状態ではない）。</summary>
````

## L234 T `public double[] Sea = [], LandHalf = [];`
````
// (1097) 対ごとの距離の成分（PairKmParts）＝Km と同じ添字。St の印が 0 の対は読まない
````

## L235 T `public byte[] St = [];`
````
// (1097) 成分の状態の印（0＝まだ・KmStDone|KmStSea|KmStLand）。幾何の署名が違う州の行と列だけ 0 へ戻す
````

## L236 T `public double[] E = [], K = [];`
````
// (1097) 州ごとの費用（E＝landKm×terrCost×landRatio・K＝terrCost×landRatio）＝清算ごとに作る
````

## L240 T `public double[] LbKm = [];`
````
// (1029) 着値の下界の表＝買い手の州×売り手の国の最短距離（清算ごとに作り直す遅延の表・セーブに載らない）
````

## L241 T `public int[] NatOff = [], NatSt = [], NatCur = [];`
````
// (1029) 国ごとの州の並び（NatSt[NatOff[n]..NatOff[n+1]]）
````

## L243-243 W 直後 `[System.ThreadStatic] internal static bool LbOffForTest;`
````
/// <summary>(1029) 試験の口：着値の下界を使わない（比べる旧の道）。既定 false＝本番は常に下界を使う。</summary>
````

## L245-245 W 直後 `internal delegate void LbAuditFn(double delLB, double del2, double lp, int buyer, int sell`
````
/// <summary>(1029) 試験の口：下界の監査（下界の着値・真の着値・自州価格・買い手の州・売り手の州）。設定中は飛ばさず全て充填する＝充填した対ごとに下界と真の着値を並べて呼ぶ。</summary>
````

## L248-248 W 直後 `internal static bool LbSkip(double delLB, double lp) => delLB >= lp;`
````
/// <summary>(1029) 下界の着値が自州価格以上なら飛ばす（肯定形の >= ＝NaN は飛ばさず旧の経路へ）。試験が境界（ちょうど等しい・1 ulp 下）をここで直に確かめる。</summary>
````

## L252-255 W 直後 `private sealed class ClearScratch`
````
/// <summary>★(347) 清算1回ぶんの作業用の配列と一覧の置き場＝スレッドごと（selfplay-batch は試合ごとにスレッド）。旧＝清算のたびに約40本の配列
/// （州・国・財の数の長さ）と一覧を作り直していた（ゴミ集めの負担）。新＝伸ばすだけで持ち越す。静的＝セーブに載らない（状態ではない・清算の頭で必ず初期化して使う）。
/// ⚠配列は要る長さより長いことがある＝要る長さの外を読まない・Array.Sort／.Length に渡さない（各配列の使い方は <see cref="StepBilateral"/>）。
/// ⚠参照を持つ配列は清算の終わりに <see cref="Release"/> で空ける（終わった試合の州・POP・世界を握り続けない）。</summary>
````

## L274 T `public double[] RailFrac = [], RailRecv = [], RailTgtN = [], RailEvenN = [], RailPotN = []`
````
// (1097) 段 R：州の線路の分の割合 ρ・州の線路の運賃の受け皿（金建て）・国ごとの目標と取り分の基底
````

## L275 T `public bool[] RailByRegN = [];`
````
// (1097) 段 R：その国の旗 RailByRegion（国ごとの Coef）
````

## L276 T `public Region[] DealtTmp = [];`
````
// ★(403) 係数 ClearingPartnerScope：1 行の覚えの下書き
````

## L277 T `public int[] Member = [];`
````
// ★(403) 係数 ClearingPartnerScope：行の相手の目印（売り手の位置→行の通し番号）。月の清算が無い設定では触らない
````

## L278 T `public uint[] IdleKey = [];`
````
// ★(403) 係数 ClearingIdleSearchQuarters：州ごとの決定論の鍵（名前の FNV-1a）。N が 1 以下では触らない
````

## L282-282 W 直後 `public static T[] Fit<T>(ref T[] a, int n) { if (a.Length < n) a = new T[n]; return a; }`
````
/// <summary>要る長さ n 以上の配列を返す（足りなければ作り直す・中身は消さない＝全要素を書いてから読む配列だけ）。</summary>
````

## L284-284 W 直後 `public static T[] FitZero<T>(ref T[] a, int n) { if (a.Length < n) a = new T[n]; else Arra`
````
/// <summary>要る長さ n 以上の配列を返し、先頭の n 個を既定値（0・null・false）にする（+= で積む配列・条件つきでしか書かない配列）。</summary>
````

## L286-286 W 直後 `public static double[][] FitRows(ref double[][] a, int n, int gc)`
````
/// <summary>内側の配列（長さ gc）の置き場。行ごとに長さを確かめ、先頭から gc 個を0にして返す。</summary>
````

## L293-293 W 直後 `public void Release(int tc, int nn, int gc)`
````
/// <summary>清算の終わり：参照を持つ配列を空ける（要る長さ tc／nn／gc の先頭だけ書いた）。</summary>
````

## L300 T `Array.Clear(DealtTmp);`
````
// ★(403) 係数 ClearingPartnerScope の下書き（Region の参照を握り続けない）
````

## L308 T `if (nn == 0) return;`
````
// 参加国なし＝清算なし（下の nations[0] を守る）
````

## L309 T `var sc = _clearScratch ??= new ClearScratch();`
````
// ★(347) 作業用の配列の置き場（スレッドごと）。使う配列は下で Fit／FitZero が長さを合わせる（FitZero は先頭 n 個を0にする）
````

## L310-316 W 直後 `var portStart = sc.PortStart; portStart.Clear();`
````
// ==== S4 裁定清算（2026-08-30 点火・docs/202608 §1-2〜1-4/§2）====
//   数量を水準式で解く：買い X=min(価格静止 X_price, 物理 X_need)・売り Y=min(価格静止 Y_price, 在庫−地元1ヶ月分)。
//   容量は同期制約（S4-1＝両端から減算・θ乗算撤去）。
//   ★2026-09-26（棚卸し econ-15・回0-3）：旧経路（定数速度×自州規模・1買い手1成約＝TradeArbitrageClearing=0）と、容量の遅延乗数の腕
//   （TradeCapacityHard=0）を旗ごと削除した＝既定では1命令も走っていなかった（差し戻しは git の1手）。
// ★月次清算（2026-08-22）：LastPortThroughput は四半期末の読み手（港湾投資・保険・通行料・ArmyShape・UI）が四半期量として読む＝
//   月次清算では四半期の第1清算だけリセットして以後は累計する。当清算ぶんは start との差分（トランジット通行料は差分に掛ける＝3重課金回避）。
````

## L318 T `var goodById = ClearScratch.FitZero(ref sc.GoodById, gc);`
````
// id の無い所は null のまま読まれる
````

## L321 T `var exRate = ClearScratch.Fit(ref sc.ExRate, nn); var tar = ClearScratch.Fit(ref sc.Tar, n`
````
// 下の国のループが全要素を書く
````

## L339-340 W 直後 `var tr = sc.Tr; int tc = 0;   // ★(347) 州の表（旧＝一覧に足してから配列へ写していた＝清算のたびに一覧と配列を2つ作った）。足りなければ伸ば`
````
// ---- 交易主体＝全active州。州ごとに「海に出る点（自港 or 最寄り港）・そこまでの陸路・アクセス・容量」を1回だけ作る ----
// ★重心は作らない（廃止）。距離は下の対ごとに引く。
````

## L341 T `var tr = sc.Tr; int tc = 0;`
````
// ★(347) 州の表（旧＝一覧に足してから配列へ写していた＝清算のたびに一覧と配列を2つ作った）。足りなければ伸ばす
````

## L342-344 W 直後 `var transitPortOwner = sc.TransitPortOwner; transitPortOwner.Clear();`
````
// Stage C（裁定A3）：内陸国トランジット＝自国に港が無い州は外国の港を借りる。旧経路と同じ候補（構築時の上位2港）を読み、
//   現所有国と交戦中なら次候補へ。借りた州は下で通行料（取扱高×TransitTollShare）を港所有国へ払う。
//   （旧の旗 TransitEnabled は 2026-10-18 に焼き込み。）
````

## L350 T `var natHostility = ClearScratch.Fit(ref sc.NatHostility, nn);`
````
// 下の国のループが全要素を書く
````

## L353 T `var railByRegN = ClearScratch.Fit(ref sc.RailByRegN, nn); var railTgtN = ClearScratch.Fit(`
````
// (1097) 下の国のループが全要素を書く
````

## L355 T `ClearingSerial++;`
````
// (1097) 計器が清算ごとの値をまとめて引くための通し番号（結果に効かない・セーブに載らない）
````

## L365-366 W 直後 `var shareBasis = Transport.ShareBasis(W, c);`
````
// ★(4) 潜在量比例の配分（旧の旗 TransportShareByPotential は 2026-10-18 に焼き込み）。前期の LastTradePotential を読む。
//   規則は1本（Transport.ShareBasis／RegionShare＝州の移し替えで容量が州と一緒に移るときも同じ割合・2026-09-30 (118)）。分母が痩せたら（開幕・実績なし）均等へ倒す＝立ち上がりの跳躍なし
````

## L368-370 W 直後 `bool byReg = railByRegN[i] = W.Coef.RailByRegion > 0;`
````
// ★B-06（2026-09-03 点火・旗 TransportBaselineIsLand は 2026-09-26 に焼き込み）：鉄道以前の基礎容量は**陸**（道路・河川）。
//   ★(166) 鉄道以前の陸の容量＝人口×基礎の目標（Transport.PreRailCapacity・旧＝国ごとの定数 TransportBaseline 50＝大国の内陸が通した割合 0.26〜10% に絞られた〔(165) の木の5種・1784〕→ 0.36〜1.0〔(166) の10種〕）。
// ★(1097) 段 R（旗 RailByRegion＝1）：州の容量＝州の線路＋鉄道以前の陸の容量×取り分（旗 0＝(国の鉄道の容量＋鉄道以前)×取り分）。φ の分母 need＝目標（門なし）×取り分。
````

## L381 T `if (firstClearingOfQuarter) { r.LastPortThroughput = 0; r.LastLandPartnerName = ""; r.Last`
````
// 四半期の第1清算でリセット（従来＝毎回＝既定 true で厳密同値）
````

## L382 T `portStart[r] = r.LastPortThroughput;`
````
// 当清算の差分の起点
````

## L383-384 W 直後 `var cc = Climate.CityCoord(r.Name);`
````
// 海に出る点＝港州なら自州、内陸州なら最寄り港（そこまでの陸路が landKm）。
// 港へ繋がらない内陸州は海上交易に参加しない（旧実装の「鉄道0＝非接続」と同じ扱い）。
````

## L400 T `if (oi != i && dip is { } dT && W.SelfPower is { } spT && nations[oi].World.SelfPower is {`
````
// 交戦＝この港は通れない
````

## L405 T `if (oi != i) transitUses.Add((i, oi, r));`
````
// 自国港化していれば通行料なし
````

## L409 T `if (lat == 0 && lon == 0) linked = false;`
````
// 座標のない地点は経路を引けない
````

## L410-415 W 直後 `if (linked && Climate.PortFrozen(lat, lon, W.Quarter - 1)) { linked = false; r.LastPortFro`
````
// ★冬季閉鎖（作者裁定2026-08-11）：凍る港はその四半期だけ海に出る口にならない。
//   ロシアのバルト海が冬に閉じる一方、黒海とペルシャ湾は通年＝**南下する動機が物理から出る**（グレートゲーム）。
//   凍結は港の場所の性質なので、自国港でも借りた港でも同じように効く。
// ★実バグ修正（2026-08-21・貿易の第2の栓ワークフローが検出）：W.Quarter の値域は {1,2,3,4}（Simulation.QuarterEnd で 4→1 へ巻き戻し）だが、
//   Climate.PortFrozen は 0基準（Q1=0 が真冬・Q4=3）を期待する。旧＝ずれのせいで**凍結2四半期の港は真夏の Q3 にだけ凍り、
//   凍結1四半期の港（リガ等）は一度も凍らなかった**。−1 で 0基準へ合わせる。
````

## L423 T `r.LastTransportCap = cap;`
````
// ★純テレメトリ（式の二重定義をしない）
````

## L424-426 W 直後 `bool seaOk = linked;`
````
// ★(1.5)：陸直行のために**州自身の座標**も持つ（上の lat/lon は最寄り港へ置き換えられている）。
//   ★港に繋がらない内陸州も陸路なら交易できる＝旧は linked=false で**交易から完全に除外**されていた
//     （中央アジア・アフリカ内陸・独墺の内陸州）。seaOk＝海に出られるか（港経由の可否）を別に持つ。
````

## L429-429 W 直後 `if (tc == tr.Length) { Array.Resize(ref sc.Tr, tr.Length * 2); tr = sc.Tr; }`
````
// ★S4-1：容量は同期制約（capLeft）で効く＝前月の律速率 LastTradeThrottle はアクセスに掛けない（同じ容量が2回効く二重拘束の回避）
````

## L434-437 W 直後 `var seaNodeOf = ClearScratch.Fit(ref sc.SeaNodeOf, tc); var seaHalf = ClearScratch.Fit(ref`
````
// ★2026-09-29（高速化の段 S2・厳密恒等）：州の表は配列で読む（List の添字は11項目の組を丸ごと写してから項目を読む＝清算の内側のループで1回約80バイト）。
//   組の項目への書き込みは無い（List では書けない）＝読む値は同じ。
// ★(335) 州ごとの最寄りの海ノードと接ぎ木の片側（州の海に出る点→そのノードの大圏距離）。距離の表と危険料の表の埋め直し（PairKm・PairRisk）が組ごとに
//   最寄りの検索と大圏距離を繰り返していた＝州ごとに1回だけ。値は SeaGraph.SeaDistanceKm が組ごとに求める値と同じ式・同じ入力（海に出る点の座標）。
````

## L438 T `var seaNodeOf = ClearScratch.Fit(ref sc.SeaNodeOf, tc); var seaHalf = ClearScratch.Fit(ref`
````
// 下のループが全要素を書く
````

## L445-449 W 直後 `var terrCost = ClearScratch.Fit(ref sc.TerrCost, tc);   // 下のループが全要素を書く`
````
// ★(3) 地形の陸路コスト係数（設計doc 20260826_地形と輸送コスト.DONE.md）＝州ごとに1回だけ算出。
//   実効係数＝馬と鉄道の**railGate ブレンド**。★2026-10-01 (150)：railGate＝鉄道輸送の門＝発見の表の「機関車」の行（2値・Transport の容量と同じ1本）
//   ＝旧＝技術水準の時計の傾斜 RailGate(TechLevel)（発見と関係なく開いた）。
//   水路タグは >0 のとき陸脚コストをその値へ**置換**（川が道の代わり＝内陸なのに港に近い扱い）。
//   表が全1.0・水運0なら terrCost は恒等的に1.0（旗 TerrainCostEnabled は 2026-09-26 に焼き込み＝表は常に効く）。
````

## L450 T `var terrCost = ClearScratch.Fit(ref sc.TerrCost, tc);`
````
// 下のループが全要素を書く
````

## L451 T `var landRatio = ClearScratch.Fit(ref sc.LandRatio, tc);`
````
// ★州ごとの実効 陸/海コスト比（鉄道時代の低下・RailCostFraction=1.0で12のまま＝恒等）
````

## L452 T `var railFrac = ClearScratch.Fit(ref sc.RailFrac, tc);`
````
// (1097) 下のループが全要素を書く（旗 0 の州は 0）
````

## L458 T `{`
````
// ★(1097) 段 R：陸の倍率＝12×[(1−φ)×基礎_馬＋φ×基礎_鉄道]（landRatio は 12 のまま・配列は 2 本のまま＝φ＝0 で旗 0 の発見の前と同じビット）。
````

## L459-459 W 直後 `var rr = tr[t0].r; int tiR = (int)rr.Terrain;`
````
//   基礎_馬＝TerrainHorseCost・基礎_鉄道＝TerrainRailCost×Clamp01(RailCostFraction)・水運の州は両方とも水運の値（基礎_鉄道＝水運の値×Clamp01(RailCostFraction)＝旗 0 の両端の値）。
````

## L469 T `railFrac[t0] = phi > 0 && m1 > 0 ? phi * br / m1 : 0.0;`
````
// 陸の脚の換算 km のうち線路の分の割合（運賃の線路の分）
````

## L474 T `double rg0 = Discovery.RailTransport(W0.Discovered) ? 1.0 : 0.0;`
````
// 鉄道の門の1本＝機関車の発見
````

## L485-485 W 直後 `var landNode = ClearScratch.Fit(ref sc.LandNode, tc); var landGraft = ClearScratch.FitZero`
````
// ★(1.5)：各州の陸グラフ最寄りノードと接ぎ木距離を**1回だけ**引く（州×州のループで NearestNode を呼ばない）。
````

## L486 T `var landNode = ClearScratch.Fit(ref sc.LandNode, tc); var landGraft = ClearScratch.FitZero`
````
// 接ぎ木の距離は陸路の旗が立つときだけ書く（下の else は0のまま読まれる）
````

## L495 T `if (TradeReachDiag.On)`
````
// 純テレメトリ（州の到達性）。Off では1命令も走らない＝ビット恒等
````

## L508-518 W 直後 `var ks = _kmScratch ??= new KmScratch();`
````
// ★手1（交易高速化doc・2026-08-30・厳密恒等）：州対距離の遅延メモ化。PairKm は Step 内で純関数（全入力が財ループ前に凍結・doc §2-1）
//   ⚠対称保存はしない（2026-08-30実測＝armstrace DIFF）：PairKm は数学的に対称でも**ビット単位では非対称**
//   （海路の経路加算順・viaSea の加算順が向きで異なる）＝計算した向きだけ保存＝旧と完全に同じ値・同じ演算。
//   旧＝財×買い手×ロールオーバー×走査深さ ≈ 数百万回/清算 → メモ化後は高々 tc(tc+1)/2 ≈ 4.6万回。
// ★表の持ち越し（2026-09-29 高速化の段 S2・厳密恒等）：PairKm(a,b) は両端の州の経路の入力（下の署名＝海に出る点の座標・海に出られるか・
//   スエズとパナマの可否・陸脚の長さ・地形係数・陸/海の比・陸グラフの最寄りノードと接ぎ木）と c.LandRouteEnabled だけで決まる純関数
//   （ほかに読むのはプロセスで不変の静的な表＝海グラフ・陸グラフ・接ぎ木の予算）。旧＝清算ごとに表を作り直し、同じ対を四半期に3回引き直していた
//   （1試合で約1億回・清算の約2割）。新＝前の清算の表をスレッドの作業領域（KmScratch＝静的＝セーブに載らない・状態ではない）に残し、
//   署名が1ビットでも違う州の行と列だけを捨てる（州の数か陸路の旗が違えば全て捨てる）＝残る対は同じ入力から同じ式で出した同じ値。
//   陸路の記帳が読む印（kmLand）は「この清算で引いた対だけ」＝旧（清算ごとに false から）と同じに保つ（世代 kmGen）。
//   危険料の表（下の PairRisk）も同じ作法で持ち越す＝署名は両端の海に出る点の座標と、その州の国のスエズとパナマの可否・海盆ごとの敵対度（c.RiskLambda は全体）。
````

## L537-537 W 直後 `static void Drop(double[] tab, long[] sOld, long[] sNew, int k, int n)`
````
// 署名の違う州の行（買い手）と列（売り手）を捨てる（(335) で添字の並びを入れ替えた・行と列の両方を捨てるので役の向きに依らない）
````

## L549-551 W 直後 `static void DropKm(double[] tab, byte[] st, long[] sOld, long[] sNew, int k, int n)`
````
// (1097) 距離の表は署名を幾何（0〜4・8・9＝海に出られるか・座標・スエズ・パナマ・陸グラフのノード・接ぎ木）と費用（5〜7＝landKm・terrCost・landRatio）に分ける。
//   費用だけが違う州は換算 km の表（Km）だけを捨て、対の成分（St・Sea・LandHalf）は残す＝引くときに ComposeKm で組み直す（値は同じ式・同じ結合の順）。
//   幾何が違う州は成分も捨てる（St を 0 へ）。
````

## L585 T `var kSt = ks.St; var kSea = ks.Sea; var kLh = ks.LandHalf;`
````
// (1097) 対の成分
````

## L588 T `for (int t0 = 0; t0 < tc; t0++) { kE[t0] = tr[t0].landKm * terrCost[t0] * landRatio[t0]; k`
````
// PairKmCore の陸脚の式と同じ積の順
````

## L589 T `long nKmRaw = 0, nKmComp = 0;`
````
// (1097) 計算量の台帳：素の計算（成分を引いた対）と成分からの組み直し（清算の終わりに足す）
````

## L590 T `var kmLand = ks.Land;`
````
// ★陸路可視化（2026-08-31・純テレメトリ）：この対の最短が陸直行だったか（PairKm と同じ比較＝算術に触れない）
````

## L594 T `int ix = b * tc + a;`
````
// ★(335) 買い手の行・売り手の列＝買い手 b を固定して売り手 a を走る（着値の充填）が同じ行の中を歩く＝キャッシュに乗る（旧は a*tc+b＝売り手ごとに tc 要素飛ぶ）。表の中身は添字の入れ替えだけ
````

## L598 T `kmTab[ix] = v;`
````
// ⚠この向きのみ（鏡像は書かない＝ビット恒等の維持）
````

## L603-605 W 直後 `int nnLb = nn;`
````
// ★(1029) 着値の下界の表（高速化・ビット恒等）：買い手の州 t × 売り手の国 nat の最短距離＝その国の全ての州の KmOf の最小（Math.Min＝NaN は伝播）。
//   表は清算ごとに空へ戻す（国の帰属・距離の表の捨て直しに依らない）。距離の表に無い対は KmOf と同じ向き（買い手の行・売り手の列）で同じ PairKm を書く。
//   ⚠距離の世代の印（kmGen）は刻まない＝刻むのは走査が実際に充填した対だけ（LandNow の読み手は最良の売り手＝必ず充填を通る）。
````

## L627 T `if (!(k >= 0)) { k = PairKm(s, t, ix); kmTab[ix] = k; kmLand[ix] = LastPairWasLand; }`
````
// KmOf と同じ書き方（向き・値）＝世代の印だけ刻まない
````

## L633 T `bool LandNow(int ix) => kmGen[ix] == kmG && kmLand[ix];`
````
// この清算で引いた対の印だけ（旧＝清算ごとに false の表から）
````

## L634-636 W 直後 `double PairKm(int a, int b, int ix)`
````
// 対ごとの実距離（km）。SeaGraph が内部でキャッシュしているので引き直しても実質ゼロコスト
// （実測 routecost＝港81件・3240対で2回目 0ms）。陸路は LandSeaCostRatio 倍して足す＝港湾都市の優位が距離から出る。
// (1097) 対の成分（海の km・陸の半分）が表にあれば組み直すだけ・無ければ成分を引いて表に残す（PairKmCore と同じ値＝KmComponentTests）。ix＝距離の表の添字（買い手の行・売り手の列）。
````

## L643 T `LastPairWasLand = land;`
````
// ★純テレメトリ（戻り値・算術は不変）。陸の印は呼び手の側で書く
````

## L646-647 W 直後 `Instruments.TrRoute RouteParts(int a, int b, bool sea, double eqBook)`
````
// ★(380) 輸送の段0 の計器（Instruments.On のときだけ呼ぶ・読むだけ）：PairKm の式を海脚・陸脚・換算 km に分けて書き直した物（sea＝その成約の経路が海経由か）。
//   値は書かない・状態を持たない。PairKm の式が変われば食い違う（番人 TransportInstrumentTests が〈海脚＋陸脚の換算 km ＝ 成約の換算 km〉を確かめる）。
````

## L655 T `rt.RealLandKm = tr[a].landKm + tr[b].landKm; rt.RealLandSellerKm = tr[a].landKm; rt.RealLa`
````
// ★(385) 陸脚を売り手側・買い手側に分ける
````

## L661 T `rt.RealLandKm = raw + landGraft[a] + landGraft[b]; rt.RealLandSellerKm = rt.RealLandKm * 0`
````
// ★(385) 陸直行は経路の半分ずつを両端の州へ（PairKm の式が両端の係数の平均）
````

## L666-670 W 直後 `var riskTab = ks.Risk;`
````
// 経路のリスク料＝敵支配度の線積分（買い手側の敵対度で見る＝荷を受け取る側が保険を負う）。交戦なしで0。
// ★通商破壊リスクのメモ化（2026-09-01・高速化第2弾）：PairRisk は Step 内の純関数（依存＝tr座標・natHostility・choke開閉＝全てStep冒頭で確定）
//   なのに、戦時の買い手×売り手×財×ロールオーバーごとに海盆経路探索（RouteBasinKm）を再実行していた＝戦争が増える終盤×貿易復活で
//   清算が2倍超遅化した主犯（kmTab と同じ番兵式・⚠**向き付き**＝買い手国の敵対ベクトルに依存＝鏡像は書かない）。純メモ＝ビット恒等。
//   ★2026-09-29（高速化の段 S2）：表は清算をまたいで持ち越す（上の KmScratch・署名の違う州の行と列だけ捨てる）。
````

## L676 T `double cached = riskTab[buyer * tc + seller];`
````
// ★(335) 距離の表と同じ並び（買い手の行・売り手の列）
````

## L686-686 W 直後 `var impTop = ClearScratch.FitRows(ref sc.ImpTop, nn, gc); var expTop = ClearScratch.FitRow`
````
// 相手の台帳＝材ごとに「最大額の相手」だけを残す（全対を持つと 54×136×54 になる）。値は同期の最大額。
````

## L687 T `var impTop = ClearScratch.FitRows(ref sc.ImpTop, nn, gc); var expTop = ClearScratch.FitRow`
````
// 財ごとの最大額＝0から
````

## L695 T `var expByGood = ClearScratch.Fit(ref sc.ExpByGood, nn); var impByGood = ClearScratch.Fit(r`
````
// 下の国のループが全要素を書く（世界の配列への参照）
````

## L703 T `Instruments.NgHead(this, nations, gc, tar, exRate);`
````
// (1003) 計器 C1：越境の蓄えを清算の頭で 0 へ（World.ImportsByGood と同じ範囲・計器が切れていれば即戻る）
````

## L704 T `var ts = Instruments.TsBegin(this, nations, gc, firstClearingOfQuarter, Cost[CostLedger.Cl`
````
// (1003) 計器 C2：調べる年の第 4 四半期の最初の清算だけ非 null
````

## L705 T `Instruments.RpSnapshot(firstClearingOfQuarter, nations, tr, tc, seaNodeOf, seaHalf, suezOk`
````
// (1071) 支配の力の影の計器：四半期の最初の清算の州の表を複写（On の門は呼ばれた側で読む＝この関数の On の読みを増やさない・読むだけ）
````

## L707-712 W 直後 `var importVal = ClearScratch.FitZero(ref sc.ImportVal, nn); var exportVal = ClearScratch.F`
````
// ★支払いの一元化 段3-1（貿易・2026-09-29・計画 §10-12-9 の 3-1・C1〜C5・D4・A7・econ-07/B21）：旧＝国ごとの純流入 netFlow を Apply で
//   国の全POP の貯蓄比に配っていた（輸入代金を払うのは国の全POP・運賃も関税の残りも同じ）＝払い手と受け手が名目と違った。
//   新＝**成約ごとの当事者が払い、受け取る**：輸入代金・運賃・関税は輸入の捌き手（買い手の州の商人POP＝国内でその在庫を売って代金を受け取る口座と同じ・Q7 の b）が払う／
//   売り手の受取（積出し価格＝次善の着値を最良の売り手の楔で割り戻した値）は④の持分（地代・国営持分・賃金＝Earned を通す）／運賃は船の持ち主（商人）へ／
//   関税と穀物法の分は通関の時点で輸入国の国庫へ（econ-07）／金建ての額は各国の通貨へ為替で換算（A7）。
//   清算所＝世界の外（払い手は清算所へ払い、受け手は清算所から受け取る）＝同じ国の州どうしの取引は同じ国の台帳に −x と +x が入って打ち消す（国内の決済）。
````

## L713 T `var importVal = ClearScratch.FitZero(ref sc.ImportVal, nn); var exportVal = ClearScratch.F`
````
// 越境の輸入額（CIF＝積出し価格＋運賃）・輸出額（FOB＝積出し価格）・金建て（同じ国の州どうしは数えない＝分子と分母を同じ規則で）
````

## L714-715 W 直後 `var partnerStd = ClearScratch.Fit(ref sc.PartnerStd, nn); var partnerBal = ClearScratch.Fi`
````
// ★(210) 取引の相手の本位（World.TradePartnerStandardBalance）＝越境の成約の積出し価格を買い手と売り手の両方に、相手の本位の符号（金＋1・銀−1・不換0）で積む。
//   本位は清算の間に変わらない＝前もって国ごとに1回引く（成約の行で World を引かない）。
````

## L716 T `var partnerStd = ClearScratch.Fit(ref sc.PartnerStd, nn); var partnerBal = ClearScratch.Fi`
````
// 本位は下の国のループが全要素を書く
````

## L718 T `double freightPool = 0;`
````
// 運賃（金建て）＝船腹の比で各国の船の持ち主へ
````

## L719 T `var railRecv = ClearScratch.FitZero(ref sc.RailRecv, tc);`
````
// (1097) 段 R：州の線路の運賃の受け皿（金建て）＝清算の終わりに州の投資家と外国の取り分へ（PayRailFreight）
````

## L721-722 W 直後 `var shipOwners = ClearScratch.FitZero(ref sc.ShipOwners, nn);   // 運賃を取らないとき（下の if に入らない）は`
````
// ★段3-1（C3）：運賃の受け手＝船の持ち主＝その国の商人POP（船を買うのは州の商人＝Transport.BuyToward）。旧＝運賃は各国の純流入に混ぜて国の全POP の貯蓄比（Apply）。
//   商人の居ない国（合成の試験世界）は活動州の全POP。受け手の居ない国は船腹の比から外す（運賃が誰にも渡らない片側記帳を作らない）。
````

## L723 T `var shipOwners = ClearScratch.FitZero(ref sc.ShipOwners, nn);`
````
// 運賃を取らないとき（下の if に入らない）は null のまま読まれない
````

## L737 T `if (!(sz > 1e-9)) continue;`
````
// 受け手不在＝船腹の比から外す
````

## L742 T `else for (int i2 = 0; i2 < nn; i2++) shipShare[i2] = ok[i2] ? 1.0 / eligible : 0.0;`
````
// ★船腹が全国0（開幕Q1・合成世界）＝受け手のいる国で均等に
````

## L743 T `if (eligible > 0) freightRate = c.FreightRatePer10Mm;`
````
// 受け手の居る国が1つも無ければ運賃を取らない
````

## L746-746 W 直後 `double frontierTech = 0;`
````
// 従量成分（重量/価値比×運賃革命）＝旧 Step のローカル関数と同式（A-高2）。前線技術は世界財＝旗に依らない。
````

## L750 T `double freightRevolution = FreightRevolution(frontierTech, c);`
````
// ★(169) 式は InternationalMarket.FreightRevolution（発見の着値と同じ1本）
````

## L751-754 W 直後 `double adValoremRev = freightRevolution;`
````
// ★貿易復活②（2026-08-15・tradewhy分解＝99_実装ログ§4-15）：運賃革命を**ad valoremマージンにも**適用。
//   旧＝従量成分（WeightMarginAdd）だけが半減し、TransportMargin×(1+距離)の従価部分は1783年から不変
//   ＝蒸気船・スエズ・鉄道が「重い財」しか安くしない歪み（史実1870-1913の運賃崩落は全面的）。
//   ★点火2026-08-15（旗 FreightRevolutionAdValorem は 2026-09-26 に焼き込み）。
````

## L763-763 W 直後 `double twoEps = 2.0 * c.PriceElasticity;   // X_price の指数（ε=0.5 なら 1＝D·rp/d−P−I）`
````
// ---- S4 のプール ----
````

## L764 T `double twoEps = 2.0 * c.PriceElasticity;`
````
// X_price の指数（ε=0.5 なら 1＝D·rp/d−P−I）
````

## L765 T `int[] nextS = sc.NextS;`
````
// ★(347) 作業領域から借りる（足りなければ下の財のループの頭で伸ばす・全要素を書いてから読む）
````

## L766-768 W 直後 `int[] candS = sc.CandS; double[] candD = sc.CandD; double[] candK = sc.CandK; double[] can`
````
// ★連結リスト圧縮（2026-09-01）：在庫が尽きた売り手（と 2026-09-26 から容量が尽きた売り手）を走査から恒久除去する「次の生存索引」
// ★逐次の候補表（2026-09-26・高速化・厳密恒等）：買い手1行のあいだ、訪問済みで有資格の売り手（着値＜MaxValue）を持つ＝伸長のみ・買い手ごとに0から。
//   旧＝反復のたびに先頭から走査し直していた（成約の直後の同一の再走査・一時スキップの踏み直し）。下の買い手ループの注記を参照。
````

## L769 T `int[] candS = sc.CandS; double[] candD = sc.CandD; double[] candK = sc.CandK; double[] can`
````
// ★(347) 作業領域から借りる（足りなければ下で伸ばす・候補の数 candN の手前だけ読む）。candF＝着値の倍率（1＋運賃＋楔＋封鎖）＝売り手の受取を割り戻す分母
````

## L770-779 W 直後 `var payerOf = ClearScratch.FitZero(ref sc.PayerOf, tc);   // 輸入の払い手（null＝払い手なし＝輸入しない）`
````
// ★段3-1：支払能力＝輸入の捌き手（州の商人POP・商人の居ない州は州の全POP）の貯蓄（自国通貨・清算の始めの値）。旧＝国の全POP の貯蓄の和（Apply と同一集合）。
//   この清算の受け取り（商人の仲介料・生産者のいない在庫の代金）は清算の終わりに入る＝この清算の支払能力に足さない（先に使えない）。
// ★為替手形（2026-09-29 高速化の段 S3b・補給の鎖の緩衝＝緊急の輸入の財布）：捌き手の商人は積荷を担保に自国の銀行で手形を割り引いて払い、
//   その在庫を国内で売った代金（EconomyStep の商人の取り分）で次の清算の始めに返す（Bank.Lend の1本＝債務の記録・預金・家計の与信を同じ額で）。
//   旧＝支払能力は商人の貯蓄だけ（(108) Q7 の b）＝商人の貯蓄が尽きた州（人口の抜けた州・建国直後の国）は、日用品が参照の約49倍に張り付き
//   配給0のまま何十年も輸入できなかった（S3a＝補給崩壊の国×四半期の95%）。史実：輸入は為替手形（ロンドン宛て手形）の引受と割引で賄われた。
//   ①清算の始めに、前の清算の手形を貯蓄から返す（州の全POP＝社会移動で債務を運んだ POP も同じ規則）
//   ②返し切れない手形の残る商人は新しい手形を振り出せない（不渡りの商人は引き受けてもらえない）＝支払能力は貯蓄だけ
//   ③手形を振り出せる商人の支払能力は積荷が担保＝上限は量（X＝物理の不足と価格の量）だけ＝∞。払う時に貯蓄で足りない分だけ借りる。
//   ⚠天井でもタイマーでもない（返す理由＝売った代金が入った・貸さない理由＝前の手形が返っていない）。商人の居ない州（試験世界）は借りない。
````

## L780 T `var payerOf = ClearScratch.FitZero(ref sc.PayerOf, tc);`
````
// 輸入の払い手（null＝払い手なし＝輸入しない）
````

## L782 T `var bill = ClearScratch.FitZero(ref sc.Bill, tc);`
````
// 手形を振り出せる（商人の払い手・返し切れない手形が無い）
````

## L785 T `var r2 = tr[t2].r; bool ins2 = Instruments.On;`
````
// (920) 計器の門はこの繰り返しで 1 回だけ読む（決済の呼び口と清算の頭の呼び口が使う）
````

## L786 T `var w2 = nations[tr[t2].nation].World;`
````
// 全ての世界に銀行（段2-2）
````

## L788 T `if (p2.Debt.Value > 0) { double back = Math.Min(p2.Debt.Value, Math.Max(0, p2.Savings.Valu`
````
// ①手形の決済（否定形の門＝NaN は返さない）
````

## L789 T `if (r2.MerchantPop is { } merchPay && !(c.ImportPayerLive > 0 && !(merchPay.Size > 1e-12))`
````
// ★(863) 旗 ImportPayerLive＞0：人の居ない商人（人数 ≦1e-12）は払い手にしない＝下の枝へ
````

## L790 T `else if (r2.Pops.Count > 0) payerOf[t2] = !(c.ImportPayerLive > 0) || r2.Pops.TrueForAll(p`
````
// ★(863) 旗＞0：人数 ＞1e-12 の POP だけ（全員なら Pops そのもの・0 人なら null＝輸入しない・手形なし）
````

## L792 T `if (bill[t2]) budget[t2] = double.PositiveInfinity; if (ins2) Instruments.CearnImportHead(`
````
// ③積荷が担保（量は X が決める）・(863) 計器：清算の頭の州だけを渡す（払い手・予算は渡さない）
````

## L794 T `var payHouse = ClearScratch.FitZero(ref sc.PayHouse, tc);`
````
// 払い手が清算所へ払う額（輸入代金＋運賃＋港湾料＋保険料・自国通貨）
````

## L795-798 W 直後 `var portOwner = ClearScratch.FitZero(ref sc.PortOwner, tc);     // 港の持ち主（港の州の投資家・不在は null＝`
````
// ★支払いの一元化 段3-4（2026-09-30・C10＝処理の一元化 段4d）：**港湾料と海上保険の保険料は取引の時点の上乗せ**＝海路の成約ごとに輸入の捌き手（荷主）が払う
//   （単価に入る＝払い手の支払能力が量を減らす・手形の振り出しも同じ額）。受け手＝港湾料は両端の港の州の投資家（港の持ち主・1端ごとに取扱高×PortFeeRate）・
//   保険料は輸入国の引受手（その国の商人の頭数）。旧＝四半期末に国の全POP から貯蓄の比で（StepPorts／StepMarineInsurance）＝荷主でない内陸の農民も払った。
//   港の州は IsPort（旧と同じ＝内陸州の取扱高には港湾料が掛からない）・持ち主のいない港は取らない・引受手のいない国は保険を掛けない（旧と同じ）。
````

## L799 T `var portOwner = ClearScratch.FitZero(ref sc.PortOwner, tc);`
````
// 港の持ち主（港の州の投資家・不在は null＝港湾料を取らない）
````

## L800 T `var portRecv = ClearScratch.FitZero(ref sc.PortRecv, tc);`
````
// 港の持ち主の受け取り（その州の国の通貨）
````

## L804 T `if (c.PortFeeRate > 0 && r2.IsPort && r2.InvestorPopIndex >= 0 && r2.InvestorPopIndex < r2`
````
// 受け手が居る＝移し方の1本が配れる（頭数＞0）
````

## L806 T `var underwriters = ClearScratch.FitZero(ref sc.Underwriters, nn);`
````
// 引受手＝その国の活きた州の商人（居ない国・外交層の無い国は保険市場が立たない＝null）
````

## L807 T `var premRecv = ClearScratch.FitZero(ref sc.PremRecv, nn);`
````
// 引受手の受け取り（その国の通貨）
````

## L815 T `if (uwSize > 1e-9) underwriters[i2] = uw;`
````
// 受け手が居る＝移し方の1本が頭数で配れる（払わせて配れない額を作らない）
````

## L817 T `var payTariff = ClearScratch.FitZero(ref sc.PayTariff, tc);`
````
// 払い手が自国の国庫へ払う関税と穀物法の分（自国通貨）
````

## L818 T `var paySub = ClearScratch.FitZero(ref sc.PaySub, tc);`
````
// 売買方針（高く買う）の補助＝国庫→払い手（自国通貨・国家の支払い率 r は払う時に掛ける）
````

## L819 T `var rev = ClearScratch.FitZero(ref sc.Rev, tc); var revX = ClearScratch.FitZero(ref sc.Rev`
````
// 財ごとの売り手の受取（自国通貨）・うち越境（仲介料の基数）＝財の清算の終わりに④で分けて0へ戻す
````

## L820 T `var expReg = ClearScratch.FitZero(ref sc.ExpReg, tc);`
````
// 越境の輸出の受取（自国通貨・全財）＝ダンピング補助の重み（輸出を捌いた州の商人）
````

## L821 T `double fxIntended = 0;`
````
// 清算所の名目の出入りの差（受け取る側の通貨−払う側の通貨）＝為替の換算で世界の名目の基礎貨幣が動く分（A7）
````

## L822 T `var potNew = ClearScratch.FitZero(ref sc.PotNew, tc);`
````
// 新定義の潜在量（容量で切る前の pot·W を両端に計上）＝θ/T4 の分母
````

## L824-839 W 直後 `bool thin = !firstClearingOfQuarter;`
````
// ★国際市場の間引き（作者裁定 2026-09-29 の3・(6)）：前の清算で成約が無かった買い手の行（州×財）は眠る＝月次の清算では回さない。
//   起こす理由＝①四半期の最初の清算で値段の差が運賃を超えているか軽く確かめる（下の 1b の打ち切り＝最良の売り手の着値の下界 ≧ 自州価格なら O(1) で終わる）
//   ②この月にその財が足りなかった（Market.LastShortage＞0＝飢饉の輸入を遅らせない）。前の清算で成約したか＝Market.PrevImport（EconomyStep が月初に写す前の月の輸入）
//   ＝新しい状態を持たない。（旧の旗 TradeMonthlyClearing は 2026-10-18 に焼き込み＝清算は常に月次。）
// ★不足で起きたが成約しない行を眠らせる（2026-09-30 計算量の予算 第2回・近似・作者裁定「起きている物だけ回す」）：②で起きた行（前の月に輸入が無く不足だけ）が
//   前の走査で成約しなかった（Market.ClearFailLp＝その時の自州価格）なら、自州価格がその値を超えて上がるまで眠る＝起こす理由は「自州価格と着値の差が買い手の側から開いた」。
//   売り手の側（在庫の出現・積出し価格・関税・運賃）で差が開いた分は①の四半期の最初の清算が拾う（印はそこで全て消す）＝遅れは (108) の間引きと同じく最長2か月。
//   census（2026-09-30・種1全長）＝この形の行は清算の着値の充填の約1割（不足だけで起きた行の成約の額の 6.7%＝貿易額の全体の 0.66% が四半期の最初まで遅れる）。
//   ⚠印は作業領域（(1125) で載る＝セーブに書く）。四半期の境のセーブは次の清算が①＝印を作り直す（往復は一致）。
// ★月の清算は潜在量を書かない＋買い手の容量が尽きた行は回さない（2026-09-30 (130) 計算量の予算・清算の眠りの切り分け）：
//   ①潜在量（容量で切る前の量＝州の輸送の容量の取り分〔Transport.ShareBasis〕・混雑の信号〔律速率＝Transport.Step の目標・港の拡張〕の分母）は
//     全ての行が起きている清算（四半期の最初）で測る。旧＝月の清算も上書きしていた＝眠った行（上の間引きと不足で起きた行の眠り）の分を数え漏らした
//     潜在量が、次の月の取り分と四半期末の港の拡張の判定に入っていた（計器 (130)＝局所の盤面12で州の潜在量の差 2〜13%・律速率の差 3〜21%）。
//   ②月の清算で、行の番が来た時に買い手の州の輸送の容量が尽きている（capLeft÷重量≦1e-12＝下の成約の量 qA の上限）行は1件も成約できない（ソースから決まる）。
//     旧＝有効な売り手を回って潜在量だけを書いていた（自州価格が上がれば起きる＝起こす理由が効かない行）。①で月の清算の潜在量は読まれない＝回さない。
//     印は走査して成約しなかった行と同じ（自州価格）。計器（(130)・5種の全長・読むだけ）＝月の清算の充填の 35% がこの行（清算の充填の全体の 18.9%）。
````

## L841-844 W 直後 `int scopeK = (int)Math.Min(Math.Max(c.ClearingPartnerScope, 1), Math.Max(tc, 1));   // 覚えの`
````
// ★(403) 係数 ClearingPartnerScope（K・既定 4）：四半期の 2・3 月目の清算（thin）で、同じ四半期の最初の清算に成約した買い手行は、
//   その清算で相手にした売り手（先の K 人）から先に買う。覚えの売り手が尽きた（在庫・容量が無い・着値が合わない）ら全ての売り手を探し直す＝覚えは先に当たる相手であって、買えない口実ではない。
//   商人は取引のある相手から買う（情報の限り）・相手探しは四半期に 1 回（最初の清算）。
//   覚えは作業領域（Market.ClearPartners・[NonSerialized]・ClearFailLp と同じ型）＝四半期の最初の清算が全て消して作り直す（四半期の境のセーブは次の清算が最初の清算＝作り直す）。最初の清算に成約しなかった行・覚えの無い行は今のとおり全ての売り手を見る。
````

## L845 T `int scopeK = (int)Math.Min(Math.Max(c.ClearingPartnerScope, 1), Math.Max(tc, 1));`
````
// 覚えの人数は 1 人以上・売り手の数（高々 tc）以下
````

## L846 T `int[] member = ClearScratch.FitZero(ref sc.Member, tc);`
````
// 売り手の位置ごとの目印（財の売り手は高々 tc 人）
````

## L847 T `int rowStamp = 0;`
````
// 行の通し番号（この清算の中で増える・目印の配列は清算ごとに 0 から）
````

## L852 T `foreach (var mC in rC.Markets) { mC.ClearFailLp = 0; mC.ClearPartners = null; }`
````
// ①＝全ての行を確かめ直す（前の四半期の印を残さない・★(403) 係数 ClearingPartnerScope の覚えも消して作り直す）
````

## L856-858 W 直後 `var mktOf = ClearScratch.Fit(ref sc.MktOf, tc); var lpOf = ClearScratch.Fit(ref sc.LpOf, t`
````
// ★(347) 財ごとの州の市場と自州価格（金建て）の読み置き。旧＝平均の走査・売り手の候補・買い手の候補の3回、同じ `tr[t].r.Markets[g].Price * exRate[国]` を読んでいた
//   （州→市場の配列→市場と3段の参照を3回）。新＝平均の走査で1回だけ読み、あとの2つの走査と買い手行・売り手の市場の読みは配列から取る。
//   値は同じ式・同じ入力（走査のあいだ価格は書かれない）＝同じ値。読むのは連結した州（linked）だけ＝書くのも連結した州だけ。
````

## L859 T `var mktOf = ClearScratch.Fit(ref sc.MktOf, tc); var lpOf = ClearScratch.Fit(ref sc.LpOf, t`
````
// 連結した州だけ書く・連結した州だけ読む
````

## L861-865 W 直後 `int idleN = c.ClearingIdleSearchQuarters >= 2 && !nations[0].World.WarmupFrozen ? (int)Mat`
````
// ★(403) 係数 ClearingIdleSearchQuarters（N・既定 4・N が 1 以下なら全ての行が毎四半期探す）：取引のない買い手行は N 四半期に 1 回だけ、四半期の最初の清算で相手探しをする。
//   作者 2026-09-26 の案〈年に1度だけ回し、取引があれば復活〉の系（N=4＝年に 1 度）。今も四半期の 2・3 月目は取引のない行を眠らせている（上の thin）＝新しいのは四半期の最初の清算。
//   眠る行＝前の月に輸入が無く（PrevImport）不足も無い（LastShortage）行のうち、番でない行。番＝(四半期の通し番号＋行の鍵)÷N の余りが 0（行ごとに位相が散る＝全行が同じ四半期に起きない）。
//   起こす理由＝取引があった（PrevImport）・不足があった（LastShortage＝飢饉の輸入を遅らせない）・番が来た。新しい状態は持たない（暦と名前と財の番号から導く）。
//   助走（暦が止まる）では番が動かない＝使わない。
````

## L882 T `{`
````
// 価値密度（RefPrice/重量）降順＝容量・予算の先取りが価値順（新定数なし・同値はid昇順＝決定論）
````

## L887-888 W 直後 `bool cheapOn = c.TradeCheapSellSubsidy > 0 && c.TradeBiasStrength > 0 && c.TradeBiasStreng`
````
// ★(471) 〈安く売る〉（交-16・旗 TradeCheapSellSubsidy）＝+1（高く買う）の鏡像の輸出奨励金。売り手の国が −1 を置いた財の**越境**の成約だけ：着値の楔を s 下げ（買い手の敷居）、買い手は積出し価格の (1−s) を払い、
//   売り手は満額を受け取り、差 s×積出し価格×r（r＝売り手の国の国家の支払い率）は売り手の国庫が出す（r＜1 の不足は売り手が食う）。率 s ＝ TradeBiasStrength（+1 と同じ・0＜s＜1 の外は働かない）。旗 0 は何も走らない。
````

## L890 T `double[]? sellCheap = cheapOn ? new double[nn] : null;`
````
// 財ごとの売り手の国の奨励率（−1 を置いた国だけ s）
````

## L891 T `double[]? subPay = cheapOn ? new double[tc] : null;`
````
// 売り手の州ごとの国庫の払い（売り手の通貨・財の清算の終わりに払う）
````

## L892 T `var swSec = MultiNationSim.TimeOn ? System.Diagnostics.Stopwatch.StartNew() : null;`
````
// ★計器（POB_TIME）
````

## L897 T `bool stapleG = gd is not null && (gd.Tier == GoodTier.Staple || gd.GrainChain);`
````
// ★(403) 主食（不足で起こす行を番に関わらず起こす財）
````

## L898 T `if (swSec is not null) { TimeClearTicks += swSec.ElapsedTicks; swSec.Restart(); }`
````
// ★前財の清算ループ時間（初回は≈0）
````

## L900-900 W 直後 `if (gd is null || gd.NonTradeable) continue;`
````
// ★植民地財も二国間清算に載る（点火2026-08-26・2026-09-28 に旗 TradeColonialGoods ごと焼き込み）。
````

## L903-904 W 直後 `double sum = 0; int cnt = 0;`
````
// ---- 平均価格（世界価格の後継）＝参加州の金建て局所価格の単純平均。市場ではなく**統計** ----
//   用途は①表示②数量の正規化（旧が世界価格で割っていた分母）だけ。清算には使わない。
````

## L911 T `mktOf[t] = mk0; lpOf[t] = lp0;`
````
// ★(347) あとの走査が読む
````

## L917 T `_price[g] = Math.Clamp(avg, gd.RefPrice * PriceBandFloorMul, gd.RefPrice * PriceBandCeilMu`
````
// 表示用の「世界価格」＝平均価格（★器 WorldPriceStatUnclamped=1 でクランプなし＝偏在財で計器が振り切れない）
````

## L920 T `double Wg = Catalog.TransportWeight(g);`
````
// 財の輸送重量（積載・容量の単位）
````

## L921 T `bool cheapG = false;`
````
// ★(471) この財に −1 を置いた国がある（昇順の打ち切りの下界を弱める行・売り手の楔を引く行）
````

## L931-934 W 直後 `sellers.Clear();`
````
// ---- 売り手候補＝出せる在庫のある州の全て。価格の昇順（枝刈りのため） ----
// ★段3-1（R6・英の交易の診断 2026-09-28 の裁定）：旧＝売り手は平均×(1+TradeBandWiden) より安い州・買い手は平均÷(1+w) より高い州だけ
//   ＝表示用の単純平均（統計）が成立の門になっていた（偏在財で平均が振れると組が閉じる・銀の平均は為替に自己参照する）。
//   新＝帯を撤去し、成立は組ごとの判定（最良の売り手の着値＜自州価格・下の 1b／1c）だけ。係数 TradeBandWiden を削除。
````

## L944 T `if (c.IsolationExportWeight > 0) sellAcc *= IsolationExportFactor(tar[ni], c);`
````
// ★鎖国の対称化（高関税レジーム＝輸出側も閉じる・0＝恒等）
````

## L945 T `if (g == c.OpiumGoodId && oexban[ni]) sellAcc *= Contraband.LeakFraction(tr[t].r.AdminFill`
````
// 輸出禁止＝取り締まれた分だけ止まる
````

## L947-947 W 直後 `double availS = m.Stock - m.TargetStock;`
````
// 出せる量＝在庫−地元1ヶ月分（裁定3＝剥ぎ取り不可）。速度の蓋は無い＝量は買い手の X と売り手の Y_price が決める
````

## L950 T `sellers.Add(new Seller(t, lp, availS));`
````
// sellAcc は成約時に再計算（sellers は後で価格順ソート＝並走リスト不可）
````

## L952 T `if (sellers.Count == 0) { ts?.NoSellers(g); continue; }`
````
// (1003) 計器 C2
````

## L953 T `sellers.Sort((a, b) => a.Price != b.Price ? a.Price.CompareTo(b.Price) : string.CompareOrd`
````
// ★買い手ソート(:515)と統一＝カルチャ非依存の決定論的タイブレーク（wave2b是正）
````

## L954 T `if (ts is not null) { ts.GoodBegin(sellers.Count); for (int s0 = 0; s0 < sellers.Count; s0`
````
// (1003) 計器 C2：売り手の表の写しと売り手側の数え
````

## L956 T `bool[]? cheapAfter = null;`
````
// ★(471) 売り手の位置 s 以後（s を含む）に −1 の売り手がいるか（昇順の打ち切りの下界を弱めるのはこの位置だけ＝−1 の財は余りもの＝安い側＝先頭に寄るので、後ろは強い下界のまま）
````

## L963 T `var left = ClearScratch.Fit(ref sc.Left, sellers.Count);`
````
// 売り手ごとの残り（出せる量から成約ごとに減る）
````

## L965 T `int headS = 0;`
````
// 先頭の生存売り手（価格昇順の死んだ接頭辞を跨ぐ）
````

## L966-966 W 直後 `if (nextS.Length < sellers.Count) nextS = sc.NextS = new int[Math.Max(64, sellers.Count * `
````
// ★連結リスト圧縮：財ごとに全員生存で初期化
````

## L970 T `{ gStamp = ++_scopeStamp; for (int s = 0; s < sellers.Count; s++) { var sr0 = tr[sellers[s`
````
// ★(403) この財の売り手の位置を州に書く
````

## L972-974 W 直後 `buyers.Clear();`
````
// ---- 買い手＝全ての州（段3-1 の R6＝帯を撤去）。**高く買う相手から順に**応じる（作者指示2026-08-11）。
//   売り手の在庫は有限なので、処理順がそのまま「誰に売るか」になる＝局所価格の高い買い手を先に通す。
//   同値は州名で全順序＝決定論（走査順に依存しない）。
````

## L984 T `if (swSec is not null) { TimeListsTicks += swSec.ElapsedTicks; swSec.Restart(); CntGoods++`
````
// ★計器
````

## L985 T `var costC = Cost; costC[CostLedger.ClearingRows] += buyers.Count;`
````
// 計算量の台帳（診断）：この財で見る買い手行（眠った行・飛ばした行も1件）
````

## L986 T `long nEvalLB = 0;`
````
// (1036) 下界を評価した売り手の数（飛ばした＋通した）＝台帳の行 ClearingSkipsLB（cscx_s の fillsSkippedLB は下の nSkipLB のまま）
````

## L987 T `bool lbAuditOn = LbAudit is not null;`
````
// (1036) 監査の呼び口の有無を財の頭で 1 回だけ読む（熱いループの中で ThreadStatic を読まない）
````

## L988 T `long nSkipLB = 0;`
````
// (1029) 着値の下界で飛ばした売り手の数（財の終わりに台帳へ・計器 cscx_s の末尾の列）
````

## L989-989 W 直後 `bool lbOn = c.TransportMargin >= 0 && adValoremRev >= 0 && weightAdd >= 0 && c.BlockadeSta`
````
// (1029) 下界を使う条件（足す項が全て負でない＝下界が真の下界）：TransportMargin×adValoremRev・WeightMarginAdd・BlockadeStapleBias・RiskLambda（危険料 1−exp(−λ…) ≧ 0）。NaN は否定形で外す
````

## L991 T `long nFill = 0, nInv = 0, nBest = 0;`
````
// 着値の充填の局所の数（財の終わりに台帳へまとめて足す）・(1024) 計器 K1 の整数の数え（着値≧自州価格の充填・最良が替わった充填＝無条件の加算で読みは増えない）
````

## L994 T `if (ts is not null) ts.Row(tr[t].nation, g);`
````
// (1003) 計器 C2：買い手の行を 1 件数える
````

## L996 T `if (thin && !(m.PrevImport > 0) && !(m.LastShortage > 0)) continue;`
````
// ★間引き：眠っている行（上の thin の注記）
````

## L997 T `if (thin && !(m.PrevImport > 0) && m.ClearFailLp > 0 && !(lp > m.ClearFailLp)) continue;`
````
// ★不足で起きたが前に成約しなかった行＝自州価格が上がるまで眠る（上の注記・近似）
````

## L998 T `double potW = 1.0;`
````
// ★(434) 係数 ClearingIdlePotentialReweight：この行が潜在量 potNew へ足す量の重み（番の標本の行だけ N・旗 0〔差し戻し口〕では常に 1＝下の加算は元の式のまま）
````

## L1000 T `{`
````
// ★(403) 取引も不足も無かった行（主食でない財の不足だけの行も＝主食〔GoodTier.Staple か麦の連鎖〕の不足だけが番に関わらず起こす〔飢饉の輸入を遅らせない〕）は番の四半期だけ相手を探す（番でなければ飛ばす・走査して成約しなかった行と同じ印 ClearFailLp＝自州価格 を書く＝2・3 月目に不足だけで起きた行が走査し直さない）
````

## L1003-1004 W 直後 `bool wakeThr = c.ClearingIdleThrottledScan > 0 && !(tr[t].r.LastTradeThrottle >= 1.0);`
````
// ★(434) 係数 ClearingIdleThrottledScan（(ii)・既定 1）：買い手の州が前の四半期の最初の清算で律速だった（LastTradeThrottle＜1・NaN も走査する側）行は、番でなくても走査する
//   ＝容量が足りない州の潜在量を番の標本に頼らない（潜在量の系統的な過小が律速を隠し、港の拡張を細らせる帰還を断つ）。読むのは前の四半期が書いた値（今の清算は末尾で書き直す）。旗 0 では州の値を読まない。
````

## L1006 T `if (!inTurn && !wakeThr) { if (MultiNationSim.TimeOn) CntIdleSkips++; if (ts is not null) `
````
// 走査して成約しなかった行と同じ印（2・3 月目は第 2 の門で眠る＝自州価格が上がれば起きる）
````

## L1007-1007 W 直後 `if (inTurn && !wakeThr && c.ClearingIdlePotentialReweight > 0) potW = idleN;`
````
// ★(434) 係数 ClearingIdlePotentialReweight（①・既定 1）：番の標本として走査した行（(ii) が起こした行は全数走査＝重み 1）の潜在量は、飛ばした (N−1) 行の分も表す＝N 倍で記帳する（抽出の確率の逆数・両端に同じ重み）
````

## L1010 T `bool restrict = false; int dealtN = 0;`
````
// ★(403) 係数 ClearingPartnerScope：覚えのある行（四半期の 2・3 月目）は覚えの売り手だけを見る
````

## L1016 T `bool scopeThr = false; long scopeFill0 = nFill, scopeInv0 = nInv, scopeBest0 = nBest, scop`
````
// ★(434) 計器（読むだけ）：買い手の州が律速か（LastTradeThrottle＜1）・この行の着値の充填の始めの件数
````

## L1017 T `int scopeCls = 0; bool scopeFell = false;`
````
// ★(403) 計器（読むだけ）：行の種類（0 最初・1 最初で眠らせる対象・2 月で前の月に輸入があった行・3 月で覚えで絞った行・5 月で前の月に輸入が無く不足で起きた行）と探し直したか
````

## L1019 T `m.ClearFailLp = 0;`
````
// 印は走査して成約しなかったときだけ（下の行の終わり）＝門で飛ばした行・成約した行は印なし
````

## L1024 T `double cornPen = gd.Tier == GoodTier.Staple || gd.GrainChain ? corn[ni] * c.CornLawImportP`
````
// 穀物法の客体＝主食＋麦の連鎖（旗 CornLawGrainChainGate は 2026-09-26 に焼き込み）
````

## L1025 T `double duty = protect + cornPen;`
````
// ★段3-1（econ-07）：関税と穀物法の分＝通関で輸入国の国庫へ入る楔（積出し価格に掛かる）
````

## L1026 T `double wedge = duty - buyDear;`
````
// 買い手側の敷居（関税・穀物法・売買方針）
````

## L1027-1029 W 直後 `double wedgeHome = -buyDear;   // 同国＝関税・穀物法なし（方針だけ残る）`
````
// ★貿易復活①（2026-08-15）：関税・穀物法は**国境の税**＝同国の売り手には掛けない（内国関税は1789仏/1834独関税同盟で消えた制度。
//   旧＝自国州からの購入にも関税wedgeが掛かり、国内州間交易まで殺していた＝tradewhy分解の壁の片翼）。
//   ★点火2026-08-15（旗 TariffBorderOnly は 2026-09-26 に焼き込み）。買い手方針buyDearは境を問わず据え置き。
````

## L1030 T `double wedgeHome = -buyDear;`
````
// 同国＝関税・穀物法なし（方針だけ残る）
````

## L1032-1054 W 直後 `if (!(m.TargetStock + m.LastDemand - m.LastProduced - m.Stock > 0)) { if (MultiNationSim.T`
````
// ==== S4：水準式の裁定清算（同じ買い手が X が尽きるか売り手/容量/予算が尽きるまで次善へ回る）====
// ★逐次の候補表（2026-09-26・高速化・厳密恒等）。旧＝反復のたびに先頭(headS)から走査し直し、訪問した有資格の売り手の中から
//   最良(best)と次善(second)を引いていた。反復と反復のあいだに変わるのは「最良の売り手1人の資格」だけなので、走査をやり直さない：
//   (a) 成約の後も最良が有資格のまま（在庫 left と容量 capLeft が残る）なら、次の反復は旧と1点も違わない走査になる
//       ＝前回の best/second をそのまま使う（旧は成約3.16億回のうち99.8%でこの同一の再走査をしていた）。
//       ⚠他の売り手の資格は成約で変わらない＝売り手の行は財ごとに州1つにつき1件・変わる容量は買い手 t と売り手 snA の2州だけで、
//         買い手 t 自身の容量が尽きたら下の break で行ごと終わる。着値は買い手の行のあいだ不変（価格・距離・楔・危険料）。
//   (b) 最良が外れた（一時スキップ・在庫切れ・容量切れ）ときは、候補表（訪問済みで有資格の売り手）から1点除いて最良と次善を引き直し、
//       前回の打ち切り位置(resS)から同じ規則で走査を続ける。1点除くと各位置の「その時点までの最良」は下がらない＝旧の再走査は
//       resS より前で打ち切られない＝旧と同じ集合を訪問する。最良＝(着値, 添字) の辞書式最小（旧の厳密比較＝同値は先に訪問した方＝添字の小さい方）、
//       次善＝着値の多重集合の2番目の値（旧の更新規則と同値）＝走査順に依らない。
//   ⇒ 一時スキップの印（旧 skipS）は二度と読まれない（外した売り手は resS より前にある）＝不要。着値の遅延表（旧 delivA/kmA）も、
//     各売り手を1行につき1回しか訪問しないので不要（距離・危険料の表 kmTab/riskTab は清算全体の純メモのまま＝値は同じ。
//     ⚠下の 1a/1b/1c から埋まる対は減る＝逆向きの kmLand を読む陸路の記帳（LastLandPartner*・読み手は App の地図だけ）が1ulp の同着で変わりうる）。
//   ⚠候補表に入れるのは着値 < MaxValue の売り手だけ＝旧の更新規則（初期値 MaxValue との厳密比較）で best/second に一度も入らない売り手（∞・NaN）は旧でも読まれない。
// ★無効な売り手（着値 ≥ 自州価格 lp・∞・NaN）は行の結果に効かない（2026-09-26・高速化・厳密恒等）。
//   ⚠(1024) 注の直し：現物が訪ねないのは下界で分かる売り手だけ（:921 の lbv≧lp の打ち切りと 1c の selP·(baseMul＋楔)≧lp の飛ばし）。下界を越えた売り手は距離と危険料を引いて充填し、
//   着値が MaxValue 未満なら着値≧lp でも候補表へ入る（その件数を計器 cscx_s の fillsInvalidCount が数える）。以下の理由は〈無効な売り手が結果に効かない〉ことの説明：
//   最良になれば下の `!(lp > bestDelA)` で書き込みの前に行が終わる／次善になっても単価は min(lp, 次善)＝lp（次善が MaxValue と同じ値）／
//   候補表から外す経路と記帳は最良が有効なときしか通らない／(着値, 添字) の最良は有効な売り手が1人でもいれば無効な売り手の有無で変わらない。
//   ⇒ 有効な売り手の集合・訪ねる順・各反復で起きること（成約／外す／行を終える）が旧と同じ＝同じ組が同じ順・量・単価で成約する。
// 1a：行を丸ごと飛ばす＝最初の反復が書き込みの前に必ず終わる行（X≦0・NaN か pot≦0・NaN）。どれも買い手だけで決まり、行の始めの値が最初の反復で読む値そのもの。
//   ⚠買い手の容量が尽きた行（capLeft[t]≦0）は飛ばさない＝有効な売り手ごとに potNew を書く（翌月の輸送容量の配分の入力）。
````

## L1055 T `if (!(m.TargetStock + m.LastDemand - m.LastProduced - m.Stock > 0)) { if (MultiNationSim.T`
````
// (1045) C4d   // 物理の不足 xNeed≦0（下の xNeed と同じ式）
````

## L1056 T `if (!(gd.RefPrice * tr[t].r.PriceLevel * exRate[ni] > 1e-9)) { if (MultiNationSim.TimeOn) `
````
// rpT≦1e-9＝xPrice が0の枝（下の rpT と同じ式）
````

## L1057 T `if (!(m.LastDemand > 0) && !(m.LastProduced + m.LastImport < 0)) { if (MultiNationSim.Time`
````
// 需要0＝D·Pow≦0 から P+I≧0 を引く＝xPrice≦0
````

## L1058 T `if (!(budget[t] > 0)) { if (MultiNationSim.TimeOn) CntRowSkipBudget++; if (ts is not null)`
````
// 支払能力0＝pot≦0（この清算の中で増えない）
````

## L1059 T `if (thin && !(capLeft[t] / Math.Max(1e-9, Wg) > 1e-12)) { m.ClearFailLp = lp; continue; }`
````
// ★(130)②買い手の容量が尽きた行＝成約できない（qA の上限）・月の清算の潜在量は読まれない＝回さない。印は走査して成約しなかった行と同じ（上の (130) の注記・否定形＝NaN も回さない）
````

## L1061 T `int rowBase = t * tc; bool hostileRow = natAnyHostile[ni];`
````
// ★(spg) 走査の局所の写し（KmOf・PairRisk の添字の行と、PairRisk の最初の枝＝買い手の国 ni＝tr[t].nation）
````

## L1063 T `double unmetQ = 0;`
````
// ★潜在量は組ごとに1回（作者裁定 2026-09-29 の2）＝この行で「容量で切られた不足」として既に数えた量（同じ不足を次善の売り手で数え直さない）
````

## L1064 T `double baseMul = 1 + c.TransportMargin * adValoremRev;`
````
// 距離0・危険0の運賃の倍率（lbMul と同じ評価順＝(1＋TM·adV)＋楔）
````

## L1065 T `double lbMul = baseMul + Math.Min(wedge, wedgeHome);`
````
// 昇順の打ち切りの下界の倍率（真の下界＝運賃革命の従価割引込み・旧の式そのもの）
````

## L1066 T `double lbMulCheap = cheapG ? lbMul - c.TradeBiasStrength : lbMul;`
````
// ★(471) −1 の売り手の楔（−s）を含めても真の下界のまま。使うのは〈自分以後に −1 の売り手がいる位置〉だけ（旗 0・−1 の売り手のいない財・最後の −1 の売り手より後は旧の式）
````

## L1067 T `int candN = 0, resS = headS, resPrev = -1;`
````
// 候補の数／次に調べる売り手（打ち切り位置）とその手前の生存売り手
````

## L1069 T `bool keepBest = false;`
````
// (a)：前回の best/second をそのまま使う
````

## L1070-1073 W 直後 `bool dealConstStale = true;`
````
// ★(335) 最良が変わらない反復（成約の直後に最良が有資格のまま＝keepBest）で値が変わらない量（単価 unitA・最良の売り手・買い手と売り手の価格の基準・
//   運賃・着値の分母・関税・港湾料・保険料・払い手の1単位の支払い・価格静止の冪）は、最良と次善が決まり直した反復（dealConstStale）でだけ求める。
//   式と評価順は旧のまま。入力は全て、最良と次善（bestA・bestPos・secondDelA）・この行の定数（t・lp・g・ni）・この清算で不変の表
//   （tr・exRate・tar・portOwner・underwriters・候補表の candF・距離の印 kmGen/kmLand）だけ＝成約で動く量（在庫・容量・予算・LastImport・LastExport）は読まない。
````

## L1075 T `double unitA = 0, rpT = 0, powVal = 0, sellAccB = 0, rpS = 0, frA = 0, sA = 0, dutyA = 0, `
````
// sellSubA＝★(471) この成約の売り手の奨励率（0＝なし）
````

## L1077 T `bool dealtRow = false;`
````
// この行で1件でも成約したか（成約しなかった行に印＝ClearFailLp）
````

## L1078 T `int guard = 0; var tsWhy = Instruments.TsExit.None; bool yRemoved = false;`
````
// (1036) 計器 C4b：行の終わりの理由（ts が null のときは書き込みだけで読まない）
````

## L1079 T `if (ts is not null) ts.Scan(tr, t, lp, left, capLeft, baseMul, wedge, duty, sellCheap, cor`
````
// (1003) 計器 C2：走査に入る行の売り手の表を最初に当たった門で数える
````

## L1082 T `if (MultiNationSim.TimeOn) CntRollIters++;`
````
// ★計器
````

## L1083 T `if (++guard > RolloverGuardMax) { tsWhy = Instruments.TsExit.Guard; break; }`
````
// 停止保証
````

## L1086 T `dealConstStale = true;`
````
// ★(335) 最良と次善が決まり直す＝下の反復不変の値を求め直す
````

## L1087-1087 W 直後 `bestA = -1; bestPos = -1; bestDelA = double.MaxValue; secondDelA = double.MaxValue;`
````
// (b) 候補表から最良と次善を引き直す（(着値, 添字) の辞書式＝候補表の並び順に依らない）
````

## L1095-1095 W 直後 `int s2 = resS, prevS = resPrev;`
````
// 打ち切り位置から同じ規則で走査を続ける（初回は headS から＝旧の走査そのもの）
````

## L1097-1098 W 直後 `var sellSpan = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(sellers);`
````
// ★(spg) 着値の充填の高速化（値は同じ・読む順も同じ＝ビット恒等）：距離と危険料の表の当たり（KmOf・PairRisk の最初の枝）をここで読み、外れのときだけ関数を呼ぶ（表の書き方は同じ）。
//   州の表 tr・距離と危険料の表は局所関数と比較の匿名関数が捕まえる＝閉包の欄＝この走査の間に差し替わらない参照と定数を局所へ写す。同じ負荷で並べた 1 種 120 四半期で行の段 −18%。
````

## L1104 T `{`
````
// ★連結リスト圧縮：left は財の清算内で単調減少＝尽きたら戻らない。外すのは旧走査でも必ず continue した
````

## L1105-1105 W 直後 `if (MultiNationSim.TimeOn) CntSkips++;   // ★計器`
````
//   純no-opだけ＝訪問集合・順序・打ち切りは不変（ビット恒等）。
````

## L1106 T `if (MultiNationSim.TimeOn) CntSkips++;`
````
// ★計器
````

## L1114 T `{`
````
// ★容量切れの売り手も同じく外す（2026-09-26）：capLeft は清算の中で減る一方（成約ごとに qA×Wg＞0 を引く）＝一度尽きたら
````

## L1115-1115 W 直後 `if (MultiNationSim.TimeOn) CntSkips++;   // ★計器`
````
//   以後この財の全ての買い手で必ず continue する純no-op（旧＝財をまたいで全ての買い手・全ての反復で踏み直していた）。
````

## L1116 T `if (MultiNationSim.TimeOn) CntSkips++;`
````
// ★計器
````

## L1121-1123 W 直後 `double selP = sel.Price;`
````
// 昇順の打ち切り。★1b：下界 Price·lbMul≦着値（浮動小数でも成り立つ＝旧の打ち切りが頼る不等式と同じ）と価格の昇順から、
//   Price·lbMul≧lp の位置から先は全員無効。旧が lp より先まで走るのは有効な売り手が候補表に1人もいない（bestDelA≧lp）ときだけで、
//   そのとき余分に訪ねるのは全員無効＝有効な売り手がいる間は bestDelA<lp なので打ち切りの位置は旧と同じ。
````

## L1128 T `if (restrict && member[s2] != rowStamp) { if (MultiNationSim.TimeOn) CntScopeWalk++; prevS`
````
// ★(403) 覚えに無い売り手は見ない（生きている売り手なので prevS を進める＝1c と同じ手）
````

## L1129 T `if (MultiNationSim.TimeOn) CntScanSteps++;`
````
// ★計器（各売り手は1行につき1回だけ訪問）
````

## L1132 T `if (cheapG && sNat != ni) wS2 -= sellCheap![sNat];`
````
// ★(471) 越境の −1 の売り手は着値の楔が s 下がる
````

## L1133-1134 W 直後 `if (selP * (baseMul + wS2) >= lp) { if (MultiNationSim.TimeOn) CntWedgeSkips++; prevS = s2`
````
// ★1c：売り手ごとの下界 Price·((1＋TM·adV)＋楔)≦着値 で無効と分かる売り手（関税・穀物法で閉じた外国の売り手）は、距離と危険料を引かずに飛ばす。
//   ⚠生きている売り手なので prevS を進める（進めないと上の連結リストの付け替えが壊れる）。打ち切りの位置は min(bestDelA, lp) で旧と同じ。
````

## L1136 T `double lbAud = double.NaN;`
````
// 試験の監査のときだけ使う（下界の着値）
````

## L1138 T `{   nEvalLB++;`
````
// (1036) 評価した件数（台帳）
````

## L1139-1139 W 直後 `double kmL = LbKmOf(t, sNat);`
````
// ★(1029) 売り手の国の最短距離で作った下界（fac2 と同じ順の式・km＝最小・risk＝0・bb＝0）が着値≧lp なら、真の着値も≧lp＝無効な売り手＝充填せず飛ばす（break にしない・prevS を進める＝1c と同じ）
````

## L1147 T `if (MultiNationSim.TimeOn) CntFills++;`
````
// ★計器（着値の計算）
````

## L1149 T `int ix = rowBase + sn;`
````
// KmOf・PairRisk と同じ添字（買い手 t の行・売り手 sn の列）
````

## L1151 T `if (km2 >= 0) kmGenL[ix] = kmGL; else km2 = KmOf(sn, t);`
````
// ★(spg) KmOf の当たりの枝そのもの（外れは KmOf が求めて表に書く）
````

## L1152 T `double risk2 = 0;`
````
// ★(spg) PairRisk の最初の2つの枝（買い手の国に敵が無い＝0・表に当たり＝その値）。外れだけ PairRisk を呼ぶ
````

## L1157 T `double fac2 = 1 + mar2 + wS2 + bb2;`
````
// 着値の倍率（段3-1＝売り手の受取を割り戻す分母）
````

## L1159 T `if (lbAuditOn && !double.IsNaN(lbAud)) LbAudit(lbAud, del2, lp, t, sn);`
````
// (1024) 計器 K1：着値≧自州価格の充填（無効な売り手・NaN は数えない）
````

## L1163 T `if (del2 < bestDelA) { nBest++; secondDelA = bestDelA; bestDelA = del2; bestA = s2; bestPo`
````
// 新しく訪問した売り手は候補表の誰よりも添字が大きい＝旧の厳密比較と同じ
````

## L1173 T `if (bestA < 0 || !(lp > bestDelA))`
````
// 否定形＝NaNは取引しない
````

## L1175-1175 W 直後 `if (restrict && capLeft[t] > 1e-12 && budget[t] > 1e-12) { restrict = false; scopeFell = t`
````
// ★(403) 覚えの売り手が尽きた（売り手の在庫・容量が無い・着値が合わない）＝全ての売り手を探し直す（足す分だけ。覚えは先に当たる相手であって、買えない口実ではない）
````

## L1188-1189 W 直後 `xPriceOn = rpT > 1e-9 && unitA > 1e-9;`
````
// ★価格振動の根②（2026-09-07・2026-09-08 点火＝旗 TradeBuyerSolvesAtUnitPrice は 2026-09-26 に焼き込み）：買い手の静止点を〈実際に払う単価 unitA〉で解く
//   （売り手側 yPrice と同じ物差し）。旧式＝最良の着値 bestDelA は、単一供給では unitA=lp より安い価格で解く＝過剰発注→閾で0の bang-bang だった。
````

## L1191 T `if (xPriceOn) powVal = Math.Pow(rpT / unitA, twoEps);`
````
// 価格静止の量の冪（旧は反復ごとに同じ入力で呼んでいた）
````

## L1193 T `if (c.IsolationExportWeight > 0) sellAccB *= IsolationExportFactor(tar[siA], c);`
````
// ★鎖国の対称化（高関税レジーム＝輸出側も閉じる・0＝恒等）
````

## L1197-1200 W 直後 `crossA = siA != ni;   // 同国取引は輸入の統計と関税の基礎に数えない（国境の税）`
````
// ★段3-1（econ-07/B21）：売り手の受取＝次善の着値（単価 unitA）を最良の売り手の着値の倍率（1＋運賃＋楔＋封鎖）で割り戻した積出し価格。
//   旧＝単価を丸ごと売り手に払った＝輸入国の関税・穀物法と影の運送（従価の運送の楔・危険料）が外国の売り手の収入になっていた
//   （関税を上げるほど輸出国への支払いが増える＝帰着が逆）。関税と穀物法の分は通関で輸入国の国庫へ・影の運送は誰にも払わない
//   （捌き手の商人が国内で売る値との差として残る）・運賃は積出し価格に掛かり船の持ち主へ。
````

## L1201 T `crossA = siA != ni;`
````
// 同国取引は輸入の統計と関税の基礎に数えない（国境の税）
````

## L1202 T `sellSubA = cheapG && crossA ? sellCheap![siA] : 0.0;`
````
// ★(471) 越境の −1 の売り手の奨励率（着値の候補表 candF に入れた −s と同じ値）
````

## L1205 T `seaA = !LandNow(t * tc + snA);`
````
// 港湾料と保険料の率（海路の成約だけ）。★(335) KmOf(snA, t) が書いた添字（買い手 t の行・売り手 snA の列）
````

## L1208 T `costA = sA * (1 + dutyA + frA + portT + portS + premA) / exRate[ni];`
````
// 払い手が1単位に払う額（積出し価格＋関税＋運賃＋港湾料＋保険料・自国通貨＝A7）
````

## L1209 T `if (sellSubA > 0) costA = sA * (1 + dutyA + frA + portT + portS + premA - sellSubA) / exRa`
````
// ★(471) 買い手の実際の支払いは積出し価格の (1−s)（差は売り手の国庫が出す）
````

## L1210 T `if (ts is not null) ts.Repick(m, tr[t].access, gd.RefPrice, tr[t].r.PriceLevel, exRate[ni]`
````
// (1045) C4d：決まり直した反復の旧の X と B-b の X
````

## L1212-1212 W 直後 `double xPrice = xPriceOn ? m.LastDemand * powVal - (m.LastProduced + m.LastImport) : 0.0;`
````
// --- 買い手 X（§1-2）：価格静止と物理の2腕 min（低すぎる着値で静止点が無い穴を X_need が塞ぐ）---
````

## L1217-1217 W 直後 `double yPrice = rpS > 1e-9 ? (msA.LastProduced + msA.LastImport) * unitA / rpS - msA.LastD`
````
// --- 売り手 Y（§1-3）：u が高いほど地元を絞って出す（固定点＝現在の輸出率）---
````

## L1219 T `double Y = sellAccB * Math.Max(0, Math.Min(yPrice, left[bestA]));`
````
// 物理上限＝avail（=Stock−TargetStock・left が消化を追う）
````

## L1221 T `pot = Math.Min(pot, budget[t] / Math.Max(1e-12, costA));`
````
// 支払能力（捌き手の貯蓄）
````

## L1224 T `if (ts is not null) ts.Iter(X, Y, left[bestA], budget[t] / Math.Max(1e-12, costA), Math.Mi`
````
// (1045) ガード終わりの内訳（反復ごとの縛り）
````

## L1225-1227 W 直後 `if (pot > 0)`
````
// 潜在量（容量で切る**前**＝θ/T4 の分母）＝成約した量＋容量で切られた不足。★不足は組ごとに1回（作者裁定 2026-09-29 の2）：
//   旧＝切られた不足を次善の売り手ごとに数え直した（同じ不足が売り手の数だけ重なる＝思想⑨）。
//   新＝この売り手で切られた分のうち、この行の不足（X）でまだ数えていない分だけを足す（行の潜在量は X を超えない）。
````

## L1232 T `double potBefore = Instruments.On ? potNew[t] : 0.0;`
````
// ★(434) 計器（読むだけ）
````

## L1233 T `if (potW != 1.0) { potNew[t] += (doneQ + newUnmet) * Wg * potW; potNew[snA] += (doneQ + ne`
````
// ★(434) ①：番の標本の行は N 倍（両端）
````

## L1235 T `if (Instruments.On) Instruments.ScopePot(this, nations[ni].World, scopeCls, scopeThr, (don`
````
// ★(434) 計器（読むだけ）
````

## L1240 T `if (!(X > 1e-12)) { tsWhy = dealtRow ? Instruments.TsExit.Dealt : xPrice <= xNeed ? Instru`
````
// 買い手が満ちた＝この財は終了
````

## L1241 T `if (capLeft[t] <= 1e-12 && !(X - unmetQ > 1e-12)) { tsWhy = Instruments.TsExit.CapMid; bre`
````
// 買い手の容量が尽き、不足は全て数えた＝この行は終わり（以後の売り手は数え直しになるだけ）
````

## L1242 T `if (!(budget[t] > 1e-12)) { tsWhy = Instruments.TsExit.Budget; break; }`
````
// 払い手の支払能力が尽きた（この清算の中で増えない）
````

## L1243-1243 W 直後 `yRemoved = true; if (ts is not null) ts.IterRemove();   // (1045)`
````
// 売り手側の事情（Y=0/容量0/在庫0）＝次善へ回る（旧＝一時スキップの印 skipS[bestA]）＝候補表から外す
````

## L1244 T `yRemoved = true; if (ts is not null) ts.IterRemove();`
````
// (1045)
````

## L1248-1248 W 直後 `if (MultiNationSim.TimeOn) CntDeals++;   // ★計器`
````
// ---- 記帳（払い手が清算所へ払い、売り手は財の清算の終わりに④で受け取る。運賃は船の持ち主へ・関税は国庫へ）----
````

## L1249 T `if (MultiNationSim.TimeOn) CntDeals++;`
````
// ★計器
````

## L1251 T `if (!thin && dealtN < scopeK)`
````
// ★(403) 最初の清算で相手にした売り手を順に覚える（重複なし）
````

## L1257 T `double vA = qA * sA;`
````
// 積出し価格の額（金建て）
````

## L1258 T `double frG = vA * frA;`
````
// 運賃（金建て）
````

## L1263 T `if (c.DiffusionWeight > 0 && crossA) AccumulatePairFlow(siA, ni, vA, nn);`
````
// ★段7：伝播のペア記帳（国際取引のみ・0＝不読＝恒等）
````

## L1264 T `if (crossA) AccumulateDiscovery(nations, c, siA, ni, g, vA);`
````
// ★段2A：発見の伝わりの記帳（その財を運び手に持つ行＝解禁済みの国からまだの国へ）
````

## L1265 T `double subV = sellSubA > 0 ? vA * sellSubA : 0.0;`
````
// ★(471) 輸出奨励金（金建て）＝積出し価格の額×s
````

## L1266 T `double payA = sellSubA > 0 ? (vA - subV + frG) / exRate[ni] : (vA + frG) / exRate[ni];`
````
// 清算所へ（輸入代金＋運賃・買い手の通貨）。★(471) 奨励金の分は買い手が払わない
````

## L1267 T `double dutyPay = vA * dutyA / exRate[ni];`
````
// 国庫へ（関税と穀物法・買い手の通貨）
````

## L1268 T `double feePay = vA * (portT + portS + premA) / exRate[ni];`
````
// 清算所へ（港湾料と保険料・買い手の通貨）＝受け手へは清算の終わりに
````

## L1270 T `double recvA = vA / exRate[siA];`
````
// 売り手の受取（売り手の通貨）
````

## L1271 T `double subSell = 0, recvEff = recvA;`
````
// ★(471) 奨励金（売り手の通貨）・売り手が清算所から受け取る額＝満額−r で払えなかった不足（売り手が食う）
````

## L1275 T `double subPaid = subSell * nations[siA].World.FiscalFundingRatio.Value;`
````
// 売り手の国庫が実際に出す額（r の分だけ）
````

## L1281 T `fxIntended += sellSubA > 0 ? recvA - subSell - payA : recvA - payA;`
````
// 為替の換算の差（運賃の受取は清算の終わりに足す）。★(471) 奨励金の分は売り手の国庫から清算所へ入る
````

## L1283 T `if (portS > 0) { double rS = vA * portS / exRate[siA]; portRecv[snA] += rS; fxIntended += `
````
// 積出し港の持ち主は自国の通貨で（換算の差は台帳へ）
````

## L1286 T `{`
````
// ★(1097) 段 R：運賃のうち線路の分＝端ごとの陸の脚の換算 km×線路の割合 ρ÷換算 km（海経由＝E÷km・陸直行＝K÷(K_a＋K_b)）＝州の受け皿へ・残りは船の持ち主へ
````

## L1290 T `if (!(rS >= 0)) rS = 0; if (!(rB >= 0)) rB = 0;`
````
// 否定形＝NaN は線路の分にしない
````

## L1295 T `if (Instruments.On) Instruments.ScopeDeal(this, nations[ni].World, nations[siA].World, sco`
````
// ★(403) 計器（読むだけ）
````

## L1296 T `if (Instruments.On) Instruments.TradeDeal(this, nations[ni].World, nations[siA].World, tr[`
````
// ★(380) 輸送の段0 の計器（読むだけ）・★(385) 運賃の配りの比を売り手側・買い手側の国で添える
````

## L1297 T `if (ts is not null) ts.Deal(crossA);`
````
// (1003) 計器 C2：この行の成約が越境か国内か
````

## L1298 T `if (buyDear > 0) paySub[t] += vA * buyDear / exRate[ni];`
````
// 売買方針（高く買う）＝積出し価格×楔（旧＝数量×表示用の平均×楔＝R6）
````

## L1299-1301 W 直後 `if (crossA) { importVal[ni] += vA + frG; impByGood[ni][g] += vA + frG; exportVal[siA] += v`
````
// ★2026-09-27（回4-1・項目12①・新1）：輸出の統計も輸入と同じ「国境を越えるか」の1本で数える。旧＝総取引額（買い手側と売り手側の両方に積む）
//   から輸入額を引いて輸出額にしていた＝同じ国の州どうしの取引が2回入り、輸出額＝本当の輸出＋国内の州間取引の2倍だった。
//   ★段3-1：輸出＝積出し価格（FOB）・輸入＝積出し価格＋運賃（CIF）＝史実の貿易統計の慣行（旧＝どちらも単価＝次善の着値）。
````

## L1303 T `if (crossA) { partnerBal[ni] += partnerStd[siA] * vA; partnerTot[ni] += vA; partnerBal[siA`
````
// ★(210) 相手の本位（買い手と売り手の両方）
````

## L1304-1305 W 直後 `if (seaA) { tr[t].r.LastPortThroughput += vA; tr[snA].r.LastPortThroughput += vA; }`
````
// ★2026-09-27（回4-1・項目12②）：港の取扱高は海路の成約だけ（この組の着値を決めた経路＝KmOf(snA, t) が書いた向きの印）。
//   陸路の直行は港を通らない。同じ国の沿岸の海路（英のニューカッスル→ロンドンの石炭）は積む＝国境でなく経路で分ける。
````

## L1310-1310 W 直後 `if (LandNow(t * tc + snA) || LandNow(snA * tc + t))   // ★(335) 添字の並びを入れ替えた（どちらの向きの印も読む）`
````
// ★陸路可視化（2026-08-31）：この対の最短が陸直行なら、両端の州へ「陸路の最大相手」を記帳（純テレメトリ・地図が実経路を描く）
````

## L1311 T `if (LandNow(t * tc + snA) || LandNow(snA * tc + t))`
````
// ★(335) 添字の並びを入れ替えた（どちらの向きの印も読む）
````

## L1316-1316 W 直後 `capLeft[t] -= qA * Wg; capLeft[snA] -= qA * Wg;`
````
// ---- 容量の簿記 ----
````

## L1318 T `if (capLeft[t] <= 1e-12) { tsWhy = Instruments.TsExit.CapMid; break; }`
````
// この買い手は今清算これ以上運べない
````

## L1319-1319 W 直後 `if (!(left[bestA] <= 1e-12) && !(capLeft[snA] <= 1e-12)) keepBest = true;`
````
// 最良が有資格のまま（旧の走査の資格判定そのもの＝否定形の NaN も同じ側）なら (a)、外れたら (b)
````

## L1323 T `if (ts is not null) ts.Exit(tsWhy);`
````
// (1036) 計器 C4b
````

## L1324 T `if (!thin && dealtN > 0) { var keep = new Region[dealtN]; Array.Copy(dealtTmp, keep, dealt`
````
// ★(403) 覚え＝最初の清算で相手にした売り手（先の K 人）
````

## L1325 T `if (Instruments.On) { Instruments.ScopeRow(this, nations[ni].World, scopeCls, dealtRow, sc`
````
// ★(403) 計器（読むだけ）・(1024) K1 cscx_s
````

## L1326 T `if (!dealtRow) m.ClearFailLp = lp;`
````
// ★走査して成約しなかった＝この自州価格を印に（月の清算で、これを超えて上がるまで眠る＝上の thin の注記）
````

## L1328 T `costC[CostLedger.ClearingFills] += nFill; costC[CostLedger.ClearingSkipsLB] += nEvalLB;`
````
// 計算量の台帳（診断）：この財の着値の充填
````

## L1329-1332 W 直後 `for (int t = 0; t < tc; t++)`
````
// ---- 財の清算の終わり：売り手の受取を④の持分で分ける（段3-1・C4）----
//   旧＝成約ごとに受取の半分（係数 ExportRevenueToProducers）を生産者の持ち主の貯蓄へ直接・残りは国の全POP の貯蓄比（Apply）＝賃金分が無く Earned を通らなかった。
//   新＝州×財ごとに1回（成約あたりは O(1) の足し算だけ）：越境の分の仲介料（MerchantTradeMargin）を州の商人へ・残りを④の持分
//   （地代→持ち主・国営持分→国庫・賃金→労働）＝国内の売上と同じ分け方で Earned を通す（所得・課税の基数）。生産者のいない在庫は捌き手の商人へ。
````

## L1341 T `{`
````
// ★(471) 輸出奨励金＝売り手の国庫→清算所（売り手の通貨）。直後の PaySales が受取と一緒に④の持分で分ける
````

## L1350 T `if (swSec is not null) TimeClearTicks += swSec.ElapsedTicks;`
````
// ★計器：最後の財の清算ループ（旧は足していなかった）
````

## L1352-1353 W 直後 `for (int t = 0; t < tc; t++)`
````
// 容量律速（LastTradeThrottle＝1未満なら鉄道/船/港が交易を絞っていた）と潜在量（LastTradePotential）＝読み手は州の輸送の容量の取り分（Transport.ShareBasis）・
//   輸送の目標の混雑（Transport.Step）・港の拡張（MultiNationSim.StepPorts）・貿易タブ。★(130)①：四半期の最初の清算（眠る行が無い）だけが書く。
````

## L1357-1358 W 直後 `double potential = potNew[t];`
````
// ★律速中は積載自体が絞られているので、容量で切る**前**の潜在量（pot·W・§2-3）で測る
//   （絞った後の量で割ると必ず1.0付近に戻ってしまう）。
````

## L1363 T `tr[t].r.LastTradePotential = potential;`
````
// ★T0（輸送doc・2026-08-13）：比だけでなく**絶対量**を残す
````

## L1367-1369 W 直後 `freightPool += PayRailFreight(nations, tr, tc, railRecv, exRate, ref fxIntended);   // (10`
````
// ---- 清算の終わり（段3-1）：運賃→船の持ち主／補助→払い手／関税→国庫（通関）／輸入代金と運賃→清算所 ----
//   受け取りを先に・払いを後に（払い手の支払能力は清算の始めの貯蓄で数えた＝この清算の受け取りは使っていない）。
//   運賃＝船腹の比で各国の船の持ち主（船を買う商人＝Transport.BuyToward）へ頭数で。
````

## L1370 T `freightPool += PayRailFreight(nations, tr, tc, railRecv, exRate, ref fxIntended);`
````
// (1097) 段 R：州の線路の運賃（受け皿が 0 の州は何もしない＝旗 0 は 1 件も払わず 0 を返す）・受け手の居ない分は船の持ち主へ戻す
````

## L1375 T `if (Instruments.On) Instruments.TradeFreightReceived(this, nations[i].World, freightPool *`
````
// ★(380) 輸送の段0 の計器（読むだけ・金建て）
````

## L1379-1379 W 直後 `for (int t = 0; t < tc; t++)`
````
// 港湾料→港の持ち主・保険料→輸入国の引受手（段3-4・C10＝上の成約の時点で捌き手が清算所へ払った分・各自の通貨＝所得を通す）
````

## L1387 T `var w0 = nations[tr[t].nation].World; if (Instruments.On) Instruments.CearnImportPayRegion`
````
// (863) 計器：払いの段の行の州（州をまたぐ払いの数え）
````

## L1388 T `if (paySub[t] > 0 && payerOf[t] is { } ps) World.Transfer((w0, null), (w0, ps, null), payS`
````
// 売買方針の補助＝国家の支払い率 r の分だけ（区分 Subsidy・作者裁定 Q14）
````

## L1390 T `{`
````
// ③手形の振り出し＝貯蓄（補助の後）で足りない分だけ自国の銀行で割り引く（払いの前＝関税と代金を満額払える）
````

## L1394 T `if (payTariff[t] > 0 && payerOf[t] is { } pt) w0.LastTariffRevenuePerClearing += World.Tra`
````
// 関税と穀物法＝輸入者から通関の時点で（econ-07）
````

## L1395 T `if (payHouse[t] > 0 && payerOf[t] is { } pp) World.Transfer((w0, pp), (null, null, null), `
````
// 輸入代金と運賃＝清算所へ（国境をまたげば世界の台帳へ・同じ国の州どうしは台帳で打ち消す）
````

## L1397 T `Cost[CostLedger.ClearingKmCompose] += nKmComp; Cost[CostLedger.ClearingKmRaw] += nKmRaw;`
````
// (1097) 計算量の台帳：距離の表の組み直しと素の計算（件数を読む処理はシミュの中に無い）
````

## L1398 T `if (Instruments.On) Instruments.CearnImportPayRegion(null); ts?.End(Cost[CostLedger.Cleari`
````
// 為替の換算の台帳（共有層＝移し方の1本が書く国境をまたぐ払いと同じ1本・段3-3）
````

## L1403 T `w0.LastExportValue = exportVal[i];`
````
// ＝ExportsByGood の和（同じ成約を同じ条件で積む）
````

## L1404 T `w0.TradePartnerStandardBalance = partnerTot[i] > 1e-12 ? partnerBal[i] / partnerTot[i] : 0`
````
// ★(210) 取引の相手の本位の差（越境の成約が無い清算は0＝相手の過半が無い）
````

## L1405-1406 W 直後 `if (tar[i] < 0 && exportVal[i] > 0)`
````
// ダンピングの輸出補助（負の関税）＝国庫→輸出を捌いた州の商人（越境の輸出の受取の比）・国家の支払い率 r の分だけ・関税の純額から減算。
//   旧＝全州の商人の頭数で等分・輸出額は単価の和・TariffRevenueRate（削除）を掛けた。
````

## L1416-1416 W 直後 `if (transitUses is { Count: > 0 } && c.TransitTollShare.Value > 1e-12)`
````
// Stage C：トランジット通行料＝利用国の国庫から港所有国の国庫へ（運河通行料と同じ台帳作法・両建てで保存）。
````

## L1424 T `double amt = c.TransitTollShare.Value * (r.LastPortThroughput - (portStart.TryGetValue(r, `
````
// 当清算ぶんの差分（四半期累計に掛けない）
````

## L1430-1433 W 直後 `foreach (var k in order)`
````
// 利用国の国家の支払い率 r の分だけ払う（2026-09-28 段2-1＝旧は利用国ごとに国庫の残り÷請求の合計＝この場所だけの率）。
//   払えない分だけ通過を止める（作者裁定 Q6）は未実施（量を減らす側＝清算の経路の変更）。
// ★段3-3（2026-09-30）：取扱高は金建て（積出し価格）＝利用国の通貨へ換算して払い、港の国は自国の通貨で受け取る（移し方の1本＝為替の換算の台帳へ）。
//   旧＝金建ての額を両国の通貨で同じ額（名目 1:1）。国庫の出入りと台帳は移し方の1本が書く（区分は払いが その他の支出・受け取りが その他の収入）。
````

## L1441 T `sc.Release(tc, nn, gc);`
````
// ★(347) 作業領域が参照を握り続けない
````


## (1485) c161tb
- StepBilateral の rg0（Discovery.RailTransport(W0.Discovered)）は旗 RailByRegion 0 の枝だけの門（陸の運び賃に線路の率を掛ける・自国の発見）。Transport.RailBuyGate（線路の財と機関車を買う門・世界の発見の和）とは別の門＝式は変えず注だけ足した。既定（RailByRegion 1）の枝は発見の門を読まない（州の線路の実物の率 φ）。

## (fx/shipmarket) 船は海では自分で走る（枝 fx/shipmarket・設計 root1230_shipmarket.md 版 2 §5-5・AI の推奨・確認待ち・2026-12-30）
- 旧：船の 5 財は海でも重さ 6 の荷で、両端の国の船の力を使い、海の残りが 0 の清算では買えず、着値に重さの割増が全部の距離に付いた。
- 新：海の重さ（Catalog.SeaWeight）を船だけ 0 にし、海の残りの判定・1 単位の時間・海の潜在量・海の着値の割増が読む。陸の道・内陸の脚・陸の潜在量・財の並び（値段÷重さ）は重さ 6（TransportWeight）のまま＝並びまで 0 にすると、船が先頭へ移って有限の予算を先に使う。
- 回航の費用は今の運賃がそのまま表す：乗組（月 0.039）と減り（月 0.0325）で 1 万 km 2.26 か月＝船の値段の 9.9%、運賃は 10%〔計算〕。新しい係数は無い。
- 海が開いているか（SeaOpen）は、重さ 0 の財では残り 0 でも真。凍った港の番号の残りを 0 から −1 に替え、船にも閉じる。
- 道の選び（KmScratch.ShipPair）：ほかの財は海と陸の換算 km の短い方。船は 1 km の費用が海と陸で違うので、着値の割増の安い方（同じ値なら km の選び）。換算 km の表 Km と道の印 Land は財を問わず 1 枚なので、船の 5 財だけ、分けて控えた海の km と陸の km から毎回組む。
- 着値の下界は、船では重さの割増を 0 で数える。元の下界（全部の km に割増）は船の海の着値を超え、買える売り手を飛ばす。
- 船は、海で通らなかった荷の控え（AddCut）に入れない。残りが尽きて切られる事が無いため。

## (fx/freightcost) 船と港が数える海の荷を、実の荷の四半期の平均にする（枝 fx/freightcost・設計 root1230_freightcost.md 版 2 の段 1・AI の推奨・確認待ち・2026-12-30）
- 旧：海の潜在量・海の運び・通らなかった荷は四半期の最初の清算だけが書き、4 四半期に 1 回だけ探す行の荷を 4 倍（potW）で足した。4 倍は〈全部の行を探す世界の荷〉の見積もりとして (434) で入れた物（当時は港の潜在量を全数の走りに合わせるため）。番でない行の荷は、その四半期には 1 つも動かない＝船と港の設備は実の荷の約 2 倍を目標にしていた〔測：種 901・4 倍込み÷実の荷 1.9〜2.2〕。
- 新：海は 1 倍。1 回目の清算が書き直し、2・3 回目は 平均＋(今の荷−平均)÷回の番号（MeanOf）。欄は増えない。休眠の倍は陸の潜在量だけに残る（鉄道・別の線）。
- 2・3 回目の通らなかった荷も同じ式で数える（旧は計算量のため数えずに飛ばした）。数えないと、望む荷が船の x 倍の時の平均が (x＋2)÷3 倍に見え、足りない国の船の注文が約 1/3 になる。
- 通らなかった荷は、どちらの側も自分の国の船が尽きた時だけ立てる。旧は、買い手の側だけがこの決まりで、売り手の側は相手の国の船だけが尽きた荷も立てた。1 回の航海に両端の国の船が要るので、相手の国の船が足りない荷は自分の船を増やしても動かない。両方が足りなければ両側に立つ＝どちらも作り始める。
- 欲しい量と予算は、船の余る国の売り手も安い順に使う（立てるのは船の尽きた国の分だけ）。船の余る売り手を選びから外す書き方は落とした：買い手の船が在れば安い売り手から来る荷の分まで、船の尽きた高い売り手の側に架空の荷として立つ（盤 S26）。
- 先月の相手だけの探し→全部の見直し、の順で同じ売り手を 2 度控えない（AddCut の seen）。買い手の国の海が使えず、両側ともう立てられない行は、残りの運べない組の着値を計算しない（cutFull＝成約も潜在量も同じ）。
- 船の訳で 1 つも届かなかった行には、値段の印（ClearFailLp）を立てない：船の力は月ごとに満ちるので、値段が上がらなくても次の月に買える。印を立てると、2・3 回目の通らなかった荷にも入らない。
- 律速率は最初の清算だけが書くまま（眠りの行を起こす合図）。計器 capskip_s の今までの重さの列は、4 倍と、売り手の側に相手の国の船だけが尽きた荷も入る事を、前の木のまま残した＝前の木と比べられる。
- 比べて落とした形：〈海が尽きた月を平均に入れない〉は、2・3 か月目だけ足りない国の不足が見えない（1 か月目の荷は 2・3 か月目より小さい）。〈1/3 ずつ直す〉は四半期をまたぐならしになる。
- 残る片寄り〔計算〕：月の頭の船の注文は、2 か月目は 1 回目だけ・3 か月目は 2 回の平均を読む。1 回目の重みが .61 になり、1 回目が小さい年は目標が平均より数 % 低く出る。

## (fx/shipbuy3) 国をまたぐ海の荷を、両端のどちらの国の船でも運べるようにする（枝 fx/shipbuy3・設計 root1230_shipbuy.md 版 2・AI の推奨・確認待ち・2026-12-30）
- 旧：国をまたぐ荷 1 つに、両端の国の船が両方とも要った。片方の国の船が尽きると、もう片方が空いていても通らない。世界の和では船が足りる年代でも荷の 23〜27% が通らず、その約半分〜9 割がこの荷だった〔測から計算・種 901 の 1 本・粗い〕。両端の国の船が両方要る決まりに当たる物は、史実に見つからない。
- 新：両方の国に船が残れば今までどおり半分ずつ、片方だけならその国が両端の分（tT＋tS）を引く。成約の途中で片方が尽きたら、引く端を決め直して続ける。凍った港は残りの番号で先に外す（残り −1 を〈どちらか〉の条件で通さない）。第三の国の船は使わない（国の番号の総なめと、戦時の中立の決まりが要る）。
- 通らなかった荷は、どちらの国の船も尽きた時だけなので、両側に立つ。売り手の側は今までどおり出せた量で締める。買い手の側は行の終わりに 1 度だけ書く：安い売り手の荷が通らずに高い売り手から海で届いた時、買い手の側に〈通った 100〉と〈通らない 100〉の両方が立たないよう、まだ足りない分までに縮める。陸で代えた分は、海で運びたかった荷のまま残す（売り手の側・前の書き方と同じ）。
- 消した物：売り手の国の船が尽きた分だけを分けた SeaOwnW・SeaOwnH、買い手の側と売り手の側で別に選ぶ 2 本立て、買い手の国の海が使えるかの札 buyerSea。
- 運賃：海の荷の分は、引いた船の時間の比でその場で両端の国の受け取りに足し、清算の終わりに船主へ渡す。旧は世界の袋へ入れて船の力の比で配った＝動かない船も受け取り、石炭を運んだ国が茶の運賃を受け取った。袋には陸の荷の運賃と、受け手の居ない国の船が運んだ分だけが残り、配りの比は前のまま（受け手の居ない国は 0）。
- 比べて落とした形：袋のまま〈使った船の時間の比〉で配る（どの国も船の月あたりの受け取りが同じになり、次の線が読む国ごとの得が消える。計器の戻る額も清算の終わりまで決まらない）。陸の荷の袋だけを使った時間の比へ替える（陸の荷を船主が受け取る事の方が誤りで、比を替えても直らない）。
- 助走の間の凍る港の荷は、相手の港の国にも自分の端の分が立つ（季節の外の荷）。相手の州の律速率も助走の間だけ下がる。
