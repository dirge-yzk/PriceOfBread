using PriceOfBread.SimCore;

// 全パース/整形を不変カルチャに固定：ロケール依存の小数区切り（de-DE等の「,」）で double.Parse が例外/誤読になるのを防ぎ、chronicle/selfplay 出力の桁区切りを一定化＝バイト再現性を保つ。
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;

// 引数の数値パースは投げない：タイプミスや不正入力で診断CLIが生スタックトレースで落ちず既定へフォールバック（chronicle 等の TryParse コマンドと挙動統一）。
static int ArgInt(string[] a, int i, int def) => a.Length > i && int.TryParse(a[i], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : def;
static ulong ArgUlong(string[] a, int i, ulong def) => a.Length > i && ulong.TryParse(a[i], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : def;
static double? ArgDouble(string[] a, int i, double? def) => a.Length > i && double.TryParse(a[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : def;

// 全角混在の列揃え（CJK≈2桁換算の簡易パディング）：史実忠実度テーブルの可読性用。
static string JpPad(string s, int width)
{
    int w = 0; foreach (var ch in s) w += ch > 0x2E7F ? 2 : 1;
    return s + new string(' ', System.Math.Max(0, width - w));
}

// 政体名の和訳（chronicle が使う1本）。
static string PolJa(Polity p) => p switch
{
    Polity.Absolutist => "絶対君主制", Polity.Despotic => "専制君主制", Polity.ConstitutionalMonarchy => "立憲君主制",
    Polity.Republic => "共和制", Polity.Shogunate => "幕府", Polity.BourgeoisDictatorship => "ブルジョア独裁",
    Polity.ProletarianDictatorship => "プロレタリア独裁", Polity.MilitaryDictatorship => "軍事独裁", Polity.Anarchy => "無政府", _ => p.ToString(),
};

// === 史実忠実度テーブルの表示（新較正基準2026-07-09＝各国が約7割のシードで史実（または近い）1914年政体・主要法に到達） ===
// selfplay-batch の集計と fidelity コマンドの両方から呼ぶ（統合＋単独表示）。
static void PrintFidelity(BatchSummary b)
{
    var fid = b.Fidelity ?? [];
    System.Console.WriteLine($"\n史実忠実度（1914参照表・完走{b.N - b.Breakdowns}試合。判定帯：◎7割帯=near55-85% / △境界=50-55,85-90% / 固着>90%=カオス不足 / 逸脱過多<50%）:");
    System.Console.WriteLine($"  {JpPad("国名", 24)}{JpPad("首都", 16)} 史実%  近い%  法一致%     判定");
    foreach (var f in fid)
    {
        string law = f.LawAxes > 0 ? $"{f.LawMatch,5:P0}({f.LawAxes}軸)" : "  —      ";
        System.Console.WriteLine($"  {JpPad(f.Nation, 24)}{JpPad(f.Capital, 16)} {f.Exact,5:P0}  {f.Near,5:P0}  {law}  {f.Verdict}");
    }
    if (fid.Count > 0)
    {
        double meanExact = fid.Average(f => f.Exact), meanNear = fid.Average(f => f.Near);
        var lawFid = fid.Where(f => f.LawAxes > 0).ToList();
        double meanLaw = lawFid.Count > 0 ? lawFid.Average(f => f.LawMatch) : 0;
        int band = fid.Count(f => f.Verdict == "◎7割帯"), edge = fid.Count(f => f.Verdict == "△境界");
        var stuck = fid.Where(f => f.Verdict == "固着").Select(f => f.Nation).ToList();
        var stray = fid.Where(f => f.Verdict == "逸脱過多").Select(f => f.Nation).ToList();
        System.Console.WriteLine($"  平均: 史実(exact) {meanExact:P0} / 近い(near) {meanNear:P0}（目標≈70%）/ 法一致 {meanLaw:P0}（{lawFid.Count}カ国で定義）");
        System.Console.WriteLine($"  判定: ◎7割帯 {band} / △境界 {edge} / 固着 {stuck.Count} / 逸脱過多 {stray.Count}（全{fid.Count}カ国）");
        // B-中7（史実検証2026-07-22）：人口軸は**独立の1行**（exact/nearへ合算しない＝過去測定との比較可能性を守る）。
        // 1783年比の成長倍率＝領土不変な定義（本ゲームは国を消さないので絶対人口の±%は噛み合わない）。帯が未定義の国はNaNで除外。
        var popFid = fid.Where(f => !double.IsNaN(f.PopMatch)).ToList();
        if (popFid.Count > 0)
            System.Console.WriteLine($"  人口: 成長倍率の一致 {popFid.Average(f => f.PopMatch):P0}（合格 {popFid.Sum(f => f.PopMatch):F1}/{popFid.Count}カ国）　" +
                string.Join("　", popFid.Select(f => $"{f.Nation}×{f.PopGrowthMean:F2}")));
        // 列強軸（2026-07-27）：人口軸と同じく**独立の1行**（exact/nearへ合算しない）。1914年にスコア上位7へ入っていた率。
        // 史実の列強は英仏独露墺伊米日の8カ国＝定員7に対し1つ多いので**理論上限は 7/8＝88%**（100%を目指さない）。
        // 追加の動機＝実測 seed1 で1783年の列強7のうち1914年も列強なのは仏だけ（英49位・工業化0.00／露53位＝最下位）だったが、
        // 「誰が列強か」は政体軸・法軸・人口軸のいずれでも測られておらず、この歪みがどの帯にも露出していなかった。
        var gpFid = fid.Where(f => !double.IsNaN(f.GreatMatch)).ToList();
        if (gpFid.Count > 0)
            System.Console.WriteLine($"  列強: 1914の顔ぶれ一致 {gpFid.Average(f => f.GreatMatch):P0}（{gpFid.Count}カ国で定義・理論上限88%＝定員7に対し史実8）　" +
                string.Join("　", gpFid.Select(f => $"{f.Nation}{f.RankMean:F0}位")));
        // ★2026-09-03（キューA-11／出典 トリアージ 10-8b）：段1の3次元は P0 の丸めだけを出しており、
        //   『何カ国中いくつ合格したか』が出力から復元できなかった（メモリ「バッチ比較はヘッダーから」の規律が働く前提を壊していた）。
        //   合格件数（一致率の総和＝シード平均の和・小数1桁）を併記する＝印字のみ・力学非接触。
        // 08_バランス調整方針（2026-07-31）＝70%計器の6次元化。経済規模・領土（本国/植民地）も**独立の行**で出す（exact/nearへ合算しない）。
        // 各次元の目標＝厳格一致50%（＝体感7割）。★初回実走では「緩≈厳×1.4〜1.5」を確認するため、次元ごとの厳格率をそのまま並べる。
        // ★E-08 多断面（2026-09-05）：1820／1870 の断面を併記（主指標は1913のまま）。定義のある国だけの平均。
        // ★1950断面（2026-09-21）：政体の exact と near（従属込み）を併記＝国別は「exact/near」。near の無い断面の行は従来と同じ印字。
        foreach (var (label, selEx, selNr, selEc) in new (string, Func<PriceOfBread.SimCore.NationFidelity, double>, Func<PriceOfBread.SimCore.NationFidelity, double>, Func<PriceOfBread.SimCore.NationFidelity, double>)[]
                 { ("1820", f => f.Exact1820, f => double.NaN, f => f.Econ1820), ("1870", f => f.Exact1870, f => double.NaN, f => f.Econ1870),
                   ("1920", f => f.Exact1920, f => double.NaN, f => double.NaN), ("1950", f => f.Exact1950, f => f.Near1950, f => double.NaN) })
        {
            var ex = fid.Where(f => !double.IsNaN(selEx(f))).ToList();
            var ec = fid.Where(f => !double.IsNaN(selEc(f))).ToList();
            var nr = fid.Where(f => !double.IsNaN(selNr(f))).ToList();
            if (ex.Count > 0 || ec.Count > 0)
                System.Console.WriteLine($"  断面{label}年: 政体exact {(ex.Count > 0 ? ex.Average(selEx) : double.NaN):P0}（{ex.Count}カ国）{(nr.Count > 0 ? $"　近い {nr.Average(selNr):P0}" : "")}　経済規模 {(ec.Count > 0 ? ec.Average(selEc) : double.NaN):P0}（{ec.Count}カ国）　"
                    + string.Join("　", ex.Select(f => $"{f.Nation}{selEx(f):P0}" + (double.IsNaN(selNr(f)) ? "" : $"/{selNr(f):P0}"))));
        }
        var econFid = fid.Where(f => !double.IsNaN(f.EconMatch)).ToList();
        if (econFid.Count > 0)
            System.Console.WriteLine($"  経済規模: GDP世界順位が史実±{HistoricalReference.GdpRankTolerance}位 {econFid.Average(f => f.EconMatch):P0}（合格 {econFid.Sum(f => f.EconMatch):F1}/{econFid.Count}カ国・目標{HistoricalReference.DimensionTargetStrict:P0}）　" +
                string.Join("　", econFid.Select(f => $"{f.Nation}{f.GdpRankMean:F0}位")));
        var homeFid = fid.Where(f => !double.IsNaN(f.HomeMatch)).ToList();
        if (homeFid.Count > 0)
            System.Console.WriteLine($"  領土（本国）: 史実州の{HistoricalReference.HomeProvinceMatchFrac:P0}以上を保有 {homeFid.Average(f => f.HomeMatch):P0}（合格 {homeFid.Sum(f => f.HomeMatch):F1}/{homeFid.Count}カ国）　" +
                string.Join("　", homeFid.Select(f => $"{f.Nation}×{f.HomeFracMean:F2}")));
        // ★HomeMatch の国別印字（2026-08-14）：従来は平均保有率（HomeFracMean）しか出ず「どの国が落ちたか」が
        //   出力から決定不能だった（平均に閾値を当てる推論は無効＝敵対検証の指摘）。判定はシードごと frac≥0.7 の平均＝これが実体。
        if (homeFid.Count > 0)
            System.Console.WriteLine($"  領土（本国）一致率の内訳: " + string.Join("　", homeFid.Select(f => $"{f.Nation}{f.HomeMatch:P0}")));
        var colFid = fid.Where(f => !double.IsNaN(f.ColonyMatch)).ToList();
        if (colFid.Count > 0)
            System.Console.WriteLine($"  領土（植民地）: 史実規模の±{HistoricalReference.ColonyCountTolerance:P0} {colFid.Average(f => f.ColonyMatch):P0}（{colFid.Count}カ国で定義・★場所でなく規模で測る）　" +
                string.Join("　", colFid.Select(f => $"{f.Nation}{f.ColonyMean:F1}")));
        if (stuck.Count > 0) System.Console.WriteLine($"  固着（>90%＝史実に固着＝カオス不足）: {string.Join("、", stuck)}");
        if (stray.Count > 0) System.Console.WriteLine($"  逸脱過多（<50%＝要因果監査・次の調整対象）: {string.Join("、", stray)}");
    }
}

try { System.Console.OutputEncoding = System.Text.Encoding.UTF8; } catch { }   // 診断出力の日本語をパイプ/リダイレクトでも可読に（headless＝副作用なし）

if (args.Length > 0 && args[0] == "play-replay") { PriceOfBread.Runner.PlayHarness.Replay(args); return; }   // ReplayAgent（2026-08-31）＝decision.raw.txt からの決定論再生
if (args.Length > 0 && args[0] == "play")
{
    PriceOfBread.Runner.PlayHarness.Run(args);
    return;
}

// 【削除2026-09-26（棚卸し pol-09）】powershares（権力の取り分の表モデル＝階級×機関の表・取り分・軍政の判定の観測）＝表モデルごと削除。
//   同じ問いの現行の計器は poweraff（PowerAffinity＝正統性の按分・軍の独占）。旧い計器は `git show b7fd1c8:PriceOfBread.Runner/Program.cs` にある。

// === 貨幣保存リーク狩り： dotnet run -- leakhunt [seed] [四半期] [warm] ===
// 恒久プローブ（Simulation.ConservationProbe）を有効化して1試合を回し、保存量 D＝基礎貨幣−累積台帳 が動いたサブステップを stderr へ出す。
// 絞り込みの順序：[PROBE共有]（四半期共有層）→[PROBE国内]（日次/月次）→[PROBE金融]（国際金融の段）→ 現場のコードを成分分解。
if (args.Length > 0 && args[0] == "leakhunt")
{
    ulong lseed = args.Length > 1 && ulong.TryParse(args[1], out var ls) ? ls : 1789UL;
    int lquarters = args.Length > 2 && int.TryParse(args[2], out var lq) ? lq : Coefficients.GameQuarters;
    bool lwarm = args.Length > 3 && args[3] == "warm";   // ★(332) 第4引数 warm＝助走（StartWarmup）を通した盤面から回す（既定は従来どおり助走なし＝既存の出力と比べられる）
    Simulation.ConservationProbe = true;
    var lm = new MultiNationSim(WorldData.Nations(), lseed, _ => new UtilityAgent());
    if (lwarm) lm.StartWarmup();   // ★(332) 助走（国庫と国債を助走の中で置く経路 World.RebaseOpeningFiscal を含む）を通した盤面から保存則を見る。⚠助走そのものは検査の外＝起点 lw0 は助走の**後**に取る（助走の各四半期は RebaseTreasury で基礎貨幣が動き RebaselineInvariants で基準線を取り直す＝前に取ると偽の漏れ）。助走の中の基礎貨幣の出入り（国庫の戻し）は money_s の treasuryResetSinceLastRowStock で数える（e7 の読み手）。国債は貨幣でなく、保有の台帳は不変条件 BondLedger が各段で見る
    // ★世界の台帳（fis-21・2026-09-26）：国ごとの D は片側記帳を拾えない＝四半期ごとに世界の合計を「正当な湧き口と消え口」で説明できるかを見る
    //   （ConservationTests の世界の合計の番人と同じ式）。人口＝Σ現存国の全州−（出生−戦争以外の死亡−戦死）の累積／
    //   貨幣＝Σ現存国の基礎貨幣−（鋳造＋不換発行）の累積（累積は一度でも居た国の全部）。
    //   ★人口には国を持たない勢力（抽象標的）の植民地の住民も数える（回1-2・作者裁定 2026-09-26「住民が消えるのは好ましくない」）＝奪われて州に入るのは世界の中の移転。
    //   ★回1-2（2026-09-27）で国際移民の世界プール（ゲーム外から人と持参金が湧く既知の湧き口）は消えた＝既定の世界で閉じる。
    //   ⚠共有層の段ごとの [PROBE世界] は、月次の段で積んだ片側（起債・利払いの対外分）と四半期末の相手側が別の段に出る＝判定はこの四半期の合計で行う。
    var lseen = new List<Simulation>(lm.Nations); var lseenSet = new HashSet<Simulation>(lm.Nations);
    (double Pop, double Money) LWorld()
    {
        double pop = 0, money = 0;
        foreach (var n in lm.Nations) { foreach (var r in n.World.Regions) pop += r.SumPopulation(); money += n.World.BaseMoney.Value; }
        foreach (var lap in lm.Diplomacy.Powers) if (lap.Nation is null) foreach (var lcol in lap.ColonyList) pop += Math.Max(0, lcol.PopSize);   // 抽象標的の植民地の住民（入植者 SettlerSize は 2026-09-30 段4g に削除＝常に0だった）
        foreach (var n in lseen) { var w = n.World; pop -= w.DiagBirths - w.DiagDeaths - w.WarDeadCumulative; money -= (w.CumulativeGoldMinted + w.CumulativeFiatIssued).Value; }
        money -= lm.Diplomacy.CumulativeFxResidual;   // ★段3-1（A7）：為替の換算で世界の名目の基礎貨幣が動く分（清算所の台帳）
        return (pop, money);
    }
    int lPopBad = 0, lMoneyBad = 0; double lPopSum = 0, lMoneySum = 0; int lEstQ = 0; double lEstSum = 0;   // ★(655)
    try
    {
        var lw0 = LWorld();
        for (int q = 0; q < lquarters; q++)
        {
            lm.StepQuarter();
            foreach (var n in lm.Nations) if (lseenSet.Add(n)) lseen.Add(n);
            var lw = LWorld();
            double dP = lw.Pop - lw0.Pop, dM = lw.Money - lw0.Money;
            if (Math.Abs(dP) > 1e-6 * Math.Max(1.0, Math.Abs(lw.Pop))) { lPopBad++; lPopSum += dP; if (lPopBad <= 20) Console.Error.WriteLine($"[世界の台帳] Q{q + 1}（{lm.Year}年）人口 {dP:+0.0;-0.0}"); }
            if (Math.Abs(dM) > 1e-6 * Math.Max(1.0, Math.Abs(lw.Money))) { lMoneyBad++; lMoneySum += dM; if (lMoneyBad <= 20) Console.Error.WriteLine($"[世界の台帳] Q{q + 1}（{lm.Year}年）基礎貨幣 {dM:+0.0;-0.0}"); }
            lw0 = lw;
            foreach (var n in lm.Nations) if (n.World.LastEstateDutyPerMonth > 0) { lEstQ++; lEstSum += n.World.LastEstateDutyPerMonth; }   // ★(655) 相続の移転が窓の中で起きたか（読むだけ・保存の検査が空の真でないことの名乗り）
        }
        // （退蔵結晶化の IW 不変条件は 2026-09-26 に削除＝結晶資産 Pop.IlliquidWealth ごと消えた・dorm-24）
        System.Console.WriteLine($"leakhunt 完走（seed={lseed}・{lquarters}四半期{(lwarm ? "・助走つき" : "")}・保存則違反なし）");
        System.Console.WriteLine($"相続の移転（★(655)）：国×四半期の最後の月に移転が正だった件数 {lEstQ}・その月の額の和 {lEstSum:G4}");
        if (PriceOfBread.SimCore.Instruments.On) System.Console.WriteLine(PriceOfBread.SimCore.PayDiag.Summary(lseen.Select(n => n.World)));   // (486) INS=1 のときだけ＝直しの枝に入ったか（H1）
        System.Console.WriteLine($"世界の台帳：説明できない増減＝人口 {lPopBad}四半期（累計 {lPopSum:+0.0;-0.0}）・基礎貨幣 {lMoneyBad}四半期（累計 {lMoneySum:+0.0;-0.0}）"
                                 + (Coefficients.OverrideSummary() is { Length: > 0 } lov ? $"（上書き {lov}）" : ""));
    }
    catch (Exception lex)
    {
        System.Console.WriteLine($"leakhunt 停止: {lex.GetType().Name}: {lex.Message}");
    }
    return;
}

// 【削除2026-09-26（棚卸し econ-15）】gapdec（量式の厳密分解）と vesselprobe（器 scaleT の反証）＝どちらも旧経路（定数速度×自州規模の量式
//   value = access × TradeSpeed × gap × scaleT × unit）を分解する計器で、既定の清算（S4＝水準式）では列の大半が常に0だった。旧経路ごと削除。

// === (2037) 起動の秒数： dotnet run -- startup-times [回数=3] [種=1789] ===
// 61 国で〈構築だけ〉〈構築＋StartWarmup〉〈助走の後の盤面の保存の書き出し・読み込み〉の壁の時計を回数ぶん測り中央を出す。シミュの値は変えない（読むだけ）。
if (args.Length > 0 && args[0] == "startup-times")
{
    int reps = System.Math.Max(1, ArgInt(args, 1, 3)); ulong seedT = (ulong)ArgInt(args, 2, 1789);
    var tBuild = new List<double>(); var tWarm = new List<double>(); var tSave = new List<double>(); var tLoad = new List<double>();
    double Sec(System.Diagnostics.Stopwatch s) => s.Elapsed.TotalSeconds;
    double Med(List<double> l) { var s = l.OrderBy(x => x).ToList(); return s[s.Count / 2]; }
    for (int i = 0; i < reps; i++)
    {
        System.GC.Collect();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var simA = new PriceOfBread.SimCore.MultiNationSim(PriceOfBread.SimCore.WorldData.Nations(), seedT, _ => new PriceOfBread.SimCore.UtilityAgent());
        tBuild.Add(Sec(sw));
        sw.Restart();
        var simB = new PriceOfBread.SimCore.MultiNationSim(PriceOfBread.SimCore.WorldData.Nations(), seedT, _ => new PriceOfBread.SimCore.UtilityAgent());
        simB.StartWarmup();
        tWarm.Add(Sec(sw));
        sw.Restart();
        using var ms = new System.IO.MemoryStream();
        PriceOfBread.SimCore.SaveGame.Save(simB, ms);
        tSave.Add(Sec(sw));
        ms.Position = 0; sw.Restart();
        var simC = PriceOfBread.SimCore.SaveGame.Load(ms);
        tLoad.Add(Sec(sw));
        System.Console.WriteLine($"startup-times 回 {i + 1}: 構築 {tBuild[i]:F2}s・構築＋StartWarmup {tWarm[i]:F2}s・保存の書き出し {tSave[i]:F2}s・保存の読み込み {tLoad[i]:F2}s・国 {simC.Nations.Count}・{ms.Length / 1048576.0:F1}MB");
    }
    System.Console.WriteLine($"startup-times 中央（{reps} 回・種 {seedT}）: 構築だけ {Med(tBuild):F2}s／構築＋StartWarmup {Med(tWarm):F2}s／助走後の保存 書き出し {Med(tSave):F2}s・読み込み {Med(tLoad):F2}s");
    return;
}

// === セーブ/ロードの往復検証： dotnet run -- savetest [seed] [事前四半期] [事後四半期] ===
// 事前四半期ぶん進めて保存→さらに事後四半期進めた「継続系列」と、ロード→事後四半期の「復元系列」を突き合わせる。
// 復元系列は自己完結の決定論（同じセーブ→同じ未来）。継続系列との厳密ビット一致は Dictionary の列挙順（削除履歴）に依存しうるため、相対差で判定する。
if (args.Length > 0 && args[0] == "savetest")
{
    // 第8段8-5（2026-07-28）：往復地点を序盤60Q→長期300Q（1858年）へ＝**マルコフ違反の自動検出**（保存されない隠れ状態・
    // 静的キャッシュへの依存は長期ほど蓄積して露見する）。
    // ⚠★2026-09-03（キューA-06）：**batch_final というスクリプトはリポジトリに存在しない**（実測＝全域grepで0件）。
    //   実際の受け皿は2段＝(1) 短距離版を xUnit に常設（SaveRoundTripTests・毎回のフルスイートで回る）
    //   (2) 長距離300Qのこのコマンドを受け入れのたび手で走らせる（運転規則の受け入れバッテリー）。
    ulong seed = args.Length > 1 && ulong.TryParse(args[1], out var s1) ? s1 : 1789UL;
    int preQ = args.Length > 2 && int.TryParse(args[2], out var q1) ? q1 : 300;
    int postQ = args.Length > 3 && int.TryParse(args[3], out var q2) ? q2 : 12;
    var sim1 = new MultiNationSim(WorldData.Nations(), seed, _ => new UtilityAgent());
    sim1.StartWarmup();   // ★2026-08-10：実ゲームと同じ開始盤面から往復する（App も自己対戦バッチも助走を通る）＝助走の凍結フラグがセーブに正しく載るかも同時に見る
    for (int q = 0; q < preQ; q++) sim1.StepQuarter();
    // (1380) 引数 4 つ以下の旧の枝（2 量だけ比べる）は消した＝保存の日 0・state の比べへ回す（第5引数が無ければ days＝0・state 有り）。
    {
        // (1309) 月の途中の保存の点：第5引数＝保存の日の並び（例 0,45,75＝四半期の頭からの日数）・第6引数 state＝終わりに全ての保存される欄を比べる。
        // A（sim1）が 1 本で進み、各点で保存。最後に各点のセーブから読んだ B_k を同じ終わりの日まで進め、A と比べる（2 量＋state なら欄ごと）。
        // 'savetest OK' を出すのは 2 量が一致し、かつ（state のとき）全ての点で値の違い 0 件の時だけ（ident_check.py は最終行がこの文字列で始まるかを読む＝不一致の行は頭が 'savetest 不一致'）。
        var days = (args.Length > 4 ? args[4] : "0").Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries).Select(int.Parse).Distinct().OrderBy(x => x).ToArray();
        bool stateMode = args.Length <= 5 || args[5] == "state";
        int endDay = postQ * Calendar.DaysPerQuarter;
        var blobs = new List<byte[]>();
        int curDay = 0;
        foreach (int d in days)
        {
            for (; curDay < d; curDay++) sim1.StepDay();
            var swK = System.Diagnostics.Stopwatch.StartNew();
            using var msK = new System.IO.MemoryStream();
            SaveGame.Save(sim1, msK);
            blobs.Add(msK.ToArray());
            var (mAsleep, mFail, mPartners) = SaveGame.MarkCounts(sim1);
            System.Console.WriteLine($"保存 {msK.Length / 1024.0 / 1024.0:F1}MB（{swK.ElapsedMilliseconds}ms）／{preQ}四半期＋{d}日の点");
            System.Console.WriteLine($"savetest 保存の点 {d}日・印前（眠り {mAsleep}・失敗 {mFail}・覚え {mPartners}）");
        }
        for (; curDay < endDay; curDay++) sim1.StepDay();
        int diffK = 0, stateBad = 0; double worstK = 0;
        for (int k = 0; k < days.Length; k++)
        {
            var swL = System.Diagnostics.Stopwatch.StartNew();
            var simB = SaveGame.Load(new System.IO.MemoryStream(blobs[k]));
            long loadK = swL.ElapsedMilliseconds;
            for (int d = days[k]; d < endDay; d++) simB.StepDay();
            for (int i = 0; i < sim1.Nations.Count; i++)
            {
                var a = sim1.Nations[i].World; var b = simB.Nations[i].World;
                double ra = System.Math.Abs((a.BaseMoney - b.BaseMoney).Value) / System.Math.Max(1.0, System.Math.Abs(a.BaseMoney.Value));
                double rp = System.Math.Abs(a.TotalPopulation - b.TotalPopulation) / System.Math.Max(1.0, a.TotalPopulation);
                double r = System.Math.Max(ra, rp);
                if (r > worstK) worstK = r;
                if (r > 1e-9) { diffK++; if (diffK <= 5) System.Console.WriteLine($"  乖離（{days[k]}日の点） {a.SelfPower?.Name}: 基礎貨幣 {a.BaseMoney:F2}⇔{b.BaseMoney:F2}　人口 {a.TotalPopulation:F0}⇔{b.TotalPopulation:F0}"); }
            }
            if (stateMode)
            {
                var sd = SaveGame.StateDiff(sim1, simB, 8);
                System.Console.WriteLine($"savetest 状態 {days[k]}日の点 値の違い {sd.Values}・順だけ {sd.OrderOnly}・比べた対象 {sd.Compared}（読込 {loadK}ms）");
                foreach (var line in sd.Samples) System.Console.WriteLine("    " + line);
                if (sd.Values > 0) stateBad++;
            }
        }
        System.Console.WriteLine(diffK == 0 && stateBad == 0
            ? $"savetest OK：{postQ}四半期後も全{sim1.Nations.Count}カ国が継続系列と一致（最大相対差 {worstK:E1}）"
            : $"savetest 不一致 {diffK}（2量）・状態の違いのある点 {stateBad}/{days.Length}（最大相対差 {worstK:E1}）");
        return;
    }
}

// === 政治アブレーション（政治アーキテクチャ整理2026-07-24 §4-4）： dotnet run -- politics-ablation [seed] ===
// 政治系の主フラグを1本ずつ0にして1試合を回し、総政変数（政体フリップのエッジ数）の感度表を出す（9本×約5.5分≈50分）。
// 「どのノブがどれだけ効いているか」の定量＝調整の起点（docs/政治ポート台帳.md とセットで使う）。
// 実装註：係数はシム構築後に全国の World.Coef インスタンス（重複排除）へ書き、走行後に必ず復元＝共有キャッシュ汚染なし。
if (args.Length > 0 && args[0] == "politics-ablation")
{
    ulong paSeed = args.Length > 1 && ulong.TryParse(args[1], out var pas) ? pas : 1UL;
    string[] paFlags = [
        "RegimeTrackRecordWeight",
        "ReformAnticipationWeight",   // PushedLawGrievance は 2026-09-20 に係数ごと削除（段の点火）・DynasticMandateEnabled／RedefinedMandateEnabled／ReformFromAboveEnabled は 2026-09-26 に旗ごと焼き込み（x-01）
    ];
    int PaRun(string? flag)
    {
        var sim = new MultiNationSim(WorldData.Nations(), paSeed, _ => new UtilityAgent());
        var saved = new List<(Coefficients c, object v)>();   // ★(248) 専用の値型の係数も扱う＝元の値は型のまま戻す
        System.Reflection.FieldInfo? fi = null;
        if (flag is not null)
        {
            fi = typeof(Coefficients).GetField(flag) ?? throw new System.InvalidOperationException($"係数 {flag} が見つからない");
            foreach (var n0 in sim.Nations)
            {
                var co = n0.World.Coef;
                if (co is null || saved.Exists(x => ReferenceEquals(x.c, co))) continue;
                saved.Add((co, fi.GetValue(co)!));
                fi.SetValue(co, UnitValues.FromDouble(fi.FieldType, 0.0));
            }
        }
        var paRoster = new PriceOfBread.Runner.NationRoster(sim.Nations);   // (2215) 国は個体で引く（併合で消えた国より後ろの添字がずれて偽の政変を数えた）
        var prevP = sim.Nations.Select(n0 => n0.World.Polity).ToArray();
        int coups = 0;
        for (int q = 0; q < Coefficients.GameQuarters; q++)
        {
            sim.StepQuarter();
            coups += paRoster.CountPolityChanges(sim.Nations, prevP);
        }
        if (fi is not null) foreach (var (co, v) in saved) fi.SetValue(co, v);   // 復元（共有キャッシュ対策）
        return coups;   // 建国スポーンの新国家は開始時集合の外＝数えない（全走行で同一規約＝比較は公平）
    }
    int paBase = PaRun(null);
    System.Console.WriteLine($"政治アブレーション（seed{paSeed}・開始{WorldData.Nations().Length}カ国・各主フラグ=0での総政変）");
    System.Console.WriteLine($"  基準（現行値）: 総政変{paBase}回");
    foreach (var f in paFlags)
    {
        int nCoups = PaRun(f);
        System.Console.WriteLine($"  {f}=0: 総政変{nCoups}回（Δ{nCoups - paBase:+0;-0;0}）");
    }
    return;
}

// === 完全な1ゲームの年代記（日付つきイベント＋10年ごと順位）： dotnet run -- chronicle [seed] ===
// WorldData の全ロスター×Coefficients.GameQuarters（1783年起点）を1試合プレイし、順位変動・政変・法律変更・戦争・恐慌を yyyymmdd で記録する。
// 日付はUI(GameViewModel)と同一規約：四半期境界＝各年の 01/04/07/10 月 1日。恐慌の定義もUIと同じ World.GdpPcDrawdown（1人あたり・閾値は SelfPlayMatch の1組＝>20%入り/<8%脱出/>25%大恐慌）。★2026-09-26 是正（fis-24）：旧は総額の World.GdpDrawdown を読みながら「UIと同じ」と書いていた
if (args.Length > 0 && args[0] == "chronicle")
{
    ulong seed = args.Length > 1 && ulong.TryParse(args[1], out var s) ? s : 1789UL;
    NationConfig[] cc = WorldData.Nations();
    var m = new MultiNationSim(cc, seed, _ => new UtilityAgent());
    // --zero A,B,… ＝指定係数を全国で0に（1項目1バッチの項目別帰属用。politics-ablationと同じ重複排除書き）
    int zi = System.Array.IndexOf(args, "--zero");
    if (zi >= 0 && zi + 1 < args.Length)
        foreach (var flag in args[zi + 1].Split(','))
        {
            var fi = typeof(Coefficients).GetField(flag) ?? throw new System.InvalidOperationException($"係数 {flag} が見つからない");
            var done = new List<Coefficients>();
            foreach (var n0 in m.Nations)
            {
                var co = n0.World.Coef;
                if (co is null || done.Exists(x => ReferenceEquals(x, co))) continue;
                done.Add(co); fi.SetValue(co, UnitValues.FromDouble(fi.FieldType, 0.0));   // ★(248) 専用の値型の係数も0にできる
            }
        }
    m.StartWarmup();   // ★2026-09-07：selfplay-batch/popprobe と同じ助走を通す＝「年代記の世界」を帯の世界と一致させる（旧＝助走なし＝英の領土崩壊が年代記に出ず、popprobe（州31→1）と食い違った＝計器の構築時バグ）（--zero の後＝ゼロ化した係数で助走する）
    int N = m.Nations.Count;
    int Q = Coefficients.GameQuarters;   // 全長＝668四半期＝167年（1783→1950・1950延長2026-09-21）

    string SufJa(Suffrage x) => x switch { Suffrage.None => "参政権なし", Suffrage.Census => "制限選挙", Suffrage.AdultMale => "男子普通選挙", Suffrage.Universal => "普通選挙", _ => x.ToString() };
    string CensJa(CensorshipLaw x) => x switch { CensorshipLaw.StatePressOnly => "国家統制報道", CensorshipLaw.Censorship => "検閲", CensorshipLaw.FreePress => "自由報道", _ => x.ToString() };
    string EduJa(EducationLaw x) => x switch { EducationLaw.Religious => "宗教教育", EducationLaw.Public => "公教育", EducationLaw.Compulsory => "義務教育", _ => x.ToString() };
    string UnionJa(LaborUnionLaw x) => x switch { LaborUnionLaw.Illegal => "組合非合法", LaborUnionLaw.Controlled => "組合官許", LaborUnionLaw.Tolerated => "組合容認", _ => x.ToString() };
    string WhJa(WorkHours x) => x switch { WorkHours.Eight => "8時間労働", WorkHours.Ten => "10時間労働", WorkHours.Twelve => "12時間労働", WorkHours.Unlimited => "労働時間無制限", _ => x.ToString() };
    string RefJa(ReformLevel x) => x switch { ReformLevel.None => "なし", ReformLevel.Limited => "限定", ReformLevel.Full => "全面", _ => x.ToString() };
    string WomenJa(WomenRightsLaw x) => x switch { WomenRightsLaw.None => "なし", WomenRightsLaw.Property => "財産権", WomenRightsLaw.Education => "教育権", WomenRightsLaw.Suffrage => "選挙権", _ => x.ToString() };   // ★統合法（2026-08-10）
    // 四半期c（1..Q）完了時点のUI日付：t=90c日 → 1783+t/360年, 月=01/04/07/10。c=0は開始(1783/01/01)。
    string Date(int c) { int year = 1783 + c / 4; int mm = c % 4; int month = mm == 0 ? 1 : mm == 1 ? 4 : mm == 2 ? 7 : 10; return $"{year:D4}{month:D2}01"; }
    var roster = new PriceOfBread.Runner.NationRoster(m.Nations);   // (2215) 開始時の国を個体で持つ＝併合で消えた国より後ろの添字がずれても隣と比べない
    string Name(int i) => roster.Name(i);

    var events = new List<(int c, string date, string nation, string cat, string text)>();
    void Ev(int c, int i, string cat, string text) => events.Add((c, Date(c), i >= 0 ? Name(i) : "—", cat, text));

    // 前回値（エッジ検出）
    var pPol = m.Nations.Select(n => n.World.Polity).ToArray();
    var pDef = new bool[N];
    // ★計器2026-09-08：戦争経路の内戦・分離戦を**戦争オブジェクト単位**で数える（ラッチboolの置き換え）＋国の出入りを建国/消滅で別に数える。
    var seenCivilWars = new HashSet<War>();
    int civilWarCount = 0, secWarCount = 0, birthCount = 0, deathCount = 0, maxRebelNations = 0;
    var foundingRegionCounts = new List<int>();
    var aliveNations = new HashSet<Simulation>(m.Nations);
    var rebelNations = new HashSet<Simulation>();
    var pSuf = m.Nations.Select(n => n.World.Suffrage).ToArray();
    var pCens = m.Nations.Select(n => n.World.Censorship).ToArray();
    var pWH = m.Nations.Select(n => n.World.WorkHours).ToArray();
    var pEdu = m.Nations.Select(n => n.World.EducationLaw).ToArray();
    var pUnion = m.Nations.Select(n => n.World.LaborUnion).ToArray();
    var pCorn = m.Nations.Select(n => n.World.CornLaws).ToArray();
    var pSerf = m.Nations.Select(n => n.World.SerfEmancipation).ToArray();
    var pLand = m.Nations.Select(n => n.World.LandReform).ToArray();
    var pWomen = m.Nations.Select(n => n.World.WomenRights).ToArray();   // ★女性の権利の梯子（統合法・2026-08-10）＝旧・財産権/参政権の2系列を1本へ
    var pConsc = m.Nations.Select(n => n.World.ConscriptionLaw).ToArray();   // ★2026-08-18：親軍法の撤去＝年表の軍事立法は徴兵法のエッジで追う
    var pGold = m.Nations.Select(n => n.World.OnGoldStandard).ToArray();
    // 恐慌エピソード（UIと同じ World.GdpPcDrawdown：>20%入り/<8%脱出・助走12Q以降）
    var inDep = new bool[N]; var depEnterC = new int[N]; var depDepth = new double[N]; var depTroughC = new int[N];
    var depCount = new int[N]; var depMaxDepth = new double[N]; var polChanges = new int[N];
    int greatDepTotal = 0, depTotal = 0;
    var pFamine = new bool[N]; var pHeat = new bool[N]; var pAust = new bool[N];
    var pDeval = m.Nations.Select(n => n.World.TreasuryLedger[(int)TreasuryCat.Devalue]).ToArray();   // 国庫の台帳の切り下げ（累積）＝前の四半期の値（累積の記憶は薄れて小さな切り下げを落とす）
    var lastDevalC = new int[N]; for (int i = 0; i < N; i++) lastDevalC[i] = -10;   // 通貨切り下げの間引き（スパイラルを年1回に）
    int prevLog = m.Diplomacy.Log.Count;

    // 順位スナップショット：表示時に最終値を読まないよう、各時点のスコア・政体・工業化を退避する
    var snaps = new List<(int year, List<(int idx, double score, Polity pol, double ind)> rows)>();
    void Snap(int c) { var rows = Enumerable.Range(0, N).Where(i => roster.Alive(i, m.Nations)).Select(i => { var w = roster.At(i).World; return (idx: i, score: NationalScore.Of(w), pol: w.Polity, ind: w.Region.TotalIndustrialization); }).OrderByDescending(r => r.score).ToList(); snaps.Add((1783 + c / 4, rows)); }
    Snap(0);

    void CloseDep(int i, int c, bool ongoing)
    {
        bool great = depDepth[i] > SelfPlayMatch.GreatDepressionDrawdown;
        if (great) greatDepTotal++;
        depTotal++; depCount[i]++; depMaxDepth[i] = Math.Max(depMaxDepth[i], depDepth[i]);
        string span = ongoing ? $"{Date(depTroughC[i])}底・終局まで継続" : $"{Date(depTroughC[i])}底・{Date(c)}回復・{(c - depEnterC[i]) / 4.0:F1}年";
        Ev(depEnterC[i], i, "恐慌", $"{(great ? "大恐慌" : "景気後退")}入り（最大ドローダウン {depDepth[i]:P0}・{span}）");
        inDep[i] = false;
    }

    // 機能5-②-1/④-4（2026-07-28）診断：多正面の分布（同一四半期の交戦戦争数/国）・大戦（同一の敵に3カ国以上が同時交戦）の初回年と回数
    var frontsDist = new int[8];
    int greatWarFirstYear = 0, greatWarQuarters = 0;

    for (int q = 0; q < Q; q++)
    {
        m.StepQuarter();
        int c = q + 1;
        {
            var nowNations = new HashSet<Simulation>(m.Nations);
            foreach (var nn in m.Nations)
                if (aliveNations.Add(nn))
                {
                    birthCount++; roster.AddBorn(nn);
                    foundingRegionCounts.Add(nn.World.Regions.Count);   // ★段7の受け入れ基準＝建国時の州数
                    if (nn.World.SelfPower is { } np)
                        foreach (var war in m.Diplomacy.Wars)
                            if (war.CivilWarParent is not null && war.CivilWarParent != np && (war.A == np || war.B == np)) { rebelNations.Add(nn); break; }
                }
            deathCount += aliveNations.RemoveWhere(x => !nowNations.Contains(x));
            rebelNations.RemoveWhere(x => !nowNations.Contains(x));
            if (rebelNations.Count > maxRebelNations) maxRebelNations = rebelNations.Count;
        }
        {
            var frontsBy = new Dictionary<PriceOfBread.SimCore.Power, int>();
            foreach (var war in m.Diplomacy.Wars)
            {
                frontsBy[war.A] = frontsBy.GetValueOrDefault(war.A) + 1;
                frontsBy[war.B] = frontsBy.GetValueOrDefault(war.B) + 1;
            }
            foreach (var kv in frontsBy) frontsDist[Math.Min(kv.Value, 7)]++;
            bool greatWarNow = frontsBy.Any(kv => kv.Value >= 3);   // 同一の敵に3カ国以上＝その敵のfronts≥3
            if (greatWarNow) { greatWarQuarters++; if (greatWarFirstYear == 0) greatWarFirstYear = 1783 + c / 4; }
        }
        // ⚠計器の是正2026-09-08：分離戦の検知は `w.HadSecession`（**一度立つと二度と落ちないラッチbool**）だったので、
        //   同四半期に13カ国が独立しても1行しか出ず、2度目以降の分離戦は永久に印字されなかった。
        //   戦争オブジェクトの同一性で数える＝**戦争1本につき必ず1行**（同時多発がそのまま並ぶ）。
        foreach (var war in m.Diplomacy.Wars)
        {
            if (war.CivilWarParent is null || !seenCivilWars.Add(war)) continue;
            var rebelP = war.A == war.CivilWarParent ? war.B : war.A;
            int pIdx = Enumerable.Range(0, roster.Count).FirstOrDefault(k => roster.Alive(k, m.Nations) && roster.At(k).World.SelfPower == war.CivilWarParent, -1);
            if (war.CivilWarSecession) { secWarCount++; Ev(c, pIdx, "内戦", $"分離独立戦争が勃発（{rebelP.Name}）"); }
            else { civilWarCount++; Ev(c, pIdx, "内戦", $"内戦が勃発（{rebelP.Name}が立った・{war.CivilWarPolity}）"); }
        }
        // 共有外交ログの差分（開戦・講和・独立・運河・疫病・鉱山枯渇・凶作）を日付つきで取り込む
        for (int li = prevLog; li < m.Diplomacy.Log.Count; li++)
        {
            string line = m.Diplomacy.Log[li];
            if (line.Contains("凶作")) continue;   // 飢饉エッジ（per国）で計上するため外交ログ側の凶作は重複として除外
            // ⚠計器の是正2026-09-08：内戦（DeclareCivilWar のログ）は「開戦」も「講和」も含まないので**外交**へ、
            //   分離独立戦争は「独立」を含むので**植民地**へ落ちていた＝年代記の内戦欄が空になる原因のひとつ。内戦の判定を先に置く。
            string cat = line.Contains("内戦") || line.Contains("分離独立戦争") || line.Contains("再統一") || line.Contains("再併合") ? "内戦"
                : line.Contains("開戦") || line.Contains("講和") ? "戦争"
                : line.Contains("独立") ? "植民地" : line.Contains("運河") ? "インフラ"
                : line.Contains("疫病") ? "疫病" : line.Contains("鉱山") ? "資源" : "外交";
            events.Add((c, Date(c), "—", cat, line));
        }
        prevLog = m.Diplomacy.Log.Count;

        for (int i = 0; i < N; i++)
        {
            if (!roster.Alive(i, m.Nations)) continue;   // (2215) 消えた国は比べをやめる
            var w = roster.At(i).World;
            if (w.Polity != pPol[i]) { Ev(c, i, "政変", $"{PolJa(pPol[i])} → {PolJa(w.Polity)}"); pPol[i] = w.Polity; polChanges[i]++; }
            // （旧経路の内戦〔CivilWarYears＝首都の政変〕の行は 2026-09-28 処理の一元化 段2 束3 で削除＝首都の蜂起も戦争の形＝上の戦争走査が1本で拾う）
            if (w.HadSovereignDefault && !pDef[i]) Ev(c, i, "財政", "国家デフォルト（債務不履行）"); pDef[i] = w.HadSovereignDefault;
            // 法律変更（離散法のみ。関税は連続値のため除外）
            if (w.Suffrage != pSuf[i]) { Ev(c, i, "法律", $"参政権：{SufJa(pSuf[i])} → {SufJa(w.Suffrage)}"); pSuf[i] = w.Suffrage; }
            if (w.Censorship != pCens[i]) { Ev(c, i, "法律", $"報道：{CensJa(pCens[i])} → {CensJa(w.Censorship)}"); pCens[i] = w.Censorship; }
            if (w.WorkHours != pWH[i]) { Ev(c, i, "法律", $"労働時間：{WhJa(pWH[i])} → {WhJa(w.WorkHours)}"); pWH[i] = w.WorkHours; }
            if (w.EducationLaw != pEdu[i]) { Ev(c, i, "法律", $"教育：{EduJa(pEdu[i])} → {EduJa(w.EducationLaw)}"); pEdu[i] = w.EducationLaw; }
            if (w.LaborUnion != pUnion[i]) { Ev(c, i, "法律", $"労働組合：{UnionJa(pUnion[i])} → {UnionJa(w.LaborUnion)}"); pUnion[i] = w.LaborUnion; }
            if (w.CornLaws != pCorn[i]) { Ev(c, i, "法律", $"穀物法：{RefJa(pCorn[i])} → {RefJa(w.CornLaws)}"); pCorn[i] = w.CornLaws; }
            if (w.SerfEmancipation != pSerf[i]) { Ev(c, i, "法律", $"農奴解放：{RefJa(pSerf[i])} → {RefJa(w.SerfEmancipation)}"); pSerf[i] = w.SerfEmancipation; }
            if (w.LandReform != pLand[i]) { Ev(c, i, "法律", $"土地改革：{RefJa(pLand[i])} → {RefJa(w.LandReform)}"); pLand[i] = w.LandReform; }
            if (w.WomenRights != pWomen[i]) { Ev(c, i, "法律", $"女性の権利：{WomenJa(pWomen[i])} → {WomenJa(w.WomenRights)}"); pWomen[i] = w.WomenRights; }
            if (w.ConscriptionLaw != pConsc[i]) { Ev(c, i, "法律", $"徴兵：{pConsc[i]} → {w.ConscriptionLaw}"); pConsc[i] = w.ConscriptionLaw; }
            if (w.OnGoldStandard != pGold[i]) { Ev(c, i, "法律", w.OnGoldStandard ? "金本位制に加入" : "金本位制を離脱（兌換停止）"); pGold[i] = w.OnGoldStandard; }
            // 恐慌（UIと同じ物差しと閾値＝1人あたり・SelfPlayMatch の1組）
            double dd = w.GdpPcDrawdown.Value;
            if (c > 12)
            {
                if (!inDep[i] && dd > SelfPlayMatch.DepressionEnterDrawdown) { inDep[i] = true; depEnterC[i] = c; depDepth[i] = dd; depTroughC[i] = c; }
                else if (inDep[i]) { if (dd > depDepth[i]) { depDepth[i] = dd; depTroughC[i] = c; } if (dd < SelfPlayMatch.DepressionExitDrawdown) CloseDep(i, c, false); }
            }
            bool famine = w.HarvestFactor < 0.80; if (famine && !pFamine[i]) Ev(c, i, "飢饉", $"飢饉（不作 {w.HarvestFactor:P0}）"); pFamine[i] = famine;
            bool heat = w.FinancialHeat > 0.85; if (heat && !pHeat[i]) Ev(c, i, "金融", $"信用過熱（与信 {w.FinancialHeat:P0}）"); pHeat[i] = heat;
            bool aust = w.AusterityIntensity > 0.01;
            if (aust && !pAust[i]) Ev(c, i, "財政", "緊縮財政に突入"); else if (!aust && pAust[i]) Ev(c, i, "財政", "緊縮財政を脱出");
            pAust[i] = aust;
            double devLed = w.TreasuryLedger[(int)TreasuryCat.Devalue];
            if (PriceOfBread.Runner.PlayFacts.DevalueStep(pDeval[i], devLed)) { if (c - lastDevalC[i] >= 4) { Ev(c, i, "財政", "通貨切り下げ（債務不履行）"); lastDevalC[i] = c; } } pDeval[i] = devLed;   // 間引き（4 四半期に 1 行）は表示の都合＝件数の判定ではない
        }
        if (c % 40 == 0) Snap(c);
    }
    for (int i = 0; i < N; i++) if (inDep[i]) CloseDep(i, Q, true);   // 終局時に継続中の恐慌を記録
    if (snaps[^1].year != 1783 + Q / 4) Snap(Q);

    // ===== 出力 =====
    Console.WriteLine($"# Price of Bread 完全プレイ年代記　seed {seed}　{N}カ国×{Q / 4}年（1783–{1783 + Q / 4}）\n");

    // 1) 10年ごとの国力ランキング（順位変動つき）
    Console.WriteLine("## 1. 10年ごとの国力ランキング（カッコ内＝前回からの順位変動）");
    var prevRank = new Dictionary<int, int>();
    foreach (var (year, rows) in snaps)
    {
        Console.WriteLine($"\n### {year}年");
        for (int r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            string mv = prevRank.TryGetValue(row.idx, out var pr) ? (pr == r ? "→" : pr > r ? $"↑{pr - r}" : $"↓{r - pr}") : "—";
            Console.WriteLine($"  {r + 1,2}. {Name(row.idx),-8} スコア{row.score,5:F0}　{PolJa(row.pol),-10}　工業化{row.ind,4:F2}　({mv})");
        }
        prevRank = new Dictionary<int, int>(); for (int r = 0; r < rows.Count; r++) prevRank[rows[r].idx] = r;
    }

    // 2) 全イベント年表
    Console.WriteLine("\n## 2. 年表：重要イベント（yyyymmdd 順）");
    foreach (var e in events.OrderBy(e => e.c).ThenBy(e => e.cat, StringComparer.Ordinal))
        Console.WriteLine(e.nation == "—" ? $"{e.date}  [{e.cat}] {e.text}" : $"{e.date}  [{e.cat}] {e.nation}：{e.text}");

    // 3) 戦争サマリー
    int opens = m.Diplomacy.Log.Count(l => l.Contains("開戦"));
    int decisivePeace = m.Diplomacy.Log.Count(l => l.Contains("講和") && !l.Contains("白紙"));
    int whitePeace = m.Diplomacy.Log.Count(l => l.Contains("白紙で講和"));
    Console.WriteLine($"\n## 3. 戦争サマリー　開戦{opens}回／決定的講和{decisivePeace}・白紙講和{whitePeace}・独立{m.Diplomacy.Log.Count(l => l.Contains("独立"))}回");
    int civilWars = m.Nations.Count(n => n.World.HadCivilWar), secs = m.Nations.Count(n => n.World.HadSecession);
    // C-高1完成検証（2026-07-25）：下賜（欽定憲法＝上からの改革でPC床を与えた回数）の実測＝発生国数と総回数
    int grantNations = m.Nations.Count(n => n.World.ReformGrantCount > 0), grantTotal = m.Nations.Sum(n => n.World.ReformGrantCount);
    Console.WriteLine($"内戦を経験：{civilWars}カ国／分離戦：{secs}カ国／国家デフォルト：{m.Nations.Count(n => n.World.HadSovereignDefault)}カ国／下賜（欽定憲法）：{grantNations}カ国・計{grantTotal}回");
    // 02断線走査2026-07-28：F3の当初目的（清1850年代に太平天国様のクラスタが出るか）をバッチ集計に出す＝Diplomacy.Logの目視から解放
    Console.WriteLine($"組織運動の内乱（F3b）：{m.Nations.Sum(n => n.World.FactionRevolts)}回／変異（F3a・千年王国の旗）：{m.Nations.Sum(n => n.World.FactionMutations)}回");
    // ★計器2026-09-08（F3b蜂起doc §5 段1）：件数（国数でなく**事象の数**）・国の出入り・同時に立っている反乱国の最大数・建国時の州数。
    Console.WriteLine($"内戦の勃発（戦争経路）：{civilWarCount}件／分離独立戦争：{secWarCount}件／同時に立っている反乱国の最大数：{maxRebelNations}");
    Console.WriteLine($"国の出入り：建国{birthCount}回・消滅{deathCount}回（初期{N}→終局{m.Nations.Count}）／建国時の州数：" +
        (foundingRegionCounts.Count > 0 ? $"1州 {foundingRegionCounts.Count(x => x == 1)}回・2州以上 {foundingRegionCounts.Count(x => x > 1)}回・最大 {foundingRegionCounts.Max()}州" : "建国なし"));
    Console.WriteLine($"F1 州一揆：鎮圧{m.Diplomacy.Log.Count(l => l.Contains("一揆を鎮圧"))}回・譲歩{m.Diplomacy.Log.Count(l => l.Contains("一揆に譲歩"))}回");
    // 機能5-②-1/④-4（2026-07-28）：多正面の分布（国×四半期の延べ）＋大戦（同一の敵に3カ国以上が同時交戦）の初回年・延べ四半期数
    Console.WriteLine($"多正面分布（戦争数:延べ国四半期）　1:{frontsDist[1]}　2:{frontsDist[2]}　3:{frontsDist[3]}　4+:{frontsDist[4] + frontsDist[5] + frontsDist[6] + frontsDist[7]}");
    Console.WriteLine($"大戦（同一の敵へ3カ国以上）：{(greatWarFirstYear > 0 ? $"初回{greatWarFirstYear}年・延べ{greatWarQuarters}四半期" : "発生なし")}");

    // 4) 恐慌サマリー（国別・回数と深さ）
    Console.WriteLine($"\n## 4. 恐慌サマリー（国別・回数と最大の深さ）　総計{depTotal}回（うち大恐慌{greatDepTotal}回）");
    for (int i = 0; i < N; i++)
        Console.WriteLine($"  {Name(i),-8} 恐慌{depCount[i]}回　最大ドローダウン{depMaxDepth[i],5:P0}　政変{polChanges[i]}回");

    // 5) 最終順位と1783→終局の順位変動
    Console.WriteLine($"\n## 5. 最終順位（{1783 + Q / 4}）と建国（1783）からの順位変動");
    var start = snaps[0].rows; var startRank = new Dictionary<int, int>(); for (int r = 0; r < start.Count; r++) startRank[start[r].idx] = r;
    var final = Enumerable.Range(0, N).Where(i => roster.Alive(i, m.Nations)).OrderByDescending(i => NationalScore.Of(roster.At(i).World)).ToList();
    for (int r = 0; r < final.Count; r++)
    {
        int i = final[r]; var w = roster.At(i).World; int sr = startRank[i];
        string mv = sr == r ? "→" : sr > r ? $"↑{sr - r}" : $"↓{r - sr}";
        Console.WriteLine($"  {r + 1,2}. {Name(i),-8} スコア{NationalScore.Of(w),5:F0}　{PolJa(w.Polity),-10}　工業化{w.Region.TotalIndustrialization,4:F2}　人口{w.TotalPopulation / 1000.0,5:F1}M　植民地{w.SelfPower?.Colonies ?? 0,2}　（1783は{sr + 1}位 {mv}）");
    }
    return;
}

// （貨幣保存の漏れ探し drift は 2026-09-26 に削除＝鋳造と不換発行の項を欠き鋳造のある世界で偽の漏れを報告した・leakhunt が同じ役を持つ・fis-19）


// === バッチ自己対戦： dotnet run -- selfplay-batch [N] ===
if (args.Length > 0 && args[0] == "selfplay-batch")
{
    int n = ArgInt(args, 1, 30);
    double? ir = ArgDouble(args, 2, null);   // 任意：初期金利の上書き（信用バブル感度の実験）
    int par = ArgInt(args, 3, 0);            // 任意：並列度の明示（0=既定のOOMガード値clamp(コア数,2,max(2,N))。RAM余裕機で 8〜10 等へ＝結果はビット一致）
    ulong seedBase = ArgUlong(args, 4, 1UL); // ★任意（2026-08-14）：シード起点。11 で seeds 11..11+N-1＝**同一ソースのノイズ床**を測る（既定1＝従来）
    int gqArg = ArgInt(args, 5, 0);          // ★任意（2026-08-30・測定高速化）：四半期数の上書き。探索は 300（1858年まで＝半分の時間）・受け入れは既定 GameQuarters。
                                             //   ⚠300Q の帯は全長の帯と別の物差し（後期次元＝航空/WWI が無測定・断面数も減る）＝同じ長さの腕同士でだけ比較する
    int gq = gqArg > 0 ? gqArg : PriceOfBread.SimCore.Coefficients.GameQuarters;
    var costSys0 = CostSys.Snap();   // ★計算量の測り（2026-09-30）：系の稼働（負荷の記録）の始点
    // ★2026-10-17（開発の高速化・ビット恒等）：試合と集計を分けた＝POB_FIRST5_OUT があれば、同じ走りの先頭5試合（seeds 1..5）の報告も書く
    //   （各試合は独立＝selfplay-batch 5 と同じ報告。5種の成績表のためにもう1本バッチを回さなくてよい）。
    var matches = SelfPlayMatch.RunMatches(n, gq, ir, par > 0 ? par : null, seedBase);
    var bAll = SelfPlayMatch.Summarize(matches, gq);
    // ★計算量の測り（2026-09-30 作者裁定「計算量の予算」）＝帯の報告とは**別のファイル**（POB_COST_OUT・measure.sh が <出力>.cost を渡す）。
    //   ⚠報告の本体には1文字も足さない＝恒等の検証（報告の全行バイト一致）を壊さない（CPU 秒は時刻と負荷で揺れる・件数は軌道で動く）。
    if (Environment.GetEnvironmentVariable("POB_COST_OUT") is { Length: > 0 } costOut)
        File.WriteAllText(costOut, CostSys.Report(bAll, costSys0, seedBase, gq));
    int Report(BatchSummary b, string basePath)
    {
    Console.WriteLine($"=== バッチ自己対戦 seeds {seedBase}..{seedBase + (ulong)b.N - 1}（各{gq}四半期{(ir is { } v ? $"・金利{v:F2}" : "")}）===");
    if (PriceOfBread.SimCore.Coefficients.OverrideSummary() is { Length: > 0 } ov)
        Console.WriteLine($"★係数の上書き（POB_COEF）: {ov}");   // 走行条件の名乗り＝ヘッダーを突き合わせてから数字を読む
    if (PriceOfBread.SimCore.Pop.Layout.Bands != 11)
        Console.WriteLine($"★年齢の層の数（POB_AGE_BANDS）: {PriceOfBread.SimCore.Pop.Layout.Bands}");   // (478) 11層（既定）では出さない＝既定の報告は1バイトも変わらない
    Console.WriteLine($"破綻（未完走）: {b.Breakdowns}/{b.N}");
    Console.WriteLine($"平均 首位確定: Q{b.AvgDecisionQuarter:F0}/{gq}    平均首位交代: {b.AvgLeadChanges:F1}回");
    Console.WriteLine($"デッドロック発生: {b.Deadlocks}/{b.N}    終盤決着(最終1割の四半期): {b.LateDecisions}/{b.N}    異常総数: {b.TotalAnomalies}");   // #135（2026-07-25）：終盤までもつれるのはバランス目標（独走不可）の達成＝病理でない（Round2で異常から除外済み）＝ラベルも情報系へ
    Console.WriteLine($"ハーネス不合格を含む試合: {b.HarnessFailMatches}/{b.N}");
    Console.WriteLine($"恐慌統計: 平均最大ドローダウン {b.AvgMaxDrawdown * 100:F1}%　大恐慌(25%超)を含む試合 {b.GreatDepressionMatches}/{b.N}　平均恐慌回数 {b.AvgDepressionEpisodes:F1}");
    // ★史実基準（2026-08-22・作者指摘）：61カ国合算は史実に対応物がない診断値。史実（Maddison系）と比較できるのは大国8の切り口だけ＝
    //   実質GDPの−20%級は大国8で計5〜7回/1783-1934（ほぼ全て大戦・大恐慌型＝1783-1913の平時はほぼ0）・最大DDは露のWWI+内戦≈40%が上限。
    Console.WriteLine($"恐慌統計（大国8・1人あたり実質GDP・史実比較用）: エピソード {b.AvgMajorDepressionEpisodes:F1}/試合（史実参照 5〜7）　最大DD {b.MaxMajorDrawdown * 100:F1}%（史実参照 ≤40%・平時≤15%）{(b.MaxMajorDdNote.Length > 0 ? $"　出所 {b.MaxMajorDdNote}" : "")}");
    Console.WriteLine($"恐慌の原因: 信用過熱先行 {b.OverheatShare * 100:F0}%　不作先行 {b.HarvestShare * 100:F0}%（残りは複合/その他）");
    Console.WriteLine($"金本位の強制離脱（兌換停止）: 総{b.GoldSuspensions}回（うちカバー率割れ {b.GoldCoverSuspensions}回）・発生試合 {b.GoldSuspensionMatches}/{b.N}");   // GoldCoverMin有効化2026-07-10
    Console.WriteLine($"国家の出入り: 生まれた国 {b.BornNations}　消えた国 {b.RemovedNations}　変名（統一/formable） {b.Formations}回　内戦分裂 {b.CivilWarSplits}回");
    if (b.WorldOutputMeans is { Count: > 0 } wom)   // (2239) 世界の実質の産出＝その年末に居る全ての国の和（参照価格換算の年額）・届いた種の平均
        Console.WriteLine($"世界の実質の産出（参照価格換算の年額・全ての国の和・種の平均）: " + string.Join("　", wom.Select(o => $"{o.Year}年末 {o.Output:F0}（{o.Seeds}種）")));
    Console.WriteLine($"選挙（E0計器）: 1試合あたり総選挙 {b.AvgElections:F0}回（全61カ国計）　平均間隔 {b.AvgElectionIntervalQ:F1}四半期（史実英1832-1914＝約15.6Q）");
    // ★(186) 計器の分母（申し送り vb#10）＝史実の側も同じ6国の平均（HistoricalReference.TradeOpenness1913＝1913 年・旧＝英1国の約40% と比べていた）。⚠ シミュの値は終局（1950年）の断面の種の平均＝桁の判定は計器（(245) から標準の計器の nation 表＝`ng.sh` の `an_trade186`・旧の注入 inj_t186 は消した）の10年の窓×種の中央で読む（実装ログ (186)(245)）。
    double tradeRef = SelfPlayMatch.MajorsTradeGdpRef1913();
    Console.WriteLine($"貿易（復活計器）: 6大国の終局 貿易/GDP 平均 {b.AvgTradeGdpMajors:P2}（史実＝同じ6国の1913年の平均 {tradeRef:P1}・比 {(tradeRef > 0 ? b.AvgTradeGdpMajors / tradeRef : 0):F3}）");
    Console.WriteLine("\n勝者分布:");
    foreach (var (nation, wins) in b.WinnerCounts) Console.WriteLine($"  {nation,-10} {wins,2} 勝");
    int polTot = b.PolityDistribution.Sum(x => x.Count);
    Console.WriteLine($"\n最終政体の分布（全{polTot}国×seed）:");
    foreach (var (pol, cnt) in b.PolityDistribution) Console.WriteLine($"  {pol,-24} {cnt,4}  ({100.0 * cnt / Math.Max(1, polTot),4:F1}%)");
    Console.WriteLine($"\n政体の出現プレイ数（{b.N}プレイ中・1国以上で採用＝要望4「希少政体も1/10」）:");
    foreach (var (pol, plays) in b.PolityPlayCount) Console.WriteLine($"  {pol,-24} {plays,3}/{b.N} プレイ");
    Console.WriteLine("\n法の多様性（全国×seed の最終法。最頻値シェアが低いほど多様＝目標5）:");
    foreach (var (axis, maxShare, dist) in b.LawDiversity ?? []) Console.WriteLine($"  {axis,-6} 最頻{maxShare:P0}: {dist}");
    PrintFidelity(b);   // 史実忠実度（新較正基準2026-07-09）＝バッチ出力へ統合（単独表示は fidelity コマンド）
    // ★海軍力の順位（2026-08-01・作者裁定「海軍の強さは測定するべき」）：1914断面の上位。報告のみ・合否には使わない。
    // ★史実の物差し＝1914年の主力艦保有は 英 ≫ 独 > 米 > 仏 ≒ 日 ≒ 露 ≒ 墺。**英が1位でなければ「富で海軍を持つ」が出ていない。**
    if (b.NavalRanking is { Count: > 0 } nav)
    {
        Console.WriteLine($"\n海軍力の順位（1914断面・艦の在庫×段の効き×乗員の充足×海の熟練）: {string.Join("　", nav.Take(8).Select((x, i) => $"{i + 1}位 {x.Nation} {x.Naval:F1}"))}");
        // ★艦の強さの値の順位（2026-08-01 段A の計器・(189) 艦の強さの値＝隻数×建造費×段の乗数の和）。**史実では英が圧倒的1位**。
        var fleet = nav.OrderByDescending(x => x.Land).Take(8).ToList();
        Console.WriteLine($"艦の強さの値の順位（同断面）: {string.Join("　", fleet.Select((x, i) => $"{i + 1}位 {x.Nation} {x.Land:F0}"))}");
    }
    // 同一ペアの再戦（2026-08-01）：作者指摘「同じ国が繰り返し開戦するのは不具合」を数で見る窓。合否には使わない（報告のみ）。
    Console.WriteLine($"\n同一ペアの再戦: 平均 最多{b.AvgWarMaxRepeat:F1}回 ／ 3回以上戦ったペア {b.AvgWarPairsGe3:F1}組 ／ 交戦ペア {b.AvgWarPairs:F1}組" +
        (string.IsNullOrEmpty(b.WarWorstPair) ? "" : $"　最悪: {b.WarWorstPair}"));
    Console.WriteLine($"列強の介入: 撃てる局面 平均{b.AvgInterveneChances:F1} ／ 調停の提案 {b.AvgPeaceOffers:F1}回（白紙講和 {b.AvgPeaceBlank:F1}・拒否 {b.AvgPeaceRefused:F1}）");
    // 合格しなかった検査の内訳（2026-07-31）：どの検査がどのseedで落ちたかを検査名で畳んで出す。★要注意フラグ（硬性ゲート）とは別欄。
    if (b.HarnessIssueLines is { Count: > 0 } hil)
    {
        Console.WriteLine($"\nハーネスの内訳（合格しなかった検査）:");
        foreach (var line in hil) Console.WriteLine($"  {line}");
    }
    // ★2026-09-03（キューB-08 前段）：同名衝突で旧 Colony 型へ落ちた件数。**0 が続けば** Colony 型と旧経路を撤去してよい根拠になる。
    // ★2026-09-03（キューA-05）：跳躍ダイジェスト＝1914断面の一致率が見ない「途中の跳躍」。報告専用（合否には使わない）。
    if (b.JumpLines is { Count: > 0 } jl)
    {
        Console.WriteLine("\n跳躍ダイジェスト（順位/政変/人口）:");
        foreach (var line in jl) Console.WriteLine($"  {line}");
    }
    Console.WriteLine($"\n要注意フラグ（{b.Flags.Count}件）:");
    if (b.Flags.Count == 0) Console.WriteLine("  なし");
    else foreach (var f in b.Flags) Console.WriteLine($"  ⚠ {f}");

    // ★★★ゲート0（2026-08-01・最終調整ハーネス設計 §4）＝**合否を持てる器**。
    // ⚠これ以前は「硬性ゲート」は**人間の目視**でしかなく、Runner に Environment.Exit も return 1 も1件も無かった＝
    //   「測定は成功したがゲートは全滅」を自動化から見分けられなかった。
    // ★機械可読の生値（丸めない分子/分母）＋終了コードを出す。人間向けの要約は上にそのまま残す。
    // 許容する不合格率。★0.05 の根拠＝**10シードでは 0/10 だけが合格**（1件で 0.1 > 0.05 ＝赤）＝現行の厳しさを保ちつつ、
    // 96シードでは 4試合まで許す＝「たまたま裾を引いた1〜4試合」で見出しが赤にならない。⚠これは緩和ではなく**標本数への正規化**である。
    const double HarnessFailRateMax = 0.05;
    var gate0 = new List<(string Name, bool Ok, string Value)>
    {
        ("破綻", b.Breakdowns == 0, $"{b.Breakdowns}/{b.N}"),
        ("デッドロック", b.Deadlocks == 0, $"{b.Deadlocks}/{b.N}"),
        ("異常", b.TotalAnomalies == 0, $"{b.TotalAnomalies}件"),
        // ★★「0件」をやめて**率**にする（2026-08-01・96シード化の前提）。
        // ⚠**10シードで0件は96シードで全緑を1ミリも保証しない。** 1試合あたり検査が落ちる確率を p とすると
        //   全緑の確率は (1−p)^N＝p=0.02 でも96シードで14%・p=0.05 なら0.7%。しかも rule of three により
        //   「10シードで0/10」から95%信頼で言えるのは **p ≤ 0.30** までである。
        // ⚠さらに悪いことに、落ちている検査「満足度・最小国」は**全カ国の最小値**（Validation.WorstSat＝Nations.Min）＝
        //   順序統計量の裾なので、**シードを増やすほど構造的に裾を引きやすくなる**。
        // ★このまま96シードへ上げると「何も変えていないのに見出しのゲートが赤になる」＝その後の判断が全部その赤に引きずられる。
        // ★率にすれば標本数に依らず同じ意味になる。10シードでは 0/10 のみが合格＝**現行と同じ厳しさ**（0.1 > 0.05 なので1件で赤）。
        ("ハーネス不合格", b.HarnessFailMatches <= HarnessFailRateMax * b.N,
            $"{b.HarnessFailMatches}/{b.N}（許容≤{HarnessFailRateMax:P0}＝{HarnessFailRateMax * b.N:F1}試合）"),
        ("要注意フラグ", b.Flags.Count == 0, $"{b.Flags.Count}件"),
    };
    Console.WriteLine($"\n=== ゲート0（機械判定・seeds {string.Join(",", Enumerable.Range((int)seedBase, b.N))}）===");
    foreach (var (nm, ok, val) in gate0) Console.WriteLine($"  {(ok ? "緑" : "★赤")} {nm}: {val}");
    // ★忠実度は**丸めない生値**で出す（:P0 では 49.6% と 50.4% がどちらも「50%」になり50%ゲートが原理的に判定不能）。
    // ⚠ 各次元の**参照エントリ数**も並記する＝3件しか定義が無い次元の「57%」は「3カ国中2カ国」でしかない、が読み取れる。
    if (b.Fidelity is { Count: > 0 } fid0)
    {
        Console.WriteLine("  --- 忠実度の生値（分子/分母・丸めなし。★参照エントリ数が小さい次元はゲートに載せない）---");
        void Raw(string dim, IEnumerable<double> vals)
        {
            var l = vals.Where(v => !double.IsNaN(v)).ToList();
            Console.WriteLine(l.Count == 0
                ? $"    {dim}: 参照エントリ0件＝測定不能"
                : $"    {dim}: {l.Sum():F6} / {l.Count} = {(l.Sum() / l.Count):F6}（参照{l.Count}カ国）");
        }
        Raw("政体exact", fid0.Select(f => f.Exact));
        Raw("政体exact(旧ラベル)", fid0.Select(f => f.LabelExact));   // ★2026-08-21：物差し切替の橋＝旧基準を同走で併記（過去測定と比べるのはこちら）
        Raw("政体near", fid0.Select(f => f.Near));
        Raw("法", fid0.Select(f => f.LawMatch));
        Raw("人口", fid0.Select(f => f.PopMatch));
        Raw("列強", fid0.Select(f => f.GreatMatch));
        Raw("経済規模", fid0.Select(f => f.EconMatch));
        Raw("領土・本国", fid0.Select(f => f.HomeMatch));
        Raw("領土・植民地", fid0.Select(f => f.ColonyMatch));
        Raw("貿易開放度", fid0.Select(f => f.TradeMatch));   // ★2026-08-15：1913年(輸出+輸入)/GDPの±50%帯（参照9カ国）
        // ⚠照合できなかった国を明示する（HistoricalReference は照合不能な国を**黙って落とす**＝「参照表の国数のはずが集計はそれより少ない」に気づけない）
        int refCount = HistoricalReference.Table.Length;
        if (fid0.Count != refCount)
            Console.WriteLine($"    ⚠ 照合できた国 {fid0.Count} ／ 参照表 {refCount}（差{refCount - fid0.Count}カ国は変名・建国・未登録のいずれかで**黙って落ちている**）");
    }
    // ★★6次元50%ゲート（2026-08-01・最終調整ハーネス設計 §5-3・裁定①で3値化）。
    // ── なぜ3値なのか（ユーザー裁定2026-08-01・設計書 §0-2）────────────────────────
    //   裁定順序「破綻しない ＞ 正しい挙動 ＞ バランス」を**そのまま終了コードの大小へ写す**。
    //     0 ＝ 硬性ゲート全緑 かつ ゲート対象の全次元が50%以上
    //     1 ＝ 硬性ゲートが赤          ← **差し戻しの理由になる唯一の値**
    //     2 ＝ 硬性ゲート緑・6次元が未達 ← 記録して進む（差し戻しの理由にならない）
    //   ⚠同じ裁定が「帯が悪化しただけでは差し戻さない」と言っている以上、6次元が exit 1 を出してはならない。
    //   ⚠しかし印字のみでは「記録を欠いた採用は認めない」という裁定の後半が機械化されない。3値なら
    //     運用規約が1行で書ける＝「rc==1 で止める、rc==2 は記録して進む」。
    // ⚠国×次元ごとに閾値を掛けない（全カ国×6次元＝多重比較で必ず誰かが落ちる）。次元の集計値で1回だけ判定する。
    bool allGreen = gate0.TrueForAll(g => g.Ok);
    bool dimsOk = true;
    if (b.Fidelity is { Count: > 0 } fidG)
    {
        // 参照エントリが少ない次元はゲートに載せない（報告のみ）。★8の根拠＝8件未満では1カ国の増減が
        // 一致率を12.5%超動かす＝「五分五分(50%)と目標(50%)の距離」を1カ国が跨いでしまい、判定が標本の当たり外れになる。
        // ⚠2026-08-01の参照データ拡充後、これに掛かるのは PopGrowthOk（7件）だけ＝人口次元のみ恒久的に報告のみ（裁定①の条件1）。
        const int MinRefEntriesForGate = 8;
        const double Target = HistoricalReference.DimensionTargetStrict;
        var dims = new (string Name, IEnumerable<double> Vals)[]
        {
            ("政体exact", fidG.Select(f => f.Exact)), ("政体exact(旧ラベル)", fidG.Select(f => f.LabelExact)), ("法", fidG.Select(f => f.LawMatch)),
            ("人口", fidG.Select(f => f.PopMatch)),
            // ★★列強軸は**2つに割る**（2026-08-01）。混ぜた集計値は情報を持たない——「誰も列強にならない」と
            //   常に答える自明な予測器が 47/55＝85.5% を取り、混ぜた実測80.9%はそれを4.6pt**下回っていた**（46:8の不均衡）。
            //   再現率＝史実の列強8カ国が列強になった率（仕様「上位8と史実8の一致5カ国以上」＝62.5%の閾値表現）
            //   特異度＝史実の非列強47カ国が列強にならなかった率（＝**アジア過近代化の直接の計器**）
            //   ⚠ゲートは**低い方**に掛かる（下でそれぞれ独立に判定するので自動的にそうなる）。
            ("列強・再現率", fidG.Where(f => f.GreatExpected).Select(f => f.GreatHit)),
            ("列強・特異度", fidG.Where(f => !f.GreatExpected).Select(f => f.GreatHit)),
            ("経済規模", fidG.Select(f => f.EconMatch)), ("領土・本国", fidG.Select(f => f.HomeMatch)),
            ("領土・植民地", fidG.Select(f => f.ColonyMatch)),
            // ★貿易開放度（2026-08-15・作者承認）：参照9カ国＝ゲート対象。現況≈0%＝既知の未達＝終了コード2の意味は変わらない
            //   （既に他次元が未達）。存在意義＝Search再較正の目的関数が貿易を見る（TradeSpeed等の再導出はこの次元込みで）。
            ("貿易開放度", fidG.Select(f => f.TradeMatch)),
        };
        // ★前回値との差分を必ず併記する（裁定①の条件2）。⚠exit 2 は「未達」であって「悪化」ではないので、
        //   **悪化の検出は差分でしか出せない**。基線は POB_FIDELITY_BASELINE のパス（measure.sh が作業ツリー直下を渡す
        //   ＝隔離スナップショットではなく走行を跨いで残る場所）。⚠毎回上書きする＝常に「直前の走行との差」を意味する。
        // ★基線に走行条件を書く（fis-23・2026-09-26）：旧＝数字だけを書いたので、長さ・シード・係数の上書きの違う腕や、同時に回した別の腕の値と
        //   黙って差を取っていた。1行目に「#条件」（シード・四半期数・係数の上書き・measure.sh が渡す SOURCE-HASH）を書き、読むときに突き合わせる。
        //   条件が食い違えば差を出さない（「前回値なし（条件違い）」）。⚠条件の記録が無い旧い基線は従来どおり差を出す（出力は旧と1字も変わらない）。
        string condKey = $"seeds={seedBase}..{seedBase + (ulong)b.N - 1}・四半期={gq}・上書き={(PriceOfBread.SimCore.Coefficients.OverrideSummary() is { Length: > 0 } ovc ? ovc : "なし")}";
        string condLine = $"#条件\t{condKey}\tSOURCE-HASH={Environment.GetEnvironmentVariable("POB_SOURCE_HASH") ?? "?"}";
        string? prevCond = null;
        var prev = new Dictionary<string, double>();
        if (basePath.Length > 0 && File.Exists(basePath))
            foreach (var ln in File.ReadAllLines(basePath))
            {
                int tab = ln.IndexOf('\t');
                if (ln.StartsWith("#条件\t")) { prevCond = ln[(tab + 1)..]; continue; }
                if (tab > 0 && double.TryParse(ln[(tab + 1)..], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out double pv)) prev[ln[..tab]] = pv;
            }
        bool condMismatch = prevCond is not null && prevCond.Split('\t')[0] != condKey;
        if (condMismatch) prev.Clear();   // 条件違い＝差を取らない（相手が別の物差し）
        var now = new List<string> { condLine };
        Console.WriteLine($"\n=== 6次元{Target:P0}ゲート（★終了コード2＝未達。硬性ゲートの赤(1)とは別の意味）===");
        if (prevCond is not null) Console.WriteLine($"  前回の基線：{prevCond.Replace('\t', '・')}{(condMismatch ? "　⚠条件が違う＝差を出さない" : "")}");
        int gated = 0, passed = 0;
        foreach (var (nm, vals) in dims)
        {
            var l = vals.Where(v => !double.IsNaN(v)).ToList();
            if (l.Count == 0) { Console.WriteLine($"  —  {nm}: 参照エントリ0件＝測定不能"); continue; }
            double rate = l.Sum() / l.Count;
            now.Add($"{nm}\t{rate.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}");
            string delta = prev.TryGetValue(nm, out double p0)
                ? $"　前回比 {(rate - p0) * 100:+0.0;-0.0;±0.0} pt"
                : condMismatch ? "　前回値なし（条件違い）" : "　前回値なし";
            if (l.Count < MinRefEntriesForGate)
            { Console.WriteLine($"  報告 {nm}: {rate:P1}（参照{l.Count}カ国＝{MinRefEntriesForGate}件未満につきゲート外）{delta}"); continue; }
            gated++;
            bool ok = rate >= Target;
            if (ok) passed++; else dimsOk = false;
            Console.WriteLine($"  {(ok ? "合格" : "未達")} {nm}: {rate:P1}（参照{l.Count}カ国）{delta}");
        }
        Console.WriteLine($"  6次元の到達: {passed}/{gated} 次元が{Target:P0}以上");
        // ★人口次元の内訳（2026-08-01・ユーザー要望）。⚠集計値だけだと「全体が下振れした」のか
        //   「境界にいる1〜2カ国が出入りしている」のか区別できない。次に D4 を拡充するとき
        //   「どの国を足せば安定するか」もこの内訳からしか分からない。
        var popRows = fidG.Where(f => !double.IsNaN(f.PopMatch)).ToList();
        if (popRows.Count > 0)
        {
            Console.WriteLine($"  人口次元の内訳（参照{popRows.Count}カ国・1カ国＝{100.0 / popRows.Count:F1}pt。(2244)＝倍率の分母は今持つ州ごと（開幕に自国の州は開幕の人口・ほかの州は持ち込み）・旧定義は領土込みで併記）:");
            foreach (var f in popRows.OrderByDescending(f => f.PopMatch))
                Console.WriteLine($"    {f.PopMatch,6:P0}  {f.Nation}（実測の人口倍率 平均{f.PopGrowthMean:F2}・領土込み{f.PopGrowthGrossMean:F2}）");
        }
        if (basePath.Length > 0) { try { File.WriteAllLines(basePath, now); } catch (IOException) { /* 基線が書けなくても測定は成立する */ } }
    }
    int rc = !allGreen ? 1 : dimsOk ? 0 : 2;
    Console.WriteLine($"\n  判定: {rc switch {
        0 => "全ゲート緑・6次元も到達（終了コード0）",
        1 => "★硬性ゲートに赤（終了コード1＝差し戻しの理由）",
        _ => "硬性ゲート緑・6次元が未達（終了コード2＝記録して進む）" }}");
    return rc;
    }
    string fidBase = Environment.GetEnvironmentVariable("POB_FIDELITY_BASELINE") ?? "";
    // POB_FIRST5_OUT：5種の報告の〈前回比〉は、この走りの前の基線と比べる（10種の報告が書き換えた後の基線＝条件違いと比べない）
    //   ＝走りの前の基線を 5種の報告の隣（<5種>.fidelity-baseline.tsv）へ写して、5種の報告はそれを読み書きする。
    byte[]? fidBefore = fidBase.Length > 0 && File.Exists(fidBase) ? File.ReadAllBytes(fidBase) : null;
    int rcAll = Report(bAll, fidBase);
    if (Environment.GetEnvironmentVariable("POB_FIRST5_OUT") is { Length: > 0 } first5 && matches.Length > 5)
    {
        var b5 = SelfPlayMatch.Summarize(matches[..5], gq);
        string fid5 = fidBase.Length > 0 ? first5 + ".fidelity-baseline.tsv" : "";
        if (fid5.Length > 0) { if (fidBefore is not null) File.WriteAllBytes(fid5, fidBefore); else File.Delete(fid5); }
        var stdout = Console.Out;
        using (var w5 = new StreamWriter(first5, false, new System.Text.UTF8Encoding(false)))
        {
            Console.SetOut(w5);
            try { Report(b5, fid5); } finally { Console.SetOut(stdout); }
        }
        // 計算量の測り：件数と推定は5試合の和から（CPU 秒の行は10試合のプロセスの値＝名乗りの行を足す）
        if (Environment.GetEnvironmentVariable("POB_COST_OUT") is { Length: > 0 })
            File.WriteAllText(first5 + ".cost", "# ★POB_FIRST5_OUT：10種の走りの先頭5試合から切り出した計算量（件数・推定は5試合の値・実測の CPU 秒と壁は10種のプロセスの値）\n" + CostSys.Report(b5, costSys0, seedBase, gq));
    }
    if (rcAll != 0) Environment.Exit(rcAll);   // ★measure.sh は $RC をそのまま返すので、自動化がそのまま乗る
    return;
}

// === 史実忠実度の単独測定： dotnet run -- fidelity [N] [金利|-] [並列度] ===
// 新較正基準（2026-07-09 ユーザー最高方針）：各国が約7割のシードで史実（または近い）1914年政体・主要法に到達するか。
// selfplay-batch と同じバッチを回し、史実忠実度テーブル**のみ**を表示（参照表＝SimCore/HistoricalReference.cs・根拠＝docs/史実参照表_1914.md）。
// 逸脱の因果監査（手順は docs/史実参照表_1914.md 末尾）：逸脱シードを selfplay <seed> 500 で再走し外交ログの連鎖（敗戦→革命→政体遷移）を追う。
if (args.Length > 0 && args[0] == "fidelity")
{
    int fn = ArgInt(args, 1, 30);
    double? fir = ArgDouble(args, 2, null);
    int fpar = ArgInt(args, 3, 0);
    int fgq = PriceOfBread.SimCore.Coefficients.GameQuarters;
    var fb = SelfPlayMatch.RunBatch(fn, fgq, fir, fpar > 0 ? fpar : null);
    Console.WriteLine($"=== 史実忠実度 seeds 1..{fb.N}（各{fgq}四半期＝1783→{1783 + fgq / 4}）===");
    if (fb.Breakdowns > 0) Console.WriteLine($"⚠ 破綻（未完走）: {fb.Breakdowns}/{fb.N}（集計は完走分のみ）");
    PrintFidelity(fb);
    return;
}

if (args.Length > 0 && args[0] == "selfplay")
{
    ulong sd = ArgUlong(args, 1, 1);
    var r = SelfPlayMatch.Run(sd, ArgInt(args, 2, 400));   // 第2引数＝四半期数（既定400。バッチ既定のCoefficients.GameQuarters（668）で再現したい時は明示）
    Console.WriteLine($"=== 自動テストプレイ seed={r.Seed}（{r.Quarters}四半期＝{r.Quarters / 4}年）===");
    Console.WriteLine($"完走: {(r.Completed ? "○" : "× 中断")}    勝者: {r.Winner}（スコア{r.WinnerScore:F1}）    首位確定: Q{r.DecisionQuarter}/{r.Quarters}");
    Console.WriteLine($"ハーネス合否: 〇{r.HarnessPass} △{r.HarnessWarn} ×{r.HarnessFail}    損失financing 累積(最大): {r.MaxLossFinanced:N0}  ピーク率: {r.WorstLossRate:P2}（名目産出比）");
    Console.WriteLine($"経済の波: 最大ドローダウン {r.MaxDrawdown * 100:F1}%　恐慌エピソード {r.DepressionEpisodes}回");
    foreach (var hi in r.HarnessIssues) Console.WriteLine($"    {hi}");
    Console.WriteLine("\n列強ランキング（国力 ＝ 人口＋軍隊＋豊かさ）:");
    foreach (var st in r.Standings)
        Console.WriteLine($"  {st.Name,-10} 国力{st.Score,6:F0}  人口{st.Population,7:N0} 軍{st.Military,4:F1} 戦死累計{st.WarDead,7:N0} 工業{st.Industrialization,4:F1} 関税{st.Tariff,4:F2} 政体{st.Polity,-22} 満足{st.Satisfaction:F2} 植民地{st.Colonies,2}");
    Console.WriteLine($"\n主要イベント（直近15件 / 全{r.Events.Count}件）:");
    foreach (var e in r.Events.TakeLast(15)) Console.WriteLine($"  {e}");
    Console.WriteLine($"\n異常/要注意（{r.Anomalies.Count}件）:");
    if (r.Anomalies.Count == 0) Console.WriteLine("  なし");
    else foreach (var a in r.Anomalies) Console.WriteLine($"  ⚠ {a}");
    return;
}

// === PriceOfBread 検証ハーネス ===
// 散発的な診断を「目標帯つきの構造化レポート」に昇格。保存則（破ると即クラッシュ）の上位で
// 「経済が"良い状態"か」を測る。帯は初期提案＝運用しながら較正し、満たしたらテスト群へ固定する。

NationConfig[] configs = [
    NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America(),
    NationConfig.Russia(), NationConfig.Prussia(), NationConfig.Ottoman(),
];
const int quarters = 400;
var sim = new MultiNationSim(configs, 1789);

SimMetrics met;
int[] traceGoods = [Catalog.CottonId, Catalog.CoalId];   // 綿花・石炭＝資源プロファイルの代表（英は綿花不足→輸入・石炭過多→輸出）。輸入依存の確認用
var trace = new List<string>();
try
{
    for (int q = 0; q < quarters; q++)
    {
        sim.StepQuarter();
        if ((q + 1) % 20 == 0)
        {
            var r = sim.Nations[2].World.Region;   // イギリス（二極化最悪）
            var parts = new List<string>();
            foreach (int gid in traceGoods)
            {
                var mk = r.Markets[gid];
                parts.Add($"{Catalog.Goods[gid].Name} P{mk.Price:F2} 産{mk.LastProduced:F0} 需{mk.LastDemand:F0} 輸入{mk.LastImport:F0} 輸出{mk.LastExport:F0}");
            }
            trace.Add($"Q{q + 1,3}  金世界{sim.Market.Price[Catalog.GoldOreId]:F2} 日関税{sim.Nations[1].World.Tariff:F2}  " + string.Join("   ", parts));
        }
    }
    met = Metrics.Compute(sim);
}
catch (Exception ex)
{
    // 完走しない＝最重要の不合格（保存則違反など）。長期テストを止める要因なので即座に報告。
    Console.WriteLine($"× 完走(保存則): 不合格 — {quarters}四半期の途中で停止");
    Console.WriteLine($"   {ex.GetType().Name}: {ex.Message}");
    return;
}

Console.WriteLine($"=== PriceOfBread 検証レポート（{configs.Length}国・{quarters}四半期＝{quarters / 4}年・seed 1789）===");
Console.WriteLine($"〇 完走(保存則): 合格 — {met.Year}年まで保存則違反なく到達\n");

// --- 各国の指標 ---
Console.WriteLine($"{"国",-10}{"工業化",7}{"満足",6}{"床%",6}{"天井%",6}{"中間%",6}{"都市%",6}{"識字",6}{"植民地",6}");
foreach (var n in met.Nations)
    Console.WriteLine($"{n.Name,-10}{n.Industrialization,7:F2}{n.MeanSatisfaction,6:F2}" +
                      $"{n.PriceFloorFrac * 100,6:F0}{n.PriceCeilFrac * 100,6:F0}{n.PriceMidFrac * 100,6:F0}" +
                      $"{n.UrbanShare * 100,6:F0}{n.MeanLiteracy,6:F2}{n.Colonies,6}");

// --- 合格判定 ---
var checks = Validation.Evaluate(met);
Console.WriteLine("\n=== 合格基準（現在の検証済み水準＝回帰検出の基準線）===");
foreach (var c in checks)
{
    string icon = c.Verdict switch { Verdict.Pass => "〇", Verdict.Warn => "△", _ => "×" };
    Console.WriteLine($"  {icon} {c.Name,-14} 実測 {c.Value,-7} 目標 {c.Target}");
}
int pass = Validation.Count(checks, Verdict.Pass), warn = Validation.Count(checks, Verdict.Warn), fail = Validation.Count(checks, Verdict.Fail);
Console.WriteLine($"\n  合計: 〇{pass}  △{warn}  ×{fail}  （全{checks.Count}項）");
Console.WriteLine("  ※帯は現在の検証済み水準＝回帰検出用。価格中間帯の二極化は既知の構造課題（コブウェブ振動×損失吸収の脆さ＝会計の再設計が宿題）。マクロ層は健全。");

// --- 診断の手がかり：床に沈む財の階層別内訳（中間帯が薄い時に何が二極化しているか）---
Console.WriteLine("\n=== 診断：床(0.05×)に沈む財の階層別内訳 ===");
Console.WriteLine($"{"国",-10}{"必需",6}{"日用",6}{"奢侈",6}{"中間財",7}{"資本",6}");
foreach (var n in sim.Nations)
{
    var r = n.World.Region;
    int[] cnt = new int[5];
    foreach (var g in r.Goods) if (g.Tier != GoodTier.Service && r.Markets[g.Id].Price <= g.RefPrice * 0.051) cnt[(int)g.Tier]++;   // 役務財(index5)は列に無い＝他プローブと同じ除外（旧はIndexOutOfRangeの潜在バグ）
    Console.WriteLine($"{r.Name,-10}{cnt[0],6}{cnt[1],6}{cnt[2],6}{cnt[3],7}{cnt[4],6}");
}

// --- 床財の採算分解（イギリス＝二極化最悪国）：赤字(price<mc・倒産が効く) vs 黒字だが床(price≥mc・倒産は効かない) ---
var brR = sim.Nations[2].World.Region; var brC = sim.Nations[2].World.Coef;
int lossFloor = 0, profitFloor = 0;
var lossEx = new List<string>(); var profitEx = new List<string>();
foreach (var g in brR.Goods)
{
    var mk = brR.Markets[g.Id];
    if (mk.Price > g.RefPrice * 0.051) continue;                       // 床財のみ
    var prod = brR.Producers.FirstOrDefault(p => p.GoodId == g.Id);
    if (prod == null) continue;                                        // 生産者なし（植民地財等）は除外
    double mc = EconomyStep.MineralSelfCost(prod, brR, brC, sim.Nations[2].World) + EconomyStep.InputCostPerUnit(prod, brR, brR, brC);   // エンジンの①供給と同じ mc（同じ関数＝表示が静かに嘘にならない・旧＝素の MarginalCost＋素の原単位の写し）
    if (mk.Price < mc) { lossFloor++; if (lossEx.Count < 6) lossEx.Add($"{g.Name}(P{mk.Price:F3}<mc{mc:F3} 産{mk.LastProduced:F0} 需{mk.LastDemand:F0} Sc{prod.Scale:F2})"); }
    else { profitFloor++; if (profitEx.Count < 6) profitEx.Add($"{g.Name}(P{mk.Price:F3}≥mc{mc:F3} 産{mk.LastProduced:F0} 需{mk.LastDemand:F0} Sc{prod.Scale:F2})"); }
}
Console.WriteLine($"\n=== 床財の採算（イギリス）：赤字{lossFloor}（倒産が効く） / 黒字だが床{profitFloor}（倒産は効かない）===");
Console.WriteLine("  赤字例  : " + string.Join("、", lossEx));
Console.WriteLine("  黒字床例: " + string.Join("、", profitEx));

// --- 下流の無い財（あれば列挙）---
if (met.DeadEndGoods > 0)
{
    var list = new List<string>();
    foreach (var g in Catalog.Goods)
    {
        if (g.IsColonial) continue;
        double maxD = 0;
        foreach (var n in sim.Nations) maxD = Math.Max(maxD, n.World.Region.Markets[g.Id].LastDemand);
        if (maxD < 0.5) list.Add($"{g.Id}:{g.Name}");
    }
    Console.WriteLine($"\n下流の無い財: {string.Join("、", list)}");
}

// --- 過剰供給の時系列（行き過ぎ→固着 か 恒常的過剰 か の判定）---
Console.WriteLine("\n=== 過剰供給の時系列（イギリス・20四半期ごと）===");
foreach (var t in trace) Console.WriteLine("  " + t);

/// <summary>★計算量の測り（2026-09-30 作者裁定「計算量の予算」）＝selfplay-batch が帯の報告とは別のファイル（POB_COST_OUT）へ書く1枚。
/// 1試合あたりの CPU 秒（プロセスの CPU÷種の数）・全長の件数の1試合の平均・推定の計算量・覆う割合・予算の上限と目標・「予算の内／超過」の1行。
/// ⚠判定は推定の計算量（決定的）で行い、実測の CPU は負荷（系の稼働・他のプロセスが使ったコア）と一緒に記録だけ（時刻と負荷で約7%揺れる）。</summary>
static class CostSys
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

    public readonly record struct Snap0(long Ticks, double Cpu, long Idle, long Kernel, long User, bool HasSys);

    public static Snap0 Snap()
    {
        long idle = 0, kernel = 0, user = 0;
        bool ok = OperatingSystem.IsWindows() && GetSystemTimes(out idle, out kernel, out user);
        return new Snap0(System.Diagnostics.Stopwatch.GetTimestamp(), System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds, idle, kernel, user, ok);
    }

    public static string Report(BatchSummary b, Snap0 s0, ulong seedBase, int gq)
    {
        var s1 = Snap();
        var proc = System.Diagnostics.Process.GetCurrentProcess();
        double cpuAll = proc.TotalProcessorTime.TotalSeconds;                         // プロセスの CPU（起動・構築・助走・報告の前まで＝全部）
        double wallBatch = (s1.Ticks - s0.Ticks) / (double)System.Diagnostics.Stopwatch.Frequency;
        double cpuBatch = s1.Cpu - s0.Cpu;
        int N = Math.Max(1, b.N);
        double cpuPerMatch = cpuAll / N;
        var o = new System.Text.StringBuilder();
        o.AppendLine("# 計算量の測り（selfplay-batch）＝帯の報告とは別のファイル（件数と CPU 秒は揺れる・報告の全行バイト一致の検証を壊さないためここだけに書く）");
        o.AppendLine($"条件: seeds {seedBase}..{seedBase + (ulong)b.N - 1}（{b.N}種）・各{gq}四半期（助走を含む）・SOURCE-HASH {Environment.GetEnvironmentVariable("POB_SOURCE_HASH") ?? "（measure.sh の外）"}・論理コア {Environment.ProcessorCount}・サーバーGC {System.Runtime.GCSettings.IsServerGC}");
        o.AppendLine($"実測: 1試合あたりの CPU {cpuPerMatch:F1} 秒（プロセスの CPU {cpuAll:F1} 秒÷{b.N}種）・バッチの壁 {wallBatch:F1} 秒・バッチの CPU {cpuBatch:F1} 秒（平均 {cpuBatch / Math.Max(1e-9, wallBatch):F2} コア）");
        if (s0.HasSys && s1.HasSys)
        {
            long tot = (s1.Kernel - s0.Kernel) + (s1.User - s0.User), idle = s1.Idle - s0.Idle;
            double busy = tot > 0 ? 1.0 - (double)idle / tot : 0;
            double other = busy * Environment.ProcessorCount - cpuBatch / Math.Max(1e-9, wallBatch);
            o.AppendLine($"負荷: 系の稼働（平均）{busy:P1}・他のプロセスが使ったコア（平均）{other:F2}（⚠他の測りと重なると1試合の CPU 秒は膨らむ＝記録だけ）");
        }
        var tot2 = b.CostTotals ?? new long[CostLedger.Count];
        var avg = new long[CostLedger.Count];
        for (int i = 0; i < avg.Length; i++) avg[i] = (tot2[i] + N / 2) / N;
        o.AppendLine("計数（1試合の平均・助走を含む）:");
        o.AppendLine("  名前\t件数\t単価（µs）\t推定（秒）");
        for (int i = 0; i < CostLedger.Count; i++)
            o.AppendLine($"  {CostLedger.Names[i]}\t{avg[i]}\t{CostLedger.UnitMicros[i]:F5}\t{avg[i] * CostLedger.UnitMicros[i] * 1e-6:F2}");
        double est = CostLedger.EstimatedSeconds(avg);
        double cover = cpuPerMatch > 0 ? est / cpuPerMatch : 0;
        o.AppendLine($"推定の計算量（1試合）: {est:F1} 秒　覆う割合（推定÷実測の CPU）: {cover:P1}（★下がったら数えていない重い処理が増えた合図）");
        double lim = CostLedger.BudgetLimitEstSeconds, cov0 = CostLedger.BudgetCoverageAtLimit;
        double tgtEst = CostLedger.BudgetTargetCpuSeconds * cov0;
        o.AppendLine(lim > 0
            ? $"予算: 上限（推定）{lim:F1} 秒（許し +{CostLedger.BudgetSlack:P0}＝{lim * (1 + CostLedger.BudgetSlack):F1} 秒）・目標 1試合の CPU {CostLedger.BudgetTargetCpuSeconds:F0} 秒（バッチの条件）＝推定の単位で {tgtEst:F1} 秒（上限を置いたときの覆う割合 {cov0:P1}）"
            : $"予算: 上限（推定）未設定・目標 1試合の CPU {CostLedger.BudgetTargetCpuSeconds:F0} 秒（バッチの条件）");
        string verdict = lim <= 0 ? "上限が未設定"
            : est <= lim * (1 + CostLedger.BudgetSlack)
                ? (est <= tgtEst ? $"予算の内（目標にも届いた＝推定 {est:F1} ≦ 目標 {tgtEst:F1} 秒・余りは機能が使ってよい）" : $"予算の内（推定 {est:F1} ≦ 上限 {lim:F1}×{1 + CostLedger.BudgetSlack:F2} 秒・目標 {tgtEst:F1} 秒まであと {est - tgtEst:F1} 秒）")
                : $"★予算の超過（推定 {est:F1} ＞ 上限 {lim:F1}×{1 + CostLedger.BudgetSlack:F2} 秒）＝どこで払ったかを実装ログとコミットに書く";
        o.AppendLine($"判定: {verdict}");
        // ★止める規則（2026-09-30 作者裁定「計算量の予算」の6・README §1-2）＝種ごとの政体 exact／near と、その平均の標準誤差（標準偏差÷√種の数）。
        //   5種の腕は、判定の量（exact・near）が線から標準誤差の2倍以上離れていれば、10種を回さずに採否を決めてよい。
        //   ⚠種ごとの値は照合できた国の平均＝帯の報告の「忠実度の生値」（国ごとの率の平均）と国の欠けの分だけ違う＝両方を書く。
        if (b.SeedFidelity is { Count: > 0 } sf)
        {
            o.AppendLine("忠実度の種ごとの値（止める規則＝README §1-2）:");
            foreach (var (seed, ex, nr) in sf) o.AppendLine($"  seed{seed}\texact {ex * 100:F1}\tnear {nr * 100:F1}");
            (double Mean, double Se) Ms(IEnumerable<double> v)
            {
                var l = v.Where(x => !double.IsNaN(x)).ToList();
                if (l.Count == 0) return (double.NaN, double.NaN);
                double m = l.Average();
                double sd = l.Count > 1 ? Math.Sqrt(l.Sum(x => (x - m) * (x - m)) / (l.Count - 1)) : double.NaN;
                return (m, sd / Math.Sqrt(l.Count));
            }
            var (me, se) = Ms(sf.Select(x => x.Exact)); var (mn, sn) = Ms(sf.Select(x => x.Near));
            o.AppendLine($"揺れ: {sf.Count}種の平均 exact {me * 100:F1}（標準誤差 {se * 100:F1}pt）・near {mn * 100:F1}（標準誤差 {sn * 100:F1}pt）＝線から標準誤差の2倍（exact {2 * se * 100:F1}・near {2 * sn * 100:F1}pt）以上離れていれば10種を回さずに決めてよい");
        }
        return o.ToString();
    }
}
