using PriceOfBread.SimCore;

// 全パース/整形を不変カルチャに固定：ロケール依存の小数区切り（de-DE等の「,」）で double.Parse が例外/誤読になるのを防ぎ、chronicle/selfplay 出力の桁区切りを一定化＝バイト再現性を保つ。
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;

// 引数の数値パースは投げない：タイプミスや不正入力で診断CLIが生スタックトレースで落ちず既定へフォールバック（chronicle 等の TryParse コマンドと挙動統一）。
static int ArgInt(string[] a, int i, int def) => a.Length > i && int.TryParse(a[i], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : def;
static ulong ArgUlong(string[] a, int i, ulong def) => a.Length > i && ulong.TryParse(a[i], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : def;
static double? ArgDouble(string[] a, int i, double? def) => a.Length > i && double.TryParse(a[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : def;

// 政体名の和訳（chronicle が使う1本）。
static string PolJa(Polity p) => p switch
{
    Polity.Absolutist => "絶対君主制", Polity.Despotic => "専制君主制", Polity.ConstitutionalMonarchy => "立憲君主制",
    Polity.Republic => "共和制", Polity.Shogunate => "幕府", Polity.BourgeoisDictatorship => "ブルジョア独裁",
    Polity.ProletarianDictatorship => "プロレタリア独裁", Polity.MilitaryDictatorship => "軍事独裁", Polity.Anarchy => "無政府", _ => p.ToString(),
};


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
        var prevP = sim.Nations.Select(n0 => n0.World.Polity).ToArray();
        int coups = 0;
        for (int q = 0; q < Coefficients.GameQuarters; q++)
        {
            sim.StepQuarter();
            for (int i = 0; i < prevP.Length; i++)
                if (sim.Nations[i].World.Polity != prevP[i]) { coups++; prevP[i] = sim.Nations[i].World.Polity; }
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
    string UnionJa(LaborUnionLaw x) => x switch { LaborUnionLaw.Illegal => "組合非合法", LaborUnionLaw.Tolerated => "組合容認", _ => x.ToString() };
    string WhJa(WorkHours x) => x switch { WorkHours.Eight => "8時間労働", WorkHours.Ten => "10時間労働", WorkHours.Twelve => "12時間労働", WorkHours.Unlimited => "労働時間無制限", _ => x.ToString() };
    string RefJa(ReformLevel x) => x switch { ReformLevel.None => "なし", ReformLevel.Limited => "限定", ReformLevel.Full => "全面", _ => x.ToString() };
    string WomenJa(WomenRightsLaw x) => x switch { WomenRightsLaw.None => "なし", WomenRightsLaw.Property => "財産権", WomenRightsLaw.Education => "教育権", WomenRightsLaw.Suffrage => "選挙権", _ => x.ToString() };   // ★統合法（2026-08-10）
    // 四半期c（1..Q）完了時点のUI日付：t=90c日 → 1783+t/360年, 月=01/04/07/10。c=0は開始(1783/01/01)。
    string Date(int c) { int year = 1783 + c / 4; int mm = c % 4; int month = mm == 0 ? 1 : mm == 1 ? 4 : mm == 2 ? 7 : 10; return $"{year:D4}{month:D2}01"; }
    string Name(int i) => m.Nations[i].World.SelfPower?.Name ?? m.Nations[i].World.Region.Name;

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
    void Snap(int c) { var rows = Enumerable.Range(0, N).Select(i => { var w = m.Nations[i].World; return (idx: i, score: NationalScore.Of(w), pol: w.Polity, ind: w.Region.TotalIndustrialization); }).OrderByDescending(r => r.score).ToList(); snaps.Add((1783 + c / 4, rows)); }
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
                    birthCount++;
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
            int pIdx = m.Nations.FindIndex(nn => nn.World.SelfPower == war.CivilWarParent);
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
            var w = m.Nations[i].World;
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
    var final = Enumerable.Range(0, N).OrderByDescending(i => NationalScore.Of(m.Nations[i].World)).ToList();
    for (int r = 0; r < final.Count; r++)
    {
        int i = final[r]; var w = m.Nations[i].World; int sr = startRank[i];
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
    // ★2026-12-15（tool/seed-split）：報告の書き手は BatchReport.Write へ切り出した＝selfplay-combine と同じ1本（報告は1バイトも変えない）。
    int rcAll = BatchReport.Write(matches, gq, ir, seedBase, costSys0, Console.Out);
    if (rcAll != 0) Environment.Exit(rcAll);   // ★measure.sh は $RC をそのまま返すので、自動化がそのまま乗る
    return;
}

// === 種1つの試合： dotnet run -- selfplay-seed <種> <出力ファイル> [金利|-] [四半期数] ===
// ★2026-12-15（tool/seed-split）：種を1つずつ別の機械で回し、結果を selfplay-combine で束ねる口。
//   試合は selfplay-batch と同じ道（SelfPlayMatch.RunMatches＝lean）で回し、MatchResult を全て書き出す（double はビット・形は MatchResultCodec）。
//   帯の報告は書かない（合否は束ねた報告で読む）＝終了コードは 0（引数の誤りは 64）。POB_COST_OUT があれば、この種の計算量（実測の CPU 秒つき）を書く。
//   計器（POB_INSTRUMENTS）は selfplay-batch と同じく種ごとのファイル（<表>_s<種>.tsv）に書かれる＝機械ごとの出力のフォルダをそのまま1つに集めればよい。
if (args.Length > 0 && args[0] == "selfplay-seed")
{
    if (args.Length < 3 || !ulong.TryParse(args[1], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out ulong seed))
    {
        Console.Error.WriteLine("使い方: selfplay-seed <種> <出力ファイル> [金利|-] [四半期数]");
        Environment.Exit(64);
        return;
    }
    string outPath = args[2];
    double? ir = ArgDouble(args, 3, null);
    int gqArg = ArgInt(args, 4, 0);
    int gq = gqArg > 0 ? gqArg : PriceOfBread.SimCore.Coefficients.GameQuarters;
    var costSys0 = CostSys.Snap();
    var m = SelfPlayMatch.RunMatches(1, gq, ir, 1, seed)[0];
    // 書きかけのファイルを束ねに拾わせない＝隣の一時ファイルへ書いてから名を変える
    string tmp = outPath + ".tmp";
    MatchResultCodec.WriteFile(tmp, new MatchResultCodec.SeedFile(m, ir, PriceOfBread.SimCore.Coefficients.OverrideSummary(), PriceOfBread.SimCore.Pop.Layout.Bands));
    File.Move(tmp, outPath, overwrite: true);
    if (Environment.GetEnvironmentVariable("POB_COST_OUT") is { Length: > 0 } costOut)
        File.WriteAllText(costOut, CostSys.Report(SelfPlayMatch.Summarize([m], gq), costSys0, seed, gq, "selfplay-seed"));
    Console.WriteLine($"selfplay-seed: seed={seed}・{gq}四半期{(ir is { } v ? $"・金利{v:F2}" : "")}・{(m.Completed ? "完走" : "★未完走")} → {outPath}");
    return;
}

// === 束ね： dotnet run -- selfplay-combine <出力の名|-> <ファイル…> ===
// ★2026-12-15（tool/seed-split）：selfplay-seed の書き出しを読み戻し、種の順に並べて selfplay-batch と同じ報告を書く（BatchReport.Write＝同じ1本）。
//   <出力の名> へ報告を書く（「-」は標準出力）。終了コードは selfplay-batch と同じ（0＝全て緑・1＝硬性ゲートに赤・2＝6次元が未達。引数と条件の誤りは 64）。
//   ⚠ 種は連続（seedBase..seedBase+N-1）でなければ止める（報告の見出しとゲート0の行が種の起点と数から書かれる）。
//   ⚠ 四半期数・金利・係数の上書き（POB_COEF）・年齢の層（POB_AGE_BANDS）は全てのファイルと束ねるプロセスで同じでなければ止める（報告の見出しがこのプロセスの値を書く）。
//   POB_FIDELITY_BASELINE・POB_FIRST5_OUT は selfplay-batch と同じ。POB_COST_OUT は計数と推定だけ（実測の CPU 秒は書かない＝各種の selfplay-seed の POB_COST_OUT にある）。
if (args.Length > 0 && args[0] == "selfplay-combine")
{
    static void Fail(string msg) { Console.Error.WriteLine($"selfplay-combine: {msg}"); Environment.Exit(64); }
    if (args.Length < 3) { Fail("使い方: selfplay-combine <出力の名|-> <ファイル…>"); return; }
    var files = args[2..].Select(p => (Path: p, F: MatchResultCodec.ReadFile(p))).OrderBy(x => x.F.Match.Seed).ToList();
    var f0 = files[0].F;
    string coefNow = PriceOfBread.SimCore.Coefficients.OverrideSummary();
    int bandsNow = PriceOfBread.SimCore.Pop.Layout.Bands;
    foreach (var (path, f) in files)
    {
        if (f.Match.Quarters != f0.Match.Quarters) Fail($"四半期数が違う：{path}（{f.Match.Quarters}）と {files[0].Path}（{f0.Match.Quarters}）");
        if (BitConverter.DoubleToInt64Bits(f.InterestRate ?? double.NaN) != BitConverter.DoubleToInt64Bits(f0.InterestRate ?? double.NaN) || f.InterestRate.HasValue != f0.InterestRate.HasValue)
            Fail($"金利の上書きが違う：{path} と {files[0].Path}");
        if (f.CoefOverride != coefNow) Fail($"係数の上書き（POB_COEF）が違う：{path}「{f.CoefOverride}」・このプロセス「{coefNow}」");
        if (f.AgeBands != bandsNow) Fail($"年齢の層の数（POB_AGE_BANDS）が違う：{path}（{f.AgeBands}）・このプロセス（{bandsNow}）");
    }
    ulong seedBase = f0.Match.Seed;
    for (int i = 0; i < files.Count; i++)
        if (files[i].F.Match.Seed != seedBase + (ulong)i)
            Fail($"種が連続でない（重なりか抜け）：{string.Join(",", files.Select(x => x.F.Match.Seed))}");
    var matches = files.Select(x => x.F.Match).ToArray();
    int rc;
    if (args[1] == "-") rc = BatchReport.Write(matches, f0.Match.Quarters, f0.InterestRate, seedBase, null, Console.Out);
    else
        using (var w = new StreamWriter(args[1], false, new System.Text.UTF8Encoding(false)))
            rc = BatchReport.Write(matches, f0.Match.Quarters, f0.InterestRate, seedBase, null, w);
    if (rc != 0) Environment.Exit(rc);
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
    BatchReport.PrintFidelity(fb, Console.Out);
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
