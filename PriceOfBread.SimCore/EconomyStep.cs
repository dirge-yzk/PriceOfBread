namespace PriceOfBread.SimCore;

/// <summary>
/// 単一地域の月次経済ステップ。§9-A（市場）＋§9-B（消費）＋§9-C（所得）＋多段チェーン（§2.4）
/// ＋労働配分（§9-D 的）＋資本・建設（CapitalEnabled 時）。
/// 売上は「実際に支払われた額」から積む（pop消費＋工場の投入支払い＋投資支払い）ので支払い＝受取で厳密保存。
/// 資本：工場能力＝min(労働能力, 資本×生産性)。利潤の出る工場が所有者貯蓄から機械・セメントを買って資本を積む
/// （都市化は資本蓄積＝工業化の速度に縛られる）。RGO（原料）は土地労働ベースで資本制約なし。
/// </summary>
public static class EconomyStep
{
    private const double Eps = 1e-9;
    private const int ServiceRankCount = 3;                   // 役務の購入優先順位の階層数（下層/中流/上流＝ServiceRank の 0/1/2）

    // 〔履歴 EconomyStep.cs#1〕
    /// <summary>★(spt2) 州ごとの前の月の消費の順（財の Id の列と数）＝NearSort の作業領域（セーブに載らない・無くても同じ結果）。州のクラスに欄を足さない（ConditionalWeakTable＝州が消えれば一緒に消える）。</summary>
    private sealed class ConsumePrevBox { public int[]? Keys; public int N; }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Region, ConsumePrevBox> ConsumePrev = new();

    private sealed class Scratch
    {
        public double[] Produced = [], InputNeed = [], InputTrickle = [], InvestDemand = [], MilitaryDemand = [], RebelDemand = [],
                        Ration = [], EffDemand = [], EffRation = [], ClearPrice = [], Revenue = [];
        public int[] ProducerCount = [];
        public double[] InputCost = [], ProdW = [], EffNeed = [];
        public double[] McOf = [];   // (1575) S08-047 ①供給で求めた mc（生産者ごと・Run の頭で NaN に戻す＝①を通らなかった生産者は④で求め直す）
        public double[]?[] BoughtPrev = []; public double[] LuxCon = [], LuxLam = [], LuxW = [], LuxNeed = [];   // (2242) c347lx 贅沢の割り当ての作業欄：先月の階級ごとの買った量の参照（財ごと）・持ち主ごとの建設と再開の発注の見込み・層ごとの λ・Σw・必需の払い（どれも月ごとに全要素を書く・月をまたいで読まない）
        public double[] SeatZero = [];   // (1842) c250rs 席 0 の再開の注文の元（1 席の能力×採算・生産者ごと・①の前に −1 へ戻す＝−1 は今の DesiredOutput を読む・月をまたいで持たない）
        public double[] OneSeat = [];    // 1 スロットの能力×採算（作り手ごと・①の前に 0 で全要素を書く・①を通らない作り手は 0・月をまたいで持たない）＝民間の建設の望みの〈まだ 1 スロット無い工場の見込み〉が読む
        public double[] SeatsAtPlan = [];   // (2139) c323uh 窓（①）で頭数を書いた席の道の工場の、その時の席の数（他は −1・月をまたいで持たない）＝締めの後の頭数の書き直しが読む
        public double[] TrickleFill = [];   // TrickleFill〔履歴 EconomyStep.cs#2〕
        public int[] EffChosen = [];
        public double[] GateOf = [];   // 生産者ごとの発見の門（Run の頭で全要素を書き、その Run の中だけで読む＝月をまたいで持たない・発見の段の後に古い値を残さない）
        public byte[] Sleep = [];   // Sleep〔履歴 EconomyStep.cs#3〕
        public double[] LaborTotalW = [];
        public double[] TrickleOwner = [];  // 作業配列（持ち主POPごとの発注額の和→充足率）
        public int[] LaborCount = [];
        public double[] LastSupply = [];   // LastSupply〔履歴 EconomyStep.cs#4〕
        public byte[] LwRole = [];         // LwRole〔履歴 EconomyStep.cs#5〕
        public bool[] IsStaple = [], IsService = [];
        public double[] GoodGate = [], DemandGate = [];   // GoodGate〔履歴 EconomyStep.cs#6〕
        public Good[] ConsumeOrder = [];
        public int[] SortSlot = [];    // ★(spt2) 財の Id→今の顔ぶれの位置＋1（NearSort.TryReorder の作業配列・全て 0 のまま返る）
        public Good[] SortBuf = [];    // ★(spt2) 並べ直しの作業配列
        // (2061) c303lb 線 B（台帳 A110）：その月だけの作業の配列（州や国の欄に足さない・セーブに載らない・RentScratch が月ごとに 0 へ戻すか、使う前に全要素を書く）。
        //   Made＝財ごとのその月に作った量・Cleared＝その月にもう清算した財・FillP＝作り手ごとの作った比・ActOut＝作り手ごとの作った量・ActSum＝財ごとの作った量の和（売上の分けの分母）。ActOut と ActSum は、誰も作らなかった財だけ、売上の分けの直前に作り手の規模へ置く（Made は作った量のまま）。
        public double[] Made = [], ActSum = [], FillP = [], ActOut = [];
        public bool[] Cleared = [];
        //   清算の順（BuildClearOrder）：財ごとの作り手の索引（Start・Idx・IdxFill）・輪の財（Cyc）と輪の財の作り手で労働力を買う物（CycProd）・たどりの作業（MarkA・MarkB・InReg・VState・Queue）。
        public int[] Start = [], Idx = [], IdxFill = [], Queue = [];
        public bool[] Cyc = [], CycProd = [], MarkA = [], MarkB = [];
        public Good?[] InReg = [];
        public byte[] VState = [];
        public Good[] ClearOrder = [];
        //   (2129) c321cf 作り手ごとの投入の平らな写し（月の頭に BuildClearOrder が全て書き直す・その月だけ・セーブに載らない）：作り手 pi の投入は InStart[pi]〜InStart[pi+1]（眠りの作り手は空）・InGood＝財の Id・InEq＝作り 1 つあたりの量・InNotSvc＝役務でない財。
        public int[] InStart = [], InGood = [];
        public double[] InEq = [];
        public bool[] InNotSvc = [];
        //   家計の順の取り置き（ReserveFor）：家計の順の位置（PosC）・層ごとの食の 1 回目の届かなかった量（FoodUnmet）と取り置き（Res）・まだ清算していない財の一覧（UGood）。
        public int[] PosC = [];
        public double[] FoodUnmet = [], Res = [];
        public Good[] UGood = [];
        //   家計の買い物の表（HouseholdTable が月の買い物の前に 1 回だけ書く・買う所と取り置きが同じ値を読む）：家計が買う財か BuyOn・財ごとの 1 人あたりの必要 NeedUnit・買い値 BuyBp・値段の因子 BuyPf・割高さ BuyKey（食でない日用の財だけ＝買い値÷参照の値段×値段の因子）。
        public bool[] BuyOn = []; public double[] NeedUnit = [], BuyBp = [], BuyPf = [], BuyKey = [];
        //   日用の財の分け方（DailyBoard が月の頭に書き、DailyDemand が買うたびに動かす）：家計が買う食でない日用の財 DayGood（割高な順・DayN 個）と、財の番号→並びの位置 DayIdx。
        //   層ごと：満ちる財の境 DayB（並びの DayB 番目から後ろが満ちる）・まだ清算していない満ちる財の代金の和 DayCf・同じく満ちない財の重みの和 DayWu。
        public Good[] DayGood = []; public int DayN; public int[] DayIdx = [], DayB = []; public double[] DayCf = [], DayWu = [];
        //   労働力の 2 段（名のある例外 1）：1 段目の比 R1・輪の財の作り手へ 1 段目で売った量 S1・輪の注文 CycOrd・R1On＝その月に 1 段目を置いた。
        public double R1, S1, CycOrd; public bool R1On;
        // PopNorm〔履歴 EconomyStep.cs#7〕
        public double[] F2Rj = [], F2Q1 = []; public int[] F2Pos = []; public double F2HhRec, F2MTot, F2HoldBp, F2CheapUnit;   // F2CheapUnit＝州の安い食の単価（自給で食べた分の値が読む）・(1935) c273ff 食の混ざりの作業欄（セーブに載らない・頭で月ごとに書き直す）：飢饉の守りの留めの単価（籠の主食の格の財の最も高い買い値・主食の格が籠に無ければ籠の最も高い買い値）・財ごとの 1 回目の残り R_j（2 回目の届かない残りを籠の財へ配る重み）・POP×籠の財の 1 回目の欲しい量（POP i の籠の位置 j は i×籠の財の数＋j）・財の Id→籠の位置＋1（籠の外は 0）・州×月の家計の記した食の需要の和と市場の必要の和（計器 f2_s の二重計上の数え）
        // (2104) c315ss 自給を先に：SsF＝作物の財ごとの豊作の余り・SsNp＝主食ごとの N_j′・SsRow＝財ごとに眠りでない行があるか（頭で毎月 0 から書く）・
        //   SsFi＝農家の層・SsL＝要る労働 L*・SsRem＝まだ取っていない量・SsT＝取った量・SsH＝収穫係数 h・SsHh＝ĥ（セーブに載らない作業の欄）。
        public double[] SsF = [], SsNp = []; public bool[] SsRow = []; public int SsFi = -1; public double SsL, SsRem, SsT, SsH, SsHh;
        public double[] FoodKeep = [];   // 〔線 fx/nextfood〕層ごとの、食の外の物を買う前に残す翌月の食の代金（月ごとに書き直す＝セーブに載らない）
        public double[] StapleSelf = [];        public double[] F2N = [], F2M = [], F2Short = [], F2Raw = [], F2R = [], F2Bp = [], F2Avail1 = [], F2CoreSold1 = [], F2CoreDem1 = [], F2Sold2 = [], F2E = [], F2Q = [], F2W = [], F2Tau = [], F2Rho = [], F2D = []; public double F2DSum; public Good[] F2Order = [];   // StapleSubst〔履歴 EconomyStep.cs#8〕・(1714) F2＝食の 2 段の段 1 の作業欄（POP ごと：(1935) 主食の必要 N・市場の必要 M・借りの不足・自給＋届いた量・2 回目の残り R／財ごと：買い値・1 回目の在庫＋産出・中核の売れた量と需要・2 回目の売れた量／2 回目の順／(1718) POP ごとの 2 回目の初めの残り F2Q・2 回目の順の財ごとの配りの割合 F2W／(1909) POP ごとの届かない見込みの分を記せる割合 F2Tau・2 回目の順の財ごとの在庫から届く見込みの割合 F2Rho・POP ごとの今の財の記した需要のうち届く見込みの分 F2D とその和 F2DSum）＝セーブに載らない・月ごとに頭で書き直す
    }
    // 〔履歴 EconomyStep.cs#10〕（主食の交差弾力の冪は計器の列と共に消した・節は残す）
    // 〔履歴 EconomyStep.cs#11〕〔履歴 EconomyStep.cs#12〕〔履歴 EconomyStep.cs#13〕〔履歴 EconomyStep.cs#14〕〔履歴 EconomyStep.cs#15〕〔履歴 EconomyStep.cs#16〕〔履歴 EconomyStep.cs#17〕〔履歴 EconomyStep.cs#18〕
    //   （割合の基準の自給〔頭の割合・段 2 の生産性・技術の比・売れ残りの能力・主食の必要の 1 人あたりの和〕は (2104) c315ss で消した＝台帳 A114〈自給を先に〉）

    // (2104) c315ss 自給を先に（台帳 A114・設計 root1218_t3_bread3.md §1）：主食ごとの作物の財 SubsCrop・1 単位に要る作物の量 SubsY・作物の労働 SubsQ・変換の労働 SubsC。
    //   製法の表（Catalog の投入 1 つの鎖）を作物までたどって 1 回だけ組む＝パン：麦・1.3・0.4×1.3・パン焼き 0.25＋粉ひき 0.05×1.0／他の主食：自分・1・農の口・0。
    private static readonly double[] SubsY = new double[Catalog.Goods.Length], SubsQ = new double[Catalog.Goods.Length], SubsC = new double[Catalog.Goods.Length];
    private static readonly int[] SubsCrop = BuildSubsStaples();   // 初期化子は書いた順＝SubsY・SubsQ・SubsC の器が先にある
    private static int[] BuildSubsStaples()
    {
        var crop = new int[Catalog.Goods.Length];
        foreach (var gd in Catalog.Goods)
        {
            if (gd.Tier != GoodTier.Staple) continue;
            int g = gd.Id; double y = 1.0, c = 0.0;
            while (Catalog.Goods[g].Inputs.Length == 1)
            {
                var inp = Catalog.Goods[g].Inputs[0];
                c += Catalog.LaborPerOutputOf(g) * y;
                y *= inp.QtyPerOutput; g = inp.GoodId;
            }
            crop[gd.Id] = g; SubsY[gd.Id] = y; SubsQ[gd.Id] = Catalog.FarmLaborPerOutputOf(g) * y; SubsC[gd.Id] = c;
        }
        return crop;
    }

    /// <summary>(2313) 農家の層の番号（人の農業労働を売る・倒産していない最初の生産者の層）。無ければ −1。自給の頭と、月の経済の外の食の読み（Shelf＝翌月の食の代金・兵の給与の食の分・月初の給付）が同じ 1 本を読む（Pop.SubsistenceShare は保存に載らないので見分けに使わない）。</summary>
    internal static int SubsistencePop(Region region)
    {
        var ps = region.Producers;
        for (int pi = 0; pi < ps.Count; pi++)
        {
            var s = ps[pi];
            if (s.GoodId == Catalog.FarmLaborId && IsHumanLaborSupply(s) && !s.Bankrupt) return s.LaborPopIndex;
        }
        return -1;
    }

    /// <summary>(2104) c315ss 自給を先に（台帳 A114）の頭：土地の逓減の後・作り手の周の前に 1 回。農家の層（人の農業労働を売る最初の行の層）が
    /// 平年の畑の時間と食べるパンの分の変換の時間で世帯の主食を作る＝要る労働 L*＝Σ N_j′×(q_j＋c_j×ĥ) を Scratch に置く（作り手の周が能力から取る）。
    /// k_j＝作物の行のうち眠り（零の状態かつ発見の門 0＝眠りの印 1）でない行があるか。N_j′＝e_j×k_j×(E÷E_k)×S（作れる主食で籠を埋める）。
    /// ĥ＝収穫係数 h と 1 の小さい方（必要より多くは食べない＝名前つきの例外）。自給の配列 self_j＝k_j×ĥ×(E÷E_k)。全ての層の割合はここで 0（周の後に農家の層へ α を書く）。</summary>
    private static void SubsistenceHead(Region region, Scratch sc, double[] demandGate, byte[] dormant, double regionLandFactor, int ng)
    {
        var pops = region.Pops;
        for (int i = 0; i < pops.Count; i++) { pops[i].SubsistenceShare = 0.0; pops[i].SubsistenceUnits = 0.0; }
        if (sc.StapleSelf.Length < ng) sc.StapleSelf = new double[ng];
        if (sc.SsF.Length < ng) { sc.SsF = new double[ng]; sc.SsNp = new double[ng]; sc.SsRow = new bool[ng]; }
        double[] self = sc.StapleSelf, nP = sc.SsNp; bool[] row = sc.SsRow;
        System.Array.Clear(self, 0, ng); System.Array.Clear(sc.SsF, 0, ng); System.Array.Clear(nP, 0, ng); System.Array.Clear(row, 0, ng);
        int fi = SubsistencePop(region);
        var ps = region.Producers;
        for (int pi = 0; pi < ps.Count; pi++)
        {
            var s = ps[pi];
            if (dormant[pi] != 1 && s.GoodId >= 0 && s.GoodId < ng) row[s.GoodId] = true;
        }
        double h = StapleHarvestFactor(region, Catalog.BreadId, regionLandFactor);
        double hs = double.IsFinite(h) ? Math.Max(0.0, h) : 1.0;   // 非有限は 1（旧の self の守りのまま）
        double hh = Math.Min(hs, 1.0);   // ĥ：必要より多くは食べない（名前つきの例外・設計 §0-2）
        double eAll = 0, eK = 0;
        foreach (var g in region.Goods)
        {
            if (g.Tier != GoodTier.Staple || g.Id >= ng) continue;
            double e = g.BaseNeed * demandGate[g.Id];   // 消費の財のループの effBaseNeed と同じ式
            eAll += e;
            int cg = SubsCrop[g.Id];
            if (cg < ng && row[cg]) eK += e;
        }
        double size = fi >= 0 ? pops[fi].Size : 0.0;
        double fill = eK > 0 ? eAll / eK : 0.0;
        double lStar = 0;
        if (eK > 0)
            foreach (var g in region.Goods)
            {
                if (g.Tier != GoodTier.Staple || g.Id >= ng) continue;
                int id = g.Id, cg = SubsCrop[id];
                if (!(cg < ng && row[cg])) continue;
                double nj = g.BaseNeed * demandGate[id] * fill * size;
                nP[id] = nj;
                lStar += nj * (SubsQ[id] + SubsC[id] * hh);
                self[id] = hh * fill;
            }
        sc.SsFi = fi; sc.SsL = lStar; sc.SsRem = lStar; sc.SsT = 0; sc.SsH = hs; sc.SsHh = hh;
    }

    /// <summary>(2133) c322sd 2 の 90 売上の分けの比＝その月に作った量÷作った量の和（分母 ActSum は豊作の余り F を含む）。和が 0 より大でなければ 0（数でない値も 0 の側）＝その財の売上は商人へ（<see cref="SalesToMerchant"/>）。
    /// 誰も作らなかった月は、作った量の代わりに作り手の規模 Scale を同じ配列へ置いて読む（Run の売上の分けの直前。輸出の代金の分け PaySales は規模を読まない＝その月は商人へ）。作り手の行・余り F の行・組合の州の平均（UnionBargaining.Prepare）が読む 1 本（旧 (2104) SurplusShare と、和が 1e-9 以下なら 1÷作り手の数の枝を畳んだ）。</summary>
    internal static double SalesShare(double made, double sum) => !(sum > 0) ? 0.0 : made / sum;

    /// <summary>(2133) c322sd その財の売上の全額を商人（居なければ州の層へ人口の比）へ回すか＝作り手が居ない、または分けの重みの和が 0 より大でない（作った量も作り手の規模も 0＝在庫の代金を受け取る作り手が居ない）。</summary>
    internal static bool SalesToMerchant(int makers, double sum) => makers == 0 || !(sum > 0);

    /// <summary>
    /// 主食の自給の収穫係数＝州の収穫係数×緯度帯天候×その主食の作物の健全度×土地係数（市場向けRGOの産出が受ける戦争の損害〔WarFarmOutputDamage〕は自給には掛からない・意図かは未確認）。〔履歴 EconomyStep.cs#19〕
    /// </summary>
    private static double StapleHarvestFactor(Region region, int gi, double regionLandFactor)
    {
        return region.HarvestFactor * region.WeatherBandFactor * regionLandFactor;   // 市場向けと同じ収穫係数
    }

    // 〔履歴 EconomyStep.cs#20〕（食の台帳の繰り入れ StapleLedgerCarry は (1906) で消した＝旗 StapleTwoTier の旧の道）

    /// <summary>
    /// 毎月呼ぶ（旗は焼き込み済み・c201fc）。〔履歴 EconomyStep.cs#21〕(2104) c315ss 自給の配列 self の書き込みは頭（SubsistenceHead）へ移した＝ここは計器 FdDiag の収穫の平均だけ（計器が無い月は呼ばない）。
    /// </summary>
    private static void StapleFoodPrepare(Region region, double[] demandGate, double regionLandFactor, int ng, Instruments.FdDiag fdd)
    {
        double eSum = 0, hSum = 0, hwSum = 0;
        foreach (var g in region.Goods)
        {
            if (g.Tier != GoodTier.Staple || g.Id >= ng) continue;
            int id = g.Id;
            double f = StapleHarvestFactor(region, id, regionLandFactor);
            double e = g.BaseNeed * demandGate[id];   // 消費の財のループの effBaseNeed と同じ式（医薬・住居の補正は無い）
            eSum += e; hSum += e * f; hwSum += e * StapleHarvestFactor(region, id, 1.0);
        }
        fdd.HarvestMean = eSum > 0 ? hSum / eSum : double.NaN; fdd.WeatherHarvestMean = eSum > 0 ? hwSum / eSum : double.NaN; fdd.LandFactor = regionLandFactor;
    }

    [System.ThreadStatic] private static Scratch? _scratch;
    /// <summary>
    /// 値は 1 つも書かない（読んだ値の和を捨て場 PrefetchSink へ足すだけ＝JIT が読みを消さないため）＝結果は 1 ビットも変わらない。〔履歴 EconomyStep.cs#22〕
    /// </summary>
    private static void Prefetch(Region region)
    {
        double acc = 0;
        var ps = region.Producers;
        for (int pi = 0; pi < ps.Count; pi++)
        {
            var q = ps[pi];
            acc += q.Scale + q.Output + q.LaborWeight + q.DesiredOutput + q.GoodId + q.LaborPopIndex + q.Inputs.Count;
            foreach (var inp in q.Inputs) acc += inp.GoodId + inp.QtyPerOutput;
        }
        foreach (var m in region.Markets) acc += m.Price + m.Stock + m.LastDemand;
        PrefetchSink += acc;
    }
    [System.ThreadStatic] private static double PrefetchSink;   // ★(spr) 先読みの捨て場（誰も読まない・スレッドごと＝競合なし・セーブに載らない静的な欄）

    private static Scratch RentScratch(int ng, int np, int npops)
    {
        var s = _scratch ??= new Scratch();   // s〔履歴 EconomyStep.cs#23〕
        if (s.Produced.Length < ng)
        {
            s.Produced = new double[ng]; s.InputNeed = new double[ng]; s.InputTrickle = new double[ng];
            s.InvestDemand = new double[ng]; s.MilitaryDemand = new double[ng]; s.RebelDemand = new double[ng]; s.Ration = new double[ng];
            s.EffDemand = new double[ng]; s.EffRation = new double[ng]; s.ClearPrice = new double[ng];
            s.Revenue = new double[ng]; s.ProducerCount = new int[ng];
            s.IsStaple = new bool[ng]; s.IsService = new bool[ng]; s.GoodGate = new double[ng]; s.DemandGate = new double[ng];
        }
        else
        {
            System.Array.Clear(s.Produced); System.Array.Clear(s.InputNeed); System.Array.Clear(s.InputTrickle);
            System.Array.Clear(s.InvestDemand); System.Array.Clear(s.MilitaryDemand); System.Array.Clear(s.RebelDemand); System.Array.Clear(s.Ration);
            System.Array.Clear(s.EffDemand); System.Array.Clear(s.EffRation); System.Array.Clear(s.ClearPrice);
            System.Array.Clear(s.Revenue); System.Array.Clear(s.ProducerCount);
            System.Array.Clear(s.IsStaple); System.Array.Clear(s.IsService);   // GoodGate は Run の頭で全要素を上書きする
        }
        if (s.InputCost.Length < np)
        {
            s.InputCost = new double[np]; s.ProdW = new double[np];
            s.EffNeed = new double[np]; s.EffChosen = new int[np]; s.TrickleFill = new double[np];
            s.McOf = new double[np];   // (1575) S08-047
            s.SeatZero = new double[np];   // (1842) c250rs ①の前に −1 で全要素を書く＝消さない
            s.OneSeat = new double[np];   // 同上（①の前に 0）
            s.SeatsAtPlan = new double[np];   // (2139) c323uh 同上（①の前に −1）
            s.Sleep = new byte[np];   // Run の頭で全要素を書く＝消さない
            s.GateOf = new double[np];   // 同上（Run の頭で全要素を書く）
        }
        else
        {
            // ProdW＝重みのループ（眠った生産者を飛ばす）が書き、読むのは供給のループ（同じく眠った生産者を飛ばす）だけ。〔履歴 EconomyStep.cs#24〕
            System.Array.Clear(s.EffNeed); System.Array.Clear(s.TrickleFill);
        }
        // (2061) c303lb 線 B：その月に作った量の作業の配列を 0 へ戻す（Made・Cleared・ActSum は財ごと・FillP・ActOut は作り手ごと）。
        if (s.Made.Length < ng) { s.Made = new double[ng]; s.ActSum = new double[ng]; s.Cleared = new bool[ng]; }
        else { System.Array.Clear(s.Made); System.Array.Clear(s.ActSum); System.Array.Clear(s.Cleared); }
        if (s.ActOut.Length < np) { s.ActOut = new double[np]; s.FillP = new double[np]; }
        else { System.Array.Clear(s.ActOut); System.Array.Clear(s.FillP); }
        s.R1 = 1.0; s.S1 = 0; s.CycOrd = 0; s.R1On = false;
        if (s.LaborTotalW.Length < npops) { s.LaborTotalW = new double[npops]; s.LaborCount = new int[npops]; s.LastSupply = new double[npops]; s.TrickleOwner = new double[npops]; }
        else { System.Array.Clear(s.LaborTotalW); System.Array.Clear(s.LaborCount); System.Array.Clear(s.TrickleOwner); }   // LastSupply は Run が月頭に全要素を上書きする
        return s;
    }

    /// <summary>
    /// 艦隊のゲージ→建造費の換算の分母。〔履歴 EconomyStep.cs#25〕
    /// </summary>
    internal static double FleetGaugeDenominator(Region region, Coefficients coef)
    {
        double basket = 0;
        for (int b = 0; b < coef.MilitaryGoods.Length; b++)
            basket += coef.MilitaryRates[b] * (region.GoodOf(coef.MilitaryGoods[b])?.RefPrice ?? 0);   // ⚠発見の解禁度（DiscoveredRates）は掛けない＝ここは**必要量ではなく単位換算**（ゲージ→建造費）であり、発見のたびに換算尺が動くと艦隊ゲージが不連続に伸縮する
        double sp = Catalog.WearRatePerMonthOf(coef.WarshipGoodId);
        if (!(basket > 0) || !(sp > 1e-12)) return double.NaN;   // ⚠否定形＝NaN が来ても落ちる側へ倒す
        return coef.SoldiersPerMilitary * coef.MilitaryUpkeepScale * basket / sp;
    }

    /// <summary>
    /// 軍需調達の必要額（★S3a の「実際の必要額」＝予算上限が min を取る相手）。〔履歴 EconomyStep.cs#26〕
    /// </summary>
    internal static double MilitaryProcurementNeed(Region region, Coefficients coef)
    {
        int ng = region.Markets.Length;
        if (region.MilitaryScale <= 0 || !AllPresent(coef.MilitaryGoods, ng)) return 0;
        double[] milRates = DiscoveredRates(region, coef, coef.MilitaryGoods, coef.MilitaryRates);
        double need = PlanBaseArms(region, coef, milRates, 0).EstCost;   // (2347) 発注と同じ見積もり（(2445) 輜重の燃料を含む）
        if (AllPresent(coef.MilitaryQualityGoods, ng))
        {
            need += TierCost(region, coef, coef.MilitaryQualityGoods, DiscoveredRates(region, coef, coef.MilitaryQualityGoods, coef.MilitaryQualityRates), true);   // 段2a：耐久品
            if (AllPresent(coef.MilitaryTier3Goods, ng))
            {
                need += TierCost(region, coef, coef.MilitaryTier3Goods, DiscoveredRates(region, coef, coef.MilitaryTier3Goods, coef.MilitaryTier3Rates), true);   // 段2a：耐久品
                if (AllPresent(coef.MilitaryAirGoods, ng))
                {
                    need += TierCost(region, coef, coef.MilitaryAirGoods, DiscoveredRates(region, coef, coef.MilitaryAirGoods, coef.MilitaryAirRates), false);   // TierCost〔履歴 EconomyStep.cs#27〕
                    double fuel = FuelNeedQty(region.MilitaryScale, AirFuelRate(region, coef), PlaneShare(region, coef));
                    if (fuel > 0) need += fuel * region.Markets[Catalog.CrudeOilId].Price;   // (2445) 空軍の燃料（予算が足りる月の発注と同じ量・原油の値段の門の前）
                }
            }
        }
        return need;
    }

    /// <summary>(2445) 輜重の燃料の率＝規模あたりの率×自動車の解禁度（装備の比 <see cref="DiscoveredRates"/> と同じ門）。車両が目標どおり在る時の量＝<see cref="VehicleShare"/> を掛けて使う。</summary>
    internal static double MotorFuelRate(Region region, Coefficients coef) => coef.MotorFuelRate * Discovery.GoodGate(region, Catalog.AutomobileId);

    /// <summary>(2445) 空軍の燃料の率＝規模あたりの率×軍用機の解禁度。望む機体が全部届く時の量＝<see cref="PlaneShare"/> を掛けて使う。</summary>
    internal static double AirFuelRate(Region region, Coefficients coef) => coef.AirFuelRate * Discovery.GoodGate(region, Catalog.MilitaryAircraftId);

    /// <summary>(2449) 軍の燃料（原油）の 1 か月の必要＝規模×率×動く車両か機体の割合。原油を掘る国かどうかは見ない＝足りなければ市場で買い、届かなければ動かない。
    /// 輜重と空軍・月初の必要額と見積もりと発注と決済と軍事タブが同じ 1 本を読む。</summary>
    internal static double FuelNeedQty(double scale, double rate, double share) => scale * rate * share;

    /// <summary>(2449) 輜重の燃料を要る車両の割合＝武器庫の自動車÷目標（0〜1＝目標を超えた車両は動かす兵が居ない・値域の守り〔例外 ⑧ A133〕）。rates＝発見の解禁度を通した基本段の表。目標 0（未発見・軍が無い）は 0。</summary>
    internal static double VehicleShare(Region region, Coefficients coef, double[] rates)
    {
        int b = System.Array.IndexOf(coef.MilitaryGoods, Catalog.AutomobileId);
        if (b < 0) return 0;
        double target = BaseArmsTarget(region.MilitaryScalePeace, rates[b], BaseArmsWear(coef, b), LandMul(coef, Catalog.AutomobileId));
        return target > Eps ? PoliticalQuantities.Clamp01(ArmsOnHand(region, Catalog.AutomobileId, target) / target) : 0;
    }

    /// <summary>(2449) 空軍の燃料を要る機体の割合の見込み＝min(軍用機の値段の門, (首都の在庫＋先月の産出)÷望む軍用機・1 まで＝値域の守り〔例外 ⑧ A133〕)。在庫には売れ残りと着いた輸入がもう入っている。
    /// 月の決算（<see cref="Run"/>）の頭（傷みの前・産出の欄を 0 に戻す前）に読めば月初の必要額と同じ値。望む機体が 0（未発見・軍が無い）は 0。⚠先月の充足 MilitaryAirFill は読まない＝燃料で減った値なので、0 から戻れなくなる。</summary>
    internal static double PlaneShare(Region region, Coefficients coef)
    {
        int b = System.Array.IndexOf(coef.MilitaryAirGoods, Catalog.MilitaryAircraftId);
        if (b < 0 || !(region.MilitaryScale > 0) || Catalog.MilitaryAircraftId >= region.Markets.Length) return 0;
        double want = region.MilitaryScale * coef.MilitaryAirRates[b] * Discovery.GoodGate(region, Catalog.MilitaryAircraftId);
        if (!(want > Eps)) return 0;
        var m = region.Markets[Catalog.MilitaryAircraftId];
        return Math.Min(StatePriceAfford(region, coef, Catalog.MilitaryAircraftId), PoliticalQuantities.Clamp01((m.Stock + m.LastProduced) / want));
    }

    /// <summary>(2449) 空軍の段の割り：ArmsShare＝機体と化学兵器の予算の割り・FuelShare＝買う燃料÷望む機体の全部が飛ぶ時の量。</summary>
    internal readonly record struct AirArmsPlan(double ArmsShare, double FuelShare);

    /// <summary>(2449) 空軍の残りの予算を機体・化学兵器・燃料へ割る。planes＝<see cref="PlaneShare"/>（届く見込みの割合）。発注と軍事タブが同じ 1 本を読む。
    /// 燃料は〈予算で買える機体〉と〈届く見込みの機体〉の少ない方の分だけ＝2 つの不足を掛け合わせない。見込みの方が少ない月は、燃料に要らない予算を機体と化学兵器の注文へ回す。</summary>
    internal static AirArmsPlan PlanAirArms(Region region, Coefficients coef, double[] rates, double budget, double planes)
    {
        double arms = TierCost(region, coef, coef.MilitaryAirGoods, rates, false, true);   // (2367) 望む量の費用〔履歴 EconomyStep.cs#173〕
        double full = FuelNeedQty(region.MilitaryScale, AirFuelRate(region, coef), 1.0);
        if (!(full > 0) || !(planes > 0)) return new AirArmsPlan(BudgetShare(budget, arms), 0.0);
        double fuel = full * StatePriceAfford(region, coef, Catalog.CrudeOilId) * region.Markets[Catalog.CrudeOilId].Price;
        double gate = StatePriceAfford(region, coef, Catalog.MilitaryAircraftId), even = BudgetShare(budget, arms + gate * fuel);
        return even * gate <= planes ? new AirArmsPlan(even, even * gate) : new AirArmsPlan(BudgetShare(budget - planes * fuel, arms), planes);
    }

    /// <summary>(2449) 届いた燃料で動く車両か機体の割合＝届いた量÷全部が動く時の量（規模×率）・0〜1＝値域の守り〔例外 ⑧ A133〕。燃料の要らない盤（率 0）は 1。</summary>
    private static double FuelRunShare(double got, double full) => full > Eps ? PoliticalQuantities.Clamp01(got / full) : 1.0;

    /// <summary>
    /// 陸の装備の見積・発注・充足の分母・在庫の目標が同じ1本を読む （分子と分母を同じ規則で）＝艦は陸の装備の必要量にも充足にも質の乗数にも入らない（艦の強さは海軍力〔Power.NavalPower〕に1度だけ数える＝思想⑨）。〔履歴 EconomyStep.cs#28〕
    /// </summary>
    internal static double LandMul(Coefficients coef, int gid) => System.Array.IndexOf(coef.FleetGoodIds, gid) >= 0 ? 0.0 : 1.0;

    /// <summary>
    /// どの段の表に居るかで決める（財の id を書かない）。〔履歴 EconomyStep.cs#29〕
    /// </summary>
    internal static double FleetTierMul(Coefficients coef, int gid)
        => System.Array.IndexOf(coef.MilitaryTier3Goods, gid) >= 0 ? 1.0 + coef.MilitaryQualityBonus + coef.MilitaryTier3Bonus
         : System.Array.IndexOf(coef.MilitaryQualityGoods, gid) >= 0 ? 1.0 + coef.MilitaryQualityBonus : 1.0;

    /// <summary>艦 <paramref name="k"/>（<see cref="Coefficients.FleetGoodIds"/> の並び）1隻の強さ＝建造費×段の乗数（換算分母 <see cref="FleetGaugeDenominator"/> で割ると艦の強さのゲージ）。
    /// 建造費は換算分母と同じ物差し（<paramref name="region"/> の財の RefPrice＝国の首都の州）。</summary>
    internal static double FleetUnitPower(Region region, Coefficients coef, int k)
    {
        int gid = coef.FleetGoodIds[k];
        return (region.GoodOf(gid)?.RefPrice ?? 0) * FleetTierMul(coef, gid);
    }

    /// <summary>
    /// 〔履歴 EconomyStep.cs#30〕
    /// </summary>
    public static double FleetPowerValue(World w)
    {
        if (w.Regions.Count == 0) return 0;
        var cap = w.Regions[0]; var c = w.Coef;
        double v = 0;
        foreach (var rr in w.Regions)
            if (rr.FleetUnits is { } fu)
                for (int k = 0; k < fu.Length && k < c.FleetGoodIds.Length; k++) v += fu[k] * FleetUnitPower(cap, c, k);
        return v;
    }

    /// <summary>
    /// 艦の種類に依らない＝装甲艦・弩級戦艦は1隻が強いだけ（乗員は同じ桁【推】）＝海軍は時代とともに資本集約になる。〔履歴 EconomyStep.cs#31〕
    /// </summary>
    internal static double FleetCrewPerHull(Region region, Coefficients coef, double denom)
        => coef.NavalCrewPerGauge * coef.SoldiersPerMilitary * (region.GoodOf(coef.WarshipGoodId)?.RefPrice ?? 0) / denom;

    /// <summary>艦の財の原単位＝その艦が居る陸の装備の段の表の値（軍艦＝基本段・装甲艦＝上位段・弩級戦艦＝最上位段）＝海軍の調達の艦の組み合わせの比（新しい数を置かない）。表に無ければ0。</summary>
    private static double FleetRate(Coefficients coef, int gid)
    {
        int b = System.Array.IndexOf(coef.MilitaryGoods, gid);
        if (b >= 0) return b < coef.MilitaryRates.Length ? coef.MilitaryRates[b] : 0;
        b = System.Array.IndexOf(coef.MilitaryQualityGoods, gid);
        if (b >= 0) return b < coef.MilitaryQualityRates.Length ? coef.MilitaryQualityRates[b] : 0;
        b = System.Array.IndexOf(coef.MilitaryTier3Goods, gid);
        if (b >= 0) return b < coef.MilitaryTier3Rates.Length ? coef.MilitaryTier3Rates[b] : 0;
        return 0;
    }

    /// <summary>
    /// 経済を持たない・換算分母が無い・海の必要量が無い・組み合わせが空＝null。〔履歴 EconomyStep.cs#32〕
    /// </summary>
    internal static double[]? FleetTargetUnits(Region region, Coefficients coef, World? world, double? soldierPayFull = null)
    {
        if (world?.SelfPower is not { } sp) return null;
        double denom = FleetGaugeDenominator(region, coef);
        if (!(denom > 0)) return null;
        double want = sp.NeedSea / Math.Max(1e-9, sp.NavySkillMul);   // 目標の艦の強さ（ゲージ）
        if (!(want > 0)) return null;
        int n = coef.FleetGoodIds.Length, ng = region.Markets.Length;
        var w = new double[n];
        double wp = 0;
        for (int k = 0; k < n; k++)
        {
            int gid = coef.FleetGoodIds[k];
            if (gid < 0 || gid >= ng) continue;
            w[k] = FleetRate(coef, gid) * Discovery.GoodGate(region, gid);
            wp += w[k] * FleetUnitPower(region, coef, k);
        }
        if (!(wp > 0)) return null;
        var t = new double[n];
        for (int k = 0; k < n; k++) t[k] = w[k] > 0 ? want * denom * w[k] / wp : 0;
        // 海軍の予算＝軍事費の器（Military.EnvelopeOf）から兵の給与の請求を引いた残り×海の金の割合   （Simulation の equipRoom×seaShare の写し・必要額で切る前＝循環しない）。〔履歴 EconomyStep.cs#33〕
        double cost = 0;
        for (int k = 0; k < n; k++) cost += t[k] * (region.GoodOf(coef.FleetGoodIds[k])?.RefPrice ?? 0);
        double afford = FleetAffordableCost(world, coef, soldierPayFull);
        if (cost > afford)
        {
            double scale = afford / cost;
            for (int k = 0; k < n; k++) t[k] *= scale;
        }
        return t;
    }

    /// <summary>
    /// 0以下・NaN は払えない（0）。〔履歴 EconomyStep.cs#34〕
    /// </summary>
    internal static double FleetAffordableCost(World world, Coefficients coef, double? soldierPayFull = null)
    {
        double spoil = Catalog.WearRatePerMonthOf(coef.WarshipGoodId);
        double room = Military.EnvelopeOf(world, coef) - (soldierPayFull ?? Military.SoldierPayFull(world, coef));   // (1834) c248wp2 引数＝月の請求が同じ式・同じ順で組んだ兵の給与の和（null＝ここで組む）
        return room > 0 && spoil > 1e-12 ? room * world.NavalSpendShare.Value / spoil : 0;   // 否定形＝NaN は払えない側（艦を目標に入れない）
    }

    /// <summary>国の財ごとの艦の在庫（全ての稼働中の州の和・<see cref="Coefficients.FleetGoodIds"/> の並び）。</summary>
    internal static double[] FleetHeldUnits(World w, Coefficients coef)
    {
        var h = new double[coef.FleetGoodIds.Length];
        foreach (var rr in w.Regions)
            if (rr.FleetUnits is { } fu)
                for (int k = 0; k < h.Length && k < fu.Length; k++) h[k] += fu[k];
        return h;
    }

    /// <summary>
    /// 財ごと＝新しい段の艦を発見すればその艦の目標が立って建艦が始まる（古い段の艦が多くても＝段の効きが更新を呼ぶ・   古い段の艦は目標を超える分を買わず劣化で減る）。〔履歴 EconomyStep.cs#35〕
    /// </summary>
    internal static double[]? FleetOrder(Region region, Coefficients coef, World? world, out double cost, double? soldierPayFull = null)
    {
        cost = 0;
        if (world is null) return null;
        if (!region.NationHasPort) return null;
        if (FleetTargetUnits(region, coef, world, soldierPayFull) is not { } t) return null;
        var have = FleetHeldUnits(world, coef);
        double[]? q = null;
        for (int k = 0; k < t.Length; k++)
        {
            double d = t[k] - have[k];
            if (!(d > 0)) continue;
            (q ??= new double[t.Length])[k] = d;
            cost += d * region.Markets[coef.FleetGoodIds[k]].Price;
        }
        return q;
    }

    /// <summary>
    /// 〔履歴 EconomyStep.cs#36〕
    /// </summary>
    internal static double FleetOrderCost(Region region, Coefficients coef, double[] q, bool atWant = false)   // atWant＝(2367) 値段の門を通した望む量の費用（予算の割りの分母）
    {
        double cost = 0;
        for (int k = 0; k < q.Length; k++)
        {
            if (!(q[k] > 0)) continue;
            cost += q[k] * (atWant ? StatePriceAfford(region, coef, coef.FleetGoodIds[k]) : 1.0) * region.Markets[coef.FleetGoodIds[k]].Price;
        }
        return cost;
    }

    /// <summary>
    /// 〔履歴 EconomyStep.cs#37〕
    /// </summary>
    internal static bool NavalHomePort(Region r) => r.IsPort && r.Tier != RegionTier.Colonial && r.LastPortThroughput > 0;

    /// <summary>
    /// 戻り値＝国の発注（FleetOrder＝目標の艦隊−国の在庫・首都の州で引く＝旧と同じ式）。〔履歴 EconomyStep.cs#38〕
    /// </summary>
    internal static double[]? NavalPortSplit(World world, Coefficients coef, double[] share, double[] budgetShare, out double needCost, double? soldierPayFull = null)
    {
        System.Array.Clear(share); System.Array.Clear(budgetShare);
        needCost = 0;
        int cap = world.Regions.FindIndex(r => r.Id == 0);
        if (cap < 0) return null;
        if (FleetOrder(world.Regions[cap], coef, world, out double capCost, soldierPayFull) is not { } q) return null;
        double tot = 0;
        foreach (var r in world.Regions) if (NavalHomePort(r)) tot += r.LastPortThroughput;
        if (!(tot > 1e-9)) { share[cap] = 1.0; budgetShare[cap] = 1.0; needCost = capCost; return q; }   // 否定形＝NaN も旧の経路（首都1本・首都の値段）
        // 予算の割合は望む量の費用の比（(2367) 発注×値段の門×値段）＝全ての州で 予算÷望む量の費用 が同じ（高い港が買い足りず安い港が使い残す形を作らない・Σ割合＝1）。needCost は値段の門の前の発注額の和（予算の請求）。〔履歴 EconomyStep.cs#39〕
        double need = 0, want = 0;
        for (int i = 0; i < world.Regions.Count; i++)
        {
            var r = world.Regions[i];
            share[i] = NavalHomePort(r) ? r.LastPortThroughput / tot : 0.0;
            if (share[i] > 0) { need += share[i] * FleetOrderCost(r, coef, q); budgetShare[i] = share[i] * FleetOrderCost(r, coef, q, true); want += budgetShare[i]; }
        }
        needCost = need;
        if (want > Eps) { for (int i = 0; i < budgetShare.Length; i++) budgetShare[i] /= want; }
        else System.Array.Copy(share, budgetShare, share.Length);   // 値段が全て0（発注の必要額が立たない）＝取扱高の比のまま
        return q;
    }

    /// <summary>
    /// 引数 capital・fleetCost は App が渡すので署名に残してあり、今は読まない。〔履歴 EconomyStep.cs#40〕
    /// </summary>
    internal static double FleetAfford(World world, Coefficients coef, Region capital, double fleetCost)
    {
        var navShare = new double[world.Regions.Count]; var navBudShare = new double[world.Regions.Count];
        if (NavalPortSplit(world, coef, navShare, navBudShare, out _) is not { } q) return 0.0;
        double navBudget = 0, navWant = 0;   // (2367) 分母＝Σ州 発注×割合×値段の門×値段
        for (int i = 0; i < world.Regions.Count; i++) { navBudget += world.Regions[i].NavalBudget; if (navShare[i] > 0) navWant += navShare[i] * FleetOrderCost(world.Regions[i], coef, q, true); }
        return BudgetShare(navBudget, navWant);
    }

    /// <summary>
    /// Simulation の州ごとの書き込みが通る1本（Σ州の予算＝国の予算を番人が見る）。〔履歴 EconomyStep.cs#41〕
    /// </summary>
    internal static double NavalPortBudget(double navalNat, double orderShare, double budgetShare) => orderShare > 0 ? navalNat * budgetShare : 0;

    /// <summary>
    /// 〔履歴 EconomyStep.cs#42〕
    /// </summary>
    internal static void SettleFleetPurchase(Region region, Coefficients coef, double[] militaryDemand, double[] ration, double[] clearPrice, double[] revenue, int ng)
    {
        for (int k = 0; k < coef.FleetGoodIds.Length; k++)
        {
            int fg = coef.FleetGoodIds[k];
            if (fg < 0 || fg >= ng || !(militaryDemand[fg] > 0)) continue;
            double got = militaryDemand[fg] * ration[fg];
            double pay = got * clearPrice[fg];
            revenue[fg] += pay;
            region.StateSpent[(int)TreasuryCat.Navy] += pay;
            (region.FleetUnits ??= new double[coef.FleetGoodIds.Length])[k] += got;
        }
    }

    internal static bool AllPresent(int[] goods, int ng)   // AllPresent〔履歴 EconomyStep.cs#43〕
    {
        foreach (int g in goods) if (g < 0 || g >= ng) return false;
        return true;
    }

    /// <summary>
    /// 装備の原単位表に発見の解禁度を掛けた表を返す（原単位 × 解禁度）。〔履歴 EconomyStep.cs#44〕
    /// </summary>
    internal static double[] DiscoveredRates(Region region, Coefficients coef, int[] goods, double[] rates)
    {
        var res = new double[rates.Length];
        for (int b = 0; b < rates.Length; b++)
            res[b] = b < goods.Length ? rates[b] * Discovery.GoodGate(region, goods[b]) : rates[b];
        return res;
    }

    /// <summary>
    /// 在庫の読み＝**開幕の武器庫の未初期化は目標**とみなす。〔履歴 EconomyStep.cs#45〕
    /// </summary>
    private static double ArmsHeld(Dictionary<int, double> stock, int gid, double target, bool opening)
        => stock.TryGetValue(gid, out double v) ? v : opening ? target : 0.0;

    /// <summary>
    /// 定常で **摩耗×目標 ＝ 従来の発注量**になるよう逆算した量 （warWear × target ＝ 平時規模 × レート × 陸海の再配分）＝新しい数を作らない。〔履歴 EconomyStep.cs#46〕
    /// </summary>
    internal static double BaseArmsTarget(double scalePeace, double rate, double wear, double milMul)   // BaseArmsTarget〔履歴 EconomyStep.cs#47〕
        => scalePeace * rate * milMul / Math.Max(1e-6, wear);

    // ArmsFillContribution〔履歴 EconomyStep.cs#48〕

    /// <summary>
    /// 財ごとの寄与＝必要 want のうち満ちた量。消耗品（摩耗率1.0）または武器庫なし＝その月の納入 got を必要の量まで（余りは他の財の不足を埋めない・(2323)）。〔履歴 EconomyStep.cs#49〕
    /// </summary>
    internal static double ArmsFillContribution(Region region, Coefficients coef, int[] goods, int b, double want, double got, double rate, double scalePeace, double milMul, Dictionary<int, double>? stock, bool opening)
    {
        int gid = goods[b];
        double wear = stock is null ? 1.0
            : ReferenceEquals(goods, coef.MilitaryGoods) ? BaseArmsWear(coef, b)
            : coef.ArmsWearRatePerMonth.Value;
        if (stock is null || !(wear < 1.0)) return Math.Min(want, got);   // 必要×満ちた割合＝値域の守り〔例外 ⑧ A133〕。買う量と払いは切らない
        double target = BaseArmsTarget(scalePeace, rate, wear, milMul);
        double a = ArmsHeld(stock, gid, target, opening);
        double warWear = wear * (1.0 + coef.ArmsWarWearScale * Math.Max(0, region.MilitaryWarMultLast - 1.0));
        a = Math.Max(0, a * (1.0 - Math.Min(0.9, warWear)));   // 1期で全損はしない＝上限0.9
        a += got;
        stock[gid] = a;
        return want * (target > Eps ? PoliticalQuantities.Clamp01(a / target) : 1.0);
    }

    /// <summary>装備充足＝必要量のうち買えた（持っている）割合∈[0,1]。必要量が無ければ1.0。国軍（Region.MilitaryEquipFill）と反乱勢力（FactionState.EquipFill）の**唯一の定義**。</summary>
    internal static double EquipFill(double equipWant, double equipGot)
        => equipWant > Eps ? PoliticalQuantities.Clamp01(equipGot / equipWant) : 1.0;

    /// <summary>装備の 1 段（goods×rates）を買う費用＝Σ TierQty×値段（durable＝ストック基準）。atWant＝(2367) 値段の門を通した望む量の費用（予算の割りの分母）。〔履歴 EconomyStep.cs#50〕</summary>
    internal static double TierCost(Region region, Coefficients coef, int[] goods, double[] rates, bool durable, bool atWant = false)   // TierCost〔履歴 EconomyStep.cs#51〕
    {
        double cost = 0;
        bool stock = durable;
        for (int b = 0; b < goods.Length; b++)
            cost += TierQty(region, coef, goods[b], rates[b], stock, LandMul(coef, goods[b])) * (atWant ? StatePriceAfford(region, coef, goods[b]) : 1.0) * region.Markets[goods[b]].Price;
        return cost;
    }

    /// <summary>
    /// 消耗品（stock=false）＝今の規模×原単位（フロー）。〔履歴 EconomyStep.cs#52〕
    /// </summary>
    internal static double TierQty(Region region, Coefficients coef, int gid, double rate, bool stock, double mul)   // TierQty〔履歴 EconomyStep.cs#53〕
    {
        if (!stock) return region.MilitaryScale * rate * mul;
        double target = BaseArmsTarget(region.MilitaryScalePeace, rate, coef.ArmsWearRatePerMonth.Value, mul);
        double have = ArmsOnHand(region, gid, target);
        return Math.Max(0, target - have);
    }

    /// <summary>基本段の財 b の月の摩耗（1.0＝月に使い切る消耗品＝弾薬と馬。1 より小さい財は武器庫に積む）。</summary>
    internal static double BaseArmsWear(Coefficients coef, int b) => b < coef.MilitaryWearRatesPerMonth.Length ? coef.MilitaryWearRatesPerMonth[b] : 1.0;

    /// <summary>(2347) 基本段の 1 か月の必要（平時の規模×比）。充足の分母・発注・軍事タブの必要が同じ 1 本を読む。</summary>
    internal static double BaseArmsNeedQty(Region region, double rate, double mul) => region.MilitaryScalePeace * rate * mul;

    /// <summary>(2347) 戦時の上乗せ＝武器庫の財が戦時の摩耗の増しを埋める量。消耗品は 0（充足は平時の必要までしか数えない）。</summary>
    internal static double BaseArmsWarQty(Region region, Coefficients coef, int b, double rate, double mul)
        => BaseArmsWear(coef, b) < 1.0 ? (region.MilitaryScale - region.MilitaryScalePeace) * rate * mul : 0.0;

    /// <summary>(2367) 予算の割り＝min(1, 予算÷望む量の費用)。望む量＝必要×値段の門（<see cref="StatePriceAfford"/>）＝値段の買い控えを 1 度だけ通した量。陸の全ての段・空軍・艦・軍事タブが同じ 1 本を読む。</summary>
    internal static double BudgetShare(double budget, double wantCost) => wantCost > Eps ? Math.Min(1.0, budget / wantCost) : 0.0;

    /// <summary>(2347)(2367) 基本段の予算の割り：平時の必要のうち値段を見て望む量の費用を先に賄い、戦時の上乗せの望む量は残りの予算で買う（平時は上乗せ 0＝割りは 1 つ）。
    /// NeedCost・WarCost は値段の門の前の必要の費用（予算の請求と MilitaryAffordRaw の物差し）、NeedWantCost・WarWantCost は望む量の費用（割りの分母）。</summary>
    internal readonly record struct BaseArmsPlan(double NeedCost, double WarCost, double NeedWantCost, double WarWantCost, double NeedShare, double WarShare)
    {
        internal double EstCost => NeedCost + WarCost;
        internal double PaidCost => NeedWantCost * NeedShare + WarWantCost * WarShare;
        internal double Order(double needQty, double warQty) => needQty * NeedShare + warQty * WarShare;
    }

    /// <summary>(2347) 基本段の見積もりと割り。rates は発見の解禁度を通した表。発注・軍需の必要額・軍事タブが同じ 1 本を読む。
    /// (2445) 輜重の燃料も入る（平時の規模の分は必要・戦時の増しは上乗せ）。(2449) 武器庫に在る車両の分だけ（<see cref="VehicleShare"/>）。</summary>
    internal static BaseArmsPlan PlanBaseArms(Region region, Coefficients coef, double[] rates, double budget)
    {
        double need = 0, war = 0, needWant = 0, warWant = 0;
        for (int b = 0; b < coef.MilitaryGoods.Length; b++)
        {
            int g = coef.MilitaryGoods[b];
            double mul = LandMul(coef, g), price = region.Markets[g].Price, gate = StatePriceAfford(region, coef, g);
            double needCost = BaseArmsNeedQty(region, rates[b], mul) * price, warCost = BaseArmsWarQty(region, coef, b, rates[b], mul) * price;
            need += needCost; needWant += needCost * gate;
            war += warCost; warWant += warCost * gate;
        }
        double fuelRate = MotorFuelRate(region, coef), vehicles = VehicleShare(region, coef, rates);
        if (fuelRate * vehicles > 0)
        {
            double price = region.Markets[Catalog.CrudeOilId].Price, gate = StatePriceAfford(region, coef, Catalog.CrudeOilId);
            double needCost = FuelNeedQty(region.MilitaryScalePeace, fuelRate, vehicles) * price, warCost = FuelNeedQty(region.MilitaryScale - region.MilitaryScalePeace, fuelRate, vehicles) * price;
            need += needCost; needWant += needCost * gate;
            war += warCost; warWant += warCost * gate;
        }
        return new BaseArmsPlan(need, war, needWant, warWant, BudgetShare(budget, needWant), BudgetShare(Math.Max(0, budget - needWant), warWant));
    }

    /// <summary>
    /// TierQty の読みと軍事タブ（App）の在庫の読みの唯一の置き場 （旧は App が別の写しを持ち、上位段は開幕の在庫を 0・基本段は開いた武器庫の無い財を目標と読んでいた＝エンジンと逆）。〔履歴 EconomyStep.cs#54〕
    /// </summary>
    internal static double ArmsOnHand(Region region, int gid, double target)
        => region.ArmsStock is { } held ? ArmsHeld(held, gid, target, false) : target;   // 武器庫が一度も開いていない＝開幕の軍（ArmsHeld）

    // 〔履歴 EconomyStep.cs#55〕

    // 〔履歴 EconomyStep.cs#56〕同業組合の取り分（職人の自営レシピの財の割合）は (1853) で消した（台帳 A033・A079）。
    /// <summary>
    /// 独占レント（茶(74)の東インド会社）の上乗せ率＝premium×独禁法係数（MonopolyRentFactor）。〔履歴 EconomyStep.cs#57〕
    /// </summary>
    internal static double MonopolyDegree(Region r, Coefficients c, double premium)
        => !(c.MonopolyRentPremium > Eps) ? 0
         : premium * r.MonopolyRentFactor;   // MonopolyRentFactor〔履歴 EconomyStep.cs#58〕

    /// <summary>
    /// 買い手が払う価格の楔＝(1+stateMonop+distM+monRent)×(1−insure) の4項（同業組合の項は (1853) で消した）。〔履歴 EconomyStep.cs#59〕
    /// </summary>
    internal static (double stateMonop, double distM, double monRent, double insure) BuyerWedge(Region region, Coefficients coef, int gi, bool isService)
    {
        double stateMonop = region.StateMonopolyMargins is { } ctr && gi >= 0 && gi < ctr.Length && ctr[gi] > Eps
            ? ctr[gi] * (1.0 - coef.StateMonopolyLeakMax * (1.0 - region.AdminFill))   // StateMonopolyLeakMax〔履歴 EconomyStep.cs#60〕
            : 0;
        double distM = region.MerchantPopIndex >= 0 && !isService ? coef.MerchantMargin : 0;
        double insure = gi == coef.MedicalGoodId ? PoliticalQuantities.Clamp01(region.InsuranceCoverage) : 0;   // 値域の守り〔例外 ⑧ A133〕
        // 茶の東インド会社独占＝買い手価格に上乗せ（専売の上乗せと同型）。上乗せ率は独禁法の段（AntitrustLaw の CartelBan・Trustbust が MonopolyRentFactor を下げる）で変わる。徴収は決済（qty確定時）で保有popへ。
        double monRent = gi == Catalog.TeaId ? MonopolyDegree(region, coef, coef.MonopolyRentPremium) : 0;
        return (stateMonop, distM, monRent, insure);
    }

    /// <summary>買い手が払った専売の上乗せを国庫へ（StateSpent の負値＝国庫収入・Treasury−＝StateSpent で精算＝保存）。物と役務の消費が同じ 1 本を呼ぶ。CumStateMonopolyRevenue は予算表の専売の実績の元。</summary>
    private static void TakeMonopoly(Region region, double amount) { region.StateSpent[(int)TreasuryCat.StateMonopoly] -= amount; region.CumStateMonopolyRevenue += amount; }

    /// <summary>(2288) 商人の居ない州で、最初に入る商人が受ける月の流通の取り分＝家計が買った量（<see cref="Market.PopBought"/>・役務の外）×値段×取り分の率。居ない間は州の人の居る層が受けている（<see cref="EmptyPopEstate"/>）＝空の層の稼ぎの欄からは読めない。
    /// 商人の行き来の式が額の大きさを読む＝工場の材料・国・造幣に売れた分（取り分は付かない）は数えない。荷の売り上げも数えない（同じ人が荷の代金も払う＝手取りに残るのは取り分）。</summary>
    internal static double VacantMerchantEarned(Region region, Coefficients coef)
    {
        double sold = 0;
        foreach (var g in region.Goods)
        {
            if (g.Tier == GoodTier.Service || region.Markets[g.Id].PopBought is not { } bought) continue;
            double q = 0; foreach (double x in bought) q += x;
            sold += q * region.Markets[g.Id].Price;
        }
        return sold * coef.MerchantMargin;
    }

    /// <summary>
    /// null＝消費者信用は発動しない （単体テスト・較正はこの経路を持たない＝厳密恒等）。〔履歴 EconomyStep.cs#62〕
    /// </summary>
    internal static double RentShareOf(Producer s, Region region, Coefficients coef)
    {
        // Min〔履歴 EconomyStep.cs#63〕
        return s.IsRgo ? System.Math.Min(s.RentShare.Value, region.FarmRentCap.Value) : s.RentShare.Value;
    }

    /// <summary>
    /// 添字が −1 か範囲の外（4 以上の枠も）は持ち主（貴族の枠）へ寄せる。〔履歴 EconomyStep.cs#64〕
    /// </summary>
    internal static int LandShareRecipient(Region region, Producer s, int slot)
    {
        int i = slot switch { 0 => s.OwnerPopIndex, 1 => region.ClergyPopIndex, 2 => s.LaborPopIndex, 3 => region.InvestorPopIndex, _ => -1 };
        return i >= 0 && i < region.Pops.Count ? i : s.OwnerPopIndex;
    }

    /// <summary>
    /// 受け手と重みの並び＝Producer.LandShares の割合が正の枠（null＝持ち主に rent そのまま＝今の 1 組）。〔履歴 EconomyStep.cs#65〕
    /// </summary>
    internal static void PayOwnerRent(World? world, Region region, Producer s, double rent, Coefficients coef)
    {
        // その後は〈凍結×持ち分−今の地代の正の部分〉を受け手の差分へ積む。〔履歴 EconomyStep.cs#67〕
        double? fz = null;
        if (world is not null && world.LandTaxBasisFixed && s.IsRgo)
        {
            if (world.WarmupFrozen && !Colonial.AbsenteeRgo(region, s))
                s.FrozenLandRentPerMonth = rent > 0 ? new MoneyPerMonth(rent) : null;
            // FrozenLandRentPerMonth〔履歴 EconomyStep.cs#68〕
            fz = s.FrozenLandRentPerMonth?.Value;
        }
        var ls = s.LandShares;
        bool crown = ls is { Length: 5 };   // crown〔履歴 EconomyStep.cs#69〕
        for (int k = 0, nk = ls is null ? 1 : crown ? 4 : ls.Length; k < nk; k++)
        {
            if (ls is not null && !(ls[k] > 0)) continue;   // 割合が 0（と NaN）の枠は並べない
            int rp = ls is null ? s.OwnerPopIndex : LandShareRecipient(region, s, k);
            double wk = ls is null ? 1.0 : crown ? ls[k] / (1.0 - ls[4]) : ls[k];   // 枠の重み（地代と凍結の差分の両方が読む 1 本）
            double rk = ls is null ? rent : rent * wk;
            region.Pops[rp].EarnedPerMonth += new MoneyPerMonth(rk);
            if (s.IsRgo && rk > 0) region.Pops[rp].LandRentPerMonth += new MoneyPerMonth(rk);   // RGOの地代（封建貢租）＝土地税の課税ベース（Fiscal）
            if (fz is { } f) region.Pops[rp].LandTaxBasisAdjPerMonth += new MoneyPerMonth((ls is null ? f : f * wk) - Math.Max(0, rk));   // LandTaxBasisAdjPerMonth〔履歴 EconomyStep.cs#70〕
        }
    }

    /// <summary>
    /// 植民地格の州の輸出作物の大農園（Colonial.AbsenteeRgo）は不在地主（首都の投資家）・欄が null は持ち主の 1 組（今のまま）・欄ありは割合が正の枠ごとに 1 組（枠の順）。〔履歴 EconomyStep.cs#71〕
    /// </summary>
    internal static void AddRentRecipients(List<Pop> to, List<double> wt, World w, Region rr, Producer pr, double rent)
    {
        if (pr.LandShares is { } ls && !Colonial.AbsenteeRgo(rr, pr))
        {
            bool crown = ls.Length == 5;   // crown〔履歴 EconomyStep.cs#72〕
            for (int k = 0, nk = crown ? 4 : ls.Length; k < nk; k++)
                if (ls[k] > 0) EmptyPopEstate.AddReceiver(to, wt, rr, rr.Pops[LandShareRecipient(rr, pr, k)], crown ? rent * (ls[k] / (1.0 - ls[4])) : rent * ls[k]);
            return;
        }
        // Add〔履歴 EconomyStep.cs#73〕
        EmptyPopEstate.AddReceiver(to, wt, rr, Colonial.AbsenteeRgo(rr, pr) && Colonial.AbsenteeOwner(w, rr) is { } ab ? ab : rr.Pops[pr.OwnerPopIndex], rent);
    }

    /// <summary>
    /// 眠った＝発見の門が0（Discovery.Gate(Region, Producer)）で、門が0 の月に操業規模が0（技術ゲート0の月の操業規模0）・産出が0（産出のスナップ）に   置かれた工場と産地。〔履歴 EconomyStep.cs#74〕
    /// </summary>
    internal static byte SleepState(Region region, Producer s, Coefficients coef)
    {
        if (s.Scale != 0 || s.Output != 0 || s.Bankrupt
            || s.BuiltScale > Eps || s.ConstructionLeft > 0 || s.SiteRow >= 0
            || s.GoodId < 0 || s.GoodId >= Catalog.Goods.Length || Catalog.Goods[s.GoodId].Tier == GoodTier.Service) return 0;
        return Discovery.Gate(region, s) > 0 ? (byte)2 : (byte)1;
    }

    /// <param name="taxClaims">この月の頭に取った税の請求の満額（POP の並び・Fiscal.TaxBook.ByRegion＝先月の稼ぎに掛かった分）。null は 0。</param>
    /// <param name="lawHoursOutput">労働時間の法が全員に届いた時の、工場の労働力の出来の倍（<see cref="LaborSupply.LawHoursOutput"/>）。1.0＝何もしない。掛かるのは工場の労働力の財を作る行だけ（台帳 A145）。</param>
    public static void Run(Region region, Coefficients coef, double lawHoursOutput = 1.0, Bank? bank = null, World? world = null, double[]? taxClaims = null)
    {
        Prefetch(region);   // ★(spr) R1 先読み（読むだけ・値を書かない＝恒等。Prefetch の注）
        // SubstMonthHead〔履歴 EconomyStep.cs#75〕・SubsistenceHead〔履歴 EconomyStep.cs#76〕：(2104) c315ss 自給の頭は土地の逓減の後へ移した（計器の段 2 の焼きの頭は列ごと消した）
        int ng = region.Markets.Length;
        int np = region.Producers.Count;
        // 計算量の台帳（診断・この国の台帳）：生産者×月・POP×月（月次決算の残り＝財政・犯罪・軍事・人口ほかは POP に比例）。world＝null（単国の直呼び）は数えない。
        long[]? costL = world?.Cost;
        bool cap = CapitalRuns(region, coef);
        // 〔履歴 EconomyStep.cs#77〕
        bool warmFrozen = world?.WarmupFrozen == true;   // warmFrozen〔履歴 EconomyStep.cs#78〕
        bool eqOn = FactoryEquipment.On(coef, warmFrozen);   // 〔履歴 EconomyStep.cs#79〕
        if (eqOn) FactoryEquipment.PlaceSlots(region, coef);   // (1587) 旗 FactorySlots：助走の無い世界の席の置き（置き済みなら何もしない）
        bool slotsOn = eqOn && FactoryEquipment.SlotsActive(coef, region);   // (1587)
        var scratch = RentScratch(ng, np, region.Pops.Count);
        // 目覚めた月は眠りの間に止めた平滑の量を極限へ追いつかせる。〔履歴 EconomyStep.cs#81〕
        var sleep = scratch.Sleep;
        var gateOf = scratch.GateOf;
        int nRun = 0;
        for (int pi = 0; pi < np; pi++)
        {
            var s = region.Producers[pi];
            gateOf[pi] = Discovery.Gate(region, s);   // 発見の門を Run の中で 1 回だけ計算（純関数・入力＝生産者の行の番号と産地の発見と国の発見の表は Run の中で書かれない）＝財の解禁と供給の輪が同じ値を読む
            byte z = SleepState(region, s, coef);
            sleep[pi] = z;
            if (z == 1) { s.LastRevenue = 0; s.LastCost = 0; s.HeadsLastMonth = 0; continue; }   // ★(519→524) 頭数の控えも 0（能力の式を通らない月）〔履歴 EconomyStep.cs#82〕
            nRun++;
            if (z == 2) { s.EffFill = 0; }   // 目覚めた＝産出0 の月の平滑の極限（効率化材は買わない＝0）
        }
        if (costL is not null) { costL[CostLedger.ProducerMonths] += nRun; costL[CostLedger.MonthlyPops] += region.Pops.Count; costL[CostLedger.AgeBandExtraPops] += (long)region.Pops.Count * (Pop.Layout.Bands - 8); }   // AgeBandExtraPops〔履歴 EconomyStep.cs#83〕
        var goodGate = scratch.GoodGate;
        Discovery.GoodGates(region, goodGate, ng, region.Discovered, gateOf);   // ★財の解禁（段2A＝レシピの解禁の最大・生産者の居ない財は既定のレシピの行）＝電化・効率化材（作るか・使うかの国の判断）
        var demandGate = scratch.DemandGate;
        Discovery.GoodGates(region, demandGate, ng, world?.WorldDiscovered ?? region.Discovered);   // ★需要の門＝世界の解禁の和（どこかの国が作れる財は輸入で手に入る）・単独の世界は国の解禁
        var produced = scratch.Produced;
        var inputNeed = scratch.InputNeed;
        var inputTrickle = scratch.InputTrickle; if (Instruments.On && world is not null) Instruments.MbillHead(world, region);   // 経1：再点火トリクルの超過分（Output超え＝止まった工場の再開発注）。〔履歴 EconomyStep.cs#84〕
        var trickleFill = scratch.TrickleFill;     // 再点火の発注の充足率（生産者ごと・A3＝持ち主の予算を通す）
        var trickleOwner = scratch.TrickleOwner;   // 同上の作業配列（持ち主POPごと）
        var investDemand = scratch.InvestDemand;   // 投資による機械・セメントの需要（資本建設）
        var militaryDemand = scratch.MilitaryDemand;   // 国家の軍需調達（小銃・弾薬等。財源は国庫＝StateSpent で保存）
        var rebelDemand = scratch.RebelDemand;         // 財源＝参加POPの貯蓄（Paid で保存）〔履歴 EconomyStep.cs#85〕
        var ration = scratch.Ration;
        var effDemand = scratch.EffDemand;         // RGO効率化材の需要（肥料/帆船/飼料/工具）。コア需要と分け、残余だけ配給＝中核生産を飢えさせない（工具は機械が先取り）
        var effRation = scratch.EffRation;         // 効率化材の配給率（残余ベース＝コアより低い）
        var clearPrice = scratch.ClearPrice;
        var revenue = scratch.Revenue;             // 各財に実際に支払われた総額（消費＋投入＋投資）→生産者へ分配
        var producerCount = scratch.ProducerCount;
        var inputCost = scratch.InputCost;         // 生産者ごとの投入支払い

        region.LastSubsistenceOutput = 0;   // 人2補完：自給産出の月次アキュムレータ（FoodMet/FoodNeedと同じ月次リセット）
        // 読み手＝労働供給（LaborSupply）。〔履歴 EconomyStep.cs#86〕
        var lastSupply = scratch.LastSupply;
        for (int pi0 = 0; pi0 < region.Pops.Count; pi0++) lastSupply[pi0] = region.Pops[pi0].SupplyFill;
        foreach (var p in region.Pops)
        {
            // ⚠下の p.PaidPerMonth の行は複数文が並ぶ＝行途中にコメントを挿さない。〔履歴 EconomyStep.cs#88〕
            p.LastEarnedPerMonth = p.EarnedPerMonth;
            p.PaidPerMonth = new MoneyPerMonth(0); p.EarnedPerMonth = new MoneyPerMonth(0); p.LandRentPerMonth = new MoneyPerMonth(0); p.LandTaxBasisAdjPerMonth = new MoneyPerMonth(0); p.IndustrialRentPerMonth = new MoneyPerMonth(0); p.RemainingBudget = p.Savings.Value; p.NeedMet = 0; p.NeedTotal = 0; p.FoodMet = 0; p.FoodNeed = 0;
            p.SubsistenceValuePerMonth = new MoneyPerMonth(0);   // SubsistenceValuePerMonth〔履歴 EconomyStep.cs#89〕
        }
        if (costL is not null)   // costL〔履歴 EconomyStep.cs#90〕
        {
            long zeroPops = 0, zeroEmpty = 0;
            foreach (var pz in region.Pops)
            {
                if (pz.Size != 0.0) continue;
                zeroPops++;
                if (pz.Savings.Value == 0.0 && pz.Debt.Value == 0.0 && pz.LastEarnedPerMonth.Value == 0.0) zeroEmpty++;
            }
            costL[CostLedger.ZeroPopMonth] += zeroPops; costL[CostLedger.ZeroPopEmptyMonth] += zeroEmpty;
        }
        // 投資家は投資枠（貯蓄の IndInvestmentFrac）を消費予算から控除＝消費と投資が同じ貯蓄を二重に使わない（貯蓄が負にならない）。
        if (cap && region.InvestorPopIndex >= 0)
            region.Pops[region.InvestorPopIndex].RemainingBudget = coef.IndInvestmentFrac.Remaining(region.Pops[region.InvestorPopIndex].RemainingBudget);   // (1392) 残りの割合は型の Remaining（x×(1−割合) と同じビット）
        bool insOn = Instruments.On && world is not null;   // insOn〔履歴 EconomyStep.cs#92〕
        long insRows = 0, insBound = 0; double insDesired = 0, insDemand = 0;
        double[]? insSpend = insOn ? Instruments.SpendBuf(world!) : null;   // insSpend〔履歴 EconomyStep.cs#93〕
        var insEnt = insOn ? Instruments.EntryBegin(world!, region) : null;   // 助走の月は null〔履歴 EconomyStep.cs#94〕
        double planeShare = PlaneShare(region, coef);   // (2449) 空軍の燃料を要る機体の割合の見込み＝傷みと産出の 0 戻しの前に控える（月初の必要額と同じ値）
        // だぶつきの恒久滞留を防ぐ。〔履歴 EconomyStep.cs#97〕
        double refrigeration = coef.RefrigerationEffect > 0 && Discovery.Refrigeration(region.Discovered)
            ? 1.0 : 0;   // 0〔履歴 EconomyStep.cs#98〕
        foreach (var good in region.Goods)
            if (good.WearRatePerMonth > 0)
            {
                double spoil = good.WearRatePerMonth;
                if (refrigeration > 0 && Catalog.IsRefrigerable(good.Id)) spoil *= 1.0 - coef.RefrigerationEffect * refrigeration;
                var spm = region.Markets[good.Id];
                // 純テレメトリ＝力学の読み手なし・ Stock の更新式は不変（結合順も同じ＝数値軌道はビット不変）。〔履歴 EconomyStep.cs#99〕
                double lost = Math.Max(0, spm.Stock) * spoil;
                spm.SpoilLog[spm.SpoilIdx] = lost; spm.SpoilIdx = (spm.SpoilIdx + 1) % 12;
                spm.Stock *= 1.0 - spoil;
            }
        if (scratch.BoughtPrev.Length < ng) scratch.BoughtPrev = new double[]?[ng];
        var boughtPrev = scratch.BoughtPrev;
        for (int gb = 0; gb < ng; gb++) boughtPrev[gb] = region.Markets[gb].PopBought;   // (2242) 先月の買った量の参照（下で null にする前に控える・新しい月は別の配列を作る）〔履歴 EconomyStep.cs#87〕
        foreach (var m in region.Markets)
        {
            m.PrevImport = m.LastImport; m.PrevExport = m.LastExport;   // ゼロ化前に前清算値を写す
            m.PrevStock = m.Stock; m.LastImport = 0; m.LastExport = 0;
            m.LastProduced = 0; m.LastSold = 0; m.LastShortage = 0;
            m.PopBought = null;   // 純記帳（項目6）＝popの購入は今月の台帳と同じ寿命。書き直されるのは③の取引のとき
        }

        // 労働配分の重み＝前期総需要。工業化度の減価償却（維持に投資が要る）。
        int npops = region.Pops.Count;
        var laborTotalW = scratch.LaborTotalW;
        var laborCount = scratch.LaborCount;
        var prodW = scratch.ProdW;
        for (int pi = 0; pi < np; pi++)
        {
            if (sleep[pi] == 1) continue;   // continue〔履歴 EconomyStep.cs#101〕
            var s = region.Producers[pi];
            // onset レシピが増えるたびに 見えない損失が積もる構造で、水力発電の追加が4カ国テスト世界の米Techアンカーを割って発覚）。〔履歴 EconomyStep.cs#102〕
            var mkR = region.Markets[s.GoodId];
            // MarginalCost は「1単位の付加価値費用＝賃金・生存線分」   ＝その労働自身の取り分なので、労働の行き先を決める式から引くと「所有者の残余利潤」で労働を配ることになる。〔履歴 EconomyStep.cs#103〕
            double rentR = mkR.Price - InputCostPerUnit(s, region, region, coef);
            if (!(rentR > 0)) rentR = 0;                                   // 否定形＝NaN も 0 側へ倒す（投入費も賄えない財は労働を取らない）
            // 重み＝付加価値×**売れる量**（前期需要）＝「労働は市場価値（売れる量×単価）に比例して行く」。〔履歴 EconomyStep.cs#104〕
            double sellR = mkR.LastDemand > coef.TargetStockFloor ? mkR.LastDemand : coef.TargetStockFloor;
            if (sleep[pi] == 2) s.LaborWeight = rentR * sellR;   // LaborWeight〔履歴 EconomyStep.cs#105〕
            else s.LaborWeight = PoliticalQuantities.Toward(s.LaborWeight, rentR * sellR, coef.SupplyAdjustSpeed);
            if (eqOn && s.Bankrupt && FactoryEquipment.Eligible(s)) { prodW[pi] = 0; continue; }   // FactoryEquipment〔履歴 EconomyStep.cs#106〕
            if (slotsOn && FactoryEquipment.Eligible(s)) { prodW[pi] = 0; continue; }   // (1587) 旗 FactorySlots：工場は席の労働で能力が決まる＝割り当ての重みの輪の外
            prodW[pi] = s.LaborWeight * s.Scale;
            if (Catalog.IsLaborGood(s.GoodId)) continue;   // 労働力・高度労働力の生産者は配分競争の外（階級全体が役務を算出し、工場が市場で買う）
            laborTotalW[s.LaborPopIndex] += prodW[pi];
            laborCount[s.LaborPopIndex]++;
        }
        // 凍結は**両側**でなければ「1783年のまま」にならない。〔履歴 EconomyStep.cs#107〕
        if (cap && !warmFrozen)
        {
            // 減価は一定率。〔履歴 EconomyStep.cs#108〕
            double dep = coef.IndDepreciation;
            region.Industrialization *= 1.0 - dep;
            if (FactoryEquipment.SlotsActive(coef, region)) FactoryEquipment.WearSlots(region, dep, costL);   // (1606) ① 旗 SlotWear：席（(1625) 国営の席も）を工業化度と同じ率で傷める（旗 0＝(1602) ⑤ の席は減価しない）
        }

        // 主食(Staple)の good.Id ルックアップ（豊作/不作は主食RGO産出と自給にのみ効く）。役務(Service)も同様に索引。
        var isStaple = scratch.IsStaple;
        var isService = scratch.IsService;
        foreach (var g in region.Goods)
        {
            if (g.Id >= isStaple.Length) continue;
            if (g.Tier == GoodTier.Staple) isStaple[g.Id] = true;
            if (g.Tier == GoodTier.Service) isService[g.Id] = true;
        }

        // 土地（耕地）の収穫逓減：農村人口が耕地賦存量(ArableLand)を超えると土地作物RGOの産出が落ちる（農地＝固定生産要素）。未設定＝1.0（制約なし）。
        double regionLandFactor;
        // Σ Size は Run 中不変（Size の書き手なし）＝一度だけ集計して各所で共有（各所の再走査と同じ加算順＝ビット恒等）
        double totalPop = 0, urbanPop = 0, ruralPop = 0;
        foreach (var p in region.Pops) { totalPop += p.Size; if (p.IsUrban) urbanPop += p.Size; else ruralPop += p.Size; }
        regionLandFactor = Territory.LandFactor(region, ruralPop, coef);
        SubsistenceHead(region, scratch, demandGate, sleep, regionLandFactor, ng);   // (2104) c315ss 自給を先に（台帳 A114）：要る労働 L*・ĥ・自給の配列 self（作り手の周が農家の層の能力から取る）

        // 労働の重み：州の役割と動力の割合 m を数える。〔履歴 EconomyStep.cs#113〕
        double mPow = 0.0;
        byte[] lwRole = scratch.LwRole;
        // 役割の器を POP の数まで伸ばし、役割と m を数える。
        {
            if (lwRole.Length < npops) scratch.LwRole = lwRole = new byte[npops];
            LaborRoles(region, lwRole);
            mPow = PowerShare(region); if (costL is not null) costL[CostLedger.LaborPowerScans] += np;   // mPow〔履歴 EconomyStep.cs#114〕
        }
        if (insOn) Instruments.LwkRegion(region, coef);   // Instruments〔履歴 EconomyStep.cs#115〕

        // === ① 供給：能力＝労働（工業化度で生産性が上がる）。供給曲線。投入充足で律速（§9-A 注2）===
        var mcOf = scratch.McOf; System.Array.Fill(mcOf, double.NaN, 0, np);   // (1575) S08-047 ①の mc を④で使い回す（①を通らない生産者は NaN のまま）
        var seatZero = scratch.SeatZero; System.Array.Fill(seatZero, -1.0, 0, np);   // (1842) c250rs ①を通らない生産者（眠り・倒産）は −1＝今の DesiredOutput を読む
        var oneSeat = scratch.OneSeat; System.Array.Clear(oneSeat, 0, np);
        var seatsAtPlan = scratch.SeatsAtPlan; System.Array.Fill(seatsAtPlan, -1.0, 0, np);   // (2139) c323uh 窓で頭数を書かない作り手（眠り・倒産・席の道でない）は −1＝締めの後に書き直さない
        // (1144→1159) A-1 の写しを書く（読み手は清算と計器だけ）＝この環は全ての生産者の写しを書くか 0 へ戻す（清算は並べた生産者だけ 0 へ戻す）
        int headsLp = -1; double headsShare = 1.0;   // (1758) c225pw 頭数の配りの POP ごとの写し（州の中だけ）
        double handBase = LaborSupply.HandLaborBase(coef), engineerBase = LaborSupply.EngineerLaborBase(coef);   // (2210) c340lb 労働の基準（世界の定数）
        double lawHoursMul = 1.0 - Politics.RegionStateReach(region) * (1.0 - lawHoursOutput);   // 労働時間の法が届いた割合だけ、工場の働き手の時間が縮む
        double hydroEta = region.HydroEta();   // (1789) c235el 水の効き η＝H÷(H＋E＋D_w)（前の月の実際の産出で・州ごとに 1 回・下の水車と水力発電の能力に掛ける）
        for (int pi = 0; pi < np; pi++)
        {
            if (sleep[pi] == 1) { var sz = region.Producers[pi]; sz.T1OutPrev = 0; sz.T1Base = 0; sz.T1Mc = 0; continue; }   // continue〔履歴 EconomyStep.cs#116〕・(1159) 眠りの写しは 0
            var s = region.Producers[pi];
            if (s.Bankrupt) { s.Output = 0; s.HeadsLastMonth = 0; s.T1OutPrev = 0; s.T1Base = 0; s.T1Mc = 0; continue; }   // 倒産工場は操業停止（産出0。Scale0で労働も配分されない）。★(519→524) 頭数の控えも 0・(1159) 倒産の写しは 0
            int lp = s.LaborPopIndex;
            // 高度労働力の生産者＝階級全体が算出（fraction=1）。工場の能力は従来通り需要シェアで按分し（規模調整）、
            // 実際の雇用（賃金支払い）は役務の購入＝投入充足が律速する。
            // (1758) c225pw 頭数の配り（(1906) で旗を焼き込み）：労働力の生産者は同じ POP の頭数を 1÷max(1, Σ 採算の乗数×投入の充足) で分ける（値段・mc・眠り・倒産・門はこの環で書かない＝POP ごとに 1 回数えて写す）
            if (s.GoodId == Catalog.LaborId && headsLp != lp) { headsShare = LaborHeadsShare(region, coef, world, lp, gateOf, sleep, hydroEta); headsLp = lp; }
            double fraction = Catalog.IsLaborGood(s.GoodId) ? (s.GoodId == Catalog.LaborId ? headsShare : 1.0)
                : laborTotalW[lp] > Eps
                    ? prodW[pi] / laborTotalW[lp]   // laborTotalW〔履歴 EconomyStep.cs#117〕〔履歴 EconomyStep.cs#118〕
                    : laborCount[lp] > 0 ? 1.0 / laborCount[lp] : 1.0;
            // 不作は**畑（農作物RGO）**の産出を落とす（麦→小麦粉→パンと波及し食糧高騰）。工場（製パン所）は天候の影響を受けない
            // ＝供給減は連鎖を通って届く。小世界の主食RGO（食料・IsRgo未設定の旧式）は無投入で判別し従来どおり対象。
            bool fieldLike = s.IsRgo || s.Inputs.Count == 0;
            // 不作：天候依存度（各財固有の連続データ）で振れる。主食(tier)は全振れ／露地作物1.0／畜産0.45・漁獲0.35／鉱物・生糸・製造は0。
            double harvestSev = isStaple[s.GoodId] ? 1.0 : Catalog.WeatherExposure(s.GoodId);
            double effHarvest = region.HarvestFactor * region.WeatherBandFactor;   // 国の局地天候×緯度帯（気候帯）の天候＝積算（欧州一帯の凶作が国の不作に重なる）。単一国は帯=1.0で中立
            double harvestMul = fieldLike && harvestSev > 0 ? 1.0 + (effHarvest - 1.0) * harvestSev : 1.0;
            double mineralMul = Catalog.IsMineral(s.GoodId) ? region.MineralGrade(s, coef) : 1.0;   // mineralMul〔履歴 EconomyStep.cs#119〕
            // 役務（教育・医療・行政・高度労働力）＝労働集約のまま＝倍率に乗らない（ボーモルのコスト病）。ただし発見の門は役務も同じ門で読む。〔履歴 EconomyStep.cs#120〕
            bool isLabor = s.GoodId is Catalog.LaborId or Catalog.FarmLaborId;   // 人力（工場労働・農業労働）
            bool baumol = isService[s.GoodId] && !isLabor;
            // 下の産出スナップが「未発明か」を**この同じ値**で判定する＝能力の式と判定式が食い違わない。〔履歴 EconomyStep.cs#121〕
            double gate = gateOf[pi];   // 発見の門＝Run の頭で計算した Discovery.Gate(region, s) の値（レシピの行を国が発見したか・表に無いレシピ＝地理差は1・鉱床の後期の産地だけ傾斜・退場のレシピは後継の発見で0）
            bool factoryMade = !fieldLike && !baumol && !isLabor;   // 投入を持つ工場＝倍率は FactoryBoost の 1 本（AI と外国の資本の見込み OneSeatNow も同じ式を読む）
            double boost = factoryMade ? FactoryBoost(s, region, coef, gate)
                : baumol ? (s.GoodId == Catalog.DomesticServiceId ? coef.DomesticServiceProductivity : 1.0) * gate   // 構築時でなく毎月読む＝POB_COEF（シムを作った後の書き換え）が届く〔履歴 EconomyStep.cs#122〕
                : isLabor ? gate   // 04材化(c)：労働力の並存レシピ（畜力/蒸気/電動）の発見の門。人力・畜力・水車＝表に無い＝×1.0
                : region.ProductivityBonus * (1.0 + coef.EffBoost * s.EffFill)
                  * gate;        // RGO は効率化材(EffFill)で増産（工場は Eff=0）。(1750) c223se 工場の蒸気と電化の倍は消した＝動力の効きは労働力の並存レシピ（蒸気機関・電動）だけ（作者 11-11・11-30）
            // 飢饉・食料充足・扶養力の丁寧な機構に 戦争が一切影響しなかった欠落を閉じる（戦争→飢饉→闘争度→政変の連鎖）。〔履歴 EconomyStep.cs#123〕
            if (s.IsRgo && region.LastWarIntensity > 1e-12)
            {
                var gdw = Catalog.Goods[s.GoodId];
                if (gdw.Tier == GoodTier.Staple || s.GoodId == Catalog.LivestockId)
                    boost *= System.Math.Max(0.0, 1.0 - (s.GoodId == Catalog.LivestockId ? coef.WarLivestockOutputDamage : coef.WarFarmOutputDamage) * region.LastWarIntensity);
            }
            // 〔履歴 EconomyStep.cs#124〕阿片の闇栽培の因子は (1849) で消した（台帳 A079）。
            // 労働財（労働力・農業/高度労働力）の供給＝働ける人口：成人（男性＋女性×参加率）＋児童労働（許可時・半人前）。
            // (2210) c340lb 標準の人口の働き手（LaborSupply の 2 つの基準）で割る＝同じ構成の層は、いつ生まれても同じ能力。徴兵・戦死で男が減ると締まり（失われた世代）、
            // 児童労働の禁止は実物の供給ショック→賃金上昇＝成人労働者は禁止に賛成する政治。
            if (isLabor || s.GoodId == Catalog.AdvLaborId)
            {
                var lpop = region.Pops[lp];
                // 〔履歴 EconomyStep.cs#125〕
                double part = LaborSupply.FemaleParticipation(region, coef, lastSupply[lp]);
                // lwW の POP は下で WeightedWork で数える。〔履歴 EconomyStep.cs#126〕
                bool lwW = (lwRole[lp] & 3) != 0;
                // 〔履歴 EconomyStep.cs#127〕阿片の労働の削り（LaborFactor）は (1849) で消した（台帳 A079）。
                // 倍率排除④：女性参加・児童労働を時間配分から創発（家計困窮×賃金保持×就学）。較正harness（学校なし・retention=0）では旧式に恒等一致。
                lpop.ChildLaborRate = new Share(LaborSupply.ChildLaborRate(lpop, region, coef, lastSupply[lp]));   // 子供の労働時間割合（識字側＝TechEducationも同式を参照）
                double work = lwW ? WeightedWork(lpop, region, coef, part, (lwRole[lp] & 1) != 0 ? mPow : 0.0)
                    : LaborSupply.AdultWork(lpop.Ages, coef, part, 1.0) + lpop.AgeShareSpan(AgeSpan.Child10To15) * coef.ChildWorkFactor * lpop.ChildLaborRate.Value;
                double laborBase = lwW ? handBase : engineerBase;
                if (insOn) Instruments.LwkWork(region, lp, part, work, laborBase, s.GoodId == Catalog.LaborId ? lawHoursMul : 1.0, world);   // Instruments〔履歴 EconomyStep.cs#128〕
                // ⚠**新しい経路を作らない**＝既存の労働供給（この work）に乗せるだけ＝産出減・賃金上昇・食料不足は既存の市場が創発させる。〔履歴 EconomyStep.cs#129〕
                if (lpop.MilitiaShare.Value > 0) work *= System.Math.Max(0.0, 1.0 - lpop.MilitiaShare.Value);
                boost *= work / laborBase;
                if (s.GoodId == Catalog.LaborId) boost *= lawHoursMul;   // 工場の労働力だけ（農業労働力・技師は法の外）。建設と開業の見込みには掛けない＝代価は労働の値段と供給で出る
            }
            // 土地作物RGO（採取/農業のうち鉱物・労働・役務を除く＝穀物/畜産/木/綿花等）に土地の収穫逓減を適用。鉱物は鉱床(mineralMul)が別に律速。
            bool landUsing = fieldLike && !Catalog.IsMineral(s.GoodId) && !isLabor && !baumol;
            if (landUsing) boost *= regionLandFactor;
            // (1820) c244sd 補助への依存で能力を削る倍率は消した（台帳 A075・名簿 57・234・235）＝支えられた工場も能力は同じ。〔履歴 EconomyStep.cs#130〕
            // 0で不読＝旧恒等。〔履歴 EconomyStep.cs#131〕
            if (!factoryMade && coef.CivilWarEconomyDisruption > 0 && region.CivilWarActive)   // 工場の分は FactoryBoost の中
                boost *= 1.0 - coef.CivilWarEconomyDisruption;
            // 規模の経済（B-2）：工場財（投入連鎖を持つ非RGO）のみ、操業規模で生産性↑＝大工場ほど単位コスト安。
            // 規模 u＝前期産出/自国市場需要。u/(u+Half)で飽和（発散しない）。輸出で規模を伸ばす国ほどボーナス＝産業集中。RGO・役務・人力は対象外。
            // 〔線 fx/investsignal〕この節の式は FactoryBoost へ移した（読む所が 2 つになったため・値は同じ）。
            if (slotsOn && FactoryEquipment.Eligible(s)) { s.Capacity = FactoryEquipment.SlotCapacity(s, boost); }   // (1587) 旗 FactorySlots：席の能力（素の l で割る）・頭数は産出の目標の後（(1602) ②）
            else {
            s.Capacity = region.Pops[lp].Size * fraction * s.Productivity * boost * harvestMul * mineralMul;
            s.HeadsLastMonth = region.Pops[lp].Size * fraction;   // ★(519→524) 能力の式の頭数（Size×fraction）の控え＝書くだけ（線 sm の欄と書き手だけを持ち込んだ・能力の式は触らない）。読み手は旗 UnionBargaining が正のときの UnionBargaining の前走査と上乗せ・(1766) MinimumWageFloor.LaborSupply（床と AI の縛りの床の分子）
            }
            if (Region.IsHydroRecipe(s)) { s.Capacity *= hydroEta; if (!FactoryEquipment.Eligible(s)) s.HeadsLastMonth *= hydroEta; }   // (1789) c235el 水車と水力発電は州の水力の素の量を分け合う（削らない・H＝0 の州は 0）・頭数も η の分だけ取る（追記 §11）。(1829) c247hy 席の道がある世界（旗 FactorySlots と RecipeEquipment が正）の席になる工場（水力発電）の頭数には掛けない＝席の置きは頭数から席を作るので、掛けると置いた席が η 倍に縮み能力に η が 2 度効く（置いた後の頭数は席×稼働）・席の道の無い世界は頭数にも η（頭数÷能力をそろえる）
            if (s.GoodId == Catalog.FarmLaborId && lp == scratch.SsFi && scratch.SsRem > 0 && s.Capacity > 0 && IsHumanLaborSupply(s))
            {   // (2104) c315ss 自給を先に：農家の層の畑と変換の時間 L* を能力の後・目標の前に取る（頭数の控えも同じ比・前の月の産出は直さない）
                double c0 = s.Capacity;
                if (c0 >= scratch.SsRem) { scratch.SsT += scratch.SsRem; s.Capacity = c0 - scratch.SsRem; scratch.SsRem = 0; }
                else { scratch.SsT += c0; scratch.SsRem -= c0; s.Capacity = 0; }
                s.HeadsLastMonth *= s.Capacity / c0;
            }
            double t1Prev = s.Output;
            s.Output = SupplyTargetAt(s, region, coef, world, gate, out double profitFactor, out double t1Mc, out double t1Base);   // ① 供給の目標と追従（掛ける順は旧のまま＝括り出し）
            mcOf[pi] = t1Mc; if (slotsOn && FactoryEquipment.Eligible(s)) { s.HeadsLastMonth = FactoryEquipment.InjectedHeads(s); seatsAtPlan[pi] = s.Scale; }   // (1575) S08-047・(1602) ② 旗 1 の頭数＝注入された人数（席×稼働）＝窓の見込み（計画×前の月の比）・(2139) c323uh 組合が読む頭数は締めの後にその月の量で書き直す（席はこの時の数を控える）・窓から締めまでにこの頭数を読むエンジンの読み手は無い（読むのは計器 slotcmp_s と uh だけ）
            if (insOn) Instruments.Slotcmp(world!, region, s, boost, profitFactor, sleep, eqOn, slotsOn);   // (1607) slotcmp_s（読むだけ）
            s.T1OutPrev = t1Prev; s.T1Base = t1Base; s.T1Mc = t1Mc;   // (1144) T1 A-1 の写し（流れの値・読み手は清算と計器だけ）
            s.DesiredOutput = WantedOutput(s, region, profitFactor);   // 採算が合えば作りたい量（再点火トリクル用＝充足前）
            if (FactoryEquipment.Eligible(s)) oneSeat[pi] = OneSeatOutput(s, Region.IsHydroRecipe(s) ? boost * hydroEta : boost, profitFactor);
            seatZero[pi] = SeatZeroOrderBase(s, slotsOn, gate, Region.IsHydroRecipe(s) ? boost * hydroEta : boost, profitFactor);   // (1842) c250rs 席 0 の再開の注文の元（席 0 でなければ −1・DesiredOutput は変えない・水の効きは能力の行と同じく掛ける）
            produced[s.GoodId] += s.MadeOutput;   // (b1219 board2 L1) 作る量の見込み（計画×前の月の充足）の和・旧＝計画の和（清算の前の読み手＝原油の門 2 つ・主食の 2 段の頭・安い食の単価が読む・(2061) c303lb 線 B は計画のまま残す）
            if (s.Inputs.Count == 0)
            {   // (2061) c303lb 線 B（台帳 A110）：投入を持たない作り手は月の初めに計画の全量を作る（作った比 1）。投入を持つ作り手は自分の財の清算の直前に作る（ProduceAtClearing）
                scratch.Made[s.GoodId] += s.Output; scratch.ActOut[pi] = s.Output; scratch.ActSum[s.GoodId] += s.Output; scratch.FillP[pi] = 1.0;
                if (insOn) { Instruments.ProdGuardMade(world!, region, s, s.Output); Instruments.MadeOut(world!, region, s, s.Output); }   // (2036) c296pg prodguard_s・(2065) 作り手ごとの作った量の口（計器だけ）
            }
        }
        {   // (2104) c315ss 自給の割合 α＝取れた量÷要る労働（取り切れば 1・L*＝0 なら 0）を農家の層へ。豊作の余り F＝α×N′×(h−ĥ)×y を作物の財の
            //   その月に作った量（市場へ出る量）・売上の分けの分母・見込みの和の 3 つへ足す（売る道＝設計 §1-3 の案 A・代金は売上の分けの後に農家の層へ）。
            double a = scratch.SsL > 0 ? (scratch.SsRem <= 0 ? 1.0 : scratch.SsT / scratch.SsL) : 0.0;
            if (scratch.SsFi >= 0) { region.Pops[scratch.SsFi].SubsistenceShare = a; region.Pops[scratch.SsFi].SubsistenceUnits = scratch.SsT; }   // (2414) c384led 時間の帳の控え
            double over = scratch.SsH - scratch.SsHh;
            if (a > 0 && over > 0)
                foreach (var g in region.Goods)
                {
                    if (g.Tier != GoodTier.Staple || g.Id >= ng || !(scratch.SsNp[g.Id] > 0)) continue;
                    int cg = SubsCrop[g.Id];
                    double f = a * scratch.SsNp[g.Id] * over * SubsY[g.Id];
                    scratch.SsF[cg] += f; scratch.Made[cg] += f; scratch.ActSum[cg] += f; produced[cg] += f;
                    if (insOn) Instruments.ProdGuardSurplus(world!, region, cg, f);   // 番人 prodguard_s の作った量の帳に余りを入れる（計器だけ）
                }
        }
        if (costL is not null)   // 熱いループの中で台帳に足さず局所の和を周の後に足す〔履歴 EconomyStep.cs#136〕
        {
            long deadZ = 0, deadB = 0, deadS = 0, deadR = 0, deadO = 0;
            for (int pd = 0; pd < np; pd++)
            {
                if (sleep[pd] == 1) continue;
                var sd = region.Producers[pd];
                if (sd.Capacity != 0.0 || sd.Output != 0.0 || !(sd.ConstructionLeft <= 0.0)) continue;
                if (sd.LaborPopIndex >= 0 && sd.LaborPopIndex < region.Pops.Count && region.Pops[sd.LaborPopIndex].Size == 0.0) deadZ++;
                else if (sd.Bankrupt) deadB++;
                else if (isService[sd.GoodId]) deadS++;
                else if (sd.IsRgo) deadR++;
                else deadO++;
            }
            costL[CostLedger.DeadProdZeroPop] += deadZ; costL[CostLedger.DeadProdBankrupt] += deadB; costL[CostLedger.DeadProdService] += deadS; costL[CostLedger.DeadProdRgo] += deadR; costL[CostLedger.DeadProdOther] += deadO;
        }

        // 地域の工業化投資：投資家（資本家）が貯蓄から「建設の束」を買い工業化度を積む（→生産性↑・都市化上限↑）
        double construction = 0;
        double privateIndPerConstruction = coef.IndPerConstruction;   // privateIndPerConstruction〔履歴 EconomyStep.cs#137〕
        ConsBundle bundle = ConsBundle.Steel(coef);   // 資本家の建設の頭（BundleOf）か下の工場建設の頭で決め、需要・決済・繰越が同じ組を読む〔履歴 EconomyStep.cs#138〕
        double newShare = 0; int newPick = -1;   // 建った束のうち、まだ 1 スロット無い工場 1 つへ行く割合と、その番号（この月の局所の値）
        double factoryBuildUnits = 0;   // プレイヤーの工場建設（特定財）が今月消費する建設の束（材料・国庫負担。工賃はStepConstruction）
        double conGapMoney = 0;          // (2242) 建てたい額（見込みの分を除く）−予算（自国の通貨・月）＝贅沢の割り当てが引く
        double conLaborUnits = 0;        // 経5：資本家建設の工賃を労働力財として立てた需要量（工賃予算/労働価格・配給前）。〔履歴 EconomyStep.cs#139〕
        // (1803) c239sw 鉄道の石炭の門 railCoalGate は保守と一緒に消した。〔履歴 EconomyStep.cs#140〕
        double airFuelFull = 0, airFuelWant = 0, motorFuelFull = 0, motorFuelWant = 0;   // full=車両と機体が全部動く時の量（届いた燃料で動く割合の分母）・want=発注量（決済はこの量×ration＝militaryDemandの他の書き手と混ざらない）〔履歴 EconomyStep.cs#141〕
        // 経17：資本家建設束のうち先月から繰越した資材（律速で使い残した非律速成分）を今月適用した量（good.Id添字）。〔履歴 EconomyStep.cs#142〕
        double[]? conCarryApplied = null;
        int conWorker = -1;   // 建設の工賃の受け手（工場労働者）
        foreach (var pw in region.Producers) if (pw.GoodId == Catalog.LaborId) { conWorker = pw.LaborPopIndex; break; }
        if (cap && region.InvestorPopIndex >= 0)
        {
            bundle = BundleOf(region, coef);
            double costPerUnit = bundle.Cost(region);   // 建設の資材の束の費用（K の1本）
            double buildCostPerUnit = costPerUnit;
            // 〔履歴 EconomyStep.cs#145〕
            double budget = coef.IndInvestmentFrac.Close(Math.Max(0, region.Pops[region.InvestorPopIndex].Savings.Value));   // (1408) 項 5：型のまま読む（旧 .Value*）
            if (Instruments.On && world is not null) Instruments.InvfinBudget(world, region, budget);   // (1472) invfinr_s
            // 〔履歴 EconomyStep.cs#146〕＝無補償で工場を取られた資本家が次の投資を控える掛け算は消した（(2220) c342lf・取られた分は貯蓄の減りとして予算に出る）。
            // 民間の建設の望みは工場の儲けから決まる：D＝δ÷(h＋δ)×(儲けの項＋E)（式＝FactoryEquipment.PrivateBuildMoney・h＝国債の利回りの月の率・δ＝スロットの傷みの率）。
            //   政府の借入で国債の利回りが上がれば h が上がり、民間の建設は減る（締め出し）。工場の空きは売れた量＝儲けにすでに出ているので、別に掛けない。
            //   旧の式（工業化度の限界収益−ハードル・株高・識字の吸収・州の埋まり）の経緯〔履歴 EconomyStep.cs#147〕〔履歴 EconomyStep.cs#148〕〔履歴 EconomyStep.cs#149〕〔履歴 EconomyStep.cs#150〕
            RatePerMonth hold = Calendar.PerYearToPerMonth(world?.GovBondRatePerYear ?? coef.BondBaseRatePerYear);
            var want = FactoryEquipment.PrivateBuildMoney(region, hold, new RatePerMonth(coef.IndDepreciation), gateOf, oneSeat, mcOf, costL);
            newShare = want.EstShare; newPick = want.Pick;
            privateIndPerConstruction = PrivateIndPerConstruction(region, coef);   // 工業化度の書き手（決済の privateIndGain）だけが読む〔履歴 EconomyStep.cs#151〕
            double unitMoney = buildCostPerUnit * (1.0 + coef.ConstructionLaborWageFrac);   // 束 1 つの値段＝材料（経4で鉄道/機関車も可）＋工賃
            construction = Math.Min(want.Money, budget) / unitMoney;
            conGapMoney = Math.Max(0, want.Money - want.Est - budget);   // 予算で切られた額のうち、儲けの項の分だけを稼ぎから取り置く（見込み E は稼ぎに入っていないお金）
            if (Instruments.On && world is not null)
            {
                Instruments.Construction(world, want.Money / unitMoney, budget / unitMoney, want.Money - want.Est, want.Est, unitMoney, construction);   // 〔履歴 EconomyStep.cs#152〕
                Instruments.ConsRegion(world, region, want.Money / unitMoney, budget / unitMoney, unitMoney, construction);   // 〔履歴 EconomyStep.cs#153〕
                Instruments.ConsTerms(world, region, in want, unitMoney);   // 〔履歴 EconomyStep.cs#154〕
                Instruments.PbuildPlan(world, region, gateOf, want.Money, want.Est, budget, construction * unitMoney);   // pbuild_s
            }
            // 控除した量は決済で built に足し戻す（手持ち資材が工業化に結実）。〔履歴 EconomyStep.cs#155〕
            region.ConstructionCarryover ??= new double[ng];
            conCarryApplied ??= new double[ng];
            AddConsWithCarry(investDemand, conCarryApplied, region.ConstructionCarryover, bundle.G0, bundle.Q0 * construction);
            AddConsWithCarry(investDemand, conCarryApplied, region.ConstructionCarryover, bundle.G1, bundle.Q1 * construction);
            AddConsWithCarry(investDemand, conCarryApplied, region.ConstructionCarryover, bundle.G2, bundle.Q2 * construction);
            AddConsWithCarry(investDemand, conCarryApplied, region.ConstructionCarryover, bundle.G3, bundle.Q3 * construction);
            // 労働量＝工賃予算/労働価格で換算（材料cost比例の工賃を労働財の量へ）。〔履歴 EconomyStep.cs#156〕
            double lWagePrice = Catalog.LaborId < ng ? Math.Max(region.Markets[Catalog.LaborId].Price, Eps) : 1.0;
            if (Catalog.LaborId < ng && conWorker >= 0)
            {
                conLaborUnits = coef.ConstructionLaborWageFrac * costPerUnit * construction / lWagePrice;
                investDemand[Catalog.LaborId] += conLaborUnits;
            }
            // 式・順序は抽出前と同一＝ CapitalEnabled=true の州ではビット恒等。〔履歴 EconomyStep.cs#157〕
            AccumulateFactoryBuild(region, coef, bundle, investDemand, ref factoryBuildUnits, world);
            // (1803) c239sw インフラ保守の払い（工業化度に比例するセメント・技師・労働・鉄道の石炭の需要）を消した＝席の傷みと二重・何も直さない払い（設計 skeleton_1209 丁）。席の傷みの建て直しは建設が受け持つ。鉄道の石炭の需要も一緒に消え、代わりの運転費は足さない。〔履歴 EconomyStep.cs#158〕〔履歴 EconomyStep.cs#159〕〔履歴 EconomyStep.cs#160〕〔履歴 EconomyStep.cs#161〕
            // (1750) c223se 投資家の送電網の敷設（送電容量の在庫と劣化）は消した＝工場の電化の判断が消え、容量の頭打ちを電動のレシピへ付け替えると汎用の投入の道に例外が要るため（案 (α)）。(1789) c235el 送電網と電化インフラの財も消した。
        }
        else if (coef.MachineGoodId < ng && coef.CementGoodId < ng)
        {
            // 従来は材料費ゼロ・工賃のみで完成する抜け道（素材階層+αの導入で価値が増すため恒久閉鎖）。〔履歴 EconomyStep.cs#162〕
            bundle = BundleOf(region, coef);
            AccumulateFactoryBuild(region, coef, bundle, investDemand, ref factoryBuildUnits, world);
        }

        // 軍需調達：国家が軍需財を消費（平時の維持＋戦時増）。財源＝国庫（予算内に収める）。消費が入力へ波及（火薬/鉛/帆船…）。
        System.Array.Clear(region.StateSpent);   // 区分つき（TreasuryCat）の今月の未精算＝精算の後も次のこの行までは先月の値として残る（月初の請求のうち工場の材料と民営の補助が読む・Fiscal.MonthClaims）
        bool milProc = region.MilitaryScale > 0 && AllPresent(coef.MilitaryGoods, ng);   // 小シナリオ（軍需財を持たない）は対象外
        // 陸の装備は首都のまま（milProc の枝は触らない）。〔履歴 EconomyStep.cs#163〕
        bool navPort = !milProc && region.NavalOrder is not null && AllPresent(coef.FleetGoodIds, ng);
        // Run 内で不変なので4つの装備表ぶんだけ先に引く（読み手は下の2つの milProc ブロックだけ＝軍需の無い州では引かない）。〔履歴 EconomyStep.cs#164〕
        double[] milRates = coef.MilitaryRates, qRates = coef.MilitaryQualityRates,
                 t3Rates = coef.MilitaryTier3Rates, airRates = coef.MilitaryAirRates;
        if (milProc)
        {
            milRates = DiscoveredRates(region, coef, coef.MilitaryGoods, coef.MilitaryRates);
            qRates = DiscoveredRates(region, coef, coef.MilitaryQualityGoods, coef.MilitaryQualityRates);
            t3Rates = DiscoveredRates(region, coef, coef.MilitaryTier3Goods, coef.MilitaryTier3Rates);
            airRates = DiscoveredRates(region, coef, coef.MilitaryAirGoods, coef.MilitaryAirRates);
        }
        if (milProc)
        {
            // estCost〔履歴 EconomyStep.cs#165〕
            double signalBudget = region.MilitaryBudgetCeiling;
            var basePlan = PlanBaseArms(region, coef, milRates, signalBudget);
            double estCost = basePlan.EstCost;
            // ★1で切らない生の比（軍の恒常性の信号）。〔履歴 EconomyStep.cs#166〕
            double affordRaw = estCost > Eps ? signalBudget / estCost : 1.0;
            region.MilitaryAffordRaw = affordRaw;
            // 残余カスケード＝基本段→上位段→tier3→空軍の入れ子で**残余**が流れる（予算が基本段に届かない国は上位以上が0）。〔履歴 EconomyStep.cs#167〕
            for (int b = 0; b < coef.MilitaryGoods.Length; b++)
            {
                int bg = coef.MilitaryGoods[b];
                double bMul = LandMul(coef, bg);
                militaryDemand[bg] += basePlan.Order(BaseArmsNeedQty(region, milRates[b], bMul), BaseArmsWarQty(region, coef, b, milRates[b], bMul)) * PriceAfford(bg);
            }
            // 武器庫に在る車両の分だけ注文する（車両は自動車の発見の後にしか無い＝掘削の前の紙の注文は立たない）。原油を掘る国かどうかは見ない。〔履歴 EconomyStep.cs#168〕
            double motorRate = MotorFuelRate(region, coef), vehicles = VehicleShare(region, coef, milRates);
            motorFuelFull = FuelNeedQty(region.MilitaryScale, motorRate, 1.0);
            motorFuelWant = basePlan.Order(FuelNeedQty(region.MilitaryScalePeace, motorRate, vehicles), FuelNeedQty(region.MilitaryScale - region.MilitaryScalePeace, motorRate, vehicles)) * PriceAfford(Catalog.CrudeOilId);   // (2347) 輜重の自動車と同じ割り
            if (motorFuelWant > 0) militaryDemand[Catalog.CrudeOilId] += motorFuelWant;
            // OrderTier〔履歴 EconomyStep.cs#169〕

            // ★段2a：見積もりは**実際に発注する量**（不足分）で立てる。〔履歴 EconomyStep.cs#170〕
            double OrderTier(int[] goods, double[] rates, double remainingBudget)
            {
                Span<double> tierQ = goods.Length <= 16 ? stackalloc double[goods.Length] : new double[goods.Length];   // 量は 1 度だけ引く（費用と発注で同じ値）
                double cost = 0;
                for (int b = 0; b < goods.Length; b++)
                {
                    tierQ[b] = TierQty(region, coef, goods[b], rates[b], true, LandMul(coef, goods[b])) * PriceAfford(goods[b]);   // (2367) 望む量＝不足分×値段の門
                    cost += tierQ[b] * region.Markets[goods[b]].Price;   // TierCost（atWant）と同じ和・同じ順
                }
                double tAfford = BudgetShare(remainingBudget, cost);
                // Length〔履歴 EconomyStep.cs#171〕
                for (int b = 0; b < goods.Length; b++)
                    militaryDemand[goods[b]] += tierQ[b] * tAfford;
                return cost * tAfford;
            }

            // 上位軍需（機関銃・装甲艦）：基本装備を整えた残余予算で調達＝戦力の質的乗数（富裕/軍国国ほど届く）。
            if (AllPresent(coef.MilitaryQualityGoods, ng))
            {
                double remaining = Math.Max(0, region.MilitaryBudget - basePlan.PaidCost);
                double remaining3 = Math.Max(0, remaining - OrderTier(coef.MilitaryQualityGoods, qRates, remaining));

                // #16 tier3軍需（戦車・弩級戦艦）：上位装備を整えた更なる残余予算で調達（最高コスト＝富裕/軍国/晩期のみ届く）。
                if (AllPresent(coef.MilitaryTier3Goods, ng))
                {
                    double remainingA = Math.Max(0, remaining3 - OrderTier(coef.MilitaryTier3Goods, t3Rates, remaining3));

                    // MilitaryAirGoods〔履歴 EconomyStep.cs#172〕
                    if (AllPresent(coef.MilitaryAirGoods, ng))
                    {
                        // 燃料は届く見込みの機体の分だけ（月の頭に控えた planeShare）。〔履歴 EconomyStep.cs#174〕
                        var airPlan = PlanAirArms(region, coef, airRates, remainingA, planeShare);
                        double airFuelRate = AirFuelRate(region, coef);
                        airFuelFull = FuelNeedQty(region.MilitaryScale, airFuelRate, 1.0);
                        for (int b = 0; b < coef.MilitaryAirGoods.Length; b++)
                            militaryDemand[coef.MilitaryAirGoods[b]] += region.MilitaryScale * airRates[b] * airPlan.ArmsShare * PriceAfford(coef.MilitaryAirGoods[b]);
                        airFuelWant = FuelNeedQty(region.MilitaryScale, airFuelRate, airPlan.FuelShare) * PriceAfford(Catalog.CrudeOilId);
                        if (airFuelWant > 0) militaryDemand[Catalog.CrudeOilId] += airFuelWant;
                    }
                }
            }
        }

        // afford と価格の門は陸の装備と同じ形。〔履歴 EconomyStep.cs#175〕
        double fleetCost = 0;
        double[]? fleetQ = (milProc || navPort) ? region.NavalOrder : null;
        if (fleetQ is not null) fleetCost = FleetOrderCost(region, coef, fleetQ, true);   // (2367) 望む量の費用
        if (fleetQ is not null)
        {
            double fAfford = BudgetShare(region.NavalBudget, fleetCost);
            for (int k = 0; k < fleetQ.Length; k++)
                if (fleetQ[k] > 0) { int fg = coef.FleetGoodIds[k]; militaryDemand[fg] += fleetQ[k] * fAfford * PriceAfford(fg); }
        }

        // 必要量＝MilitaryUpkeepScale×参加人数（Simulation の MilitaryScale と同じ換算）× DiscoveredRates（未発見の装備は要らない）。〔履歴 EconomyStep.cs#176〕
        List<(FactionState F, double Scale, double[] Rates, double[] Want, double[] Order, List<(Pop P, double Share)> Payers)>? rebelOrders = null;
        if (coef.RebelArmsMarketEnabled > 0 && world is not null && world.Factions.Count > 0 && AllPresent(coef.MilitaryGoods, ng))
        {
            foreach (var f in world.Factions)
            {
                if (!ReferenceEquals(f.Region, region)) continue;
                double size = 0, funds = 0;
                var payers = new List<(Pop P, double Share)>();
                foreach (var p in region.Pops)
                {
                    if (p.Size <= 1e-9) continue;
                    double part = FactionSnapshot.Participation(world, p);
                    if (!(part > 0)) continue;
                    var (bloc, ideo) = FactionSnapshot.BlocIdeo(p);
                    if (bloc != f.Bloc || ideo != f.Ideo) continue;
                    size += p.Size * part;
                    double cash = Math.Max(0, p.Savings.Value) * part;
                    funds += cash;
                    payers.Add((p, cash));
                }
                if (size <= 1e-9) continue;   // 今月は参加者なし＝買わず武器庫も触らない（運動の不在は四半期の Factions.Step が扱う）
                double scale = coef.MilitaryUpkeepScale * size;
                double[] rates = DiscoveredRates(region, coef, coef.MilitaryGoods, coef.MilitaryRates);
                double estCost = 0;
                for (int b = 0; b < coef.MilitaryGoods.Length; b++)
                    estCost += scale * rates[b] * region.Markets[coef.MilitaryGoods[b]].Price;
                double afford = estCost > Eps ? Math.Min(1.0, funds / estCost) : 0.0;   // 予算＝参加者の貯蓄。割りの分母は門の前の必要の費用＝国軍は (2367) で二重（割りと値段の門）を外した。反乱は A178 で据え置き
                double leak = world.CivilianArmsBan ? Contraband.LeakFraction(region.AdminFill, coef) : 1.0;   // 禁止＝取り締まれた分だけ買えない（前月の行政充足を読む＝Simulation の禁制品と同じ）
                var want = new double[coef.MilitaryGoods.Length];
                var order = new double[coef.MilitaryGoods.Length];
                double planned = 0;
                for (int b = 0; b < coef.MilitaryGoods.Length; b++)
                {
                    int g = coef.MilitaryGoods[b];
                    double mul = LandMul(coef, g);
                    want[b] = scale * rates[b] * mul;                                      // 必要量（afford前）＝国軍の equipWant と同じ式
                    order[b] = scale * rates[b] * afford * mul * PriceAfford(g) * leak;    // 発注＝必要量 × 割り × 値段の門 × 漏れ（国軍の (2367) の形とは違う・A178 で据え置き）
                    rebelDemand[g] += order[b];
                    planned += order[b] * region.Markets[g].Price;
                }
                if (funds > Eps)
                    for (int i = 0; i < payers.Count; i++)
                    {
                        double share = payers[i].Share / funds;   // 財布の比で払う（貯蓄0の参加者は払わない）
                        var pp = payers[i].P;
                        payers[i] = (pp, share);
                        pp.RemainingBudget = Math.Max(0, pp.RemainingBudget - planned * share);
                    }
                rebelOrders ??= new();
                rebelOrders.Add((f, scale, rates, want, order, payers));
            }
        }

        // 〔履歴 EconomyStep.cs#177〕
        double PriceAfford(int gid) => StatePriceAfford(region, coef, gid);   // PriceAfford〔履歴 EconomyStep.cs#178〕

        // 行政調達（軍事費の行政版）：国家が官僚の算出する「行政」を買う。予算不足や官僚不足＝AdminFill<1。
        double adminNeed = 0, adminWant = 0, adminMul = 1.0;
        bool adminProc = region.BureaucratPopIndex >= 0 && Catalog.AdminId < ng;
        if (adminProc)
        {
            adminNeed = coef.AdminNeedPerPop * totalPop;
            // AdminDistanceMul〔履歴 EconomyStep.cs#179〕
            if (world is not null) adminMul = Fiscal.AdminDistanceMul(world, region);
            // **予算の制約（afford）は残す**＝それ自体が「価格相応」   （高くなれば同じ金で買える量は減る）。〔履歴 EconomyStep.cs#180〕
            adminWant = StateProcureWant(adminNeed, region.Markets[Catalog.AdminId].Price, adminMul, region.AdminBudget, out double est);
            if (Instruments.On && world is not null) Instruments.AdminNeedPurchase(world, region, est);   // AdminNeedPurchase〔履歴 EconomyStep.cs#181〕
            militaryDemand[Catalog.AdminId] += adminWant;   // 国家需要として総需要に算入（軍需と同じ経路）
        }

        // 上下水道調達（#4 施設化・行政の公共事業版）：国家が施設の算出する「上下水道」を行政費で買う。充足率＝衛生（過密の疫病を抑える）。
        double infraNeed = 0, infraWant = 0;
        bool infraProc = HasProducerOf(region, Catalog.InfrastructureId, ng);   // 施設(producer)が在る国だけ＝無い世界は InfraFill=1.0 で疫病なし（従来挙動）
        if (infraProc)
        {
            infraNeed = coef.InfraNeedPerUrban * urbanPop;
            infraWant = StateProcureWant(infraNeed, region.Markets[Catalog.InfrastructureId].Price, 1.0, region.InfraBudget, out _);   // infraWant〔履歴 EconomyStep.cs#182〕
            militaryDemand[Catalog.InfrastructureId] += infraWant;   // 国家需要（行政・軍需と同じ経路）
        }

        // 兵の給与を、兵が食を買う前に渡す（請求は今月の食の値段で数えてある＝値上がりした月の食も、その月の給与で買える）。SoldierPayBudget＝州の兵の数×単価×払える率。
        // 払えない月は単価が r で下がる＝充足↓＝弱兵。〔履歴 EconomyStep.cs#183〕〔履歴 EconomyStep.cs#319〕
        if (region.SoldierPopIndex >= 0)
        {
            var sp = region.Pops[region.SoldierPopIndex]; double pay = region.SoldierPayBudget;
            sp.EarnedPerMonth += new MoneyPerMonth(pay); sp.RemainingBudget += Calendar.OneMonthOf(new MoneyPerMonth(pay)).Value;
            region.StateSpent[(int)TreasuryCat.Army] += pay;
        }

        // === ② 工場の投入需要 ＋ 財ごとの生産者数 ===
        // (1750) c223se 工場の電化と蒸気動力の買いの判断（倍が払う電力と石炭）は消した＝動力は労働力の並存レシピ（蒸気機関・電動）が電力と石炭を投入として買う。〔履歴 EconomyStep.cs#184〕
        var effNeed = scratch.EffNeed;      // RGO効率化材の購入量
        var effChosen = scratch.EffChosen;  // 今期その産者が選んだ効率化材の good.Id（候補から最安を選択。-1＝買わない）
        for (int i = 0; i < np; i++) effChosen[i] = -1;
        // 効率化材の解禁判定＝財の解禁（Run の頭で1回求めた goodGate＝その州の生産者の門の最大・生産者の居ない財は既定のレシピの行）。
        for (int pi = 0; pi < np; pi++)
        {
            if (sleep[pi] == 1) continue;   // continue〔履歴 EconomyStep.cs#185〕
            var s = region.Producers[pi];
            producerCount[s.GoodId]++;
            // ★(spi) 休んだ生産者（この月の産出0・作りたい量0＝採算の率0）は下の段が 0 を足すか 0 を書くだけ＝飛ばす（恒等）：
            //   投入の需要 Output×eq＝0・再点火 max(0, 割合×作りたい量−産出)×eq＝0（trickleFill は 0 のまま）・
            //   効率化材の量 Output×…＝0（effChosen は −1 のまま＝読み手は effNeed＞0 のときだけ選んだ財を読む）。財の生産者の数（上）は数える。
            double reigBase = ReignitionBase(s, seatZero[pi]);   // (1842) c250rs 再点火の注文の元（席 0 の工場は 1 席の能力×採算・他は DesiredOutput）
            if (s.Output == 0 && reigBase == 0) continue;
            foreach (var inp in s.Inputs)
            {
                double eq = inp.QtyPerOutput;   // (1750) c223se 電化の省人（EffectiveQty）は消した＝名前どおりの量
                // 経1：Output ベースの投入は通常の需要＝配給され、消費され、支払われる。〔履歴 EconomyStep.cs#186〕
                inputNeed[inp.GoodId] += s.Output * eq;
                double trickle = Math.Max(0, coef.ReignitionDemandFrac.Value * reigBase - s.Output) * eq;   // 供給ベースを超える再点火分＝止まった工場の再開発注
                trickleFill[pi] += trickle * region.Markets[inp.GoodId].Price;   // 発注額（下で持ち主の予算を通してから需要へ入れる＝A3）
                // 新＝**止まった工場の持ち主が払い、売った側がその金を受け取る**。〔履歴 EconomyStep.cs#187〕
            }
            // RGO効率化の意思決定（電化のRGO版）：候補のうち profit-gate を通る**最安**を選ぶ（市場が安い増強材を採る＝並存レシピと同思想）。
            // profit-gateで「消費した効率化材＞増えた産出」が構造的に起きない（材が高騰すれば自動で買い控え＝工具が奪い合いなら火薬へ逃げ、両方高ければ買わない）。
            double outPrice = region.Markets[s.GoodId].Price;
            int chosen = -1; double bestPrice = double.MaxValue;
            foreach (int bg in s.EffGoods)
            {
                if (bg < 0 || bg >= ng) continue;
                // 生産者が居ない財は既定のレシピの行で判定＝財の解禁（goodGate）そのもの。〔履歴 EconomyStep.cs#188〕
                if (!(goodGate[bg] > 0)) continue;   // goodGate〔履歴 EconomyStep.cs#189〕
                double bp = region.Markets[bg].Price;
                if (coef.EffBoost * outPrice <= coef.EffPerOutput * bp) continue;   // 割に合わない
                if (bp < bestPrice) { bestPrice = bp; chosen = bg; }
            }
            if (chosen >= 0)
            {
                effNeed[pi] = s.Output * coef.EffPerOutput;
                effChosen[pi] = chosen;
                effDemand[chosen] += effNeed[pi];   // コア需要と別建て＝残余だけ配給（最低優先）
            }
        }
        // 実支払いは決済で Paid へ。〔履歴 EconomyStep.cs#190〕
        // (2313) 食の代金（層ごとの市場の必要×安い食の単価）を、持ち主の予算を使う前に出す（家計の予算は読まない）。食の頭が同じ結果を読む。
        int foodN = StapleBill(region, coef, scratch, demandGate, produced, region.Goods.Count, ng, out double foodPMin, out double foodUnit);
        // (1990) c286pb 植民地の不在地主の産地（Colonial.AbsenteeRgo・首都の投資家が居る州＝④の absentee と同じ区分）の再点火の注文は、在地の持ち主の予算を通さず
        //   首都の投資家の持ち高（World.Transfer が削るのと同じ max(0, 貯蓄)）で充足を決める＝min(1, 持ち高÷州の不在地主の注文の和)（持ち高に連続＝崖なし）。
        //   請求は在地の口座の支払いに載せず、④で持ち主へ払う地代から同じ額を引く（送る正味も同じ額だけ減る）＝在地の所得と地代の帳簿に素通しの額を残さない・
        //   正味が負なら RemitAbsenteeRent が首都の投資家から埋める（新しいお金の道は作らない）。
        Pop? absOwner = world is not null && region.Tier == RegionTier.Colonial ? Colonial.AbsenteeOwner(world, region) : null;
        double absOrder = 0;
        for (int pi = 0; pi < np; pi++)
        {
            int oi = region.Producers[pi].OwnerPopIndex;
            if (!(trickleFill[pi] > 0 && oi >= 0 && oi < region.Pops.Count)) continue;
            if (absOwner is not null && Colonial.AbsenteeRgo(region, region.Producers[pi])) absOrder += trickleFill[pi];
            else trickleOwner[oi] += trickleFill[pi];
        }
        double absHeld = absOwner is not null && absOwner.Savings.Value > 0 ? absOwner.Savings.Value : 0;
        double absFill = absOrder > 0 ? Math.Min(1.0, absHeld / absOrder) : 0;
        double[]? absBill = absOrder > 0 ? new double[np] : null;   // 不在地主の産地の請求（決済で書き④で正味から引く・この月だけの作業配列）
        if (insOn) Instruments.FoodFirstOrder(world!, region, trickleOwner, scratch.F2M, foodUnit);   // (2313) f2_s の注文の列（注文の前の予算を計器の側へ控える）
        for (int k = 0; k < region.Pops.Count; k++)
        {
            var o = region.Pops[k]; double bill = scratch.F2M[k] * foodUnit, next = scratch.F2M[k] * scratch.F2CheapUnit;
            scratch.FoodKeep[k] = next - Math.Min(next, Calendar.OneMonthOf(o.EarnedPerMonth).Value);   // 〔線 fx/nextfood〕翌月の食の代金＝今月と同じ額（棚が空の月は籠の最も安い買い値で数える）。今月の稼ぎは月の終わりに入り翌月の食に使えるので、残す分は稼ぎが落ちた月のための 1 か月分の貯え。買い物の前に受け取る給与（ここまでに今月の稼ぎへ入った分）は食の代金に当たる＝その分だけ残さない（兵は給与が払えない月の貯えが薄い）
            if (!(trickleOwner[k] > 0)) continue;
            double fill = Math.Min(1.0, Math.Max(0, o.RemainingBudget - bill) / trickleOwner[k]);   // (2313) 食の代金を残した後の予算から取る（食べてから商売へ回す）
            o.RemainingBudget -= trickleOwner[k] * fill;
            trickleOwner[k] = fill;   // 以後は持ち主ごとの充足率
        }
        if (scratch.LuxCon.Length < region.Pops.Count) { int n = region.Pops.Count; scratch.LuxCon = new double[n]; scratch.LuxLam = new double[n]; scratch.LuxW = new double[n]; scratch.LuxNeed = new double[n]; }
        var luxCon = scratch.LuxCon; System.Array.Clear(luxCon);   // (2242) 持ち主ごとの建設と再開の発注の見込みの払い C
        for (int pi = 0; pi < np; pi++)
        {
            var s = region.Producers[pi];
            int oi = s.OwnerPopIndex;
            double fill = trickleFill[pi] > 0 && oi >= 0 && oi < region.Pops.Count ? (absBill is not null && Colonial.AbsenteeRgo(region, s) ? absFill : trickleOwner[oi]) : 0;
            trickleFill[pi] = fill;   // 以後は生産者ごとの充足率（決済が同じ量を再現して請求する）
            if (!(fill > 0)) continue;
            if (!(absBill is not null && Colonial.AbsenteeRgo(region, s)))   // 不在地主の請求は在地の払いに載らない
                foreach (var inp in s.Inputs)
                    luxCon[oi] += Math.Max(0, coef.ReignitionDemandFrac.Value * ReignitionBase(s, seatZero[pi]) - s.Output) * inp.QtyPerOutput * fill * region.Markets[inp.GoodId].Price * region.Markets[inp.GoodId].LastRation.Value;
            foreach (var inp in s.Inputs)
                inputTrickle[inp.GoodId] += Math.Max(0, coef.ReignitionDemandFrac.Value * ReignitionBase(s, seatZero[pi]) - s.Output) * inp.QtyPerOutput * fill;
        }

        // 2 か所で止める：①月初（ここ・家計の与信の分岐の前＝負の穴を借りて埋めて買う形を避ける）②買う場所（下の `affordable`＝②の塵は月初の床では届かない）。〔履歴 EconomyStep.cs#192〕
        if (Instruments.On && world is not null)
            foreach (var p in region.Pops)
                if (p.RemainingBudget < 0) { world.DiagSfBudgetNegCumPopMonthK += p.Size; world.DiagSfBudgetNegCumAmount -= p.RemainingBudget; }
        // 月初の床（追記 2 の訂正 6）：家計の与信の分岐（下の `shortfall`）が負の残りの予算の穴まで借りて買わない（Savings は触らない＝貯蓄の記帳は不変・否定形＝NaN も 0）
        foreach (var p in region.Pops) if (!(p.RemainingBudget > 0)) p.RemainingBudget = 0;

        insEnt?.Start();   // Start〔履歴 EconomyStep.cs#193〕
        // === ③ 各財の取引（消費＝予算制約・優先度順 §9-B、＋工場投入需要＋投資需要）===
        // 消費順＝第1キー tier（エンゲル：生存→日用→贅沢は価格に依らず維持）／第2キー＝食・贅沢・役務は 1 個の値段の**安い順**。
        // 食でない日用の財は組で同時に買う（DailyDemand＝払う額をふつうの値段の比で分ける）＝並びは清算の順だけを決める：割高な財が先（荷の無い財ほど割高＝届かなかったお金が残りの日用の財へ回る）。
        int ngoods = region.Goods.Count;
        HouseholdTable(region, coef, scratch, demandGate, isService, urbanPop, totalPop, ng);
        if (scratch.ConsumeOrder.Length < ngoods) scratch.ConsumeOrder = new Good[ngoods];
        var consumeOrder = scratch.ConsumeOrder;
        for (int ci = 0; ci < ngoods; ci++) consumeOrder[ci] = region.Goods[ci];
        System.Comparison<Good> consumeCmp = (a, b) =>
        {
            int fd = (b.Nutrition > 0).CompareTo(a.Nutrition > 0);   // (1935) c273ff 第 1 の鍵＝食の財（栄養が正）が先＝肉 3 財は日用品の並びから抜けて食の塊に入る
            if (fd != 0) return fd;
            int t = ((int)a.Tier).CompareTo((int)b.Tier);
            if (t != 0) return t;
            // List.Sort は introsort＝**不安定**で、   タイブレークを入れないと同 Tier・同価格の並びが region.Goods の並び順（＝配列長依存）に落ちる。〔履歴 EconomyStep.cs#194〕
            if (IsDailyShare(a)) { int k = scratch.BuyKey[b.Id].CompareTo(scratch.BuyKey[a.Id]); return k != 0 ? k : a.Id.CompareTo(b.Id); }
            int pcmp = region.Markets[a.Id].Price.CompareTo(region.Markets[b.Id].Price);
            return pcmp != 0 ? pcmp : a.Id.CompareTo(b.Id);
        };
        // ★(spt2) 前の月の並びから挿入で並べ直す（NearSort の注・NaN の値段・顔ぶれの違い・大きな崩れ・同値の月は元の全部の並べ替え＝結果は同じ）。
        //   前の並びは州ごとの作業領域（ConsumePrev・セーブに載らない・無くても同じ結果）。
        var consumePrev = ConsumePrev.GetValue(region, static _ => new ConsumePrevBox());
        if (scratch.SortSlot.Length < ng) scratch.SortSlot = new int[ng];
        if (scratch.SortBuf.Length < ngoods) scratch.SortBuf = new Good[ngoods];
        if (!NearSort.TryReorder(consumeOrder.AsSpan(0, ngoods), consumePrev.Keys, consumePrev.N, x => x.Id, consumeCmp, x => double.IsNaN(region.Markets[x.Id].Price), scratch.SortSlot, scratch.SortBuf))
            System.Array.Sort(consumeOrder, 0, ngoods, System.Collections.Generic.Comparer<Good>.Create(consumeCmp));
        NearSort.Remember<Good>(consumeOrder.AsSpan(0, ngoods), x => x.Id, ref consumePrev.Keys, ref consumePrev.N);
        // (2242) c347lx 贅沢と家事奉仕の λ（POP ごと）＝先月の手取りの残り÷λ＝1 の費用。ここでは LastRation・BoughtPrev がまだ先月の値・先月の稼ぎは荷の代金を返した後の手取り（清算の頭で引いてある）。〔履歴 EconomyStep.cs#195〕〔履歴 EconomyStep.cs#196〕〔履歴 EconomyStep.cs#197〕
        if (cap && construction > 0)
        {   // 建設の払いの見込み：持ち越しを引いた注文×値段×先月の届いた割合＋工賃（決済の *Got・labPay と同じ形）
            double ConBuy(int g, double q) => Math.Max(0, q * construction - (conCarryApplied?[g] ?? 0)) * region.Markets[g].Price * region.Markets[g].LastRation.Value;
            luxCon[region.InvestorPopIndex] += ConBuy(bundle.G0, bundle.Q0) + ConBuy(bundle.G1, bundle.Q1) + ConBuy(bundle.G2, bundle.Q2) + ConBuy(bundle.G3, bundle.Q3)
                + (conLaborUnits > 0 && Catalog.LaborId < ng ? conLaborUnits * region.Markets[Catalog.LaborId].Price * region.Markets[Catalog.LaborId].LastRation.Value : 0);
        }
        double[] luxLambda = ResidualLambda(region, coef, world, scratch, demandGate, isService, taxClaims, conGapMoney, warmFrozen);
        if (costL is not null) costL[CostLedger.LuxuryAllotPops] += region.Pops.Count;
        // ★純記帳の準備だけ＝ここでは何も決めない（力学の読み手はゼロ）。〔履歴 EconomyStep.cs#198〕
        int popClassLen = 0;
        foreach (var p in region.Pops) if (p.ClassId >= popClassLen) popClassLen = p.ClassId + 1;
        // 〔履歴 EconomyStep.cs#199〕同業組合の取り分は (1853) で消した。
        // 主食の台帳（前計算 1 段＋決済後の締め 1 段）は常に走る（旧の旗 2 本は焼き込み済み・c201fc）。〔履歴 EconomyStep.cs#200〕
        Instruments.FdDiag? fdd = Instruments.On ? Instruments.FdBegin(region) : null;   // fdd〔履歴 EconomyStep.cs#201〕
        double[] fdSelf = []; int f2S = 0, f2N = 0;   // (1714) f2＝食の 2 段の段 1・f2S＝主食の数（並びの先頭）・f2N＝2 回目に訪れる籠の財の数
        {
            if (fdd is not null) StapleFoodPrepare(region, demandGate, regionLandFactor, ng, fdd);
            if (insOn) Instruments.ArtfamMonth(world!, region);   // (2250) artfam_s：月の行を開く（主食の頭が b と cMin を渡す前）
            fdSelf = scratch.StapleSelf; f2N = StapleTwoTierHead(region, scratch, foodN, foodPMin, foodUnit, consumeOrder, ngoods, costL, out f2S); if (insOn) { Instruments.F2Head(world!, region); Instruments.FoodFirstHead(world!, region, trickleOwner, scratch.F2M, scratch.F2Q1, f2N); }   // (1714) 頭で λ・M・借りの不足・2 回目の順（計器 f2_s は旗によらず自分の式で λ を数える）
            if (costL is not null) costL[CostLedger.StapleLedgerPops] += (long)region.Pops.Count;   // 計算量の台帳：前計算 1 段＋決済後の締め 1 段
        }
        // 飛ばす側でも GoodNeed・GoodDemand には +0 を書く（財ごとの作業欄＝飛ばすと前の財の値が残る）。〔履歴 EconomyStep.cs#202〕
        bool skipZeroPop = !insOn && insSpend is null && insEnt is null && fdd is null;
        long skippedZero = 0;
        long dayMoves = 0;   // 日用の財の境を動かした回数（計算量の台帳の「消費：POP×財」に足す）
        int consumedGoods = 0;   // POP のループを回した財（必要の無い財を除く）＝計算量の台帳の「消費：POP×財」（財のループの後にまとめて足す）
        // (2061) c303lb 線 B（台帳 A110・形 S）：清算の順＝家計の順から投入を先にたどる深さ優先の順（作り手は自分の財の清算の直前に、その月に届いた投入で作る）。
        //   輪の財（労働力から投入をたどって届き、かつ労働力へたどる財）の作り手が労働力を買う辺だけ切る（名のある例外 1）。食の 2 回目は清算の順で最後の食の財の後。
        long cntOrder = 0, cntCyc = 0, cntR1 = 0, cntRes = 0, cntProd = 0; double clampQ = 0;   // 計算量の台帳の 5 行（局所の和を周の後に足す）・0 に留めた量の和（番人 zeroClampQ）
        int f2Food = f2S;   // 家計の順の食の塊の長さ（清算の順で f2S を書き換える前の値＝取り置きが読む）
        var clearOrder = BuildClearOrder(region, consumeOrder, ngoods, sleep, ng, scratch, out int f2Ins, ref cntOrder, ref cntCyc);
        if (f2N > 0) f2S = f2Ins;
        if (Catalog.LaborId < ng)
        {   // 労働力の 2 段の 1 段目の比 r1（名のある例外 1・比例）：輪の財の作り手は r1 で受け取る（受け取る量＝r1×cycOrd）＝輪の財はその月の機械の労働力を使えない。
            //   (2102) c314lb 式：M′＝min(mach, tot−cycOrd)・r1＝min(1, av0÷(tot−M′))（分母 1e-12 以下は 1）。2 段目（輪の外の買い手・機械の労働力ができた後の普通の清算）の比＝min(1, (av0＋made−r1×cycOrd)÷(tot−cycOrd))。
            //   r1＜1 の時は av0＝r1×(tot−M′) なので 2 段目の比＝min(1, r1＋(made−r1×M′)÷(tot−cycOrd))。向き：made＝mach なら輪の外は r1 以上／mach≧tot−cycOrd で av0＜cycOrd なら輪の外は 1／made＜r1×M′（石炭や馬が届かず機械の労働力が作れない月）なら輪の外は r1 より低い＝作れなかった分は輪の外の買い手だけが負う。
            //   mach は機械の労働力の作り手の作る量の見込み（計画×前の月の届いた比）＝〈前の月の比で見込む形〉（例外〈作り手の見込み〉A116 の窓）。2 段目の注文 tot−cycOrd が 1e-12 以下の月は式を解かず、普通の清算の留め（注文 1e-12 以下なら在庫があれば比 1・無ければ 0）に任せる。
            //   分子＝労働力の在庫＋投入なしで作った労働力・全ての注文（再点火の注文を含む）から、機械の労働力（投入を持つ労働力の作り手＝畜力・蒸気・電動）の計画で賄われる分を除く。
            //   賄われる分＝min(機械の労働力の計画の和, 全ての注文−輪の注文)（輪の注文は全ての注文に含まれる＝差は丸めの桁より下に行かない・下限で削る形は置かない〈AI の推奨・確認待ち〉）。
            int L = Catalog.LaborId;
            double av0 = region.Markets[L].Stock + scratch.Made[L];
            double tot = inputNeed[L] + investDemand[L] + militaryDemand[L] + rebelDemand[L] + inputTrickle[L];
            double cycOrd = 0, mach = 0;
            for (int pi = 0; pi < np; pi++)
            {   // 輪の注文と機械の労働力の計画の和を作り手の 1 つの周で数える
                if (sleep[pi] == 1) continue;
                var s = region.Producers[pi];
                if (scratch.CycProd[pi]) foreach (var inp in s.Inputs) if (inp.GoodId == L) cycOrd += s.Output * inp.QtyPerOutput;
                if (s.GoodId == L && s.Inputs.Count > 0) mach += s.MadeOutput;   // (b1219 board2 L1) 機械の労働力の作る量の見込み（計画×前の月の充足）
            }
            cntR1 += np;
            double den = tot - Math.Min(mach, tot - cycOrd);
            scratch.R1 = den > 1e-12 ? Math.Min(1.0, av0 / den) : 1.0;   // 分母が 0（労働力の注文が無い月）は比 1
            scratch.CycOrd = cycOrd; scratch.S1 = scratch.R1 * cycOrd; scratch.R1On = true;
            if (insOn) Instruments.ProdGuardR1(world!, region, scratch.R1, !(den > 1e-12));   // (2102) c314lb 番人 prodguard_s の 2 段目の比−r1（計器だけ）
        }
        DailyBoard(region, consumeOrder, ngoods, ng, scratch, coef);
        int npopR = region.Pops.Count;
        if (scratch.PosC.Length < ng) scratch.PosC = new int[ng];
        for (int i = 0; i < ngoods; i++) scratch.PosC[consumeOrder[i].Id] = i;
        if (scratch.FoodUnmet.Length < npopR) { scratch.FoodUnmet = new double[npopR]; scratch.Res = new double[npopR]; } else System.Array.Clear(scratch.FoodUnmet);
        bool p2Done = f2N == 0;   // 食の 2 回目をもう清算したか（取り置きが食の 2 回目の分を見込むかを決める）
        long lagN = 0;   // まだ清算していない投入を前の月の配り率で読んだ作り手（番人 lagProdMonths・計器だけ）
        for (int coi = 0; coi < ngoods + f2N; coi++)
        {
            bool p2 = coi >= f2S && coi < f2S + f2N; var good = p2 ? scratch.F2Order[coi - f2S] : clearOrder[coi < f2S + f2N ? coi : coi - f2N];   // (1714) p2＝2 回目（(2061) 清算の順で最後の食の財の後に籠の財を買い値の安い順に訪れる）・旗 0 は f2N＝0＝clearOrder[coi]
            int gi = good.Id;
            var m = region.Markets[gi];
            bool staple = good.Tier == GoodTier.Staple;
            bool food = good.Nutrition > 0;   // (1935) c273ff 食の財（栄養が正の 8 財）＝欲しい量は頭の食の混ざり・届いた量は FoodMet へ
            double needUnit = scratch.NeedUnit[gi];   // 1 人あたりの必要（月の頭の表）
            bool housingGood = gi == Catalog.HousingId && coef.HousingNeedPerUrban > 0;   // 都市住宅（housing-urban-rent-absent）〔履歴 EconomyStep.cs#205〕
            double popDemand = 0;
            // ⚠ p.GoodNeed・p.GoodDemand は財ごとの作業欄＝飛ばすと前の財の値が残る＝この財の後段で2つを読むループも一緒に飛ばす     （新聞は識字・教育は子供から必要を作る＝対象外。〔履歴 EconomyStep.cs#207〕
            bool needless = !scratch.BuyOn[gi];
            // ★必要の無い財は楔・価格弾力の冪を求めない（計算量・恒等）：下で使うのは POP のループ（needless なら回さない）と後段の POP のループ（同）だけ＝needless の財では値が読まれない。
            bool residualGood = LuxuryResidual.IsResidualGood(good, isService[gi]);   // 〔履歴 EconomyStep.cs#213〕
            double stateMonop = 0, distM = 0, monRent = 0, insure = 0, buyerPrice = 0, priceFactor = 0;
            if (!needless)
            {
                // BuyerWedge〔履歴 EconomyStep.cs#208〕
                (stateMonop, distM, monRent, insure) = BuyerWedge(region, coef, gi, isService[gi]);
                buyerPrice = scratch.BuyBp[gi];
                // 自己価格弾力（基準からの乖離→需要）と交差弾力（主食内の相対価格による再配分）を**指数空間で一度に合成し単一クランプ**する（audit #8）。〔履歴 EconomyStep.cs#209〕
                // 買えるかは予算制約が決める＝買えなければ FoodMet<FoodNeed で飢える。〔履歴 EconomyStep.cs#210〕
                priceFactor = scratch.BuyPf[gi];   // (1935) 食の財は値段の冪と削りを読まない（量は頭の食の混ざりで決める）
            }
            if (!needless && !p2) consumedGoods++;
            if (insEnt is not null && !needless && !p2) insEnt.GoodBegin(staple ? 0 : good.Tier == GoodTier.Daily ? 1 : good.Tier == GoodTier.Luxury ? 2 : 3);   // 〔履歴 EconomyStep.cs#212〕
            int pIdx = -1;   // POP の添字（所得の因子と λ を引く）
            bool resOn = !needless && !p2 && ReserveFor(region, gi, consumeOrder, f2Food, f2N, p2Done, scratch, coef, isService, luxLambda, ref cntRes);   // (2061) c303lb 家計の順の取り置き（名のある例外 2）
            bool daily = !needless && IsDailyShare(good);
            if (!needless && !p2)
            foreach (var p in region.Pops)
            {
                pIdx++;
                if (skipZeroPop && p.Size == 0.0) { p.GoodNeed = 0; p.GoodDemand = 0; skippedZero++; continue; }   // skipZeroPop〔履歴 EconomyStep.cs#214〕
                p.GoodNeed = HouseholdNeed(p, gi, scratch, coef);
                // 経済の行動であって政治の量ではない＝食料の二重計上にならない（思想⑨）。〔履歴 EconomyStep.cs#218〕
                double marketNeed = staple ? p.GoodNeed * (1.0 - p.SubsistenceShare * scratch.SsHh) : p.GoodNeed;   // 自給分は市場に出さない（農民）。〔履歴 EconomyStep.cs#219〕(2104) c315ss＝GoodNeed×M÷N（M＝N×(1−α×ĥ)・農家以外は α＝0）
                double demand = 0;
                if (marketNeed > 0 || (food && scratch.F2M[pIdx] > 0) || (staple && !p2 && p.SubsistenceShare > 0))   // (2104) c315ss 自給で満ち市場の必要が 0 の農家の層も 1 回目は通す（食べた量の記帳＝下の sub）・(1935) 食の財は財ごとの自給に依らず POP の市場の必要 M を籠で分けた量（主食の 1 財の市場の必要が 0 でも、M＞0 の POP は混ざりの分を買う）
                {
                    double desired = food ? scratch.F2Q1[pIdx * f2N + scratch.F2Pos[gi] - 1] : HouseholdWant(marketNeed, pIdx, good, isService[gi], luxLambda, scratch);   // (1935) c273ff 食の財＝1 回目は頭の食の混ざりの欲しい量（M×s×κ）
                    if (fdd is not null && staple) { fdd.MarketNeed += marketNeed; fdd.Desired += desired; }   // SubsistenceShare〔履歴 EconomyStep.cs#221〕
                    // 〔履歴 EconomyStep.cs#223〕
                    // 〔履歴 EconomyStep.cs#224〕（棚が目標の 1/4 を切ると主食の欲しい量を最大 1.5 倍にする買い占めの倍は消した＝線 fx/towngate3）
                    // 〔履歴 EconomyStep.cs#225〕（主食が買えないときの借りの入口は消した）
                    double own = resOn ? p.RemainingBudget - scratch.Res[pIdx] : p.RemainingBudget;   // (2061) 家計の順で前にあってまだ清算していない財の取り置きを除く
                    double left = food ? own : own - scratch.FoodKeep[pIdx];   // 〔線 fx/nextfood〕食の外の物は、翌月の食の代金を残した余りで買う（今月の食には使ってよい）
                    if (!(left > 0)) left = 0;
                    double affordable = left / buyerPrice; if (!(affordable > 0)) affordable = 0;   // 税込みの実効価格で買える量〔履歴 EconomyStep.cs#226〕買い値 0（保険の肩代わりが 10 割）で日用のお金も 0 の月の 0÷0 は 0
                    demand = Math.Min(daily ? DailyDemand(p, pIdx, good, desired, left, scratch, coef, ref dayMoves) : desired, affordable);
                    if (insOn && Tg.Pe) Instruments.PeRow(world!, region, coef, good, pIdx, demand, desired, buyerPrice, food, residualGood);   // (2254) priceelas_s
                    if (insOn) { insRows++; if (demand < desired - 1e-12) insBound++; insDesired += desired * buyerPrice; insDemand += demand * buyerPrice; }
                    if (insEnt is not null) insEnt.Want(pIdx, desired);   // priceFactor〔履歴 EconomyStep.cs#227〕
                }
                p.GoodDemand = demand;
                popDemand += demand;
            }
            if (p2) popDemand = StapleWant2(region, scratch, buyerPrice, coi - f2S, f2N, costL);   // (1714) 2 回目の欲しい量＝min(残り R, 残りの予算÷買い値)・(1718) R の代わりに 2 回目の初めの残り×配りの割合
            // コア需要（消費・工場投入・建設投資・軍需）＝通常の比例配給。〔履歴 EconomyStep.cs#229〕
            double coreDemand = p2 ? popDemand : popDemand + inputNeed[gi] + investDemand[gi] + militaryDemand[gi] + rebelDemand[gi]   // coreDemand〔履歴 EconomyStep.cs#230〕
                              + inputTrickle[gi];
            if (!p2) ProduceAtClearing(region, gi, sleep, ration, scratch, world, insOn, ref lagN, ref cntProd);   // (2061) c303lb この財の作り手は、先に清算した投入のその月の配り率で作る
            double available = p2 ? m.Stock : m.Stock + scratch.Made[gi];   // (1714) 2 回目の在庫＝1 回目の残り・(2061) 売るのはその月に作った量だけ（旧＝在庫＋計画の和）
            bool twoL = !p2 && scratch.R1On && gi == Catalog.LaborId;
            if (twoL)
            {   // (2061) 労働力の 2 段目：1 段目で輪の財の作り手へ売った分を除いた在庫を、残りの注文へ（売りと注文は下で帳へ戻す）。
                //   非負の量の留め（物理で負になれない量の丸めの留め・大きさを削る上限や下限ではない〈AI の推奨・確認待ち〉）。0 に留めた量の和は番人の zeroClampQ で数える。
                available -= scratch.S1; coreDemand -= scratch.CycOrd;
                if (available < 0) { clampQ += -available; available = 0; }
                if (coreDemand < 0) { clampQ += -coreDemand; coreDemand = 0; }
                if (insOn && !(coreDemand > 1e-12)) Instruments.ProdGuardSt2OrdZero(world!, region);   // (2102) c314lb 2 段目の注文が 1e-12 以下＝普通の清算の留めに任せた月（計器だけ）
            }
            double coreSold = coreDemand > 1e-12 ? Math.Min(available, coreDemand) : 0;
            double rationNow = coreDemand > 1e-12 ? coreSold / coreDemand : (available > 1e-12 ? 1.0 : 0); if (!p2) ration[gi] = rationNow; if (insOn && !p2) Instruments.ProdGuardMarket(world!, region, gi, inputNeed[gi], inputTrickle[gi], rationNow);   // (2036) c296pg prodguard_s・(1714) 2 回目の配り率は局所（ration[gi] は 1 回目のまま＝工場の払いが読む）・(2007) c289dz 需要 0 の月は min(1, 届く量÷需要) の需要→0 の極限（届く量が正なら 1・0 なら 0）。渡しと払いは coreSold＝0 のまま
            if (gi == coef.SoapGoodId)
            {   // 石鹸の充足＝家計に届いた量（層ごとに必要まで＝下の充足の台帳 met と同じ数え方）÷家計の必要。衛生（Region.Sanitation）が読む。必要の無い月は 0（作業欄は前の財の値＝読まない）
                double soapNeed = 0, soapMet = 0;
                if (!needless) foreach (var p in region.Pops) { soapNeed += p.GoodNeed; soapMet += Math.Min(p.GoodNeed, p.GoodDemand * ration[gi]); }
                region.SoapFill = soapNeed > 0 ? soapMet / soapNeed : 0;
            }
            // 1934拡張E3：新聞/ラジオの per-pop 充足（予算×配給で実際に読めた率）。国民意識（CrownParliament）と政治意識（Politics）が読む。
            if (gi == Catalog.NewspaperId)
                foreach (var p in region.Pops) p.NewsFill = p.GoodNeed > Eps ? PoliticalQuantities.Clamp01(p.GoodDemand * ration[gi] / p.GoodNeed) : 0;
            else if (gi == Catalog.RadioId)
                foreach (var p in region.Pops) p.RadioFill = !needless && p.GoodNeed > Eps ? PoliticalQuantities.Clamp01(p.GoodDemand * ration[gi] / p.GoodNeed) : 0;   // 必要の無い財＝必要0＝0（作業欄は前の財の値＝読まない）
            if (housingGood) region.HousingFill = needUnit > 0 ? (coreDemand > 1e-12 ? ration[gi] : 0) : 1.0;   // (2007) 門の開いた州で需要 0＝家計が住居を買えない＝0（需要で読む）。住居充足＝移民摩擦へ。都市化ゲート未満の州＝住居需要なし＝過密なし(1.0)
            // 価格はコア＋効率化の総需要で形成＝高需要なら高騰し、profit-gateで効率化用途が自然に買い控える（史実の奪い合い）。〔履歴 EconomyStep.cs#232〕
            double effResid = Math.Max(0, available - coreSold);
            double effSold = !p2 && effDemand[gi] > 1e-12 ? Math.Min(effResid, effDemand[gi]) : 0;
            if (!p2) effRation[gi] = effDemand[gi] > 1e-12 ? effSold / effDemand[gi] : 0;
            double totalDemand = p2 ? coreDemand : food ? coreDemand - popDemand * (1 - rationNow) + effDemand[gi] : coreDemand + effDemand[gi];   // トリクル超過分は coreDemand に既算入・(1935) 食の財の 1 回目は家計の届かない分を記さない（2 回目と届かない残り X で 1 度だけ記す）
            if (food) scratch.F2HhRec += p2 ? popDemand : popDemand * rationNow;   // (1935) 計器 f2_s の二重計上の数え（家計の記した食の需要の和）
            double sold = coreSold + effSold;
            if (insOn && Tg.Pe) Instruments.PeMarket(world!, region, gi, m.Price, popDemand, coreDemand - popDemand + effDemand[gi], available, p2);   // (2254) priceelas_s
            m.LastDemand = p2 ? m.LastDemand + totalDemand : totalDemand;                          // 次期の労働配分の重み（効率化需要も含む＝価格上昇に反映）
            clearPrice[gi] = m.Price;

            // popが1単位も欲しがらなかった月は配列ごと落とす（null）＝BaseNeed=0 の財（鉄鉱石・機械…）に配列を作らない。〔履歴 EconomyStep.cs#236〕
            double[]? popBought = null;
            if (p2) popBought = popDemand > Eps && popClassLen > 0 ? (m.PopBought is { } pb2 && pb2.Length == popClassLen ? pb2 : (m.PopBought = new double[popClassLen])) : m.PopBought; else if (popDemand > Eps && popClassLen > 0)
            {   // (1714) 2 回目（p2）は 1 回目の欄に足す（消さない）
                popBought = m.PopBought;
                if (popBought is null || popBought.Length != popClassLen) m.PopBought = popBought = new double[popClassLen];
                else Array.Clear(popBought);
            }
            else m.PopBought = null;
            if (isService[gi] && good.BaseNeed > 0 && !(gi == Catalog.DomesticServiceId))   // 家事奉仕は比例の配給（下の else）へ〔履歴 EconomyStep.cs#237〕
            {
                // === 役務（教育・医療）の優先配分 ===
                // 「教育は下層POPが優先的に買い、なお余った分を中流が買う」＝中流に届く。
                // 比例配給ではなく階層順に在庫を埋める。役務は充足の比（Pop.NeedFill）に数えない＝生活水準の較正を変えず、
                // 効果は Fill（識字の天井・人口扶養力・昇格ゲート）として別経路で効く。
                foreach (var p in region.Pops)
                {
                    if (gi == Catalog.EducationId) p.EducationFill = 0;
                    else if (gi == Catalog.HealthcareId) p.HealthFill = 0;
                }
                sold = 0;
                double remaining = available;
                for (int rank = 0; rank < ServiceRankCount && remaining > 1e-12; rank++)
                {
                    double groupDemand = 0;
                    foreach (var p in region.Pops) if (ServiceRank(p) == rank) groupDemand += p.GoodDemand;
                    if (groupDemand <= 1e-12) continue;
                    double take = Math.Min(remaining, groupDemand);
                    double gr = take / groupDemand;
                    foreach (var p in region.Pops)
                    {
                        if (ServiceRank(p) != rank) continue;
                        double qty = p.GoodDemand * gr;
                        if (popBought is not null) popBought[p.ClassId] += qty;   // 純記帳（項目6）：役務も「自腹で買った分」だけ数える（義務教育の国庫肩代わりは下の別ブロック＝入れない）
                        double sale = qty * m.Price, monopoly = sale * stateMonop, pay = sale + monopoly;   // 役務の上乗せは専売だけ
                        p.PaidPerMonth += new MoneyPerMonth(pay); if (insOn) Instruments.LuxNeed(region, p, pay);
                        if (insSpend is not null) Instruments.AddSpend(insSpend, p.ClassId, gi, pay, qty, sale, monopoly);   // Instruments〔履歴 EconomyStep.cs#241〕
                        p.RemainingBudget -= pay; TakeMonopoly(region, monopoly);   // 専売の上乗せは国庫へ
                        revenue[gi] += sale;               // 受講料/診療費 → 教師・聖職者・医者の売上（保存）。
                        double fill = p.GoodNeed > Eps ? Math.Min(1.0, qty / p.GoodNeed) : 0;   // (2332) 必要の無い層（学齢の子の居ない兵士・人の居ない層）は 0＝買っていない役務で識字を上げない
                        if (gi == Catalog.EducationId) p.EducationFill = fill;
                        else if (gi == Catalog.HealthcareId) p.HealthFill = fill;
                    }
                    remaining -= take;
                    sold += take;
                }
                // 義務教育：popが買えなかった必要量を**教育費スライダーの割合だけ**国庫が買い与える＝全民就学・ただし多大な財政コスト（教師給与を国家が払う）。〔履歴 EconomyStep.cs#243〕
                if (gi == Catalog.EducationId && region.CompulsoryEduFunding > Eps)
                {
                    double unmet = 0;
                    if (remaining > 1e-12)
                    {
                        foreach (var p in region.Pops) if (!p.IsSoldier && p.GoodNeed > Eps) unmet += p.GoodNeed * Math.Max(0, 1.0 - p.EducationFill);
                    }
                    else
                    {
                        foreach (var p in region.Pops) if (!p.IsSoldier && p.GoodNeed > Eps) unmet += Math.Max(0, p.GoodNeed - p.GoodDemand);   // 供給が尽きた月：予算の足りなさ
                        if (costL is not null) costL[CostLedger.ConsumePopGoods] += region.Pops.Count;   // 計算量の台帳（診断）：尽きた月の POP の 1 周
                    }
                    // 財源率（教育費スライダー：満額1.0＝全民就学・半分＝半数就学）も行政の届きも**天井にだけ**効く。〔履歴 EconomyStep.cs#246〕
                    double want = unmet * region.CompulsoryEduFunding;   // 国庫の買いたい分（旧の take の式から Math.Min(remaining, …) を外した中身）
                    double take = Math.Min(remaining, want);
                    double boughtQty = 0;
                    if (take > 1e-12)
                    {
                        boughtQty = take;
                        double gr = take / unmet;   // Σ_p need×(1−fill)×gr ＝ unmet×gr ＝ take（保存）
                        foreach (var p in region.Pops)
                        {
                            if (p.IsSoldier || p.GoodNeed <= Eps) continue;
                            double qty = p.GoodNeed * Math.Max(0, 1.0 - p.EducationFill) * gr;
                            if (qty <= 0) continue;
                            double pay = qty * m.Price;
                            revenue[gi] += pay;
                            region.StateSpent[(int)TreasuryCat.Education] += pay;     // 国庫→教師（国家が授業料を肩代わり＝保存）
                            region.CumEducationCost += pay;   // 診断：義務教育費の累積（UI予算表示）
                            p.EducationFill = Math.Min(1.0, p.EducationFill + qty / p.GoodNeed);
                        }
                        sold += take;
                        m.LastDemand += take;             // 国家購入も需要として記録（次期の労働配分の重み）
                    }
                    if (want > boughtQty) m.LastDemand += want - boughtQty;   // 供給が足りる月は want == boughtQty で 0 を足さない）〔履歴 EconomyStep.cs#247〕
                }
                ration[gi] = totalDemand > 1e-12 ? Math.Min(1.0, sold / totalDemand) : (available > 1e-12 ? 1.0 : 0);   // (2007) c289dz 需要 0 の月は極限の向き（:1463 と同じ）
            }
            else
            {
                // 需要の階層（エンゲルの法則）：「空腹」と「紅茶がない」を同じ台帳で数えない。〔履歴 EconomyStep.cs#254〕
                double needW = food || gi == Catalog.DomesticServiceId ? 0.0 : good.Tier switch { GoodTier.Daily => coef.DailyNeedWeight, GoodTier.Luxury => coef.LuxuryNeedWeight, _ => 1.0 };
                // 必要の無い財（上の needless）＝どの POP も買う量0・必要0＝このループは支払い・売上・国庫・台帳へ +0.0 を足し（各欄は月初に +0 から積む＝−0 にならない）、
                //   0 の特権の取り分を捨て（Privileges.Record は正の額だけ）、充足の台帳（GoodNeed>Eps）に入らない＝回さない（作業欄は前の財の値＝読まない）。
                int insI = -1;   // insI〔履歴 EconomyStep.cs#255〕
                if (!needless)
                for (int fdI = 0; fdI < region.Pops.Count; fdI++)   // region〔履歴 EconomyStep.cs#256〕
                {
                    var p = region.Pops[fdI];
                    if (skipZeroPop && p.Size == 0.0) continue;   // skipZeroPop〔履歴 EconomyStep.cs#257〕
                    double qty = p2 ? StapleTake2(scratch, fdI, p.GoodDemand, available, coreDemand, rationNow) : p.GoodDemand * ration[gi];   // (1909) 2 回目は届く見込みの分を先に配る
                    if (insEnt is not null) insI++;
                    if (popBought is not null) popBought[p.ClassId] += qty;   // 純記帳（項目6）：この財を実際に買ったのは誰か＝階級別の量
                    // 経13：補助のベースを基礎価格(m.Price)から税・流通込み総額へ揃える（buyerPrice の (1-insure) と整合）。〔履歴 EconomyStep.cs#259〕
                    double insureBase = m.Price * (1.0 + (stateMonop + distM));
                    double subsidy = qty * insureBase * insure;   // 健康保険(#3)：医薬品の購入費の insure 割合を国家が肩代わり（insure>0 は医薬品のみ）
                    double pay = qty * m.Price * (1 + stateMonop + distM + monRent) - subsidy;  // 専売＋流通マージン＋独占レント込み − 国家負担分＝popの実支払い
                    p.PaidPerMonth += new MoneyPerMonth(pay);
                    if (insOn) { if (residualGood) Instruments.LuxOrder(region, p, p.GoodNeed * priceFactor * luxLambda[fdI] * buyerPrice, p.GoodDemand * buyerPrice, pay); else Instruments.LuxNeed(region, p, pay); }   // 計器 lux_s：贅沢は欲しい額・注文した額・払った額、ほかは必需の実の払い
                    if (insSpend is not null) Instruments.AddSpend(insSpend, p.ClassId, gi, pay, qty, qty * m.Price, qty * m.Price * (stateMonop + (monRent > 0 && !(gi == Catalog.TeaId && region.InvestorPopIndex >= 0 && region.InvestorPopIndex < region.Pops.Count) ? monRent : 0)));   // InvestorPopIndex〔履歴 EconomyStep.cs#260〕
                    if (insEnt is not null && !p2) insEnt.Pay(insI, ration[gi], buyerPrice);   // buyerPrice〔履歴 EconomyStep.cs#261〕
                    p.RemainingBudget -= pay;
                    // ⚠無いと「パン代が浮いて布を買う」＝飢饉の月に満足度が上がる符号反転（隔離プローブで 0.20→1.00）。〔履歴 EconomyStep.cs#262〕
                    if (food && p2 && coi == f2S + f2N - 1)   // (1714) 旗 1 の主食は 2 回目の最後の財でだけ（届かない分は次の財へ持ち越す）・(1723) 最後の財で 1 度だけ
                    {
                        double unfilled = p2 ? scratch.F2R[fdI] - qty : p.GoodDemand - qty;   // (1723) POP の届かなかった残りの必要（F2R はこの財の届いた量を :1807 で引く前）＝籠 2 財以上でも残りを最後の財で 1 度だけ留める・(1935) 留めの単価は頭の F2HoldBp（籠の主食の格の財の最も高い買い値＝肉 3 財の値で留めない）
                        if (unfilled > 0) { double hold = unfilled * scratch.F2HoldBp; if (p2 && hold > p.RemainingBudget) hold = p.RemainingBudget > 0 ? p.RemainingBudget : 0; p.RemainingBudget -= hold; }   // (1723) 留めは残りの予算で買える分まで（予算の縛り＝StapleWant2 の afford と同じ形）〔線 fx/nextfood〕翌月の食の代金 FoodKeep はこの分で減らさない＝減らすと、食が届かない月ほど食の外を多く買う（浮いた食の代金が同じ月に流れる）
                    }
                    revenue[gi] += qty * m.Price;             // 消費者の支払い（税・マージン抜き）を売上へ（実支払いベース＝保存の要）
                    region.StateSpent[(int)TreasuryCat.Welfare] += subsidy;             // 国家の医療費負担（国庫→生産者＝保存。pop が払わない分を国庫が補填）
                    TakeMonopoly(region, qty * m.Price * stateMonop);   // 専売は国庫へ
                    if (distM > 0) region.Pops[region.MerchantPopIndex].EarnedPerMonth += new MoneyPerMonth(qty * m.Price * distM);   // 流通マージン＝商人の収入（消費者→商人で保存）
                    if (monRent > 0)   // タスクC：独占レント＝茶(74)は資本家(東インド会社)へ・投資家の層の無い州は国庫へ（消費者→保有者で保存）
                    {
                        double monPay = qty * m.Price * monRent;
                        if (gi == Catalog.TeaId && region.InvestorPopIndex >= 0 && region.InvestorPopIndex < region.Pops.Count)
                        {
                            region.Pops[region.InvestorPopIndex].EarnedPerMonth += new MoneyPerMonth(monPay);
                            // 独占の記帳（特権の台帳）は消した。〔履歴 EconomyStep.cs#264〕
                        }
                        else region.StateSpent[(int)TreasuryCat.StateMonopoly] -= monPay;
                        // 注〔履歴 EconomyStep.cs#265〕
                    }
                    if (food && !p2) { double rq = scratch.F2Q1[fdI * f2N + scratch.F2Pos[gi] - 1] - qty; if (rq > 0) { scratch.F2Rj[gi] += rq; scratch.FoodUnmet[fdI] += rq; } }   // (2061) FoodUnmet＝層ごとの食の 1 回目の届かなかった量（取り置きの食の 2 回目の見込み）   // (1935) 財ごとの 1 回目の残り R_j（欲しい量−買えた量の正の部分）＝2 回目の届かない残り X を配る重み
                    if (p2 || (food && !staple)) { scratch.F2Raw[fdI] += qty * good.Nutrition; scratch.F2R[fdI] -= qty; } else if (p.GoodNeed > Eps)
                    {   // (1714) 2 回目（p2）は届いた量だけを積む（自給と必要は 1 回目で数えた）
                        // 経2（飢饉の深さ）：自給充足の収穫係数。〔履歴 EconomyStep.cs#266〕
                        double sub = staple ? p.GoodNeed * p.SubsistenceShare * fdSelf[gi] : 0;   // 自給で満たした分（市場外・無償）＝(2104) c315ss 食べた量 X_j＝必要×α×k_j×ĥ×(E÷E_k)。不作は自給も減らす＝足りない分を市場で買う
                        double met = sub + Math.Min(qty, p.GoodNeed - sub);
                        p.NeedMet += met * needW;
                        // ★嗜好品は分母にも met を積む＝買えた分は「満たされた成分」として比を1へ引き上げ、買えない分は台帳に1ビットも載らない（＝罰にならない）。
                        //   met ≤ GoodNeed（上の met の定義）かつ嗜好は分子=分母＝分子 ≤ 分母は保たれる＝下の Clamp は非拘束のまま（思想⑧）。
                        p.NeedTotal += (good.Tier == GoodTier.Luxury ? met : p.GoodNeed) * needW;
                        if (insOn) Instruments.SatNeeds(world, p, good.Tier, met * needW, (good.Tier == GoodTier.Luxury ? met : p.GoodNeed) * needW, p.GoodNeed * needW);   // (1206) satneeds_s・(1214) 欲しい量の引数
                        if (staple)   // 締めは財のループの後〔履歴 EconomyStep.cs#267〕
                        {
                            if (fdd is not null) { fdd.Demand += p.GoodDemand; fdd.Sub += sub; }   // GoodDemand〔履歴 EconomyStep.cs#268〕
                        }
                        if (staple) { scratch.F2Raw[fdI] += (sub + qty) * good.Nutrition; scratch.F2R[fdI] -= qty; p.FoodNeed += p.GoodNeed * good.Nutrition; region.LastSubsistenceOutput += sub; p.SubsistenceValuePerMonth += new MoneyPerMonth(sub * scratch.F2CheapUnit); }   // 不作/高騰/過密で買えねば met<need→飢饉。〔履歴 EconomyStep.cs#269〕
                    }
                    else if (staple) scratch.F2R[fdI] -= qty;   // (1944) c275ff 主食の必要が Eps 以下の POP（人数のごく小さい層）も 1 回目に買えた量を残り R から引く＝2 回目に同じ量をもう一度記さない（二重計上の禁止・事前登録 m1944 §4・追記 1）
                }
            }

            if (available - sold < 0) clampQ += sold - available;   // (2061) 清算の在庫の 0 の留めの量（番人 zeroClampQ）
            m.Stock = Math.Max(0, available - sold); if (p2) scratch.F2Sold2[gi] = sold;   // 優先配分の浮動小数点残差で極微の負になりうる（−1e−15）。非負へクランプ（物理で負になれない量の丸めの留め）
            m.LastProduced = scratch.Made[gi]; if (!p2) scratch.Cleared[gi] = true; if (food && !p2) { scratch.F2Avail1[gi] = available; scratch.F2CoreSold1[gi] = coreSold; scratch.F2CoreDem1[gi] = coreDemand; }   // (2061) LastProduced＝その月に作った量（旧＝計画の和）
            m.LastSold = p2 ? m.LastSold + sold : sold;
            if (twoL) { m.LastSold += scratch.S1; m.LastDemand += scratch.CycOrd; }   // (2061) 労働力の 1 段目の売りと注文を帳へ戻す
            if (p2 && coi == f2S + f2N - 1) p2Done = true;
            m.LastRation = new Share(p2 ? (scratch.F2CoreDem1[gi] + totalDemand > 1e-12 ? (scratch.F2CoreSold1[gi] + sold) / (scratch.F2CoreDem1[gi] + totalDemand) : (scratch.F2Avail1[gi] > 1e-12 ? 1.0 : 0)) : ration[gi]);   // 財別の配給率を記帳（生産タブの材別「供給:n%」が読む唯一の出所）。純記帳＝力学の読み手なし
            m.LastShortage = p2 ? ShortOf(m.LastShortage, m.LastDemand, scratch.F2Avail1[gi]) : twoL ? Math.Max(0, totalDemand + scratch.CycOrd - available - scratch.S1) : ShortOf(0, coreDemand + effDemand[gi], available);   // (2430) 食の財も 1 回目は注文の全部から数える（需要の欄 LastDemand は家計に届かない分を引いて記す＝そこから出すと、2 回目に別の食で済んだ分が消える）・(2061) 労働力は 2 段を合わせた注文と在庫
            // ※値段はここで動かさない。財の値段は (2438) から月の清算の直後に 1 歩（Simulation.StepGoodsPrices→MarketFlow.StepGoods）・役務と労働の値段は旬ごと（MarketFlow.StepDay）。〔履歴 EconomyStep.cs#272〕
        }
        {   // 台帳の締め〔履歴 EconomyStep.cs#273〕
            for (int fi = 0; fi < region.Pops.Count; fi++)
            {
                var p = region.Pops[fi];
                double oldMet = p.FoodMet + Math.Min(scratch.F2Raw[fi], p.FoodNeed);   // (1714) 旗 1 は繰り入れが無い＝計器の旧の値も新の値
                {
                    double carry = Math.Min(scratch.F2Raw[fi], p.FoodNeed);   // (1714) 旗 1＝FoodMet は自給＋届いた量の和を必要で切った 1 行（繰り入れは読まない）
                    if (carry > 0) p.FoodMet += carry;
                }
                if (fdd is not null) Instruments.FdPop(fdd, p, oldMet);   // Instruments〔履歴 EconomyStep.cs#274〕
            }
        }
        if (costL is not null)   // costL〔履歴 EconomyStep.cs#275〕
        {
            long zeroNow = 0;
            foreach (var pq in region.Pops) if (pq.Size == 0.0) zeroNow++;
            costL[CostLedger.ConsumeSkipZeroPop] += skippedZero; costL[CostLedger.ConsumeZeroPopIndep] += zeroNow * consumedGoods;
        }
        if (costL is not null) costL[CostLedger.ConsumePopGoods] += (long)consumedGoods * region.Pops.Count + dayMoves;   // 計算量の台帳（診断）：消費で見た POP×財（必要の無い財を除く）
        if (costL is not null) { costL[CostLedger.ClearOrderGoods] += cntOrder; costL[CostLedger.ClearCycleScans] += cntCyc; costL[CostLedger.LaborTwoStageScans] += cntR1; costL[CostLedger.HouseholdReserveItems] += cntRes; costL[CostLedger.ProduceAtClearingScans] += cntProd; }   // (2061) c303lb 線 B の 5 行
        if (insOn) Instruments.ProdGuardMonthCounts(world!, region, lagN, clampQ);   // (2061) 番人の 2 列（lagProdMonths・zeroClampQ・計器だけ）
        if (insOn) { Instruments.ConsumeMonth(world!, insRows, insBound, insDesired, insDemand); Instruments.F2Tail(world!, region, scratch.F2Sold2, scratch.F2CoreDem1, scratch.F2HhRec, scratch.F2MTot); }   // (1935) 二重計上の数え（家計の記した食の需要の和＞市場の必要の和）・(1944) 超えた量と相対の超えは計器が数える   // ConsumeMonth〔履歴 EconomyStep.cs#276〕
        insEnt?.Finish();   // Finish〔履歴 EconomyStep.cs#277〕

        // === 工場の投入支払い：同じ額を「投入費」と「投入財の売上」へ計上（相殺＝厳密保存）===
        for (int pi = 0; pi < np; pi++)
        {
            if (sleep[pi] == 1) continue;   // continue〔履歴 EconomyStep.cs#279〕
            var s = region.Producers[pi];
            double reigBase = ReignitionBase(s, seatZero[pi]);   // (1842) c250rs 上の投入の段と同じ読み口（この 2 つの段の間に seatZero と DesiredOutput は書かれない）
            if (s.Output == 0 && reigBase == 0)
            {   // ★(spi) 休んだ生産者（上の投入の段で飛ばした個体と同じ条件＝この 2 つの段の間に産出と作りたい量は書かれない）＝代金は全て 0（量が 0）・
                //   効率化材の量も 0＝下の充足の平滑は目標 0 へ同じ式で寄せる（状態はこれと投入費だけ・(1750) c223se 電化率と蒸気率は欄ごと消した）。
                s.EffFill = PoliticalQuantities.Toward(s.EffFill, 0, coef.FillInertia);
                inputCost[pi] = 0;
                continue;
            }
            double ic = 0;
            double trickleBill = 0;   // 持ち主の持ち出し＝工場の営業費用ではないので ic には入れない〔履歴 EconomyStep.cs#280〕
            for (int fk = scratch.InStart[pi]; fk < scratch.InStart[pi + 1]; fk++)   // (2129) c321cf 投入は月の頭に写した平らな配列を同じ順で読む
            {
                int ig = scratch.InGood[fk]; double eq = scratch.InEq[fk];
                // (2061) c303lb 線 B：届いた量（輪の財の作り手の労働力は 1 段目の比 r1）のうち、作った量の分だけ使う。使わなかった投入は売り手の在庫へ戻す（売れた量から引く）。払いと売上は使った分。
                double got = s.Output * eq * RecvRatio(scratch, pi, ig, ration);
                double use = Math.Min(got, s.Output * eq * scratch.FillP[pi]);
                if (got - use > 0)
                {
                    var mi = region.Markets[ig]; mi.Stock += got - use; mi.LastSold -= got - use;
                    if (insOn) Instruments.ProdGuardBack(world!, region, s, ig, got - use);   // (2036) prodguard_s の戻しの列（計器だけ）
                }
                double pay = clearPrice[ig] * use;
                ic += pay;
                revenue[ig] += pay;
                // 売った側の売上へそのまま入れる（請求と受け取りが同じ額＝厳密保存）。〔履歴 EconomyStep.cs#281〕
                double tb = clearPrice[ig] * Math.Max(0, coef.ReignitionDemandFrac.Value * reigBase - s.Output) * eq * trickleFill[pi] * ration[ig];
                trickleBill += tb;
                revenue[ig] += tb;
            }
            // 発注は需要の段で持ち主の予算を通して控えてある＝請求は控えた額以下（値段は同じ・配給率≦1）＝払い切れる。〔履歴 EconomyStep.cs#282〕
            if (absBill is not null && Colonial.AbsenteeRgo(region, s)) absBill[pi] = trickleBill;   // (1990) c286pb 不在地主の産地の請求は在地の支払いに載せず④で持ち主へ払う地代から引く
            else if (trickleBill > 0) { region.Pops[s.OwnerPopIndex].PaidPerMonth += new MoneyPerMonth(trickleBill); if (insOn) Instruments.FoodFirstPaid(world!, trickleBill); }
            if (insSpend is not null && trickleBill > 0) { Instruments.AddSpend(insSpend, absBill is not null && absOwner is not null && Colonial.AbsenteeRgo(region, s) ? absOwner.ClassId : region.Pops[s.OwnerPopIndex].ClassId, Instruments.ExtraSlot(Instruments.SpendExtra.ReignitionOrder), trickleBill, 0, trickleBill); if (absBill is not null && absOwner is not null && Colonial.AbsenteeRgo(region, s)) Instruments.AddSpendClassBill(world!, absOwner.ClassId, trickleBill); Instruments.AbsRentBill(world!, region, s, trickleBill); }   // ReignitionOrder〔履歴 EconomyStep.cs#283〕
            // (1750) c223se 工場の電力と石炭（倍が払う動力）の決済と、電化率・蒸気率の平滑は消した。〔履歴 EconomyStep.cs#284〕
            // RGO効率化材の決済（任意＝買えなくても基礎産出は出る）。買えた率が効率(EffFill)に積もる。
            if (effNeed[pi] > 0)
            {
                int bg = effChosen[pi];
                double pay = clearPrice[bg] * effNeed[pi] * effRation[bg];   // 残余ベースの配給率（コアより低い）
                ic += pay;
                revenue[bg] += pay;
            }
            double effFillTarget = effNeed[pi] > 0 ? effRation[effChosen[pi]] : 0;
            s.EffFill = PoliticalQuantities.Toward(s.EffFill, effFillTarget, coef.FillInertia);   // 効率化もゆっくり進み・剥がれる（慣性）
            inputCost[pi] = ic;
        }

        // === 投資の決済：建設の束を買って工業化度を積む。最も不足する成分が律速（支払い＝各財の売上で保存）===
        if (cap && construction > 0)
        {
            int sg = bundle.G0, mg = bundle.G1, cg = bundle.G2, lg = bundle.G3;
            // 経17：新規購入量(*Got)は「今月立てた需要＝Cons×construction−充当繰越」×配給＝investDemand と厳密に一致させる（充当分を引かないと支払いが需要を上回り金銭が漏れる）。
            double sApp = conCarryApplied?[sg] ?? 0, mApp = conCarryApplied?[mg] ?? 0, cApp = conCarryApplied?[cg] ?? 0, lApp = conCarryApplied?[lg] ?? 0;
            double sGot = Math.Max(0, bundle.Q0 * construction - sApp) * ration[sg];
            double mGot = Math.Max(0, bundle.Q1 * construction - mApp) * ration[mg];
            double cGot = Math.Max(0, bundle.Q2 * construction - cApp) * ration[cg];
            double lGot = Math.Max(0, bundle.Q3 * construction - lApp) * ration[lg];
            // 経17：手持ち繰越(今月控除して充当した分)を各成分に足し戻して built を測る＝手持ち資材が工業化に結実（過小計上と繰越の暴走を防ぐ）。充当0なら加算0。
            double sEff = sGot + sApp;
            double mEff = mGot + mApp;
            double cEff = cGot + cApp;
            double lEff = lGot + lApp;
            double built = bundle.Units(sEff, mEff, cEff, lEff, Eps);   // built〔履歴 EconomyStep.cs#285〕
            // 従来は労働を買っても built に一切入らず「買えた分だけ払う」だけで、 「資本があっても人がいないと工場は建たない」が成立していなかった。〔履歴 EconomyStep.cs#286〕
            if (conLaborUnits > 0 && Catalog.LaborId < ng)
                built = Math.Min(built, construction * ration[Catalog.LaborId]);
            double cost = sGot * clearPrice[sg] + mGot * clearPrice[mg] + cGot * clearPrice[cg] + lGot * clearPrice[lg];   // 支払いは新規購入(*Got)のみ＝充当した繰越は先月支払い済み（保存）
            // 二重雇用（工場へ全量売りつつ建設賃金も別途受領）を解消。〔履歴 EconomyStep.cs#287〕
            if (conLaborUnits > 0 && Catalog.LaborId < ng)
            {
                double labQ = conLaborUnits * ration[Catalog.LaborId];
                double labPay = labQ * clearPrice[Catalog.LaborId];
                cost += labPay;   // labPay〔履歴 EconomyStep.cs#288〕
                revenue[Catalog.LaborId] += labPay;
            }
            region.Pops[region.InvestorPopIndex].PaidPerMonth += new MoneyPerMonth(cost);   // 投資家（資本家）が建設を負担（材料＋工賃）
            if (insSpend is not null) Instruments.AddSpend(insSpend, region.Pops[region.InvestorPopIndex].ClassId, Instruments.ExtraSlot(Instruments.SpendExtra.Construction), cost, built, cost);
            if (insOn) Instruments.ConstructionFill(world!, construction, built, ration[sg], ration[mg], ration[cg], ration[lg], conLaborUnits > 0 && Catalog.LaborId < ng ? ration[Catalog.LaborId] : 1.0);   // ConstructionFill〔履歴 EconomyStep.cs#289〕
            if (insOn) Instruments.ConsRegionPaid(world!, region, built, cost);   // ConsRegionPaid〔履歴 EconomyStep.cs#290〕
            if (insOn) Instruments.PbuildPaid(world!, cost);   // pbuild_s
            revenue[sg] += sGot * clearPrice[sg];
            revenue[mg] += mGot * clearPrice[mg];
            revenue[cg] += cGot * clearPrice[cg];
            revenue[lg] += lGot * clearPrice[lg];
            // ★助走：材料は買って払った（上の決済で完了）が、**能力にはしない**＝1783年の生産能力のまま価格だけ均衡へ寄る。
            //   ⚠`built` そのものを0にしてはいけない＝下の建設端数の繰越（KeepMaterial の eff−built×Cons）が全量繰越に化けて
            //     翌月の新規購入が消え、結局は建設需要が抜ける（＝止めたかった副作用が裏口から入る）。加算だけを止める。
            double privateIndGain = built * privateIndPerConstruction;   // privateIndGain〔履歴 EconomyStep.cs#292〕
            if (!warmFrozen)
            {
                if (eqOn && FactoryEquipment.SlotsActive(coef, region)) FactoryEquipment.DistributeSlots(region, coef, built, costL, newShare, newPick);   // (1587) 旗 FactorySlots：席の増え＝建った束÷B（Renormalize しない）
                else if (eqOn) FactoryEquipment.Distribute(region, coef, privateIndGain, region.TotalIndustrialization, costL);   // TotalIndustrialization〔履歴 EconomyStep.cs#293〕
                region.Industrialization += privateIndGain;
                // privateIndGain〔履歴 EconomyStep.cs#294〕
            }
            // 経17：律速で使い残した非律速資材（eff − built×Cons ≥0）を来月へ繰り越す。〔履歴 EconomyStep.cs#295〕
            if (region.ConstructionCarryover is { } carry)
            {
                void KeepMaterial(int gid, double eff, double cons)
                    => carry[gid] = (carry[gid] + Math.Max(0, eff - built * cons)) * Catalog.DurabilityOf(gid);
                KeepMaterial(sg, sEff, bundle.Q0);
                KeepMaterial(mg, mEff, bundle.Q1);
                if (bundle.Slots > 2)   // bundle〔履歴 EconomyStep.cs#296〕
                {
                    KeepMaterial(cg, cEff, bundle.Q2);
                    KeepMaterial(lg, lEff, bundle.Q3);
                }
            }
        }

        // 着工中の工場へ建設の資材の束を流す。材料費は国庫。
        // 完成は労働力（StepConstruction の日次工賃で BuiltScale を積む）＝ここでは材料の消費と国庫支払いのみ（工業化度は積まない）。
        if (factoryBuildUnits > 0)   // factoryBuildUnits〔履歴 EconomyStep.cs#299〕
        {
            int sg = bundle.G0, mg = bundle.G1, cg = bundle.G2, lg = bundle.G3;
            double sGot = bundle.Q0 * factoryBuildUnits * ration[sg];
            double mGot = bundle.Q1 * factoryBuildUnits * ration[mg];
            double cGot = bundle.Q2 * factoryBuildUnits * ration[cg];
            double lGot = bundle.Q3 * factoryBuildUnits * ration[lg];
            double cost = sGot * clearPrice[sg] + mGot * clearPrice[mg] + cGot * clearPrice[cg] + lGot * clearPrice[lg];
            region.StateSpent[(int)TreasuryCat.FactoryBuild] += cost;   // 材料費は国庫が負担（国庫→生産者で保存）
            revenue[sg] += sGot * clearPrice[sg];
            revenue[mg] += mGot * clearPrice[mg];
            revenue[cg] += cGot * clearPrice[cg];
            revenue[lg] += lGot * clearPrice[lg];
        }

        // (1803) c239sw インフラ保守の決済（投資家がセメント・技師・労働・鉄道の石炭を買う払い）も消した。計器の支出の枠〈インフラ保守〉も消した（spend_s の添字 2 は欠番＝0 の行は書かないので表の形は変わらない）。〔履歴 EconomyStep.cs#300〕〔履歴 EconomyStep.cs#301〕

        // (1750) c223se 投資家の送電網の決済と送電容量の積み増し・劣化は消した（敷設の段と同じ理由）。計器の支出の枠〈送電網〉も消した（spend_s の添字 3 は欠番＝0 の行は書かないので表は変わらない）。InvestorPopIndex〔履歴 EconomyStep.cs#302〕

        // 買えた艦は下の決済で積む（劣化→積み増し＝旧 FleetStock と同じ順）。〔履歴 EconomyStep.cs#303〕
        if (region.FleetUnits is { } fleetUnits)
            for (int k = 0; k < fleetUnits.Length && k < coef.FleetGoodIds.Length; k++) fleetUnits[k] *= Catalog.DurabilityOf(coef.FleetGoodIds[k]);

        // 軍需の決済：国家が買った分の支払い（→生産者の売上）。総額は StateSpent＝Simulation が国庫から引く（国庫→生産者で保存）。
        // 装備充足率＝必要量(MilitaryScale×レート)のうち実際に買えた割合（予算afford×在庫ration）。武器が買えないと兵力が下がる（Militaryで即応度に乗算）。
        if (milProc)
        {
            double equipWant = 0, equipGot = 0;
            // 〔履歴 EconomyStep.cs#304〕
            bool opening = region.ArmsStock is null;   // 武器庫が一度も開いていない＝1783年の開幕の軍（ArmsHeld＝この月だけ未初期化を目標と読む・上位段と tier3 も同じ月の同じ値）
            region.ArmsStock ??= new Dictionary<int, double>();
            double motorFuelGot = motorFuelWant > 0 ? motorFuelWant * ration[Catalog.CrudeOilId] : 0.0, motorRun = FuelRunShare(motorFuelGot, motorFuelFull);   // (2449) 届いた燃料で動く車両の割合
            for (int b = 0; b < coef.MilitaryGoods.Length; b++)
            {
                int gi = coef.MilitaryGoods[b];
                if (LandMul(coef, gi) == 0.0) continue;   // continue〔履歴 EconomyStep.cs#305〕
                // mul〔履歴 EconomyStep.cs#306〕
                double mul = LandMul(coef, gi);
                double want = BaseArmsNeedQty(region, milRates[b], mul);   // (1650) 充足の重みと分母は平時の必要（戦時の倍率は武器庫の減りと、武器庫の財を買う量だけ）・afford前の必要量（★発見の解禁度を通した後＝未発見の装備は理想の軍隊に入らない）
                equipWant += want;
                double got = 0;
                if (militaryDemand[gi] > 0)
                {
                    got = militaryDemand[gi] * ration[gi];
                    double pay = got * clearPrice[gi];
                    revenue[gi] += pay;
                    region.StateSpent[(int)TreasuryCat.Army] += pay;
                }
                // 消耗品の寄与は必要の量まで（ArmsFillContribution）〔履歴 EconomyStep.cs#307〕
                double contrib = ArmsFillContribution(region, coef, coef.MilitaryGoods, b, want, got, milRates[b], region.MilitaryScalePeace, mul, region.ArmsStock, opening);
                equipGot += gi == Catalog.AutomobileId ? Math.Min(contrib, want * motorRun) : contrib;   // (2449) 動くのは、武器庫の車両と届いた燃料の少ない方だけ（ほかの装備は燃料を要らない）
            }
            region.MilitaryEquipFill = EquipFill(equipWant, equipGot);
            // ⚠燃料そのものは equipWant/equipGot（装備充足の分母分子）に入れない＝消費。効きは上の自動車の寄与だけ。〔履歴 EconomyStep.cs#308〕
            if (motorFuelWant > 0)
            {
                double mfPay = motorFuelGot * clearPrice[Catalog.CrudeOilId];
                revenue[Catalog.CrudeOilId] += mfPay;
                region.StateSpent[(int)TreasuryCat.Army] += mfPay;
            }

            // 返り値＝充足（艦は決済に入らない＝陸の装備だけ）。〔履歴 EconomyStep.cs#309〕
            double SettleTier(int[] goods, double[] rates)
            {
                var stock = (region.ArmsStock ??= new Dictionary<int, double>());
                double tWant = 0, tGot = 0;
                for (int b = 0; b < goods.Length; b++)
                {
                    int gi = goods[b];
                    bool tSea = LandMul(coef, gi) == 0.0;   // 調達側（LandMul）と同一の判定＝新しい分類表を作らない
                    if (tSea) continue;   // continue〔履歴 EconomyStep.cs#310〕
                    double mul = 1.0;
                    double want = TierQty(region, coef, gi, rates[b], false, mul);
                    double got = 0;
                    if (militaryDemand[gi] > 0)
                    {
                        got = militaryDemand[gi] * ration[gi];
                        double pay = got * clearPrice[gi];
                        revenue[gi] += pay;
                        region.StateSpent[(int)TreasuryCat.Army] += pay;
                    }
                    double held = ArmsFillContribution(region, coef, goods, b, want, got, rates[b], region.MilitaryScalePeace, mul, stock, opening);
                    tWant += want; tGot += held;
                }
                return tWant > Eps ? PoliticalQuantities.Clamp01(tGot / tWant) : 0.0;   // 分子分母とも MilitaryScale 比例＝痩せても比は跳ねない
            }

            // 上位軍需の充足率＝戦力の質的乗数（Diplomacy が Power.Military を 1+Bonus×これ で増幅）
            if (AllPresent(coef.MilitaryQualityGoods, ng))
                region.MilitaryQualityFill = SettleTier(coef.MilitaryQualityGoods, qRates);

            // #16 tier3軍需の充足率（Power.Military を +MilitaryTier3Bonus×これ で増幅＝最上位の質的乗数）
            if (AllPresent(coef.MilitaryTier3Goods, ng))
                region.MilitaryTier3Fill = SettleTier(coef.MilitaryTier3Goods, t3Rates);

            // 1934拡張E2：空軍装備の充足率（Diplomacy が AirPower=Military×これ に使う＝空の別枠）。財の解禁前は got 0 ＝ Fill 0。
            if (AllPresent(coef.MilitaryAirGoods, ng))
            {
                double aWant = 0, aGot = 0, afUse = 0;
                double afGot = airFuelWant > 0 ? airFuelWant * ration[Catalog.CrudeOilId] : 0.0, airRun = FuelRunShare(afGot, airFuelFull);   // (2449) 届いた燃料で飛べる機体の割合
                for (int b = 0; b < coef.MilitaryAirGoods.Length; b++)
                {
                    int gi = coef.MilitaryAirGoods[b];
                    double want = region.MilitaryScale * airRates[b];
                    aWant += want;
                    if (militaryDemand[gi] <= 0) continue;
                    double got = militaryDemand[gi] * ration[gi];
                    if (gi == Catalog.MilitaryAircraftId)
                    {   // (2449) 飛べるのは、届いた機体と届いた燃料の少ない方だけ。使う燃料は届いた機体の分まで。化学兵器は燃料を要らない
                        aGot += Math.Min(got, want * airRun);
                        if (want > Eps) afUse = Math.Min(afGot, airFuelFull * (got / want));
                    }
                    else aGot += got;
                    double pay = got * clearPrice[gi];
                    revenue[gi] += pay;
                    region.StateSpent[(int)TreasuryCat.Army] += pay;
                }
                region.MilitaryAirFill = aWant > Eps ? PoliticalQuantities.Clamp01(aGot / aWant) : 0.0;
                // ⚠aWant（分母）には一切触れない。〔履歴 EconomyStep.cs#311〕
                if (afGot > 0)
                {
                    double afPay = afUse * clearPrice[Catalog.CrudeOilId];
                    revenue[Catalog.CrudeOilId] += afPay;
                    region.StateSpent[(int)TreasuryCat.Army] += afPay;
                    double back = afGot - afUse;   // 機体が見込みより届かず使わなかった分は払わず、売り手の在庫へ戻す（工場が使わなかった投入と同じ型）
                    if (back > 0) { var mc = region.Markets[Catalog.CrudeOilId]; mc.Stock += back; mc.LastSold -= back; }
                }
            }

            // 海軍の強さが海兵の数から決まるのはナンセンス」）。〔履歴 EconomyStep.cs#312〕
            SettleFleetPurchase(region, coef, militaryDemand, ration, clearPrice, revenue, ng);   // SettleFleetPurchase〔履歴 EconomyStep.cs#313〕
        }
        else if (navPort)
            SettleFleetPurchase(region, coef, militaryDemand, ration, clearPrice, revenue, ng);   // SettleFleetPurchase〔履歴 EconomyStep.cs#314〕

        // 質＝国軍と**同じ関数**（ArmsFillContribution／EquipFill）＝耐久品は運動の武器庫に積み、同じ摩耗（戦時は同じ増し）で減る。〔履歴 EconomyStep.cs#315〕
        if (rebelOrders is not null && world is not null)
        {
            foreach (var (f, scale, rates, want, order, payers) in rebelOrders)
            {
                f.ArmsStock ??= new Dictionary<int, double>();
                double equipWant = 0, equipGot = 0, pay = 0;
                for (int b = 0; b < coef.MilitaryGoods.Length; b++)
                {
                    int g = coef.MilitaryGoods[b];
                    equipWant += want[b];
                    double got = order[b] > 0 ? order[b] * ration[g] : 0.0;
                    double payB = got * clearPrice[g];
                    revenue[g] += payB;
                    pay += payB;
                    double mul = LandMul(coef, g);
                    equipGot += ArmsFillContribution(region, coef, coef.MilitaryGoods, b, want[b], got, rates[b], scale, mul, f.ArmsStock, false);
                }
                f.EquipFill = EquipFill(equipWant, equipGot);
                double charged = 0;
                for (int i = 0; i < payers.Count; i++)
                {
                    double x = i == payers.Count - 1 ? pay - charged : pay * payers[i].Share;
                    payers[i].P.PaidPerMonth += new MoneyPerMonth(x);
                    if (insSpend is not null) Instruments.AddSpend(insSpend, payers[i].P.ClassId, Instruments.ExtraSlot(Instruments.SpendExtra.RebelArms), x, 0, x);   // Instruments〔履歴 EconomyStep.cs#316〕
                    charged += x;
                }
            }
        }

        // 行政の決済：国家が買った行政の支払い（→官僚の売上・国庫→官僚で保存）。充足率＝行政の充足（Fiscal が税収の漏れに使う）。
        if (adminProc)
        {
            double got = SettleStateProcure(region, adminWant, ration[Catalog.AdminId], clearPrice[Catalog.AdminId], adminMul, revenue, Catalog.AdminId);   // 単価×距離の割増（上の予算の見積もりと同じ）
            region.AdminFill = StateProcureFill(got, adminNeed, 0.0);   // AdminFill〔履歴 EconomyStep.cs#317〕
        } else if (Catalog.AdminId < ng) region.AdminFill = 0.0;   // AdminFill〔履歴 EconomyStep.cs#318〕

        // 上下水道の決済：国家が買った上下水道の支払い（→施設＝建設会社の売上・国庫→popで保存）。充足率＝衛生。
        if (infraProc)
        {
            double got = SettleStateProcure(region, infraWant, ration[Catalog.InfrastructureId], clearPrice[Catalog.InfrastructureId], 1.0, revenue, Catalog.InfrastructureId);
            region.InfraFill = StateProcureFill(got, infraNeed, 1.0);
        }

        if (insOn) Instruments.UhPre(world!, region);   // (2139) c323uh 計器 sbu_s の uh の列：窓の頭数を締めの前に控える（計器だけ）
        // 投入充足率を更新（次期の産出を制約。最も不足する投入が律速＝リービッヒ・§9-A 注2）。
        // 産出の床は撤廃（無から有を禁じる＝投入ゼロなら産出ゼロ）。デッドロックは入力需要の「再点火トリクル」で防ぐ
        // （死んだ工場も採算が合えば小さな入力需要を出す→入力財の価格が上がる→上流が蘇る。封鎖・独立からの回復）。
        for (int pi = 0; pi < np; pi++)
        {
            if (sleep[pi] == 1) continue;   // continue〔履歴 EconomyStep.cs#320〕
            var s = region.Producers[pi];
            if (scratch.InStart[pi] == scratch.InStart[pi + 1]) { s.LastInputFill = 1.0; s.LastMaterialFill = 1.0; continue; }   // (2129) c321cf 投入が 0 件（眠りでない作り手の範囲が空）
            bool madeAtClearing = scratch.Cleared[s.GoodId];   // (2109) c316mo その財を清算の順で訪れた＝この月の FillP が書かれた（月の頭に 0 へ戻す配列）
            double fill = madeAtClearing ? scratch.FillP[pi] : 1.0, mfill = 1.0;   // (2109) 届いた比＝清算で作った時の比 FillP（MadeOutput＝ActOut）・訪れなかった財の作り手だけ下の RecvRatio
            for (int fk = scratch.InStart[pi]; fk < scratch.InStart[pi + 1]; fk++)
            {
                int ig = scratch.InGood[fk];
                if (!madeAtClearing) fill = Math.Min(fill, RecvRatio(scratch, pi, ig, ration));   // (2061) 輪の財の作り手の労働力は 1 段目の比 r1 で読む
                // 力学は fill（労働込み）だけを読む＝挙動不変〔履歴 EconomyStep.cs#321〕
                if (scratch.InNotSvc[fk] && ration[ig] < mfill) mfill = ration[ig];   // (2129) c321cf 役務でない財（平らな配列の印）
            }
            if (insOn && (s.DesiredOutput > 0 || seatZero[pi] >= 0)) Instruments.FoodFirstFill(world!, s.LastInputFill, fill, trickleFill[pi]);   // (2313)
            s.LastInputFill = fill;
            s.LastMaterialFill = mfill;
        }
        // (2139) c323uh 組合の頭数を月の締めの後の実際の量へ（root1221_window.md 案 E の組合の分）：組合の付加価値（分子）はその月に作った量、頭数（分母）は窓の見込みだった＝時刻を揃える。
        // 窓で頭数を書いた席の道の工場だけ（眠り・倒産・席の道でない作り手は −1＝触らない）。この時刻の MadeOutput はその月に作った量。InjectedHeads は今の席を掛けるので、
        // 窓の後に席の配り（DistributeSlots）が足した席（その月は働いていない）を、窓の時の席との比で外す（足されていなければ比は 1）。環の中に置かない（締めの環は投入 0 件の作り手を飛ばす）。
        if (slotsOn)
            for (int pi = 0; pi < np; pi++)
            {
                double s0 = seatsAtPlan[pi];
                if (!(s0 >= 0)) continue;
                var s = region.Producers[pi];
                s.HeadsLastMonth = s.Scale > 0 ? FactoryEquipment.InjectedHeads(s) * (s0 / s.Scale) : 0.0;
            }
        region.GdpVersion++;   // (2102) c314lb 国内総生産の写し（World.GdpPerMonth・Region.GdpOutputMemo）は作った量 MadeOutput＝Output×LastInputFill を読む＝充足の書きでも写しを古くする（Output の書きだけでは足りない・量子化キャッシュの番）
        if (Instruments.On && world is not null) { Instruments.ZdFill(world, region); Instruments.ProdGuardClose(world, region); Instruments.MadeOutClose(world, region); }   // (2036) c296pg prodguard_s・(2007) c289dz zdfill_s（計器だけ・世界は変えない）

        // 国内の売り上げの分け：在庫のうち商人の物（着いた荷）の割合を先に渡し、残りを下で作り手と豊作の余りが作った量の比で受け取る＝和は売り上げ。〔履歴 EconomyStep.cs#323〕〔履歴 EconomyStep.cs#324〕
        // 誰も作らなかった財も商人の割りは同じ。残り＝作り手の売れ残りの代金は、作った量の比が決まらないので作り手の規模の比で分ける（眠った作り手は規模 0）。
        // 作り手が居ない財だけは全額（割り 1）。〔履歴 EconomyStep.cs#352〕（商人の居ない州は、割りの分を州の人へ人口の比で）
        for (int pi = 0; pi < np; pi++)
        {
            var s = region.Producers[pi];
            if (!(revenue[s.GoodId] > 0) || scratch.Made[s.GoodId] > 0) continue;
            scratch.ActOut[pi] = s.Scale; scratch.ActSum[s.GoodId] += s.Scale;
        }
        for (int gi = 0; gi < ng; gi++)
        {
            var m = region.Markets[gi];
            m.MixOutput();
            if (!(revenue[gi] > 0) || region.GoodOf(gi) is null) continue;
            double cut = revenue[gi] * (SalesToMerchant(producerCount[gi], scratch.ActSum[gi]) ? 1.0 : m.MerchantShare.Value);
            if (!(cut > 0)) continue;
            revenue[gi] -= cut;
            if (region.MerchantPopIndex >= 0) { region.Pops[region.MerchantPopIndex].EarnedPerMonth += new MoneyPerMonth(cut); if (insOn) Instruments.CearnStockSale(region, cut); }
            else if (totalPop > Eps) foreach (var p in region.Pops) p.EarnedPerMonth += new MoneyPerMonth(cut * (p.Size / totalPop));
        }

        // 世界の無い試験（world=null）は 1＝満額。〔履歴 EconomyStep.cs#325〕
        double payRate = world?.FiscalFundingRatio.Value ?? 1.0;
        // 植民地格でない州・世界の無い試験・不在地主の居ない国は null＝何もしない。〔履歴 EconomyStep.cs#326〕
        double[]? absentee = world is not null && region.Tier == RegionTier.Colonial && Colonial.AbsenteeOwner(world, region) is not null ? new double[region.Pops.Count] : null;
        double[]? absLand = absentee is not null ? new double[region.Pops.Count] : null;   // (2288) そのうち正の地代の和（空の在地の口座に残す地代の記録）
        if (insOn) Instruments.UhPost(world!, region);   // (2139) c323uh 計器 sbu_s の uh の列：組合の Prepare が読む頭数を窓の頭数と並べる（計器だけ）
        // 旗 0／禁止の国は何も計算しない。〔履歴 EconomyStep.cs#327〕
        bool ubOn = world is not null && world.LaborUnion != LaborUnionLaw.Illegal;
        UnionBargaining.Ctx ub = default;
        if (ubOn) { ub = UnionBargaining.Prepare(world!, region, np, sleep, scratch.ActOut, scratch.ActSum, revenue, inputCost, insOn); if (insOn) Instruments.SbRegionMonth(world!, in ub); }
        List<Producer>? retiring = null;   // (1575) S05-076 同じ月の引退（環の後に FactoryEquipment.RetireMany で 1 回）
        for (int pi = 0; pi < np; pi++)
        {
            if (sleep[pi] == 1) continue;   // continue〔履歴 EconomyStep.cs#328〕
            var s = region.Producers[pi];
            int gi = s.GoodId;
            double share = SalesShare(scratch.ActOut[pi], scratch.ActSum[gi]);   // (2061) c303lb 売上の分け＝その月に作った量の比（旧＝計画の比）・(2133) c322sd 和が 0 より大でない月は 0（売上は上で全額が商人へ渡っている）・誰も作らなかった月は規模の比（上で置く）
            double producerRevenue = revenue[gi] * share;
            // 赤字（負の付加価値）は所有者＝資本が負う。〔履歴 EconomyStep.cs#329〕
            double stateFrac = World.StateProfitShare(s);
            double rent, wages;
            // (1918) c269sb 補助＝売上の上乗せ（台帳 A075 ②）。〔履歴 EconomyStep.cs#330〕
            // 実効の率 ρe＝補助の率×払える率 r×民間の取り分。国営持分は**損失を国庫が全額負う**（下の StateSpent）ので、そこへ補助金を重ねるのは同じ支援の二重計上。〔履歴 EconomyStep.cs#331〕
            // (1923) c270sm 2 の 68：上乗せは民間の持分の物＝国の取り分（下の地代×国の取り分・赤字×国の取り分）は上乗せを除いた付加価値の上で数える
            //   ＝民間の取り分が掛かるのは ρe の 1 度だけ（旧は地代にも掛け、民間の持ち主の受けが (1−sf)² だった）。
            double privFrac = 1.0 - stateFrac;
            double subEff = s.SubsidyRate.Value * payRate * privFrac;
            // 上乗せ＝ρe×この作り手の国内の売上（売った量×清算の値段・輸出の代金 PaySales には乗らない）＝売上に足して付加価値に入れ、地代と賃金に今の割りで分ける。
            //   国庫の補助の欄に同じ額（国庫→作り手＝保存）。売上 0 なら 0（否定形＝NaN は足さない）。月初の請求は先月のこの欄÷先月の r＝満額で見込む（Simulation の請求の行）。
            //   式は UnionBargaining.MarkupOf の 1 本＝組合の交渉の州の平均（Prepare・上の行）も同じ上乗せの後の売上で数える（(1923) 2 の 67）。
            double markup = UnionBargaining.MarkupOf(s, payRate, producerRevenue);
            if (markup > 0) { region.StateSpent[(int)TreasuryCat.Subsidy] += markup; producerRevenue += markup; }
            double valueAdded = producerRevenue - inputCost[pi];
            double lsSf0 = insOn && s.IsRgo ? region.StateSpent[(int)TreasuryCat.StateFactory] : 0;   // lsSf0〔履歴 EconomyStep.cs#332〕
            if (valueAdded >= 0)
            {
                double rentShare = RentShareOf(s, region, coef);   // ★段3-1：輸出代金と輸送財の代金（InternationalMarket.PaySales）も同じ1本を読む
                rent = rentShare * valueAdded; wages = valueAdded - rent;
                if (ubOn)
                {   // 合計は付加価値のまま。〔履歴 EconomyStep.cs#334〕
                    double ubRent0 = rent, ubWages0 = wages;
                    var ubo = UnionBargaining.Transfer(ref ub, world!, region, s, sleep[pi], valueAdded, rent);
                    if (ubo.Transfer > 0) { rent -= ubo.Transfer; wages = valueAdded - rent; }
                    if (insOn && ubo.Eligible) Instruments.SbFactory(world!, in ubo, valueAdded, ubRent0, rent, ubWages0, wages);
                }
                // (1923) 国の取り分は上乗せを除いた付加価値の割り（(付加価値−上乗せ)÷付加価値）の地代にだけ掛かる＝上乗せの地代の側は全て民間へ。上乗せ 0 なら今の式のまま。
                //   上乗せを除くと赤字（付加価値−上乗せ＜0）なら、下の赤字の枝と同じく国の損＝(付加価値−上乗せ)×国の取り分（地代の割りに依らない＝補助で国の持分の損を軽くしない）。
                double va0 = valueAdded - markup;
                if (stateFrac > 0 && markup > 0 && va0 < 0) { double stTake = va0 * stateFrac; region.StateSpent[(int)TreasuryCat.StateFactory] -= stTake; rent -= stTake; }
                else if (stateFrac > 0)
                {
                    double stShare = markup > 0 ? stateFrac * (va0 / valueAdded) : stateFrac;   // 上乗せ＞0 の道では va0≧0 かつ付加価値≧上乗せ＞0＝比は 0〜1
                    region.StateSpent[(int)TreasuryCat.StateFactory] -= rent * stShare; rent *= 1.0 - stShare;   // 国営持分の利潤は国庫へ（StateSpentの負値＝国庫収入。Treasury-=StateSpent がそのまま精算＝保存）
                }
            }
            else
            {
                wages = 0;
                region.StateSpent[(int)TreasuryCat.StateFactory] += -(valueAdded - markup) * stateFrac;   // 国営持分の赤字（上乗せを除いた付加価値の国の分）＝国庫が全額負う（払えない分は国庫の借越＝Simulation の負の国庫の道）
                rent = valueAdded * privFrac + markup * stateFrac;       // 民間持分の赤字だけを持ち主が負う（国営の損を民間へ回さない）・上乗せは全て民間の側（(1923)：上乗せ 0 なら今の式）
            }
            // (1820) c244sd 支えられた月に積む依存の記録は消した（台帳 A075）＝補助の払いと国営の肩代わりは上の行のまま。〔履歴 EconomyStep.cs#335〕
            if (insOn && s.IsRgo && world is not null) Instruments.LandshareRgo(world, region, s, rent, lsSf0);   // LandshareRgo〔履歴 EconomyStep.cs#336〕
            double rentOwn = absBill is not null && Colonial.AbsenteeRgo(region, s) ? rent - absBill[pi] : rent;   // (1990) c286pb 不在地主の産地は再点火の請求を引いた地代（請求の無い州は rent のまま）
            PayOwnerRent(world, region, s, rentOwn, coef);   // PayOwnerRent〔履歴 EconomyStep.cs#337〕
            region.Pops[s.LaborPopIndex].EarnedPerMonth += new MoneyPerMonth(wages);
            if (absentee is not null && Colonial.AbsenteeRgo(region, s)) { absentee[s.OwnerPopIndex] += rentOwn; absLand![s.OwnerPopIndex] += Math.Max(0, rentOwn); }   // R1：不在地主の分（精算の後に送る・赤字も）・(1990) c286pb 再点火の請求を引いた正味
            if (!s.IsRgo && rent > 0 && s.OwnerPopIndex == region.InvestorPopIndex
                     && !(s.GoodId >= 0 && s.GoodId < Catalog.Goods.Length && Catalog.Goods[s.GoodId].GrainChain))
                region.Pops[s.OwnerPopIndex].IndustrialRentPerMonth += new MoneyPerMonth(rent);   // 工業レントの物差し（書き込みタグ。〔履歴 EconomyStep.cs#338〕
            // 除外後の IndustrialRent が真の工業利潤の物差し。〔履歴 EconomyStep.cs#339〕
            s.LastRevenue = producerRevenue; s.LastCost = inputCost[pi] + wages;   // 工場別の収入・支出（損益＝収入−支出。UI表示用）

            // 操業規模の更新（参入退出）：採算（価格 vs 限界費用）で伸縮。採算良→拡張（労働を集める）・採算悪→縮小（≒閉鎖・労働を手放す）。
            double mc = pi < mcOf.Length && !double.IsNaN(mcOf[pi]) ? mcOf[pi] : MineralSelfCost(s, region, coef, world) + InputCostPerUnit(s, region, region, coef);   // ①供給と同じ mc（(1575) S08-047 ①で求めた値を使う＝間で投入の値段などが動いても求め直さない）
            // 採算は上乗せを含む売上の単価（清算の値段×(1＋ρe)）で見る＝倒産・休止・規模の伸縮は同じ 1 つの売上を読む。〔履歴 EconomyStep.cs#340〕
            double margin = mc > Eps ? (clearPrice[gi] * (1.0 + subEff) - mc) / mc : 0;
            // 経3：BuiltScale が ScaleMax を超えると floor>ScaleMax で Math.Clamp が min>max→ArgumentException（工場を多数建てると BuiltScale が累積して踏む）。〔履歴 EconomyStep.cs#341〕
            double catMax = coef.ScaleMax, catSpeed = coef.ScaleAdjustSpeed;
            if (s.IsRgo && s.GoodId != Catalog.FishId)
            {
                catSpeed = coef.ScaleAdjustSpeed * coef.RgoScaleSpeedFactor;
            }
            // margin は上乗せを含む（subEff）。休止の上限は民間の持分だけ＝国が負う持分（損を国庫が全額負う）は休止しない。〔履歴 EconomyStep.cs#343〕
            if (coef.FactoryMothballRate > 0 && s.BuiltScale > Eps && !s.IsRgo && Catalog.Goods[gi].Tier != GoodTier.Service)
            {
                double mbDir = s.SmoothedMargin < -coef.FactoryMothballMarginIn ? 1.0 : s.SmoothedMargin > 0 ? -1.0 : 0.0;
                if (mbDir != 0) s.MothballFrac = new Share(Math.Clamp(s.MothballFrac.Value + mbDir * coef.FactoryMothballRate, 0, coef.FactoryMothballCap.Value * (1.0 - stateFrac)));
            }
            double floor = Math.Min(Math.Max(coef.ScaleFloor, s.BuiltScale * (1.0 - s.MothballFrac.Value)), catMax);   // 建設した工場容量＝Scaleの下限（建てた工場は操業を続ける・休止分は除く）。⚠catMaxで抑える＝経3のmin>max例外を防ぐ
            // 「上がったから更に上がる」と確信して拡張し、 外れて過剰能力＝バブルと崩壊がこの1項から出る（予見的期待は入れない＝歴史を平坦にする側・05 §2-2）。〔履歴 EconomyStep.cs#344〕
            double scaleTarget = Math.Clamp(1.0 + margin + (s.BuysLabor ? coef.InvestExtrapolationWeight * (margin - s.SmoothedMargin) : 0.0), floor, catMax);   // ★カテゴリ上限
            bool eqS = eqOn && FactoryEquipment.Eligible(s);   // eqS〔履歴 EconomyStep.cs#345〕
            if (!eqS) s.Scale = PoliticalQuantities.Toward(s.Scale, scaleTarget, catSpeed);   // ★カテゴリ速度
            // 上の scaleTarget は 1+利幅 が基底なので、**作れない財でも Scale が1.0付近へ育つ**（1783年に機関銃工場が7つ）。〔履歴 EconomyStep.cs#346〕
            if (s.GoodId is not (Catalog.LaborId or Catalog.FarmLaborId)
                && !(Discovery.Gate(region, s) > 0))   // 否定形＝NaN も「作れない」側へ倒す・役務も同じ門を読む（労働の並存レシピの引退は別の題＝労働の 2 財は外したまま）
            {
                if (eqS && s.Scale > 0) (retiring ??= []).Add(s);   // FactoryEquipment〔履歴 EconomyStep.cs#347〕・(1575) S05-076 引退は環の後にまとめて 1 回
                else s.Scale = 0;
            }

            // 数期移動平均の採算で倒産/再参入（有限責任：慢性赤字の工場は退出し損失の垂れ流しを止める＝過剰在庫と床の固定を解消）
            if (sleep[pi] == 2) s.SmoothedMargin = margin;   // SmoothedMargin〔履歴 EconomyStep.cs#348〕
            else s.SmoothedMargin = PoliticalQuantities.Toward(s.SmoothedMargin, margin, coef.FactoryMarginSmoothing);
            if (s.Bankrupt)
            {
                // 倒産中：採算回復 or 品薄（需要>供給＝数量ベース）なら操業再開。コブウェブで価格が希少性を反映しなくても数量で再開＝死のスパイラル防止・恐慌からの回復。
                var rm = region.Markets[gi];
                bool shortage = rm.LastShortage > 0;   // (1378)(1386) 同じ月の清算の足りない量（注文−前の在庫−今月の産出の正の部分・(2430) 食は 1 回目の注文から）＝前の在庫で満たした月は品薄でない・NaN は品薄でない側
                if (margin > coef.FactoryReentryMargin || shortage) { s.Bankrupt = false; s.SmoothedMargin = 0; if (!eqS) s.Scale = coef.FactoryReentryScale; }   // FactoryReentryMargin〔履歴 EconomyStep.cs#349〕
            }
            // 免除は退出できない慢性赤字（肥料/甜菜糖/精密工作機械等＝倒産マージン割れで約200万生産者・月）の損失を資本家の負債（LossFinanced）へ垂れ流していた。〔履歴 EconomyStep.cs#350〕
            else if (s.SmoothedMargin < coef.FactoryBankruptcyMargin && s.BuiltScale <= Eps
                     && Catalog.Goods[gi].Tier != GoodTier.Service)
            {
                s.Bankrupt = true; if (!eqS) s.Scale = 0;   // 慢性赤字→倒産（操業停止・労働を黒字財へ解放）。〔履歴 EconomyStep.cs#351〕
            }
        }
        if (retiring is not null) FactoryEquipment.RetireMany(region, retiring, costL);   // (1575) S05-076 同じ月の引退をまとめて 1 回で縮め直す
        if (scratch.SsFi >= 0)   // (2104) c315ss 豊作の余りの代金＝売上×F÷その月に作った量の和（作り手の行は売上×作った量÷和＝和は売上・地代も投入費も無い自分の畑の作物）
            for (int gi = 0; gi < ng; gi++)
            {
                double f = scratch.SsF[gi];
                if (!(f > 0) || producerCount[gi] == 0) continue;
                region.Pops[scratch.SsFi].EarnedPerMonth += new MoneyPerMonth(revenue[gi] * SalesShare(f, scratch.ActSum[gi]));
            }

        EmptyPopEstate.PassIncome(world, region, absentee, absLand);   // (2288) 人の居ない層に立った稼ぎと地代は、決済の前に同じ州の人の居る層へ
        foreach (var p in region.Pops)
        {
            p.SettleMonth();   // SettleMonth〔履歴 EconomyStep.cs#353〕
            // ⚠**必要なものをどれだけ買えているかだけ**で決まる。〔履歴 EconomyStep.cs#354〕（(1746) 比は Pop.NeedFill が NeedMet÷NeedTotal から読む＝欄に写さない）
        }
        if (Instruments.On) Instruments.ArtfamSettle(region);   // (2250) artfam_s
        if (Instruments.On && Tg.Pe && world is not null) Instruments.PeClose(world, region);   // (2254) pebudget_s
        if (absentee is not null) Colonial.RemitAbsenteeRent(world!, region, absentee);   // R1：精算の後に不在地主へ（④で積んだ在地の口座ごとの地代）

        // Producers〔履歴 EconomyStep.cs#355〕

        // 失業＝自分の労働（労働力/農業/高度）の売れ残りの率（Politics が参照）。
        foreach (var s in region.Producers)
            if (Catalog.IsLaborGood(s.GoodId)
                && s.LaborPopIndex >= 0 && s.LaborPopIndex < region.Pops.Count)
            {
                var m = region.Markets[s.GoodId];
                var lpop = region.Pops[s.LaborPopIndex];
                double unsold = m.LastProduced > Eps ? 1.0 - m.LastSold / m.LastProduced : 0;
                // 農業労働は自給分（自作＝市場外の雇用）を失業から除く。工場労働は全量が市場労働。
                if (s.GoodId == Catalog.FarmLaborId)
                {   // 〔履歴 EconomyStep.cs#356〕(2104) c315ss 1 本：(作った−売れた)÷(作った＋自分の畑と変換に取った量 T)（T は農家の層の行だけ）
                    double tk = s.LaborPopIndex == scratch.SsFi ? scratch.SsT : 0.0;
                    unsold = m.LastProduced + tk > Eps ? (m.LastProduced - m.LastSold) / (m.LastProduced + tk) : 0;
                }
                lpop.UnemploymentRate = new Share(PoliticalQuantities.Clamp01(unsold));
            }

        // 式は労働3財と同一（売れ残り率・(2065) 分母は計画の和＝人の労働は作った量＝計画）。(1263) c129k12 で旗 ServiceUnemployment（×1.0）を焼いた。〔履歴 EconomyStep.cs#357〕
        // (2102) c314lb 版 5 の 2-10：役務の 4 財の計画の和を 1 周で財ごとに積む（足す順は region.Producers の並び順で、旧の 2 重の周と同じ）。
        double pEdu = 0, pHea = 0, pAdm = 0, pDom = 0;
        foreach (var s2 in region.Producers)
            switch (s2.GoodId)
            {
                case Catalog.EducationId: pEdu += s2.Output; break;
                case Catalog.HealthcareId: pHea += s2.Output; break;
                case Catalog.AdminId: pAdm += s2.Output; break;
                case Catalog.DomesticServiceId: pDom += s2.Output; break;
            }
        foreach (var s in region.Producers)
            if (s.GoodId is Catalog.EducationId or Catalog.HealthcareId or Catalog.AdminId or Catalog.DomesticServiceId
                && s.LaborPopIndex >= 0 && s.LaborPopIndex < region.Pops.Count)
            {
                var m = region.Markets[s.GoodId];
                var sp = region.Pops[s.LaborPopIndex];
                if (sp.IsSoldier) continue;
                double plan = s.GoodId == Catalog.EducationId ? pEdu : s.GoodId == Catalog.HealthcareId ? pHea : s.GoodId == Catalog.AdminId ? pAdm : pDom;   // (b1219 board2 L1) 計画の和（produced は作る量の見込みになった・眠りの作り手は Output 0 なので同じ和）。(2065) c304lb2 分母＝働き手の側の量（計画の和）。線 B で LastProduced は作った量＝投入が届かず作れない月に失業 0 と数えていた
                double unsold = plan > Eps ? 1.0 - m.LastSold / plan : 0;
                sp.UnemploymentRate = new Share(PoliticalQuantities.Clamp01(unsold));
            }

        // -1=未捕捉（初回は現在値から開始＝跳躍なし）。〔履歴 EconomyStep.cs#358〕
        if (coef.JobSearchUsesEma > 0)
            foreach (var p in region.Pops)
            {
                if (p.UnemploymentEma.Value < 0) p.UnemploymentEma = p.UnemploymentRate;
                else p.UnemploymentEma = new Share(p.UnemploymentEma.Value + coef.JobSearchUsesEma * (p.UnemploymentRate.Value - p.UnemploymentEma.Value));
            }
    }


    /// <summary>
    /// 工場建設（着工中Producer）の材料需要（既存4材束＋素材階層+α）を積む。〔履歴 EconomyStep.cs#359〕
    /// </summary>
    private static void AccumulateFactoryBuild(Region region, Coefficients coef, ConsBundle bundle, double[] investDemand, ref double factoryBuildUnits, World? world)
    {
        // 工事は r の分だけ進む（World.StepConstruction）＝材料も r の分だけ＝同じ1本の率。〔履歴 EconomyStep.cs#360〕
        double payRate = world?.FiscalFundingRatio.Value ?? 1.0;
        // プレイヤーの工場建設（特定財）：建設中の生産者は材料を建設期間で徐々に消費（工賃はStepConstructionで日次・国庫）。
        // 素材の必要「量」は参照価格で較正した固定量＝実支払い（下段）は現在の市場価格×量なので、鋼などが高い時期は建設費も上がる（真の素材価格依存）。
        double costPerUnitRef = BundleRef(coef);
        double buildAfford = double.NaN;   // 国営の工事の採算率（工事中の作り手に初めて当たった時に 1 回だけ解く）〔履歴 EconomyStep.cs#361〕
        foreach (var cs in region.Producers)
            if (cs.ConstructionLeft > 0)
            {
                if (double.IsNaN(buildAfford)) buildAfford = World.ConstructionAfford(region, coef);
                var fs = Catalog.FactorySpec(cs.GoodId);
                double conMonths = Math.Max(1.0, fs.Quarters * (double)Calendar.MonthsPerQuarter);                              // 建設の月数（四半期×3）
                double u = coef.FactoryMaterialFrac.Value * fs.Cost / conMonths / Math.Max(Eps, costPerUnitRef) * buildAfford * payRate * World.ConstructionRatio(cs, coef);   // 素材の必要量×採算率×r×ρ（(1953) 1 回の建設の比＝工賃の欄から解く）＝支払いは量×現在価格＝真の価格依存
                if (!(u > Eps)) continue;   // 否定形＝NaN は買わない側
                factoryBuildUnits += u;
                investDemand[bundle.G0] += bundle.Q0 * u;
                investDemand[bundle.G1] += bundle.Q1 * u;
                investDemand[bundle.G2] += bundle.Q2 * u;
                investDemand[bundle.G3] += bundle.Q3 * u;
            }
    }

    // 〔線 fx/investsignal〕工業化度の飽和とハードルから AI の信号を出す式 3 つは消した＝信号は工場の儲けから出す（World.FactoryReturns）。
    // 旧の式の経緯〔履歴 EconomyStep.cs#362〕〔履歴 EconomyStep.cs#363〕〔履歴 EconomyStep.cs#364〕〔履歴 EconomyStep.cs#365〕

    /// <summary>
    /// 参照の束は BundleRef。〔履歴 EconomyStep.cs#366〕
    /// </summary>
    internal static double BundleCost(Region r, Coefficients c) => BundleOf(r, c).Cost(r);

    /// <summary>
    /// 旧の束（鋼・機械・セメント・製材）は Steel＝4 枠・量は ConsSteel ほか・財の id は SteelGoodId ほか。〔履歴 EconomyStep.cs#367〕
    /// </summary>
    internal readonly struct ConsBundle
    {
        public readonly int G0, G1, G2, G3;
        public readonly double Q0, Q1, Q2, Q3;
        public readonly int Slots;
        public bool IsBuilding => Slots == 2;
        public ConsBundle(int g0, double q0, int g1, double q1, int g2, double q2, int g3, double q3)
        { G0 = g0; Q0 = q0; G1 = g1; Q1 = q1; G2 = g2; Q2 = q2; G3 = g3; Q3 = q3; Slots = 4; }
        private ConsBundle(int g0, double q0, int g1, double q1)
        { G0 = g0; Q0 = q0; G1 = g1; Q1 = q1; G2 = g0; Q2 = 0; G3 = g1; Q3 = 0; Slots = 2; }
        public static ConsBundle Steel(Coefficients c) => new(c.SteelGoodId, c.ConsSteel, c.MachineGoodId, c.ConsMachine, c.CementGoodId, c.ConsCement, c.LumberGoodId, c.ConsLumber);
        public static ConsBundle Building(Coefficients c) => new(Catalog.BuildingId, c.ConsBuilding, c.MachineGoodId, c.ConsMachine);
        public double Cost(Region r)
            => Slots == 2 ? Q0 * Math.Max(r.Markets[G0].Price, Eps) + Q1 * Math.Max(r.Markets[G1].Price, Eps)
             : Q0 * Math.Max(r.Markets[G0].Price, Eps) + Q1 * Math.Max(r.Markets[G1].Price, Eps)
             + Q2 * Math.Max(r.Markets[G2].Price, Eps) + Q3 * Math.Max(r.Markets[G3].Price, Eps);
        /// <summary>リービッヒの律速＝組が何単位ぶん賄えるか（枠ごとの 量÷必要量 の最小）（分母の床 <paramref name="floor"/>＝呼び手の 1e-9）。2 枠は前の 2 枠だけ。</summary>
        public double Units(double e0, double e1, double e2, double e3, double floor)
            => Slots == 2 ? Math.Min(e0 / Math.Max(floor, Q0), e1 / Math.Max(floor, Q1))
             : Math.Min(Math.Min(e0 / Math.Max(floor, Q0), e1 / Math.Max(floor, Q1)), Math.Min(e2 / Math.Max(floor, Q2), e3 / Math.Max(floor, Q3)));
    }

    /// <summary>
    /// 建造物の組 （建造物の市場が州に無い世界〔最小の試験の世界〕は鋼の組）。〔履歴 EconomyStep.cs#368〕
    /// </summary>
    internal static ConsBundle BundleOf(Region r, Coefficients c)
    {
        int n = r.Markets.Length;
        if (!(Catalog.BuildingId < n && c.MachineGoodId < n)) return ConsBundle.Steel(c);
        return ConsBundle.Building(c);
    }

    /// <summary>
    /// 国家の全ての調達（軍需の発注・行政と電力と軍用電力・海軍の燃料・侵攻の物資・武力解錠＝ Colonial.BuyUpkeepGood）と画面・診断の同じ量が読む。〔履歴 EconomyStep.cs#369〕
    /// </summary>
    internal static double StatePriceAfford(Region region, Coefficients coef, int gid)
    {
        if (gid < 0 || gid >= region.Markets.Length || gid >= Catalog.RefPrices.Length) return 1.0;
        double rp = Catalog.RefPrices[gid] * Math.Max(region.PriceLevel, Eps);   // rp〔履歴 EconomyStep.cs#370〕
        if (!(rp > Eps)) return 1.0;   // ⚠否定形＝参照価格が無い財は絞らない（fail-open）
        double a = coef.FactoryBuildAfford(Math.Max(region.Markets[gid].Price, Eps), rp);
        return a > 0 && a <= 1 ? 1.0 - 1.0 * (1.0 - a) : 1.0;   // ゲート比で連続に混合（満額適用＝1.0）
    }

    // 〔履歴 EconomyStep.cs#371〕

    /// <summary>州の生産者に財 <paramref name="gid"/> の作り手が居るか（財の範囲外は居ない）。</summary>
    internal static bool HasProducerOf(Region region, int gid, int ng)
    {
        if (gid < ng) foreach (var pr in region.Producers) if (pr.GoodId == gid) return true;
        return false;
    }

    /// <summary>国家が買いたい量＝必要×払える割合（予算÷見積）（(1789) c235el 価格の門は電化インフラだけが使っていた＝財ごと消した）。見積＝必要×max(価格, Eps)×mul（<paramref name="est"/> に返す）。予算は据え置き＝買い控えた分の国庫は残る。</summary>
    internal static double StateProcureWant(double need, double price, double mul, double budget, out double est)
    {
        est = need * Math.Max(price, Eps) * mul;
        double afford = est > Eps ? Math.Min(1.0, budget / est) : 0.0;
        return need * afford;
    }

    /// <summary>決済：買えた量＝買いたい量×配給率。支払い＝買えた量×清算価格×mul を財の売上と国庫の行政費の支出に積む。戻り値＝買えた量。</summary>
    internal static double SettleStateProcure(Region region, double want, double ration, double clearPrice, double mul, double[] revenue, int gid)
    {
        double got = want * ration;
        double pay = got * clearPrice * mul;
        revenue[gid] += pay;
        region.StateSpent[(int)TreasuryCat.Admin] += pay;
        return got;
    }

    /// <summary>充足率＝買えた量÷必要（0〜1）。必要が Eps 以下なら <paramref name="whenNoNeed"/>。</summary>
    internal static double StateProcureFill(double got, double need, double whenNoNeed)
        => need > Eps ? PoliticalQuantities.Clamp01(got / need) : whenNoNeed;

    /// <summary>
    /// 束の数＝州の年所得÷基準の束の費用（建設の賃金と物価を含む）。返す値はその逆数（資本産出比は 1 年に焼き込んだ・(2305)）。所得 0 なら IndPerConstruction。〔履歴 EconomyStep.cs#372〕
    /// </summary>
    internal static double PrivateIndPerConstruction(Region region, Coefficients coef)
    {
        MoneyPerMonth regionIncome = default;
        foreach (var ip in region.Pops) if (ip.LastEarnedPerMonth.Value > 0) regionIncome += ip.LastEarnedPerMonth;
        double bundlesPerIndexPoint = Calendar.PerMonthToPerYear(regionIncome).Value
            / (BundleRef(coef) * (1.0 + coef.ConstructionLaborWageFrac) * Math.Max(region.PriceLevel, Eps));
        return bundlesPerIndexPoint > 0 && !double.IsInfinity(bundlesPerIndexPoint)
            ? 1.0 / bundlesPerIndexPoint : coef.IndPerConstruction;   // 行の数を保つ（[CallerLineNumber] の鍵）
    }

    /// <summary>建設の資材の束1単位の参照価格（名目・1783年＝<see cref="Catalog.RefPrices"/>）。実質で比べる所は呼び手が州の物価水準を掛ける。</summary>
    internal static double BundleRef(Coefficients c)
        => c.ConsBuilding * Catalog.RefPrices[Catalog.BuildingId] + c.ConsMachine * Catalog.RefPrices[c.MachineGoodId];   // MachineGoodId〔履歴 EconomyStep.cs#373〕

    /// <summary>経17：建設束の1資材について、手持ち繰越(carry)を want まで充当し、新規需要は不足分だけ investDemand へ積む。
    /// 充当量を applied[gid] に記録（決済で built に足し戻す）し、手持ち carry からは充当分を差し引く（消費）。</summary>
    private static void AddConsWithCarry(double[] investDemand, double[] applied, double[] carry, int gid, double want)
    {
        double use = System.Math.Min(carry[gid], want);   // 手持ちで賄える分（≤want・≤手持ち）
        applied[gid] += use;                               // 今月充当した繰越量（決済で built に加算）
        carry[gid] -= use;                                 // 手持ちから消費（残余は決済の KeepMaterial で今月の端数を累積し腐敗率で減衰）
        investDemand[gid] += want - use;                   // 不足分だけ新規購入（先月支払い済みの充当分は買い直さない）
    }

    /// <summary>先月の注文の分だけ作る作り手＝役務で、人と材料を市場で買う者（労働の財は除く）。今は水道局 1 つ。能力が州の工場労働者の全員分（都市の必要の約 150 倍）在るので、注文を見ずに計画すると、費用が下がった月に何十倍も作る。
    /// 教師・官僚・医者・使用人は自分が働く（人の数が能力）ので入らない。作り手が 1 州に 2 つ以上になる時は注文を分ける（今の式は 1 つずつが注文の全量を計画する）。〔設計 root0102_waterorder §1〕</summary>
    internal static bool MakesToOrder(Producer s)
        => s.BuysLabor && s.GoodId >= 0 && s.GoodId < Catalog.Goods.Length && Catalog.Goods[s.GoodId].Tier == GoodTier.Service && !Catalog.IsLaborGood(s.GoodId);

    /// <summary>作りたい量＝能力×採算（材料の届きを掛ける前・再開の注文の元）。注文の分だけ作る役務は、計画と同じく先月の注文まで＝止まった水道局が能力の 3% 分（必要の何倍も）の材料を注文しない。</summary>
    internal static double WantedOutput(Producer s, Region region, double profitFactor)
        => MakesToOrder(s) ? Math.Min(s.Capacity * profitFactor, region.Markets[s.GoodId].LastDemand) : s.Capacity * profitFactor;   // 〔例外 ⑧ A133〕注文で止める＝SupplyTargetAt の印と同じ訳

    /// <summary>
    /// ① 供給の目標と追従を 1 本にした純関数（T0a・旗なし・恒等の括り出し）：能力×投入充足×採算 →×在庫の調整 → Toward → 負の切り捨て → 未発明と床。
    /// 状態は書かない（Output・DesiredOutput は呼び側が書く）。<paramref name="profitFactor"/>＝採算の乗数（DesiredOutput＝Capacity×これ）。返り値＝新しい Output。
    /// (2102) c314lb 二重計上の例外〈作り手の見込み〉（台帳 A116・錠を残す）：この計画は前の月の届いた比 LastInputFill を含み、作る量（ProduceAtClearing の act）はさらにその月の届いた比を掛ける。理由：作り手は前の月の届き具合から今月の計画を立てる（見込みで仕入れを決める）。
    /// </summary>
    internal static double SupplyTargetAt(Producer s, Region region, Coefficients coef, World? world, double gate, out double profitFactor)
        => SupplyTargetAt(s, region, coef, world, gate, out profitFactor, out _, out _);

    /// <summary>(1144) 同じ式で、T1 A-1 の写しの 2 値も返す：<paramref name="mcOut"/>＝mc・<paramref name="baseOut"/>＝能力×投入充足×在庫の調整（未発明は −1）。式と掛ける順は上の 7 引数の版と同じ。</summary>
    internal static double SupplyTargetAt(Producer s, Region region, Coefficients coef, World? world, double gate, out double profitFactor, out double mcOut, out double baseOut)
    {
        double mc = MineralSelfCost(s, region, coef, world) + InputCostPerUnit(s, region, region, coef);   // mc〔履歴 EconomyStep.cs#132〕
        mcOut = mc;
        double price = region.Markets[s.GoodId].Price;
        profitFactor = ProfitFactor(s, price, mc, coef);   // profitFactor〔履歴 EconomyStep.cs#133〕
        // target〔履歴 EconomyStep.cs#134〕
        double target = s.Capacity * s.LastInputFill * profitFactor;   // 実産出目標＝能力×投入充足×採算（従来と同一）
        // メッツラー在庫循環：望ましい在庫との不足/過剰を自己有界な正規化ギャップで測り産出目標に加減。
        double invAdj = InventoryAdjust(region, s.GoodId, coef);
        target *= invAdj;
        double output = PoliticalQuantities.Toward(s.Output, target, coef.SupplyAdjustSpeed);
        if (MakesToOrder(s)) output = Math.Min(region.Markets[s.GoodId].LastDemand, Math.Max(target, output));   // 〔例外 ⑧ A133〕貯められず買い手が国 1 人の役務で、注文を超えた分は売れない＝先月の注文の量で止める（都市の人・国の予算・値段で毎月動く量）。水道局をスロットの工場へ移す線で消す〈AI の推奨・確認待ち〉。能力は余っているので上がりは待たず、下がりは上の追従のまま
        if (output < 0) output = 0;
        // 上の追従式は**目標が0でも幾何級数で減るだけ**でゼロに到達しない＝1783年に内燃機関・自動車が 「生産量0.0kなのに世界シェア3%/5%」を持ち、廃棄率の分母が 1e-8 級になって 12,543,372% と出ていた。〔履歴 EconomyStep.cs#135〕
        {
            bool unInvented = !(gate > 0);   // 否定形＝NaN も未発明側へ倒す（役務も同じ門を読む）
            baseOut = unInvented ? -1.0 : s.Capacity * s.LastInputFill * invAdj;
            if (unInvented) output = 0;
            else if (!(target > 0) && output < coef.TargetStockFloor) output = 0;
        }
        return output;
    }

    /// <summary>(1842) c250rs 試験だけが立てる口：真の間は <see cref="SeatZeroOrderBase"/> が −1 を返す＝席 0 の再開の注文を出さない前の規則（同じ盤面で前と後を比べる単体の試験の対照）。
    /// 係数でも状態でもない（スレッドごと・セーブに載らない・シミュの中で書く所は無い）。</summary>
    [System.ThreadStatic] internal static bool SeatZeroOrderOffForTest;

    /// <summary>(1842) c250rs 席 0 の再開の注文の元（月の作業の値・純関数）。席の道がある州（<paramref name="slotsOn"/>）の席になる工場（<see cref="FactoryEquipment.Eligible"/>）で、
    /// 席が 0（Scale＝0）・発見の門が開き・倒産でない物は〈1 席の能力（λ0÷素の l×その月の倍率）×採算〉。それ以外は −1（＝<see cref="ReignitionBase"/> が今の DesiredOutput を読む）。
    /// 否定形：倍率か採算が NaN・非正・無限なら 0（注文 0）。能力の環が 1 回だけ呼び、再点火の段と請求の段が同じ値を読む。</summary>
    internal static double SeatZeroOrderBase(Producer s, bool slotsOn, double gate, double boost, double profitFactor)
    {
        if (!slotsOn || s.Scale != 0 || !FactoryEquipment.Eligible(s) || !(gate > 0) || s.Bankrupt || SeatZeroOrderOffForTest) return -1.0;   // 安い判定を先に・試験の口は末尾（腕の前の反証役の低）
        return OneSeatOutput(s, boost, profitFactor);
    }

    /// <summary>工場（投入を持ち、農地と鉱山・役務・人の労働でない作り手）の能力に掛かるその月の倍率＝州の生産性×効率化の材×発見の門×内戦の混乱×規模の経済。Run と、Run の外で見込みを立てる <see cref="OneSeatNow"/> が同じ 1 本を読む。</summary>
    internal static double FactoryBoost(Producer s, Region region, Coefficients coef, double gate)
    {
        double boost = region.ProductivityBonus * (1.0 + coef.EffBoost * s.EffFill) * gate;
        if (coef.CivilWarEconomyDisruption > 0 && region.CivilWarActive) boost *= 1.0 - coef.CivilWarEconomyDisruption;
        if (coef.ScaleEconomyGain > 0)
        {
            double demand = System.Math.Max(region.Markets[s.GoodId].LastDemand, 1e-9);
            double u = s.MadeOutput / demand;   // (b1219 board2 L1) 前期に作った量（供給①の前＝計画×その月の充足は前の月に作った量）
            boost *= 1.0 + coef.ScaleEconomyGain * u / (u + coef.ScaleEconomyHalf);
        }
        return boost;
    }

    /// <summary>Run の外（四半期の頭の AI の決めと四半期の末の国際金融）で、工場 <paramref name="s"/> の〈1 スロット建てた時に作る量〉と原価 <paramref name="mc"/> を今の盤面から求める。
    /// 式は Run の供給①と同じ関数（MineralSelfCost・InputCostPerUnit・ProfitFactor・FactoryBoost・水の効き HydroEta・OneSeatOutput）。状態は書かない。</summary>
    internal static double OneSeatNow(Producer s, World w, Region r, double gate, out double mc)
    {
        var c = w.Coef;
        mc = MineralSelfCost(s, r, c, w) + InputCostPerUnit(s, r, r, c);
        double boost = FactoryBoost(s, r, c, gate);
        return OneSeatOutput(s, Region.IsHydroRecipe(s) ? boost * r.HydroEta() : boost, ProfitFactor(s, r.Markets[s.GoodId].Price, mc, c));
    }

    /// <summary>職人が国に 1 人もいない時、この州で 1 人が工房を開いて受ける月の稼ぎの見込み＝職人の作り手（衣料・家具・革製品・陶磁器）のうち最良の 1 つの［1 人の能力×採算×前の月の投入の届き×(値段−投入の費用)］。
    /// 能力・採算・倍率は Run の供給①と同じ関数。1 人が 1 つの品を作る勘定なので、和でなく最良の 1 つ（民間の建設の見込みと同じ読み）。状態は書かない。</summary>
    internal static double VacantArtisanEarned(Region r, World w)
    {
        var c = w.Coef; double best = 0;
        foreach (var s in r.Producers)
        {
            if (s.LaborPopIndex != r.ArtisanPopIndex || s.OwnerPopIndex != r.ArtisanPopIndex || s.Bankrupt) continue;
            double gate = Discovery.Gate(r, s), price = r.Markets[s.GoodId].Price, cost = InputCostPerUnit(s, r, r, c);
            double e = s.Productivity * FactoryBoost(s, r, c, gate) * ProfitFactor(s, price, MineralSelfCost(s, r, c, w) + cost, c) * s.LastInputFill * (price - cost);
            if (e > best) best = e;   // NaN は足さない側
        }
        return best;
    }

    /// <summary>1 スロットの能力（λ0÷素の l×その月の倍率）×採算＝席 0 の再開の注文と、民間の建設の望みの〈1 スロット建てた時に作る量〉が読む 1 本の式。倍率か採算が NaN・非正・無限なら 0。</summary>
    internal static double OneSeatOutput(Producer s, double boost, double profitFactor)
    {
        double v = Simulation.SlotLaborPerHead / FactoryEquipment.RawLabor(s) * boost * profitFactor;
        return double.IsFinite(v) && v > 0 ? v : 0.0;
    }

    /// <summary>(1842) c250rs 再点火の注文の元の量の読み口（1 本）：<paramref name="seatZero"/>（<see cref="SeatZeroOrderBase"/> の値）が 0 以上ならそれ、−1 なら DesiredOutput（前と同じ値）。
    /// 読み手＝投入の段の休みの判定・再点火の発注・持ち主の予算を通した後の需要・決済の請求の 4 か所。</summary>
    internal static double ReignitionBase(Producer s, double seatZero) => seatZero >= 0 ? seatZero : s.DesiredOutput;

    /// <summary>
    /// 投入1単位あたりの費用（限界費用の投入分）。〔履歴 EconomyStep.cs#374〕
    /// (1750) c223se 電化の省人を消した＝名前どおりの量。<paramref name="home"/>・<paramref name="coef"/> は読まない（呼び手が Runner と画面の試験にあるので署名は変えない）。
    /// </summary>
    internal static double InputCostPerUnit(Producer s, Region home, Region market, Coefficients coef)
    {
        double c = 0;
        foreach (var inp in s.Inputs)
            c += market.Markets[inp.GoodId].Price * inp.QtyPerOutput;
        return c;
    }

    /// <summary>
    /// **人力の労働力・農業労働力**（IsHumanLaborSupply）だけ崖（隠れた最低賃金＝自己費用×物価水準）を外す。〔履歴 EconomyStep.cs#375〕
    /// </summary>
    internal static double ProfitFactor(Producer s, double price, double mc, Coefficients coef)
    {
        if (IsHumanLaborSupply(s))
        {
            if (!(price > 0)) return 0.0;
            double full = mc * (1.0 + coef.SupplySlope);   // 満額になる値段（旧と同じ位置）
            return full > 0 ? Math.Min(1.0, price / full) : (full == 0 ? 1.0 : 0.0);
        }
        return price <= mc ? 0.0 : Math.Min(1.0, (price - mc) / (mc * coef.SupplySlope));
    }

    /// <summary>人力の労働の供給＝労働力・農業労働力の生産者のうち、レシピ名が空（人力）で投入を持たないもの。畜力・蒸気機関・電動・水車は投入費を持つ企業の採算＝対象外。技師（高度労働力）も対象外。</summary>
    internal static bool IsHumanLaborSupply(Producer s)
        => (s.GoodId == Catalog.LaborId || s.GoodId == Catalog.FarmLaborId) && s.RecipeName.Length == 0 && s.Inputs.Count == 0;

    /// <summary>(1766) c227mw 頭数の配り（LaborHeadsShare）が同じ POP の頭数を分ける作り手＝労働力（人力と畜力・水車・蒸気機関・電動）で倒産していない。
    /// 読み手＝LaborHeadsShare と Territory.JobRoom（旗 LaborRecipeHeadsShare 1 の産出の母集合）。</summary>
    internal static bool IsHeadsShareLabor(Producer p) => p.GoodId == Catalog.LaborId && !p.Bankrupt;

    // ===== (2061) c303lb 線 B（台帳 A110・形 S・腕 D）：その月に届いた投入で作った量だけを売る =====
    /// <summary>(2061) 州の 1 か月の傷みの率（財の傷み×(1−冷蔵の効き)・冷蔵の発見と冷やせる財だけ）。月の初めの傷みの段と同じ値。読み手は望む在庫（InventoryAdjust）。</summary>
    internal static double RegionWearRate(Region region, int goodId, Coefficients coef)
    {
        double w = Catalog.Goods[goodId].WearRatePerMonth;
        if (w > 0 && coef.RefrigerationEffect > 0 && region.Discovered is not null && Discovery.Refrigeration(region.Discovered) && Catalog.IsRefrigerable(goodId)) w *= 1.0 - coef.RefrigerationEffect;
        return w;
    }

    /// <summary>(2061) 作り手 <paramref name="pi"/> が投入 <paramref name="g"/> で受け取る比。輪の財の作り手の労働力は 1 段目の比 r1、ほかは清算の配り率。</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static double RecvRatio(Scratch sc, int pi, int g, double[] ration) => sc.R1On && g == Catalog.LaborId && sc.CycProd[pi] ? sc.R1 : ration[g];

    /// <summary>(2061) 清算の順。財ごとの作り手の索引（その月だけ）を作り、家計の順から投入を先にたどる深さ優先の順を返す。
    /// 輪の財（労働力から投入をたどって届き、かつ労働力へ投入をたどる財・労働力そのものは除く）の作り手が労働力を買う辺だけを切る（名のある例外 1）。
    /// 労働力の作り手（畜力・蒸気・電動）の投入の辺は切らない＝機械の労働力は、その月に清算した馬・蒸気機関・電力・石炭で作る。<paramref name="f2Ins"/>＝最後の食の財の次の位置（食の 2 回目の置き場）。</summary>
    /// <summary>(2129) c321cf 州×月の頭に、眠りでない作り手の投入を平らな配列へ同じ順で写す（払いの周・充足の周・ProduceAtClearing が読む）。眠りの作り手の範囲は空。その月の中で Inputs は書かれない。</summary>
    private static void BuildInputFlat(Region region, byte[] zz, Scratch sc, int np)
    {
        if (sc.InStart.Length < np + 1) sc.InStart = new int[np + 16];
        var inStart = sc.InStart; var prods = region.Producers; int tot = 0;
        for (int pi = 0; pi < np; pi++)
        {
            inStart[pi] = tot;
            if (zz[pi] == 1) continue;
            var ins = prods[pi].Inputs; int n = ins.Count;
            if (sc.InGood.Length < tot + n)
            {
                int nl = Math.Max(sc.InGood.Length * 2, tot + n + 64);
                System.Array.Resize(ref sc.InGood, nl); System.Array.Resize(ref sc.InEq, nl); System.Array.Resize(ref sc.InNotSvc, nl);
            }
            for (int k = 0; k < n; k++)
            {
                var inp = ins[k];
                sc.InGood[tot] = inp.GoodId; sc.InEq[tot] = inp.QtyPerOutput; sc.InNotSvc[tot] = Catalog.Goods[inp.GoodId].Tier != GoodTier.Service; tot++;
            }
        }
        inStart[np] = tot;
    }

    private static Good[] BuildClearOrder(Region region, Good[] consumeOrder, int ngoods, byte[] zz, int ng, Scratch sc, out int f2Ins, ref long cntOrder, ref long cntCyc)
    {
        int np = region.Producers.Count, L = Catalog.LaborId;
        cntOrder += ngoods; cntCyc += np;
        BuildInputFlat(region, zz, sc, np);
        if (sc.Start.Length < ng + 1) { sc.Start = new int[ng + 1]; sc.IdxFill = new int[ng]; sc.Cyc = new bool[ng]; sc.MarkA = new bool[ng]; sc.MarkB = new bool[ng]; sc.InReg = new Good?[ng]; sc.VState = new byte[ng]; sc.Queue = new int[ng]; }
        else { System.Array.Clear(sc.Start); System.Array.Clear(sc.Cyc); System.Array.Clear(sc.InReg); System.Array.Clear(sc.VState); }
        if (sc.Idx.Length < np) { sc.Idx = new int[np + 16]; sc.CycProd = new bool[np + 16]; } else System.Array.Clear(sc.CycProd);
        if (sc.ClearOrder.Length < ngoods) sc.ClearOrder = new Good[ngoods + 16];
        var start = sc.Start; var idx = sc.Idx; var inReg = sc.InReg; var cyc = sc.Cyc; var state = sc.VState;
        for (int pi = 0; pi < np; pi++) { if (zz[pi] == 1) continue; int g = region.Producers[pi].GoodId; if (g < ng) start[g + 1]++; }
        for (int g = 0; g < ng; g++) start[g + 1] += start[g];
        System.Array.Copy(start, sc.IdxFill, ng);
        for (int pi = 0; pi < np; pi++) { if (zz[pi] == 1) continue; int g = region.Producers[pi].GoodId; if (g < ng) idx[sc.IdxFill[g]++] = pi; }
        for (int i = 0; i < ngoods; i++) inReg[consumeOrder[i].Id] = consumeOrder[i];
        if (L < ng && inReg[L] is not null)
        {
            var A = sc.MarkA; var B = sc.MarkB; System.Array.Clear(A); System.Array.Clear(B);
            var q = sc.Queue; int qh = 0, qt = 0; A[L] = true; q[qt++] = L;
            while (qh < qt)
            {   // A＝労働力から投入をたどって届く財
                int g = q[qh++];
                for (int ai = start[g]; ai < start[g + 1]; ai++)
                    foreach (var inp in region.Producers[idx[ai]].Inputs) { int j = inp.GoodId; if (j < ng && inReg[j] is not null && !A[j]) { A[j] = true; q[qt++] = j; } }
            }
            B[L] = true; bool ch = true;
            while (ch)
            {   // B＝投入をたどって労働力へ届く財（不動点）
                ch = false; cntCyc += np;
                for (int pi = 0; pi < np; pi++)
                {
                    if (zz[pi] == 1) continue;
                    var s = region.Producers[pi]; int g = s.GoodId;
                    if (g >= ng || B[g]) continue;
                    foreach (var inp in s.Inputs) if (inp.GoodId < ng && B[inp.GoodId]) { B[g] = true; ch = true; break; }
                }
            }
            for (int g = 0; g < ng; g++) cyc[g] = g != L && A[g] && B[g];
            for (int pi = 0; pi < np; pi++)
            {
                if (zz[pi] == 1) continue;
                var s = region.Producers[pi];
                if (s.GoodId >= ng || !cyc[s.GoodId]) continue;
                foreach (var inp in s.Inputs) if (inp.GoodId == L) { sc.CycProd[pi] = true; break; }
            }
        }
        var order = sc.ClearOrder; int k = 0;
        void Visit(int g)
        {
            if (state[g] != 0) return;   // 2＝済み・1＝たどり中（戻りの辺＝その投入は前の月の配り率で読まれる＝番人 lagProdMonths が数える）
            state[g] = 1;
            for (int ai = start[g]; ai < start[g + 1]; ai++)
                foreach (var inp in region.Producers[idx[ai]].Inputs)
                {
                    int j = inp.GoodId;
                    if (j >= ng || inReg[j] is null) continue;
                    if (j == L && cyc[g]) continue;   // 輪の切り：輪の財の作り手が労働力を買う辺（1 段目で売る）
                    Visit(j);
                }
            state[g] = 2; order[k++] = inReg[g]!;
        }
        for (int i = 0; i < ngoods; i++) Visit(consumeOrder[i].Id);
        f2Ins = 0;
        for (int i = 0; i < ngoods; i++) if (order[i].Nutrition > 0) f2Ins = i + 1;
        return order;
    }

    /// <summary>(2061) 財 <paramref name="gi"/> の清算の直前に、その財の投入を持つ作り手が〈計画×その月の届いた比の最小〉を作る（投入を持たない作り手は月の初めに作った）。
    /// 届いた比＝先に清算した投入の配り率（輪の財の作り手の労働力は 1 段目の比 r1）。まだ清算していない投入（清算の順の戻りの辺）は前の月の配り率で読み、その作り手を番人の lagProdMonths で数える。</summary>
    private static void ProduceAtClearing(Region region, int gi, byte[] zz, double[] ration, Scratch sc, World? world, bool insOn, ref long lagN, ref long cnt)
    {
        int L = Catalog.LaborId;
        for (int ai = sc.Start[gi]; ai < sc.Start[gi + 1]; ai++)
        {
            int pi = sc.Idx[ai];
            cnt++;
            var s = region.Producers[pi];
            int fa = sc.InStart[pi], fe = sc.InStart[pi + 1];   // (2129) c321cf 投入の平らな配列（BuildClearOrder が月の頭に書く）
            if (fa == fe) continue;
            double f = 1.0; bool lag = false;
            for (int fk = fa; fk < fe; fk++)
            {
                int j = sc.InGood[fk];
                bool r1 = sc.R1On && j == L && sc.CycProd[pi];
                double r = r1 ? sc.R1 : sc.Cleared[j] ? ration[j] : region.Markets[j].LastRation.Value;
                if (!r1 && !sc.Cleared[j]) lag = true;
                if (r1 && insOn) Instruments.ProdGuardRecv(world!, region, s, j, r);   // 番人の届いた量（この作り手は清算の比でなく r1 で受け取る）
                f = Math.Min(f, r);
            }
            if (lag) lagN++;
            double act = s.Output * f;   // (2102) c314lb 二重計上の例外〈作り手の見込み〉（台帳 A116）：計画 s.Output はすでに前の月の届いた比を含む（SupplyTargetAt）。作る量はそれにその月の届いた比の最小 f をもう 1 回掛ける＝不足が 2 か月続くと同じ不足を 2 回数える。理由：作り手は前の月の届き具合から今月の計画を立て（見込み）、その月に届いた分だけを作る
            sc.FillP[pi] = f; sc.ActOut[pi] = act; sc.ActSum[gi] += act; sc.Made[gi] += act;
            if (insOn) { Instruments.ProdGuardMade(world!, region, s, act); Instruments.MadeOut(world!, region, s, act); }   // (2036) prodguard_s：在庫へ入れた量・(2065) 作り手ごとの作った量の口（計器だけ）
        }
    }

    /// <summary>(2242) c347lx 層ごとの λ（設計 root1223_luxdemand.md §3・root1224_seat_luxdemand.md §3）。E＝LastEarnedPerMonth（先月の稼ぎ）・T＝その稼ぎに掛かった税の請求・H＝港の月割・B＝先月の必需の払い・C＝建設と再開の発注（sc.LuxCon）＋建てたい額が予算で切られた分 conGap（投資家だけ）・
    /// 荷の代金の項は無い：E は清算の頭で返した荷の代金を引いた手取り＝もう 1 度引くと二重。全ての層に同じ式。</summary>
    private static double[] ResidualLambda(Region region, Coefficients coef, World? world, Scratch sc, double[] demandGate, bool[] isService, double[]? taxClaims, double conGap, bool warmFrozen)
    {
        int npop = region.Pops.Count;
        double[] lam = sc.LuxLam, sumW = sc.LuxW, need = sc.LuxNeed;
        System.Array.Clear(lam); System.Array.Clear(sumW); System.Array.Clear(need);
        bool gauge = Instruments.On && world is not null;
        if (gauge) Instruments.LuxMonth(world!, region);
        // 財の周を 1 回：必需は先月の払い B、贅沢は λ＝1 の費用 Σw
        foreach (var g in region.Goods)
        {
            int id = g.Id;
            bool lux = LuxuryResidual.IsResidualGood(g, isService[id]);
            var bought = lux ? null : sc.BoughtPrev[id];
            double unit = lux ? g.BaseNeed * demandGate[id] : 0;
            if (bought is null && !(unit > 0)) continue;
            var (sm, dm, mr, ins) = BuyerWedge(region, coef, id, isService[id]);
            double bp = Math.Max(region.Markets[id].Price, Eps) * (1 + sm + dm + mr) * (1 - ins);
            if (lux)
            {
                double w1 = unit * DetMath.Pow(g.RefPrice / bp, g.Elasticity) * bp;
                for (int ip = 0; ip < npop; ip++) sumW[ip] += w1 * region.Pops[ip].Size;
            }
            else
                for (int ip = 0; ip < npop; ip++) { int c = region.Pops[ip].ClassId; if ((uint)c < (uint)bought!.Length) need[ip] += bought[c] * bp; }
        }
        // 港の月割：港を払う四半期の末と同じ門と額（多国の世界だけが港を払う）
        double portMonth = world is not null && !world.StepsDiplomacy && region.IsPort && MultiNationSim.PortInvestorGate(world, region, coef, warmFrozen)
            ? Calendar.PerQuarterToPerMonth(MultiNationSim.PortInvestorQuarter(region.Pops[region.InvestorPopIndex], coef)) : 0;
        for (int ip = 0; ip < npop; ip++)
        {
            var p = region.Pops[ip];
            bool inv = ip == region.InvestorPopIndex;
            double e = p.LastEarnedPerMonth.Value, t = taxClaims is not null && ip < taxClaims.Length ? taxClaims[ip] : 0, h = inv ? portMonth : 0, gap = inv && conGap > 0 ? conGap : 0;
            double before = LuxuryResidual.Before(e, t, h, need[ip], sc.LuxCon[ip] + gap), x = LuxuryResidual.Allot(before);
            lam[ip] = LuxuryResidual.Lambda(x, sumW[ip]);
            if (gauge)
            {
                bool dup = false; for (int k = 0; k < ip; k++) if (region.Pops[k].ClassId == p.ClassId && region.Pops[k].Size > 0 && p.Size > 0) { dup = true; break; }   // 同じ階級の層が州に 2 つあれば PopBought の分け方が要る＝数える
                Instruments.LuxPop(region, p, e, t, h, need[ip], sc.LuxCon[ip], gap, sumW[ip], before, dup);
            }
        }
        return lam;
    }

    /// <summary>(2061) 家計の順の取り置き（名のある例外 2）。家計は家計の順（consumeOrder：食→日用→贅沢）で予算を使う。清算の順でそれより早く来た財を買う時は、
    /// 家計の順で前にあって、まだ清算していない財（食の 2 回目を含む）の分の予算を、届く比 1 の見込みで取り置く（層ごとの額を sc.Res へ）。取り置くなら真。
    /// 見込み：食の 1 回目＝頭が決めた欲しい量×買い値・食の 2 回目＝1 回目に届かなかった量（残りの必要まで）×留めの単価・食でない財＝買う所と同じ欲しい量（HouseholdWant）×買い値。
    /// 食でない日用の財を買う時は食の分だけを取り置く（日用の財どうしは DailyDemand が同時に分ける）。
    /// 食の 2 回目の見込みが負（買った量の丸めで残りの必要が負）なら取り置かない（非負の量の留め＝負の取り置きは置かない）。</summary>
    private static bool ReserveFor(Region region, int gi, Good[] consumeOrder, int f2Food, int f2N, bool p2Done, Scratch sc, Coefficients coef, bool[] isService, double[] luxLam, ref long cnt)
    {
        int pc = sc.PosC[gi];
        bool p2Pend = !p2Done && f2N > 0 && pc >= f2Food;
        if (sc.UGood.Length < consumeOrder.Length) sc.UGood = new Good[consumeOrder.Length];
        var ugood = sc.UGood; int nh = 0;
        bool foodOnly = IsDailyShare(consumeOrder.Length > pc ? consumeOrder[pc] : null);
        for (int i = 0; i < pc; i++)
        {
            var h = consumeOrder[i];
            if (foodOnly && !(h.Nutrition > 0)) break;   // 食は並びの先頭の塊
            if (sc.Cleared[h.Id]) continue;
            if (!sc.BuyOn[h.Id]) continue;
            ugood[nh++] = h;
        }
        if (nh == 0 && !p2Pend) return false;
        int npop = region.Pops.Count;
        for (int ip = 0; ip < npop; ip++)
        {
            var p = region.Pops[ip]; double r = 0;
            for (int k = 0; k < nh; k++)
            {
                var h = ugood[k];
                if (h.Nutrition > 0) { if (f2N > 0 && sc.F2Pos[h.Id] > 0) r += sc.F2Q1[ip * f2N + sc.F2Pos[h.Id] - 1] * sc.F2Bp[h.Id]; }
                else r += HouseholdWant(HouseholdNeed(p, h.Id, sc, coef), ip, h, isService[h.Id], luxLam, sc) * sc.BuyBp[h.Id];
            }
            if (p2Pend) { double u2 = Math.Min(sc.FoodUnmet[ip], sc.F2R[ip]); if (u2 > 0) r += u2 * sc.F2HoldBp; }
            sc.Res[ip] = r;
        }
        cnt += (long)npop * nh + pc;
        return true;
    }

    /// <summary>家計の買い物の表を、月の買い物の前に 1 回だけ書く（買う所と取り置きが同じ値を読む）。清算の途中で動く量（石鹸の充足＝衛生）は先月の値で決まる＝清算の順で必要が変わらない。
    /// 1 人あたりの必要＝財の必要×門（医療は疫病の倍も）・住居＝都市の門の先で都市の人だけ。買い値＝値段×（1＋専売＋商人の取り分＋独占の上乗せ）×（1−保険）・
    /// 値段の因子＝NonFoodPriceFactor（食の財は 1＝量は頭の食の混ざりで決まる）。</summary>
    private static void HouseholdTable(Region region, Coefficients coef, Scratch sc, double[] demandGate, bool[] isService, double urbanPop, double totalPop, int ng)
    {
        if (sc.BuyOn.Length < ng) { sc.BuyOn = new bool[ng]; sc.NeedUnit = new double[ng]; sc.BuyBp = new double[ng]; sc.BuyPf = new double[ng]; sc.BuyKey = new double[ng]; }
        foreach (var g in region.Goods)
        {
            int id = g.Id;
            double unit = g.BaseNeed;   // 〔履歴 EconomyStep.cs#203〕〔履歴 EconomyStep.cs#234〕〔履歴 EconomyStep.cs#235〕阿片の依存の在庫と更新・困窮の門は (1849) で消した（台帳 A079）＝阿片は普通の奢侈品の式
            // 過密/スラムの疫病：都市化が**衛生（上下水道の充足率）**を上回ると疫病圧が立ち、医療(医者の役務)の需要が跳ねる。
            // 満たせねば HealthFill↓→扶養力↓(死亡)＋不満。＝#4施設化で「衛生＝工業化proxy」を**実財(上下水道)の充足率**に置換（市場問題として emergent）。
            if (id == Catalog.HealthcareId)
            {
                // 衛生＝上下水道(InfraFill)＋石鹸消費(SoapFill)（公衆衛生＝清潔。医療品ほどではない＝控えめ）。どちらも先月の値。施設/石鹸の無い世界は従来どおり疫病なし
                double sanitation = region.Sanitation(coef);
                double diseasePressure = totalPop > Eps ? (urbanPop / totalPop) * (1.0 - sanitation) : 0;
                unit *= 1.0 + coef.HealthCrowdingBoost * diseasePressure;
            }
            // 地理差のレシピが1本でもある財は常に×1.0。〔履歴 EconomyStep.cs#204〕
            unit *= demandGate[id];
            // 都市住宅：住居の必要量は**都市popのみ**（NeedHeads）・都市化度ゲートの先でだけ立てる（AgrarianToUrban低都市率で0）。〔履歴 EconomyStep.cs#206〕
            if (id == Catalog.EducationId) unit = coef.EduPerChild;   // 学齢の子 1 人あたり
            if (id == Catalog.HousingId && coef.HousingNeedPerUrban > 0) unit = PopDecision.HousingGateOpen(coef, urbanPop, totalPop) ? coef.HousingNeedPerUrban : 0.0;
            sc.NeedUnit[id] = unit; sc.BuyKey[id] = 0;   // 買わない日用の財は並びの後ろ
            // 新聞と役務は必要 0 でも充足の欄を書く＝家計の周を回す
            bool on = sc.BuyOn[id] = unit != 0.0 || id == Catalog.NewspaperId || id == Catalog.EducationId || (isService[id] && g.BaseNeed > 0);
            if (!on) continue;   // 必要の無い財は楔も値段の冪も求めない（買い値は読まれない）
            var (sm, dm, mr, ins) = BuyerWedge(region, coef, id, isService[id]);
            double bp = Math.Max(region.Markets[id].Price, Eps) * (1 + sm + dm + mr) * (1 - ins);
            sc.BuyBp[id] = bp;
            sc.BuyPf[id] = g.Nutrition > 0 ? 1.0 : NonFoodPriceFactor(g, bp, LuxuryResidual.IsResidualGood(g, isService[id]), coef);
            if (IsDailyShare(g) && g.RefPrice > 0) sc.BuyKey[id] = bp / g.RefPrice * sc.BuyPf[id];
        }
    }

    /// <summary>組で同時に買う財＝食でない日用の財。日用の格の食（加工肉・干物・缶詰）は食の塊に入る。</summary>
    internal static bool IsDailyShare(Good? g) => g is not null && g.Tier == GoodTier.Daily && !(g.Nutrition > 0);

    /// <summary>層 <paramref name="p"/> の財の必要の量（月）＝月の頭の表の 1 人あたりの必要×その財を要る人の数。買う所と取り置きが同じこの 1 本を読む。</summary>
    private static double HouseholdNeed(Pop p, int gi, Scratch sc, Coefficients coef) => sc.NeedUnit[gi] * NeedHeads(p, HeadKind(gi, coef));

    /// <summary>財を要る人の区分：0＝全員・1＝都市の人（住居）・2＝字を読める人（新聞）・3＝学齢の子（教育）。</summary>
    private static int HeadKind(int gi, Coefficients coef) => gi == Catalog.HousingId && coef.HousingNeedPerUrban > 0 ? 1 : gi == Catalog.NewspaperId ? 2 : gi == Catalog.EducationId ? 3 : 0;

    private static double NeedHeads(Pop p, int kind) => kind switch
    {
        0 => p.Size,
        1 => p.IsUrban ? p.Size : 0,   // housingGood〔履歴 EconomyStep.cs#215〕
        2 => p.Size * p.Literacy,      // 1934拡張E3：新聞は読める者だけの需要（識字比例＝旧・国民運動の識字重みの財化）
        _ => p.AgeShareSpan(AgeSpan.School5To15) * p.Size,   // 少子化＝学校需要減）〔履歴 EconomyStep.cs#216〕 義務教育のような国庫の肩代わりは無い（自費のみ）。〔履歴 EconomyStep.cs#217〕
    };

    /// <summary>(2445) 層の教育の必要の量（月）＝学齢の子×1 人あたり。月の買い物の <see cref="HouseholdNeed"/> と同じ 2 つの掛け算（月の作業の表が無い月初と AI の先の読みが呼ぶ）。</summary>
    internal static double SchoolNeed(Pop p, Coefficients coef) => coef.EduPerChild * NeedHeads(p, HeadKind(Catalog.EducationId, coef));

    /// <summary>食でない財の欲しい量＝必要×値段の因子（贅沢と家事奉仕は λ も〔履歴 EconomyStep.cs#222〕）。買う所と取り置きが同じこの 1 本を読む。</summary>
    private static double HouseholdWant(double need, int ip, Good g, bool isService, double[] luxLam, Scratch sc)
    {
        double want = need * sc.BuyPf[g.Id];
        return LuxuryResidual.IsResidualGood(g, isService) ? want * luxLam[ip] : want;
    }

    /// <summary>食でない日用の財の組を月の頭に組む：割高な順の並びと、全部の財が満ちるとした時の層ごとの代金の和（1 人あたりの代金を、要る人の区分ごとに 1 回だけ足す）。</summary>
    private static void DailyBoard(Region region, Good[] consumeOrder, int ngoods, int ng, Scratch sc, Coefficients coef)
    {
        int npop = region.Pops.Count, m = 0;
        if (sc.DayGood.Length < ngoods) sc.DayGood = new Good[ngoods];
        if (sc.DayIdx.Length < ng) sc.DayIdx = new int[ng];
        if (sc.DayB.Length < npop) { sc.DayB = new int[npop]; sc.DayCf = new double[npop]; sc.DayWu = new double[npop]; }
        Span<double> perHead = stackalloc double[4]; perHead.Clear();
        for (int i = 0; i < ngoods; i++)
        {
            var g = consumeOrder[i];
            if (!IsDailyShare(g) || !sc.BuyOn[g.Id]) continue;
            sc.DayIdx[g.Id] = m; sc.DayGood[m++] = g;
            perHead[HeadKind(g.Id, coef)] += sc.NeedUnit[g.Id] * sc.BuyPf[g.Id] * sc.BuyBp[g.Id];
        }
        sc.DayN = m;
        for (int ip = 0; ip < npop; ip++)
        {
            double c = 0; for (int kind = 0; kind < 4; kind++) if (perHead[kind] > 0) c += NeedHeads(region.Pops[ip], kind) * perHead[kind];
            sc.DayB[ip] = 0; sc.DayCf[ip] = c; sc.DayWu[ip] = 0;
        }
    }

    /// <summary>食でない日用の財 <paramref name="good"/> の注文。<paramref name="left"/>＝日用に使えるお金（残りの予算−食の取り置き−翌月の食の代金）。まだ清算していない日用の財の組で、
    /// 財 i に払う額＝min(欲しい額, s×必要×参照の値段)・和＝left となる s を解く。割高さ＝欲しい額÷(必要×参照の値段) は州で 1 つなので、割安な財から満ちる＝並びのある境から後ろが満ちる。
    /// 境を今のお金に合わせて動かし（減れば割高な財を外し・増えれば戻す）、満ちる財は欲しい量そのまま、満ちない財は s×必要×参照の値段÷買い値。届かなかった財のお金は残りの予算に残る＝次の財を買う時に同じ比で回る。</summary>
    private static double DailyDemand(Pop p, int ip, Good good, double desired, double left, Scratch sc, Coefficients coef, ref long moves)
    {
        int b = sc.DayB[ip], n = sc.DayN, k = sc.DayIdx[good.Id];
        double cf = sc.DayCf[ip], wu = sc.DayWu[ip];
        double Need(int j) => HouseholdNeed(p, sc.DayGood[j].Id, sc, coef);
        double Cost(int j) { int g = sc.DayGood[j].Id; return Need(j) * sc.BuyPf[g] * sc.BuyBp[g]; }
        double Weight(int j) => Need(j) * sc.DayGood[j].RefPrice;
        double Share() => wu > 0 ? (left - cf) / wu : left >= cf ? double.PositiveInfinity : -1.0;   // s（満ちない財が無い時は、足りれば ∞）
        double s = Share();
        for (; b < n && sc.BuyKey[sc.DayGood[b].Id] > s; moves++, s = Share())
        {   // お金が足りない＝割高な財から満ちる側を外す
            if (!sc.Cleared[sc.DayGood[b].Id]) { cf -= Cost(b); wu += Weight(b); }
            if (++b == n) cf = 0;
        }
        for (; b > 0 && sc.BuyKey[sc.DayGood[b - 1].Id] <= s; moves++, s = Share())
        {   // お金が余る（前の財が届かなかった）＝割安な財から満ちる側へ戻す
            b--;
            if (!sc.Cleared[sc.DayGood[b].Id]) { cf += Cost(b); wu -= Weight(b); }
            if (b == 0) wu = 0;
        }
        double want = k >= b ? desired : Math.Min(desired, s * Weight(k) / sc.BuyBp[good.Id]);
        if (k >= b) cf -= Cost(k); else wu -= Weight(k);   // 今から清算する財は組から抜ける
        sc.DayB[ip] = b; sc.DayCf[ip] = cf; sc.DayWu[ip] = wu;
        return want;
    }

    /// <summary>食でない財の欲しい量の、値段の因子＝(参照÷買い値)^弾力。買う所と取り置きが同じこの 1 本を読む。
    /// 高い財は下の留め無しで下がる（(1939) 旧 0.4 は係数ごと消した）。安い側の留めは、値段→0 で欲しい量が発散する錠（11-11 問い 2）。
    /// 教育は 1 まで：必要の量は学齢の子が全員通う授業の量＝安くてもそれを超えて買う授業は無い。因子は〈通わせる子の割合〉＝0〜1 の値域で、選んだ天井ではない＝値域の守り〔例外 ⑧ A133〕（一掃の名簿 311〔値段の帯〕の線が 2.5 と 1.4 を消す時も、この 1 は残す）。
    /// 贅沢と家事奉仕（<paramref name="residual"/>）は留めを読まない＝払いの和が割り当て X で決まる（(2242)）。</summary>
    private static double NonFoodPriceFactor(Good g, double buyerPrice, bool residual, Coefficients coef)
    {
        double f = DetMath.Pow(g.RefPrice / buyerPrice, g.Elasticity);
        return residual ? f : Math.Min(f, g.Id == Catalog.EducationId ? 1.0 : g.Tier == GoodTier.Daily ? coef.DemandElasticityMaxDaily : coef.PriceFactorMax);
    }

    /// <summary>メッツラー在庫循環の産出目標への乗数＝望ましい在庫との不足/過剰を自己有界な正規化ギャップで測り、不足で1より上・過剰で下。
    /// InventoryAdjustGain が0以下なら1（項が消える）。①供給の産出目標と生産の診断（ProductionDiag.ExplainUtilization）が同じ1本を読む。</summary>
    internal static double InventoryAdjust(Region region, int goodId, Coefficients coef)
    {
        if (!(coef.InventoryAdjustGain > 0)) return 1.0;
        var im = region.Markets[goodId];
        double desiredInv = coef.DesiredInventoryCover * im.LastDemand * (1.0 - RegionWearRate(region, goodId, coef));   // (1510) 床を外した・(2061) c303lb 値段の目標（MarketFlow＝TargetStockBuffer×需要）から傷みの分を引いた値＝傷みで持てない在庫は望まない（傷みの率 1.0 の労働力・電力は 0＝在庫の調整 1.0 倍）（州の傷み＝冷蔵の効きを含む・値段の目標 MarketFlow は変えない）
        double invGap = (desiredInv - im.Stock) / (desiredInv + im.Stock + Eps);   // 不足で+・過剰で−・有界
        return System.Math.Max(0.0, 1.0 + coef.InventoryAdjustGain * invGap);
    }

    /// <summary>
    /// 生産者の**自己費用**（1単位の付加価値費用＝Producer.MarginalCost）を**価格と同じ単位**で返す＝ RGO・工場・役務・労働の**全ての生産者**の唯一の入口。〔履歴 EconomyStep.cs#376〕
    /// </summary>
    internal static double MineralSelfCost(Producer s, Region region, Coefficients coef, World? world)
    {
        double own = s.MarginalCost * (world?.CostPriceLevel ?? 1.0);   // ①参照価格の単位→名目（自己費用の物価水準・(1668) 州の乗数を消した）
        if (!(coef.MineralCostFollowsGrade > 0) || !s.IsRgo || !Catalog.IsMineral(s.GoodId)) return own;
        double gm = region.MineralGrade(s, coef);
        if (!(gm > Eps)) return own;   // 否定形＝NaN/非正の倍率は割らない側へ倒す（Clamp は NaN を消さない）
        return own / gm;
    }

    /// <summary>(1758) c225pw 担い手の POP <paramref name="lp"/> の労働力の生産者（人力と並存レシピの畜力・蒸気機関・電動・水車）の頭数の配り＝1÷max(1, Σ 採算の乗数×投入の充足)。
    /// 並存レシピの自己費用は播種で頭数あたりに直してある（Simulation.ApplyRecipeCostFollowsProductivity＝★(331)）ので、ここでは頭数の二重計上だけを閉じる。Σ は眠り（1）・倒産・発見の門 0 を除く労働力の生産者の
    /// ProfitFactor（値段と mc＝MineralSelfCost＋InputCostPerUnit の純関数）×前の月の投入の充足 LastInputFill（SupplyTargetAt の目標と同じ形＝投入が足りないレシピの分は頭数を取らない）の和。
    /// 使う頭数＝Σ Size×これ×pf×fill ≦ Size（頭数は湧かない）・Σ＞1 なら＝Size（頭数は消えない）。Σ≦1 なら 1.0（旧のまま）。
    /// (1789) c235el 水車の項は州の水の効き <paramref name="hydroEta"/>（Region.HydroEta）を掛けて数える＝能力に η を掛けた分だけ頭数を取る（H＝0 の州の水車は頭数を取らない・使う頭数の和の不変は保つ）。</summary>
    internal static double LaborHeadsShare(Region region, Coefficients coef, World? world, int lp, double[] gateOf, byte[] dormant, double hydroEta)
    {
        double sum = 0.0;
        double price = region.Markets[Catalog.LaborId].Price;
        for (int j = 0; j < region.Producers.Count; j++)
        {
            var p = region.Producers[j];
            if (!IsHeadsShareLabor(p) || p.LaborPopIndex != lp) continue;
            if (j < dormant.Length && dormant[j] == 1) continue;
            if (j < gateOf.Length && !(gateOf[j] > 0)) continue;
            double pf = ProfitFactor(p, price, MineralSelfCost(p, region, coef, world) + InputCostPerUnit(p, region, region, coef), coef);
            if (pf > 0) sum += Region.IsHydroRecipe(p) ? pf * p.LastInputFill * hydroEta : pf * p.LastInputFill;   // 追記 2（腕の前の反証役の中 1）：投入の充足で数える・(1789) 水車は η も
        }
        return sum > 1.0 ? 1.0 / sum : 1.0;
    }

    /// <summary>
    /// 階級の番号でなく売る財で切る （FullChain の簡易世界は ClassId が PopClass と食い違う・同じ POP に 1 つの基準）。〔履歴 EconomyStep.cs#377〕
    /// </summary>
    internal static void LaborRoles(Region region, byte[] role)
    {
        System.Array.Clear(role, 0, region.Pops.Count);
        foreach (var s in region.Producers)
        {
            int lp = s.LaborPopIndex;
            if ((uint)lp >= (uint)region.Pops.Count) continue;
            if (s.GoodId == Catalog.LaborId) role[lp] |= 1;
            else if (s.GoodId == Catalog.FarmLaborId) role[lp] |= 2;
            else if (s.GoodId == Catalog.AdvLaborId) role[lp] |= 4;
        }
    }

    /// <summary>
    /// 動力の割合 m〔履歴 EconomyStep.cs#378〕。(1750) c223se 州の労働力（LaborId）の産出のうち、並存レシピの蒸気機関と電動（Simulation.AddServiceProducers）の産出の割合。
    /// 産出は前の月の供給の値（供給の段の前に読む）。分母が 0・NaN、または労働力の市場が無い世界は 0。産出が正でない生産者は数えない。
    /// </summary>
    internal static double PowerShare(Region region)
    {
        if (Catalog.LaborId >= region.Markets.Length) return 0.0;   // 財の少ない世界（労働力の市場が無い）
        double all = 0.0, powered = 0.0;
        foreach (var s in region.Producers)
        {
            if (s.GoodId != Catalog.LaborId || !(s.MadeOutput > 0)) continue;   // (b1219 board2 L1) 前の月に作った量
            all += s.MadeOutput;
            if (s.RecipeName is "蒸気機関" or "電動") powered += s.MadeOutput;
        }
        if (!(all > 0)) return 0.0;
        double m = powered / all;
        return m >= 0 ? m : 0.0;
    }

    /// <summary>
    /// w_女＝手＋(1−手)×m・w_子＝手＋(1−手)×m（機械の端は 1.0）。〔履歴 EconomyStep.cs#379〕
    /// </summary>
    internal static double WeightedWork(Pop lpop, Region region, Coefficients coef, double part, double m)
    {
        double wF = coef.FemaleHandLaborWeight + (1.0 - coef.FemaleHandLaborWeight) * m;
        double wC = coef.ChildHandLaborWeight + (1.0 - coef.ChildHandLaborWeight) * m;
        return LaborSupply.AdultWork(lpop.Ages, coef, part, wF) + lpop.AgeShareSpan(AgeSpan.Child10To15) * wC * lpop.ChildLaborRate.Value;
    }

    // (1750) c223se 投入の有効係数（電化の省人）は関数ごと消した＝呼び手は名前どおりの量 QtyPerOutput を読む。〔履歴 EconomyStep.cs#380〕

    /// <summary>役務（教育・医療）の購入優先順位：0=下層（農民・労働者）→ 1=中流（近代エリート）→ 2=上流・閉鎖階級・兵士。
    /// 下層が基礎教育を先に買い、余剰が中流へ届く。</summary>
    internal static int ServiceRank(Pop p) => Politics.IsMassPop(p) ? 0 : p.IsModernElite ? 1 : 2;

    /// <summary>(2313) 食の籠の頭＝籠（栄養が正の財で必要の重み e＝BaseNeed×門 が 0 でない財）の重み e・買い値 bp（財の番号で引く）と、買い値の安い順（同じ値は Id 順）の並び order を書く。返り値＝籠の財の数。
    /// 呼び手は 2 つ：月の中の食の代金（StapleBill・食の混ざりの頭 StapleTwoTierHead はその結果を読む）と、月の経済の外の見積り（Shelf・翌月の食の代金と兵の給与の食の分と月初の給付の食の代金）。</summary>
    internal static int StapleBasket(Region region, Coefficients coef, double[] gate, int ng, double[] eArr, double[] bpArr, Good[] order, out double pMin, out double holdSt, out double holdAll)
    {
        int n = 0;
        pMin = double.PositiveInfinity; holdSt = 0; holdAll = 0;
        foreach (var g in region.Goods)
        {
            if (!(g.Nutrition > 0) || g.Id >= ng) continue;
            int id = g.Id;
            double e = g.BaseNeed * gate[id];   // 消費のループの effBaseNeed と同じ式
            if (e == 0.0) continue;   // 必要の無い食の財は籠に入れない（消費のループも回さない）
            eArr[id] = e;
            double bp = FoodBuyerPrice(region, coef, id);   // 消費のループの buyerPrice と同じ式
            bpArr[id] = bp;
            if (bp > holdAll) holdAll = bp;
            if (g.Tier == GoodTier.Staple && bp > holdSt) holdSt = bp;   // 飢饉の守りの留めの単価＝籠の主食の格の財の最も高い買い値（籠が 8 財になっても肉の値で留めない＝(1714) の〈主食の籠の最も高い財〉のまま）
            if (bp < pMin) pMin = bp;   // 割合は p_min の選び方に依らない（全ての w に同じ因子）・最も安い財の重みが e×1＞0＝Σw は 0 にならない
            int k = n++;
            while (k > 0 && (bpArr[order[k - 1].Id] > bp || (bpArr[order[k - 1].Id] == bp && order[k - 1].Id > id))) { order[k] = order[k - 1]; k--; }
            order[k] = g;
        }
        return n;
    }

    [ThreadStatic] private static NextFoodScratch? _nextFood;   // 国ごとに並べて走る清算の頭が読む＝糸ごとの作業欄（毎回、読む所を全部書いてから読む）
    private sealed class NextFoodScratch
    {
        public readonly double[] Gate = new double[Catalog.Goods.Length], E = new double[Catalog.Goods.Length], Bp = new double[Catalog.Goods.Length], Avail = new double[Catalog.Goods.Length];
        public readonly Good[] Order = new Good[Catalog.Goods.Length];
        public double[] Held = [], Ratio = []; public int[] Rank = [];   // 層ごと：手持ちの写しと SplitFoodCost の並べ（月初の給付だけ・毎回全部書いてから読む）
    }

    /// <summary>州の人が翌月の頭に買う主食の代金の見積り。PerHead＝1 人の代金（主食の必要×安い食の単価）・農家の層 FarmPop だけ先月の自給の率 SelfShare の分を引く。Known＝求めた印（借りの在る州だけで求める）。</summary>
    internal readonly record struct NextFood(bool Known, double PerHead, int FarmPop, double SelfShare)
    {
        internal double Of(Region r, int pop) => PerHead * r.Pops[pop].Size * (pop == FarmPop ? 1.0 - SelfShare : 1.0);
    }

    /// <summary>州の投資家が建設へ投資する州か（資本が在り、機械とセメントの市場が在る）。真なら月の頭に投資の枠が食の予算より先に引かれる。</summary>
    internal static bool CapitalRuns(Region r, Coefficients c) => r.CapitalEnabled && c.MachineGoodId < r.Markets.Length && c.CementGoodId < r.Markets.Length;

    /// <summary>翌月の食の代金の見積り（州に 1 回）＝主食の必要×単価（<see cref="ShelfFoodUnit"/>）。棚が空なら単価 0＝代金 0。盤を書かない。</summary>
    internal static NextFood NextFoodOf(Region region, World world)
    {
        var s = _nextFood ??= new NextFoodScratch();
        double unit = ShelfFoodUnit(region, world.Coef, world, s, out double u, out int farm, out double self, out _);
        return new NextFood(true, u * unit, farm, self);
    }

    /// <summary>州の安い食の単価を、月の経済の外から今の値段で（翌月の食の代金と、兵の給与の食の分が読む 1 本）：州の全ての層の主食の必要（1 人 <paramref name="u"/>＝主食の財の BaseNeed×門の和・農家の層 <paramref name="farm"/> だけ先月の自給の率 <paramref name="self"/> の分を引く）を、
    /// 買い値の安い順に詰めた平均の買い値＝月の中の食の代金（StapleBill）と同じ StapleBasket と StapleCheapFill。在る量＝今の在庫×(1−傷む率)＋先月の産出（今月の産出はまだ決まっていない）。
    /// 詰めた量が 0 なら 0。発見の門も食の頭と同じ＝世界の解禁の和で読む（世界のどこかが作れる食は買える・誰も知らない食＝開幕の棚に在る缶詰は数えない）。<paramref name="pMin"/>＝籠の最も安い買い値（籠が空なら 0）。</summary>
    private static double ShelfFoodUnit(Region region, Coefficients coef, World world, NextFoodScratch s, out double u, out int farm, out double self, out double pMin)
    {
        int n = Shelf(region, coef, world, s, out u, out farm, out self, out pMin);
        double need = 0;
        for (int i = 0; i < region.Pops.Count; i++) need += ShelfNeed(region, i, u, farm, self);
        double cost = StapleCheapFill(s.Order, s.Bp, s.Avail, n, need, out double filled);
        return filled > 0 ? cost / filled : 0.0;
    }

    /// <summary>月の経済の外から見る州の食の棚：籠と買い値の安い順（作業欄 E・Bp・Order）と在る量 Avail＝今の在庫×(1−傷む率)＋先月の産出。<paramref name="u"/>＝1 人の主食の必要・<paramref name="farm"/>＝農家の層・<paramref name="self"/>＝その層の先月の自給の率・<paramref name="pMin"/>＝籠の最も安い買い値（籠が空なら 0）。返り値＝籠の財の数。
    /// 翌月の食の代金・兵の給与の食の分（単価＝ShelfFoodUnit）と、月初の給付の食の代金（層ごと＝FoodBills）が同じ 1 本を読む。盤を書かない。</summary>
    private static int Shelf(Region region, Coefficients coef, World world, NextFoodScratch s, out double u, out int farm, out double self, out double pMin)
    {
        Discovery.GoodGates(region, s.Gate, Catalog.Goods.Length, world.WorldDiscovered ?? region.Discovered);
        int n = StapleBasket(region, coef, s.Gate, Math.Min(Catalog.Goods.Length, region.Markets.Length), s.E, s.Bp, s.Order, out pMin, out _, out _);
        if (n == 0) pMin = 0;
        u = 0;
        for (int j = 0; j < n; j++)
        {
            int id = s.Order[j].Id; var m = region.Markets[id];
            if (s.Order[j].Tier == GoodTier.Staple) u += s.E[id];
            s.Avail[id] = m.Stock * (1.0 - RegionWearRate(region, id, coef)) + m.LastProduced;
        }
        farm = SubsistencePop(region);
        self = farm >= 0 && farm < region.Pops.Count && region.Pops[farm].FoodNeed > Eps ? PoliticalQuantities.Clamp01(region.LastSubsistenceOutput / region.Pops[farm].FoodNeed) : 0.0;
        return n;
    }

    /// <summary>棚から見た層の市場の必要 M＝1 人の主食の必要×今の人数×（農家の層だけ 1−先月の自給の率）。</summary>
    private static double ShelfNeed(Region region, int i, double u, int farm, double self) => u * region.Pops[i].Size * (i == farm ? 1.0 - self : 1.0);

    /// <summary>(2277) 月初の給付の食の代金 C（層ごと・bill[i]）。M＝<see cref="ShelfNeed"/>・
    /// 代金＝手持ち÷必要の小さい層から順に安い在庫を当てた時の、その層の分の費用（SplitFoodCost）。州の和＝全ての層の M の和を安い順に詰めた代金＝物が足りなければ在る分の代金だけ。
    /// 兵は受け手でないが、在庫を分け合う相手として入る。兵の手持ちには今月の給与の請求を足す＝給与は食を買う前に渡る（入れないと、兵が一番貧しい層と読まれて安い食を先に取り、ほかの層の代金が上がる）。
    /// <paramref name="taxClaims"/>＝これから取る税の請求（POP の並び）＝手持ちから先に引く（徴収の前に代金を割り振るから）。null は 0。
    /// 盤を書かない。u は n0（先月の人数）の割り算に使うので返す。</summary>
    internal static void FoodBills(Region region, World world, Coefficients coef, double[] bill, out double u, double[]? taxClaims = null)
    {
        var s = _nextFood ??= new NextFoodScratch();
        int np = region.Pops.Count;
        for (int i = 0; i < np; i++) bill[i] = 0;
        int n = Shelf(region, coef, world, s, out u, out int farm, out double self, out _);
        if (!(u > 0)) return;
        if (s.Held.Length < np) s.Held = new double[np];
        for (int i = 0; i < np; i++)
        {
            bill[i] = ShelfNeed(region, i, u, farm, self);
            s.Held[i] = Fiscal.HeldAfterTax(region.Pops[i], taxClaims is null ? 0 : taxClaims[i]) + (i == region.SoldierPopIndex ? region.SoldierPayBudget : 0);
        }
        SplitFoodCost(bill, s.Held, np, s.Order, s.Bp, s.Avail, n);
    }

    /// <summary>食の代金を層へ割り振る（設計 root1225_whyhungry.md §2-2 線 2・〈AI の推奨・確認待ち〉）。市場では手持ちの足りない層が最も安い食だけを買う＝数える側もそれに合わせる。
    /// bill＝入る時は層の必要 M（0 以上）・出る時は層の代金 C。held＝層の手持ち S（0 以上・M と同じ並び）。手持ち÷必要の小さい層から順に安い在庫を当て、自分までの代金−自分の前までの代金をその層の代金にする。
    /// 物が足りない時は、先に全ての層の必要を同じ割合（詰めた量÷ΣM）で縮める。比が同じ層は 1 つにまとめ、中は必要の比で分ける＝同点に順は要らない。代金の和＝ΣM を安い順に詰めた代金（丸めを除く）＝割り振りは和を動かさない。盤を書かない。</summary>
    internal static void SplitFoodCost(double[] bill, ReadOnlySpan<double> held, int np, Good[] order, double[] bp, ReadOnlySpan<double> avail, int n)
    {
        var fb = _nextFood ??= new NextFoodScratch();
        if (fb.Rank.Length < np) { fb.Rank = new int[np]; fb.Ratio = new double[np]; }
        double[] ratio = fb.Ratio; int[] rank = fb.Rank;
        double mSum = 0; int cnt = 0;
        for (int i = 0; i < np; i++)
        {
            double m = bill[i];
            if (!(m > 0)) { bill[i] = 0; continue; }   // 必要の無い層は代金 0＝並べに入れない
            mSum += m; ratio[i] = held[i] / m;
            int k = cnt++;
            while (k > 0 && ratio[rank[k - 1]] > ratio[i]) { rank[k] = rank[k - 1]; k--; }
            rank[k] = i;
        }
        if (cnt == 0) return;
        StapleCheapFill(order, bp, avail, n, mSum, out double filled);
        double fit = filled / mSum;   // 物が足りていれば 1
        double upTo = 0, before = 0;
        for (int a = 0; a < cnt;)
        {
            int z = a + 1; double r = ratio[rank[a]], mg = bill[rank[a]];   // 先頭の層は必ず取る＝手持ちが数でない値でも環が進む（比べるのは続く層だけ）
            for (; z < cnt && ratio[rank[z]] == r; z++) mg += bill[rank[z]];
            upTo += mg;
            double c = StapleCheapFill(order, bp, avail, n, upTo * fit, out _), own = c - before;
            for (; a < z; a++) bill[rank[a]] = own * (bill[rank[a]] / mg);
            before = c;
        }
    }

    /// <summary>(1935) c273ff 食の混ざりの頭（主食の塊の前・月ごとに作業欄を書き直す＝セーブに載らない・事前登録 measurements/m1935_20261216_prereg_ff.txt）。
    /// 籠・買い値の安い順 F2Order・主食の必要 N・市場の必要 M・安い食の単価 c_r は、先に回した StapleBill の結果を読む（(2313)）。
    /// POP ごとに 1 単位あたりの予算 P＝(月の流れ L＋自給 (N−M)×c_r)÷N を出し、
    /// 籠の財 j の割合 s_j＝w_j÷Σw・w_j＝e_j×exp(−(p_j−p_min)÷P)（台帳 A095 ③）で 1 回目の欲しい量 M×s_j を作業欄 F2Q1 に置く。
    /// 〔線 fx/nextfood〕手元の額 b は、翌月の食の代金 FoodKeep を残した残り（安い食の代金 M×F2CheapUnit までは必ず使える）。
    /// 籠の費用 M×Σs_j p_j が手元の額 b を超える POP は c(P′)＝b÷M をニュートン法 4 回で解き、残りは κ＝min(1, b÷籠の費用) で縮める・
    /// 最も安い籠にも届かない POP（b＜M×p_min）は最も安い財（同じ値は e の比）を b÷p_min だけ。
    /// 借りの不足 C_min−B（B のまま）を書く。返り値＝2 回目に訪れる籠の財の数。stapleCount＝消費の並びの先頭の食の財の数。</summary>
    private static int StapleTwoTierHead(Region region, Scratch sc, int n, double pMin, double cUnit,
        Good[] consumeOrder, int ngoods, long[]? costL, out int stapleCount)
    {
        int np = region.Pops.Count;
        stapleCount = 0;
        while (stapleCount < ngoods && consumeOrder[stapleCount].Nutrition > 0) stapleCount++;
        if (sc.F2Q1.Length < np * n) sc.F2Q1 = new double[np * n];
        for (int j = 0; j < n; j++)
        {
            int id = sc.F2Order[j].Id;
            sc.F2Pos[id] = j + 1; sc.F2Rj[id] = 0;
        }
        double mTot = 0; long mixPops = 0; bool insP = Instruments.On;   // (2254) 計器の読みを 1 回にまとめる（artfam_s・priceelas_s の呼び口が共有・OnDoubleReadScanTests）
        for (int i = 0; i < np; i++)
        {
            var p = region.Pops[i];
            double mNeed = sc.F2M[i], nNeed = sc.F2N[i];
            double b = p.RemainingBudget, cMin = mNeed * cUnit;   // b は月初の床で 0 以上
            if (insP && i == region.MerchantPopIndex) Instruments.MbillFood(region, b, cMin);
            if (insP && i == region.ArtisanPopIndex) Instruments.ArtfamHead(region, p, mNeed, b, cMin, cUnit);
            if (insP && Tg.Pe) Instruments.PeHead(region, i, b);   // (2254) priceelas_s・pebudget_s：月初の予算を控える（読むだけ）   // (2250) artfam_s：エンジンの b と cMin を受け取るだけ
            double bf = Math.Max(Math.Min(b, mNeed * sc.F2CheapUnit), b - sc.FoodKeep[i]);   // 〔線 fx/nextfood〕籠を選ぶ手元：安い食は必ず買え、高い食は翌月の食の代金を残した残りで買う
            bool open = mNeed > 0 && n > 0;
            sc.F2R[i] = mNeed; sc.F2Raw[i] = 0;
            sc.F2Short[i] = open && cMin > b ? cMin - b : 0;
            int off = i * n;
            if (!open) { for (int j = 0; j < n; j++) sc.F2Q1[off + j] = 0; continue; }
            mixPops++;
            double pUnit = (StapleLamBudget(p, bf) + (nNeed - mNeed) * cUnit) / nNeed;   // P＝(流れ L＋自給×安い食の単価)÷主食の必要（自給 0 なら L÷M）
            double t = pUnit > 0 ? 1.0 / pUnit : double.PositiveInfinity;   // t＝1÷P（P≦0 は極限＝最も安い財）
            double qty = mNeed; bool solved = false, below = false;   // (2439) 食の弾力の計器へ渡すだけの印（予算で割合を解いた層・最も安い籠にも届かない層）＝分岐と値に使わない
            if (bf < mNeed * pMin) { t = double.PositiveInfinity; qty = bf / pMin; below = true; }   // 最も安い籠にも届かない層＝最も安い財を b÷p_min だけ
            double c = FoodMixAt(sc, n, pMin, t, off);
            if (qty == mNeed && mNeed * c > bf)   // 籠の費用が手元の額 b（〔線 fx/nextfood〕bf）を超える＝c(P′)＝b÷M を t についてニュートン法 4 回（c は t に減る・dc/dt＝−分散）
            {
                double target = bf / mNeed, tLo = t; solved = true;
                for (int it = 0; it < 4; it++)
                {
                    double v = 0;
                    for (int j = 0; j < n; j++) { double d = sc.F2Bp[sc.F2Order[j].Id] - c; v += sc.F2Q1[off + j] * d * d; }
                    if (!(v > 0)) break;
                    if (c > target) tLo = t;
                    double tn = t + (c - target) / v;
                    t = tn > tLo ? tn : tLo;   // 根は c＞b÷M の側の t より右
                    c = FoodMixAt(sc, n, pMin, t, off);
                }
                if (mNeed * c > bf) qty = bf / c;   // 残りの浮動小数の差＝κ＝b÷籠の費用で縮める（予算の恒等式）
            }
            if (insP && Tg.Pe) Instruments.PeFood(region, i, n, sc.F2Q1, off, sc.F2E, sc.F2Bp, sc.F2Order, mNeed, bf, solved, below);   // (2254) priceelas_s：食の混ざりの微分（人数の必要を掛ける前の割合から・読むだけ）
            for (int j = 0; j < n; j++) sc.F2Q1[off + j] = qty * sc.F2Q1[off + j];
            mTot += mNeed;
        }
        sc.F2MTot = mTot; sc.F2HhRec = 0;
        if (costL is not null) costL[CostLedger.StapleLedgerPops] += (long)np;   // 計算量の台帳：頭の 1 段
        if (costL is not null) costL[CostLedger.FoodMixPopGoods] += mixPops * n;   // (1935) 計算量の台帳：食の混ざり＝POP×籠の財（月）
        return n;
    }

    /// <summary>(1935) c273ff 食の混ざりの割合 s_j（POP の作業欄 F2Q1[off..off+n) に書く）と籠の 1 単位の値段 Σ s_j p_j を返す。t＝1÷P。
    /// t が +∞（P≦0・最も安い籠にも届かない層）は極限の形＝買い値が p_min の財だけを e の比で（同じ値段の財は e の比）。足す順は F2Order の順。</summary>
    private static double FoodMixAt(Scratch sc, int n, double pMin, double t, int off)
    {
        double sw = 0;
        for (int j = 0; j < n; j++)
        {
            int id = sc.F2Order[j].Id; double bp = sc.F2Bp[id];
            double w = double.IsPositiveInfinity(t) ? (bp == pMin ? sc.F2E[id] : 0) : sc.F2E[id] * DetMath.Exp(-(bp - pMin) * t);
            sc.F2Q1[off + j] = w; sw += w;
        }
        double c = 0;
        for (int j = 0; j < n; j++) { double s = sc.F2Q1[off + j] / sw; sc.F2Q1[off + j] = s; c += s * sc.F2Bp[sc.F2Order[j].Id]; }
        return c;
    }

    /// <summary>(1718) 安い食の費用の単価：籠の財を買い値の安い順（F2Order）に、在庫＋産出（1 回目に買える量）まで詰めて need を満たす費用 Σ q×買い値÷詰めた量 Σ q。
    /// 籠の全ての在庫＋産出が need に届かなければ、単価は届いた量の平均の買い値（在庫の量の倍率では動かない＝λ が在庫の細りで上がらない）。詰めた量 0 なら 0（p_min が無い＝λ＝1 の道で読まれない）。</summary>
    private static double StapleCheapFill(Region region, Scratch sc, double[] produced, int n, double need)
    {
        Span<double> av = stackalloc double[Math.Max(1, produced.Length)];
        for (int j = 0; j < n; j++) { int id = sc.F2Order[j].Id; av[id] = region.Markets[id].Stock + produced[id]; }
        double cost = StapleCheapFill(sc.F2Order, sc.F2Bp, av, n, need, out double filled);
        return filled > 0 ? cost / filled : 0;
    }

    /// <summary>(2313) 在る量 avail（財の番号で引く）を買い値の安い順に need まで詰めた**代金の合計**（Σ q×買い値）。filled＝詰めた量。呼び手が割り算する（頭は 合計÷詰めた量＝単価）。</summary>
    internal static double StapleCheapFill(Good[] order, double[] bp, ReadOnlySpan<double> avail, int n, double need, out double filled)
    {
        double rest = need, cost = 0;
        for (int j = 0; j < n && rest > 0; j++)
        {
            int id = order[j].Id;
            double a = avail[id];
            if (!(a > 0)) continue;
            double q = Math.Min(a, rest);
            cost += q * bp[id]; rest -= q;
        }
        filled = need - rest;
        return cost;
    }

    /// <summary>(2313) 食の頭の前半（家計の予算を読まない）：籠・買い値の安い順・層ごとの必要 N と市場の必要 M・安い食の単価 cUnit。層 i の食の代金＝F2M[i]×cUnit。
    /// 再開の注文（食の代金を残した後の予算から取る）と、食の混ざりの頭（StapleTwoTierHead）が同じ 1 回の結果を読む。返り値＝籠の財の数。</summary>
    private static int StapleBill(Region region, Coefficients coef, Scratch sc, double[] demandGate, double[] produced, int ngoods, int ng, out double pMin, out double cUnit)
    {
        int np = region.Pops.Count;
        if (sc.F2N.Length < np) { sc.F2N = new double[np]; sc.F2M = new double[np]; sc.F2Short = new double[np]; sc.F2Raw = new double[np]; sc.F2R = new double[np]; sc.F2Q = new double[np]; sc.FoodKeep = new double[np]; }
        if (sc.F2Bp.Length < ng) { sc.F2Bp = new double[ng]; sc.F2Avail1 = new double[ng]; sc.F2CoreSold1 = new double[ng]; sc.F2CoreDem1 = new double[ng]; sc.F2Sold2 = new double[ng]; sc.F2E = new double[ng]; sc.F2Rj = new double[ng]; sc.F2Pos = new int[ng]; }
        else { System.Array.Clear(sc.F2Sold2, 0, ng); System.Array.Clear(sc.F2Pos, 0, ng); }
        if (sc.F2W.Length < ngoods) sc.F2W = new double[ngoods];
        if (sc.F2Order.Length < ngoods) sc.F2Order = new Good[ngoods];
        int n = StapleBasket(region, coef, demandGate, ng, sc.F2E, sc.F2Bp, sc.F2Order, out pMin, out double holdSt, out double holdAll);
        sc.F2HoldBp = holdSt > 0 ? holdSt : holdAll;
        double mSum = 0;
        for (int i = 0; i < np; i++)
        {
            var p = region.Pops[i];
            double nNeed = 0, mNeed = 0;
            for (int j = 0; j < n; j++)
            {
                var g = sc.F2Order[j];
                if (g.Tier != GoodTier.Staple) continue;   // 肉は必要を増やさない（主食の必要 N と市場の必要 M は主食の財だけ）
                int id = g.Id;
                double gn = sc.F2E[id] * p.Size;   // 消費のループの GoodNeed と同じ式
                nNeed += gn;
            }
            mNeed = nNeed * (1.0 - p.SubsistenceShare * sc.SsHh);   // (2104) c315ss 層の和の 1 行 M＝N×(1−α×ĥ)（消費のループの marketNeed の和と同じ量）
            sc.F2N[i] = nNeed; sc.F2M[i] = mNeed;
            mSum += mNeed;
        }
        cUnit = mSum > 0 ? StapleCheapFill(region, sc, produced, n, mSum) : 0; sc.F2CheapUnit = cUnit > 0 ? cUnit : n > 0 ? pMin : 0;   // 詰める必要か在庫と産出が 0 の月の自給の値は籠の最も安い買い値・(1718) 州の市場の必要の和を安い順に詰めた費用÷詰めた量（籠の 8 財）
        return n;
    }

    /// <summary>(2430) 清算の足りない量＝注文−在る量の正の部分。食の 2 回目は 1 回目に書いた量 before と比べて大きい方を取る＝同じ人の 2 度の注文を足さない。NaN はそのまま通す。</summary>
    internal static double ShortOf(double before, double ordered, double available) => Math.Max(before, ordered - available);

    /// <summary>食の財の買い値＝市場の値段×買い手の楔。</summary>
    private static double FoodBuyerPrice(Region region, Coefficients coef, int id)
    {
        var (sm, dm, mr, ins) = BuyerWedge(region, coef, id, false);
        return Math.Max(region.Markets[id].Price, Eps) * (1 + sm + dm + mr) * (1 - ins);
    }

    /// <summary>この州で月の経済が 1 度でも回ったか＝先月の食の必要（<see cref="Pop.FoodNeed"/>）が数えられた層が在る。産出や売れた量では見ない＝作り手の居ない植民地の州も、先月は在る。</summary>
    internal static bool HasLastMonth(Region region)
    {
        foreach (var p in region.Pops) if (p.FoodNeed > 0) return true;
        return false;
    }

    /// <summary>兵の給与の食の分が読む州の安い食の単価＝<see cref="ShelfFoodUnit"/>（翌月の食の代金の見積りと同じ 1 本）。<paramref name="need"/>＝1 人の主食の必要。
    /// 詰める必要か、在庫と産出が 0 なら籠の最も安い買い値。
    /// 先月がまだ無い州（<see cref="HasLastMonth"/> でない＝開幕の 1 か月目と、取ったばかりの州の 1 か月目。賃金の側も 0）は 0：賃金も歳入もまだ測れていない月に食の分だけを請求すると、器 0 の国の兵が全て〈未払い＝失業 1〉と読まれる。</summary>
    internal static double CheapFoodUnit(Region region, Coefficients coef, World world, out double need)
    {
        var s = _nextFood ??= new NextFoodScratch();
        double unit = ShelfFoodUnit(region, coef, world, s, out need, out _, out _, out double pMin);
        return !HasLastMonth(region) ? 0 : unit > 0 ? unit : pMin;
    }

    /// <summary>この州の 1 人の 1 か月の食の代金＝1 人の主食の必要×<see cref="CheapFoodUnit"/>（農村と町の移りが読む）。必要は棚が足りない月も縮めない＝足りない月は高い食まで入って上がる。</summary>
    internal static MoneyPerMonth FoodCostPerHead(Region region, Coefficients coef, World world)
        => new(CheapFoodUnit(region, coef, world, out double need) * need);

    /// <summary>(1718) 2 回目の配りの割合（2 回目の最初の財で 1 回）：POP ごとの 2 回目の初めの残り F2Q（R が Eps×M を超える POP だけ）と州の和 Rc を、
    /// 籠の財の 1 回目の残りの在庫 S へ買い値の安い順に詰める（q＝min(S, 詰めの残り)）。最も安い財は F2W＝1（残りの必要を全て記す＝届かない分はその財の超過の需要に 1 度だけ立つ・旧と同じ）。
    /// 2 番目より後の財は F2W＝q÷Rc（その財の残りの在庫で届く量だけを記す＝同じ飢えを次の財にもう一度記さない）。Rc＝0 なら 0。
    /// (1734) 全ての財を F2W＝q÷Rc にし、籠の全体で届かない残り U＝Rc−Σq を籠の財へ市場の必要の和の割合 F2Mn÷ΣF2Mn で足す（ΣF2W＝1・記した需要の和＝買えた量＋U）。
    /// Rc と F2Q_i は min(残りの必要 R_i, 2 回目の初めの残りの予算÷最初の財の買い値 bp0)（追記 2：買えない層の必要で縛られない層の配りを薄めない・予算 0 の段差なし＝StapleWant2 の afford と同じ形）。
    /// (1769) c228fq の (b′)（上の端だけの不動点・二分）は (1780) c232fx で置き換えた：下の端も開いた両側の不動点 p＝C(Rc(p))÷Rc(p)（C＝在庫へ安い順に詰めた量×買い値の和・届かない残り U の項を除く）を区間ごとの厳密な解で求める。</summary>
    private static void StapleShare2(Region region, Scratch sc, double bp0, int n, long[]? costL)
    {
        // (1780) c232fx 縛る値 p は h(p)＝Σ_i min(p×R_i, B_i)−C(Rc(p)) の根（Rc(p)＝Σ_i min(R_i, B_i÷p)・B_i＝残りの予算・予算 0 の POP は入らない）。
        // h は p に減らない（Σmin(pR, B) は増え・Rc は減り・C は Rc に減らない）・h(0+)＝−C(ΣR)≦0・h(籠の最も高い買い値)≧0＝根は [0, 籠の最も高い買い値] に 1 つ（下の端 bp0 で縛らない）。
        // 切れ目は POP の t_i＝B_i÷R_i（p＞t_i で縛られる）と在庫の詰めの切れ目 X_k（Rc がそこを通る p）。区間の中は Rc＝A＋S÷p（A＝縛られない POP の R の和・S＝縛られる POP の B の和）・
        // C＝c_k＋s_k(X−X_k)（s_k＝k 番目の財の買い値・届かない残りの区間は s＝0）＝p の 2 次式 A p²＋(S−c_k−s_k(A−X_k)) p−s_k S＝0（根の積≦0＝負でない根は 1 つ）。在庫 0（C＝0）は p＝0（極限＝F2Q＝R）で例外を置かない。
        int np = region.Pops.Count, nb = 0;
        double rTot = 0, tMin = double.PositiveInfinity, hi = 0;
        for (int i = 0; i < np; i++)
        {
            double r = sc.F2R[i], b = region.Pops[i].RemainingBudget;
            if (!(r > Eps * sc.F2M[i]) || !(b > 0)) continue;
            rTot += r; nb++;
            double t = b / r; if (t < tMin) tMin = t;
        }
        if (costL is not null) costL[CostLedger.StapleLedgerPops] += np;   // 計算量の台帳：POP の 1 周（切れ目）
        double p = bp0, pl = bp0;   // pl＝根を挟む POP の区間の左の端（h＜0 の側）
        if (rTot > 0)
        {
            Span<double> xk = stackalloc double[n + 1], ck = stackalloc double[n + 1], sk = stackalloc double[n + 1];   // 詰めの切れ目 X_k・そこまでの費用 c_k・傾き s_k（k＝n は届かない残り）
            for (int j = 0; j < n; j++)
            {
                int id = sc.F2Order[j].Id;
                double s = region.Markets[id].Stock, bpj = sc.F2Bp[id];
                if (bpj > hi) hi = bpj;
                sk[j] = bpj;
                xk[j + 1] = xk[j] + (s > 0 ? s : 0);
                ck[j + 1] = ck[j] + (s > 0 ? s : 0) * bpj;
            }
            sk[n] = 0;
            int m = 0;
            pl = 0;
            double a = rTot, sb = 0, xl = rTot, xu = rTot, cAt = StapleCostAt(xk, ck, sk, n, rTot);
            if (rTot * tMin - cAt < 0)   // 最も小さい t でまだ h＜0＝縛られる POP がある区間に根
            {
                Span<int> ix = nb <= 128 ? stackalloc int[nb] : new int[nb];
                Span<double> tt = nb <= 128 ? stackalloc double[nb] : new double[nb], asuf = nb <= 128 ? stackalloc double[nb + 1] : new double[nb + 1];
                int c = 0;
                for (int i = 0; i < np; i++)
                {
                    double r = sc.F2R[i], b = region.Pops[i].RemainingBudget;
                    if (!(r > Eps * sc.F2M[i]) || !(b > 0)) continue;
                    double t = b / r; int k = c++;
                    while (k > 0 && tt[k - 1] > t) { tt[k] = tt[k - 1]; ix[k] = ix[k - 1]; k--; }   // t の昇順・同じ t は POP の番号の順
                    tt[k] = t; ix[k] = i;
                }
                asuf[nb] = 0;
                for (int l = nb - 1; l >= 0; l--) asuf[l] = asuf[l + 1] + sc.F2R[ix[l]];   // 縛られない POP の R の和（後ろから足す＝全て縛られる区間で A＝0 ちょうど）
                for (m = 0; m < nb; m++)
                {
                    double t = tt[m], x = asuf[m] + sb / t;
                    if (asuf[m] * t + sb - StapleCostAt(xk, ck, sk, n, x) >= 0) break;   // 区間 m の右の端で h≧0
                    sb += region.Pops[ix[m]].RemainingBudget;
                }
                a = asuf[m];
                pl = m > 0 ? tt[m - 1] : 0;
                xl = m > 0 ? a + sb / pl : a;
                xu = m < nb ? a + sb / tt[m] : a;
                if (costL is not null) costL[CostLedger.StapleLedgerPops] += nb;   // 計算量の台帳：切れ目の並べと区間の歩み
            }
            int kk = n;
            while (kk > 0 && xk[kk] > xl) kk--;   // 区間の左の端の Rc を含む詰めの区間
            for (; kk > 0; kk--)
            {
                if (xk[kk] <= xu) break;   // 詰めの区間 kk が区間の右の端の Rc を含む
                double pk = sb / (xk[kk] - a);
                if (a * pk + sb - ck[kk] >= 0) break;   // 詰めの切れ目 X_kk で h≧0
            }
            double qa = a, qb = sb - ck[kk] - sk[kk] * (a - xk[kk]), qc = sk[kk] * sb;   // qa p²＋qb p−qc＝0
            if (sk[kk] == 0) p = qa > 0 ? Math.Max(pl, -qb / qa) : xk[kk] > 0 ? sb / xk[kk] : hi;   // 平らな区間（届かない残り・C＝c_k）は 1 次式 p＝(c_k−S)÷A（丸めで左の端より下に出たら左の端）・全て縛られる平らな区間は端 S÷X_k（hi は X_k＝0 の 0 割の守り）
            else if (qa > 0) { double sq = Math.Sqrt(qb * qb + 4 * qa * qc); p = qb >= 0 ? (qb + sq > 0 ? 2 * qc / (qb + sq) : 0) : (sq - qb) / (2 * qa); }
            else p = qb > 0 ? qc / qb : hi;
        }
        StapleFill2(region, sc, p, n, costL);
    }

    /// <summary>(1780) 量 X を籠の在庫へ安い順に詰めた費用 C(X)＝c_k＋s_k(X−X_k)（X_k≦X の最も後ろの k）。</summary>
    private static double StapleCostAt(ReadOnlySpan<double> xk, ReadOnlySpan<double> ck, ReadOnlySpan<double> sk, int n, double x)
    {
        int k = n;
        while (k > 0 && xk[k] > x) k--;
        return ck[k] + sk[k] * (x - xk[k]);
    }

    /// <summary>(1769) StapleShare2 の 1 回の配り：POP ごとの F2Q（縛る値 p）と和 Rc を出し、籠の財の残りの在庫へ安い順に詰めて F2W を書く（(1718)・(1734) の形のまま・p だけが引数）。</summary>
    private static void StapleFill2(Region region, Scratch sc, double p, int n, long[]? costL)
    {
        double rc = 0;
        for (int i = 0; i < region.Pops.Count; i++) { double r = sc.F2R[i]; double q = !(r > Eps * sc.F2M[i]) ? 0 : region.Pops[i].RemainingBudget > 0 ? (p > 0 ? Math.Min(r, region.Pops[i].RemainingBudget / p) : r) : 0; sc.F2Q[i] = q; rc += q; }   // (1780) p＝0（在庫 0）は極限の R
        double rest = rc;
        for (int j = 0; j < n; j++)
        {
            double q = Math.Min(region.Markets[sc.F2Order[j].Id].Stock, rest);
            rest -= q;
            sc.F2W[j] = !(rc > 0) ? 0 : q / rc;
        }
        if (rc > 0 && rest > 0)   // (1734) 届かない残りを籠の財へ連続の重みで記す（最も安い 1 財へ全てを記さない）
        {
            double mn = 0;
            for (int j = 0; j < n; j++) mn += sc.F2Rj[sc.F2Order[j].Id];   // (1935) c273ff 重みは財ごとの 1 回目の残り R_j（1 回目に品薄だった財に寄る・市場の必要の和 F2Mn の比を置き換えた）
            if (mn > 0) for (int j = 0; j < n; j++) sc.F2W[j] += rest * (sc.F2Rj[sc.F2Order[j].Id] / mn) / rc;
        }
        if (costL is not null) costL[CostLedger.StapleLedgerPops] += region.Pops.Count;   // 計算量の台帳：2 回目の初めに POP の 1 周（(1780) 縛る値を解いた後の 1 回）
    }

    /// <summary>(1714) 食の 2 段の段 1 の 2 回目の欲しい量：POP ごとに min(残り R, 残りの予算÷買い値)（R が市場の必要の丸めの許容 Eps×M 以下なら 0）を GoodDemand に置き、和を返す。
    /// (1718) R の代わりに 2 回目の初めの残り F2Q×配りの割合 F2W[j]（j＝2 回目の順の位置・StapleShare2 を j＝0 で 1 回）・(1723) を今の残り R で抑えた値。
    /// (1909) c267sw：配りの割合のうち在庫から届く見込みの割合 ρ̂_j と届かない見込みの割合 1−ρ̂_j を分け、届かない見込みの分だけを POP ごとの τ_i で縛る
    /// （τ＝届く見込みの分を払った後の 2 回目の初めの予算で記せる割合）＝記した需要の金額の和は 2 回目の初めの予算以下・在庫に連続・順に依らない（(1785) の空の棚の段差と積み U を置き換えた）。</summary>
    private static double StapleWant2(Region region, Scratch sc, double buyerPrice, int j, int n, long[]? costL)
    {
        int np = region.Pops.Count;
        if (j == 0)
        {
            StapleShare2(region, sc, buyerPrice, n, costL);
            if (sc.F2Tau.Length < np) sc.F2Tau = new double[np];   // (1909) 作業欄（セーブに載らない・j＝0 で各 POP を書き直す）
            if (sc.F2Rho.Length < n) sc.F2Rho = new double[n];
            double rc = 0;
            for (int i = 0; i < np; i++) rc += sc.F2Q[i];   // StapleFill2 の rc と同じ足し方（ビットで同じ）
            double rest = rc, pw = 0, qw = 0;
            for (int k = 0; k < n; k++)
            {
                int id = sc.F2Order[k].Id;
                double q = Math.Min(region.Markets[id].Stock, rest);   // StapleFill2 の詰めと同じ式＝在庫から届く量
                rest -= q;
                double fw = sc.F2W[k], rho = fw > 0 ? (q / rc) / fw : 1;   // (1909) 在庫から届く見込みの割合（届かない残りの配りが無い財は y÷y＝1 ちょうど・在庫 0 は 0）
                sc.F2Rho[k] = rho;
                pw += fw * rho * sc.F2Bp[id]; qw += fw * (1 - rho) * sc.F2Bp[id];   // 1 量あたりの届く見込みの金額と届かない見込みの金額
            }
            for (int i = 0; i < np; i++)
            {
                double b = region.Pops[i].RemainingBudget, pp = sc.F2Q[i] * pw, qq = sc.F2Q[i] * qw;
                sc.F2Tau[i] = qq > 0 ? (b > pp ? Math.Min(1.0, (b - pp) / qq) : 0) : 1;   // (1909) 届かない見込みの分を記せる割合（届かない見込みが無ければ 1・届く見込みの分で予算が尽きれば 0）
            }
            if (costL is not null) costL[CostLedger.StapleLedgerPops] += np;   // 計算量の台帳：(1909) 2 回目の初めに POP の 1 周（rc と τ）
        }
        double rh = sc.F2Rho[j], sum = 0, sumD = 0;
        if (sc.F2D.Length < np) sc.F2D = new double[np];   // (1909) 作業欄（セーブに載らない・財ごとに各 POP を書き直す）
        for (int i = 0; i < np; i++)
        {
            var p = region.Pops[i];
            double r = sc.F2R[i], w = 0;
            if (r > Eps * sc.F2M[i] && buyerPrice > 0)
            {
                double afford = p.RemainingBudget / buyerPrice;   // 払いは持つお金を超えない（今の残りの予算で縛る）
                w = afford > 0 ? Math.Min(Math.Min(sc.F2Q[i] * sc.F2W[j] * (rh + (1 - rh) * sc.F2Tau[i]), r), afford) : 0;   // (1723) 今の残りの必要 r（F2R）を超えない・(1909) 届かない見込みの分は τ で縛る・(1913) 係数は ρ̂＋(1−ρ̂)τ と書く（1−(1−ρ̂)(1−τ) は τ か ρ̂ が 2^-53 の近くで 1−τ が丸まり係数が 0〜2 倍に化けて予算を超えた）＝ρ̂＝1 は 1＋0×τ・τ＝1 は ρ̂＋fl(1−ρ̂)＝1 ちょうど（fl(1−ρ̂) の丸めは 2^-54 以下）＝上限とビットで同じ
            }
            p.GoodDemand = w;
            sum += w;
            double d = Math.Min(w, sc.F2Q[i] * sc.F2W[j] * rh);   // (1909) 記した需要のうち在庫から届く見込みの分（ρ̂＝1 なら w そのもの＝和も sum とビットで同じ）
            sc.F2D[i] = d; sumD += d;
        }
        sc.F2DSum = sumD;
        if (Instruments.On) Instruments.F2Want2(region, j, n, sc.F2Q, sc.F2W, sc.F2R, sc.F2M, sc.F2Bp, sc.F2Order);   // (1785) 計器 f2_s の在庫 0 の州×月の記した金額（計器が自分で在庫を読み旧と新の形を数える）
        if (costL is not null) costL[CostLedger.StapleLedgerPops] += region.Pops.Count;   // 計算量の台帳：2 回目の財ごとに POP の 1 周
        return sum;
    }

    /// <summary>(1909) c267sw 2 回目の POP i の買えた量（呼び手の配り）。在庫が記した需要の和 sumW に足りない財では、記した需要 w のうち届く見込みの分 d（StapleWant2 の F2D）を先に配り
    /// （d の和 F2DSum が在庫を超える時だけ比で）、残りの在庫を届かない見込みの分 w−d に比で配る＝届かない見込みの分を記さない縛られる層の取り分が、記した縛られない層へ移らない
    /// （記帳だけを縛り配りの分母に縛られない層の届かない分を残すと、縛られる層が 2 度比で削られる）。在庫が足りる財と、全ての POP で d＝w の財は今の w×配り率のまま（ビットで同じ）。</summary>
    private static double StapleTake2(Scratch sc, int i, double w, double avail, double sumW, double rationNow)
    {
        double sd = sc.F2DSum;
        if (!(sumW > 1e-12) || !(sumW > avail) || !(sd < sumW)) return w * rationNow;
        double d = sc.F2D[i];
        if (sd >= avail) return sd > 0 ? d * (avail / sd) : 0;
        return d + (w - d) * ((avail - sd) / (sumW - sd));
    }

    /// <summary>(1838) c249hl 主食の好む食の割合 λ の比べに使う予算（お金÷月）＝min(b, 前の月の稼ぎ＋b×その POP の 1 か月の世代の入れ替わりの率)。
    /// 1 か月の食費（フロー）を蓄えの全額（ストック）と比べない＝蓄えは世代の長さで均した 1 か月の量だけを数える（事前登録 measurements/m1838_20261213_prereg_hl.txt）。
    /// min(b, …)＝手元の額を超えて計画しない（予算の恒等式＝今の b そのもの）。稼ぎが負・NaN は 0・流れが NaN か 0 以下なら 0（λ＝0 の側）。
    /// 変えるのは好む食と安い食の割合の決め方だけ：借りの入口 F2Short・2 回目の縛り・消費の払いは b（RemainingBudget）のまま＝使える額は縛らない。</summary>
    internal static double StapleLamBudget(Pop p, double b)
    {
        double earned = p.LastEarnedPerMonth.Value;
        if (!(earned > 0)) earned = 0;
        double flow = earned + b * p.GenerationalMix(0.0, 1.0, 1);   // GenerationalMix(0, 1, 1)＝入る大人÷(大人＋入る大人)＝1 か月の入れ替わりの率（年齢の分布が壊れた POP は 0）
        return !(flow > 0) ? 0 : flow < b ? flow : b;
    }
}
