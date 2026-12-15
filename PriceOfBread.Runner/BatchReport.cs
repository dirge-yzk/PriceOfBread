using PriceOfBread.SimCore;

/// <summary>★帯の報告の書き手（2026-12-15 tool/seed-split）＝selfplay-batch（全ての種を1つのプロセスで回す）と
/// selfplay-combine（selfplay-seed が種ごとに書き出した結果を読み戻して束ねる）の両方がここを呼ぶ＝報告の写しを作らない。
/// 帯の報告・POB_FIDELITY_BASELINE・POB_FIRST5_OUT・POB_COST_OUT を、旧 Program.cs の selfplay-batch と同じ順で書く（報告は1バイトも変えない）。
/// ⚠ PriceOfBread.Tests にもリンクする（束ねた報告＝まとめて回した報告の試験）＝Console ではなく渡された書き手へ書く。</summary>
internal static class BatchReport
{
    // 全角混在の列揃え（CJK≈2桁換算の簡易パディング）：史実忠実度テーブルの可読性用。
    static string JpPad(string s, int width)
    {
        int w = 0; foreach (var ch in s) w += ch > 0x2E7F ? 2 : 1;
        return s + new string(' ', System.Math.Max(0, width - w));
    }

    // === 史実忠実度テーブルの表示（新較正基準2026-07-09＝各国が約7割のシードで史実（または近い）1914年政体・主要法に到達） ===
    // selfplay-batch の集計と fidelity コマンドの両方から呼ぶ（統合＋単独表示）。
    public static void PrintFidelity(BatchSummary b, TextWriter o)
    {
        var fid = b.Fidelity ?? [];
        o.WriteLine($"\n史実忠実度（1914参照表・完走{b.N - b.Breakdowns}試合。判定帯：◎7割帯=near55-85% / △境界=50-55,85-90% / 固着>90%=カオス不足 / 逸脱過多<50%）:");
        o.WriteLine($"  {JpPad("国名", 24)}{JpPad("首都", 16)} 史実%  近い%  法一致%     判定");
        foreach (var f in fid)
        {
            string law = f.LawAxes > 0 ? $"{f.LawMatch,5:P0}({f.LawAxes}軸)" : "  —      ";
            o.WriteLine($"  {JpPad(f.Nation, 24)}{JpPad(f.Capital, 16)} {f.Exact,5:P0}  {f.Near,5:P0}  {law}  {f.Verdict}");
        }
        if (fid.Count > 0)
        {
            double meanExact = fid.Average(f => f.Exact), meanNear = fid.Average(f => f.Near);
            var lawFid = fid.Where(f => f.LawAxes > 0).ToList();
            double meanLaw = lawFid.Count > 0 ? lawFid.Average(f => f.LawMatch) : 0;
            int band = fid.Count(f => f.Verdict == "◎7割帯"), edge = fid.Count(f => f.Verdict == "△境界");
            var stuck = fid.Where(f => f.Verdict == "固着").Select(f => f.Nation).ToList();
            var stray = fid.Where(f => f.Verdict == "逸脱過多").Select(f => f.Nation).ToList();
            o.WriteLine($"  平均: 史実(exact) {meanExact:P0} / 近い(near) {meanNear:P0}（目標≈70%）/ 法一致 {meanLaw:P0}（{lawFid.Count}カ国で定義）");
            o.WriteLine($"  判定: ◎7割帯 {band} / △境界 {edge} / 固着 {stuck.Count} / 逸脱過多 {stray.Count}（全{fid.Count}カ国）");
            // B-中7（史実検証2026-07-22）：人口軸は**独立の1行**（exact/nearへ合算しない＝過去測定との比較可能性を守る）。
            // 1783年比の成長倍率＝領土不変な定義（本ゲームは国を消さないので絶対人口の±%は噛み合わない）。帯が未定義の国はNaNで除外。
            var popFid = fid.Where(f => !double.IsNaN(f.PopMatch)).ToList();
            if (popFid.Count > 0)
                o.WriteLine($"  人口: 成長倍率の一致 {popFid.Average(f => f.PopMatch):P0}（合格 {popFid.Sum(f => f.PopMatch):F1}/{popFid.Count}カ国）　" +
                    string.Join("　", popFid.Select(f => $"{f.Nation}×{f.PopGrowthMean:F2}")));
            // 列強軸（2026-07-27）：人口軸と同じく**独立の1行**（exact/nearへ合算しない）。1914年にスコア上位7へ入っていた率。
            // 史実の列強は英仏独露墺伊米日の8カ国＝定員7に対し1つ多いので**理論上限は 7/8＝88%**（100%を目指さない）。
            // 追加の動機＝実測 seed1 で1783年の列強7のうち1914年も列強なのは仏だけ（英49位・工業化0.00／露53位＝最下位）だったが、
            // 「誰が列強か」は政体軸・法軸・人口軸のいずれでも測られておらず、この歪みがどの帯にも露出していなかった。
            var gpFid = fid.Where(f => !double.IsNaN(f.GreatMatch)).ToList();
            if (gpFid.Count > 0)
                o.WriteLine($"  列強: 1914の顔ぶれ一致 {gpFid.Average(f => f.GreatMatch):P0}（{gpFid.Count}カ国で定義・理論上限88%＝定員7に対し史実8）　" +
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
                    o.WriteLine($"  断面{label}年: 政体exact {(ex.Count > 0 ? ex.Average(selEx) : double.NaN):P0}（{ex.Count}カ国）{(nr.Count > 0 ? $"　近い {nr.Average(selNr):P0}" : "")}　経済規模 {(ec.Count > 0 ? ec.Average(selEc) : double.NaN):P0}（{ec.Count}カ国）　"
                        + string.Join("　", ex.Select(f => $"{f.Nation}{selEx(f):P0}" + (double.IsNaN(selNr(f)) ? "" : $"/{selNr(f):P0}"))));
            }
            var econFid = fid.Where(f => !double.IsNaN(f.EconMatch)).ToList();
            if (econFid.Count > 0)
                o.WriteLine($"  経済規模: GDP世界順位が史実±{HistoricalReference.GdpRankTolerance}位 {econFid.Average(f => f.EconMatch):P0}（合格 {econFid.Sum(f => f.EconMatch):F1}/{econFid.Count}カ国・目標{HistoricalReference.DimensionTargetStrict:P0}）　" +
                    string.Join("　", econFid.Select(f => $"{f.Nation}{f.GdpRankMean:F0}位")));
            var homeFid = fid.Where(f => !double.IsNaN(f.HomeMatch)).ToList();
            if (homeFid.Count > 0)
                o.WriteLine($"  領土（本国）: 史実州の{HistoricalReference.HomeProvinceMatchFrac:P0}以上を保有 {homeFid.Average(f => f.HomeMatch):P0}（合格 {homeFid.Sum(f => f.HomeMatch):F1}/{homeFid.Count}カ国）　" +
                    string.Join("　", homeFid.Select(f => $"{f.Nation}×{f.HomeFracMean:F2}")));
            // ★HomeMatch の国別印字（2026-08-14）：従来は平均保有率（HomeFracMean）しか出ず「どの国が落ちたか」が
            //   出力から決定不能だった（平均に閾値を当てる推論は無効＝敵対検証の指摘）。判定はシードごと frac≥0.7 の平均＝これが実体。
            if (homeFid.Count > 0)
                o.WriteLine($"  領土（本国）一致率の内訳: " + string.Join("　", homeFid.Select(f => $"{f.Nation}{f.HomeMatch:P0}")));
            var colFid = fid.Where(f => !double.IsNaN(f.ColonyMatch)).ToList();
            if (colFid.Count > 0)
                o.WriteLine($"  領土（植民地）: 史実規模の±{HistoricalReference.ColonyCountTolerance:P0} {colFid.Average(f => f.ColonyMatch):P0}（{colFid.Count}カ国で定義・★場所でなく規模で測る）　" +
                    string.Join("　", colFid.Select(f => $"{f.Nation}{f.ColonyMean:F1}")));
            if (stuck.Count > 0) o.WriteLine($"  固着（>90%＝史実に固着＝カオス不足）: {string.Join("、", stuck)}");
            if (stray.Count > 0) o.WriteLine($"  逸脱過多（<50%＝要因果監査・次の調整対象）: {string.Join("、", stray)}");
        }
    }

    /// <summary>試合の結果を束ねて帯の報告を <paramref name="output"/> へ書き、終了コード（0＝全て緑・1＝硬性ゲートに赤・2＝6次元が未達）を返す。
    /// <paramref name="matches"/> は種の順（seedBase, seedBase+1, …）。<paramref name="costSys0"/> は計算量の測りの始点（null＝束ね＝試合を回していないので実測の CPU 秒を書かない）。</summary>
    public static int Write(IReadOnlyList<MatchResult> matches, int gq, double? ir, ulong seedBase, CostSys.Snap0? costSys0, TextWriter output)
    {
    var bAll = SelfPlayMatch.Summarize(matches, gq);
    // ★計算量の測り（2026-09-30 作者裁定「計算量の予算」）＝帯の報告とは**別のファイル**（POB_COST_OUT・measure.sh が <出力>.cost を渡す）。
    //   ⚠報告の本体には1文字も足さない＝恒等の検証（報告の全行バイト一致）を壊さない（CPU 秒は時刻と負荷で揺れる・件数は軌道で動く）。
    if (Environment.GetEnvironmentVariable("POB_COST_OUT") is { Length: > 0 } costOut)
        File.WriteAllText(costOut, CostSys.Report(bAll, costSys0, seedBase, gq));
        int Report(BatchSummary b, string basePath, TextWriter o)
        {
        o.WriteLine($"=== バッチ自己対戦 seeds {seedBase}..{seedBase + (ulong)b.N - 1}（各{gq}四半期{(ir is { } v ? $"・金利{v:F2}" : "")}）===");
        if (PriceOfBread.SimCore.Coefficients.OverrideSummary() is { Length: > 0 } ov)
            o.WriteLine($"★係数の上書き（POB_COEF）: {ov}");   // 走行条件の名乗り＝ヘッダーを突き合わせてから数字を読む
        if (PriceOfBread.SimCore.Pop.Layout.Bands != 11)
            o.WriteLine($"★年齢の層の数（POB_AGE_BANDS）: {PriceOfBread.SimCore.Pop.Layout.Bands}");   // (478) 11層（既定）では出さない＝既定の報告は1バイトも変わらない
        o.WriteLine($"破綻（未完走）: {b.Breakdowns}/{b.N}");
        o.WriteLine($"平均 首位確定: Q{b.AvgDecisionQuarter:F0}/{gq}    平均首位交代: {b.AvgLeadChanges:F1}回");
        o.WriteLine($"デッドロック発生: {b.Deadlocks}/{b.N}    終盤決着(最終1割の四半期): {b.LateDecisions}/{b.N}    異常総数: {b.TotalAnomalies}");   // #135（2026-07-25）：終盤までもつれるのはバランス目標（独走不可）の達成＝病理でない（Round2で異常から除外済み）＝ラベルも情報系へ
        o.WriteLine($"ハーネス不合格を含む試合: {b.HarnessFailMatches}/{b.N}");
        o.WriteLine($"恐慌統計: 平均最大ドローダウン {b.AvgMaxDrawdown * 100:F1}%　大恐慌(25%超)を含む試合 {b.GreatDepressionMatches}/{b.N}　平均恐慌回数 {b.AvgDepressionEpisodes:F1}");
        // ★史実基準（2026-08-22・作者指摘）：61カ国合算は史実に対応物がない診断値。史実（Maddison系）と比較できるのは大国8の切り口だけ＝
        //   実質GDPの−20%級は大国8で計5〜7回/1783-1934（ほぼ全て大戦・大恐慌型＝1783-1913の平時はほぼ0）・最大DDは露のWWI+内戦≈40%が上限。
        o.WriteLine($"恐慌統計（大国8・1人あたり実質GDP・史実比較用）: エピソード {b.AvgMajorDepressionEpisodes:F1}/試合（史実参照 5〜7）　最大DD {b.MaxMajorDrawdown * 100:F1}%（史実参照 ≤40%・平時≤15%）{(b.MaxMajorDdNote.Length > 0 ? $"　出所 {b.MaxMajorDdNote}" : "")}");
        o.WriteLine($"恐慌の原因: 信用過熱先行 {b.OverheatShare * 100:F0}%　不作先行 {b.HarvestShare * 100:F0}%（残りは複合/その他）");
        o.WriteLine($"金本位の強制離脱（兌換停止）: 総{b.GoldSuspensions}回（うちカバー率割れ {b.GoldCoverSuspensions}回）・発生試合 {b.GoldSuspensionMatches}/{b.N}");   // GoldCoverMin有効化2026-07-10
        o.WriteLine($"国家の出入り: 分離独立の建国 {b.Independences}回　変名（統一/formable） {b.Formations}回　内戦分裂 {b.CivilWarSplits}回");
        o.WriteLine($"選挙（E0計器）: 1試合あたり総選挙 {b.AvgElections:F0}回（全61カ国計）　平均間隔 {b.AvgElectionIntervalQ:F1}四半期（史実英1832-1914＝約15.6Q）");
        // ★(186) 計器の分母（申し送り vb#10）＝史実の側も同じ6国の平均（HistoricalReference.TradeOpenness1913＝1913 年・旧＝英1国の約40% と比べていた）。⚠ シミュの値は終局（1950年）の断面の種の平均＝桁の判定は計器（(245) から標準の計器の nation 表＝`ng.sh` の `an_trade186`・旧の注入 inj_t186 は消した）の10年の窓×種の中央で読む（実装ログ (186)(245)）。
        double tradeRef = SelfPlayMatch.MajorsTradeGdpRef1913();
        o.WriteLine($"貿易（復活計器）: 6大国の終局 貿易/GDP 平均 {b.AvgTradeGdpMajors:P2}（史実＝同じ6国の1913年の平均 {tradeRef:P1}・比 {(tradeRef > 0 ? b.AvgTradeGdpMajors / tradeRef : 0):F3}）");
        o.WriteLine("\n勝者分布:");
        foreach (var (nation, wins) in b.WinnerCounts) o.WriteLine($"  {nation,-10} {wins,2} 勝");
        int polTot = b.PolityDistribution.Sum(x => x.Count);
        o.WriteLine($"\n最終政体の分布（全{polTot}国×seed）:");
        foreach (var (pol, cnt) in b.PolityDistribution) o.WriteLine($"  {pol,-24} {cnt,4}  ({100.0 * cnt / Math.Max(1, polTot),4:F1}%)");
        o.WriteLine($"\n政体の出現プレイ数（{b.N}プレイ中・1国以上で採用＝要望4「希少政体も1/10」）:");
        foreach (var (pol, plays) in b.PolityPlayCount) o.WriteLine($"  {pol,-24} {plays,3}/{b.N} プレイ");
        o.WriteLine("\n法の多様性（全国×seed の最終法。最頻値シェアが低いほど多様＝目標5）:");
        foreach (var (axis, maxShare, dist) in b.LawDiversity ?? []) o.WriteLine($"  {axis,-6} 最頻{maxShare:P0}: {dist}");
        PrintFidelity(b, o);   // 史実忠実度（新較正基準2026-07-09）＝バッチ出力へ統合（単独表示は fidelity コマンド）
        // ★海軍力の順位（2026-08-01・作者裁定「海軍の強さは測定するべき」）：1914断面の上位。報告のみ・合否には使わない。
        // ★史実の物差し＝1914年の主力艦保有は 英 ≫ 独 > 米 > 仏 ≒ 日 ≒ 露 ≒ 墺。**英が1位でなければ「富で海軍を持つ」が出ていない。**
        if (b.NavalRanking is { Count: > 0 } nav)
        {
            o.WriteLine($"\n海軍力の順位（1914断面・艦の在庫×段の効き×乗員の充足×海の熟練）: {string.Join("　", nav.Take(8).Select((x, i) => $"{i + 1}位 {x.Nation} {x.Naval:F1}"))}");
            // ★艦の強さの値の順位（2026-08-01 段A の計器・(189) 艦の強さの値＝隻数×建造費×段の乗数の和）。**史実では英が圧倒的1位**。
            var fleet = nav.OrderByDescending(x => x.Land).Take(8).ToList();
            o.WriteLine($"艦の強さの値の順位（同断面）: {string.Join("　", fleet.Select((x, i) => $"{i + 1}位 {x.Nation} {x.Land:F0}"))}");
        }
        // 同一ペアの再戦（2026-08-01）：作者指摘「同じ国が繰り返し開戦するのは不具合」を数で見る窓。合否には使わない（報告のみ）。
        o.WriteLine($"\n同一ペアの再戦: 平均 最多{b.AvgWarMaxRepeat:F1}回 ／ 3回以上戦ったペア {b.AvgWarPairsGe3:F1}組 ／ 交戦ペア {b.AvgWarPairs:F1}組" +
            (string.IsNullOrEmpty(b.WarWorstPair) ? "" : $"　最悪: {b.WarWorstPair}"));
        o.WriteLine($"列強の介入: 撃てる局面 平均{b.AvgInterveneChances:F1} ／ 調停の提案 {b.AvgPeaceOffers:F1}回（白紙講和 {b.AvgPeaceBlank:F1}・拒否 {b.AvgPeaceRefused:F1}）");
        // 合格しなかった検査の内訳（2026-07-31）：どの検査がどのseedで落ちたかを検査名で畳んで出す。★要注意フラグ（硬性ゲート）とは別欄。
        if (b.HarnessIssueLines is { Count: > 0 } hil)
        {
            o.WriteLine($"\nハーネスの内訳（合格しなかった検査）:");
            foreach (var line in hil) o.WriteLine($"  {line}");
        }
        // ★2026-09-03（キューB-08 前段）：同名衝突で旧 Colony 型へ落ちた件数。**0 が続けば** Colony 型と旧経路を撤去してよい根拠になる。
        // ★2026-09-03（キューA-05）：跳躍ダイジェスト＝1914断面の一致率が見ない「途中の跳躍」。報告専用（合否には使わない）。
        if (b.JumpLines is { Count: > 0 } jl)
        {
            o.WriteLine("\n跳躍ダイジェスト（順位/政変/人口）:");
            foreach (var line in jl) o.WriteLine($"  {line}");
        }
        o.WriteLine($"\n要注意フラグ（{b.Flags.Count}件）:");
        if (b.Flags.Count == 0) o.WriteLine("  なし");
        else foreach (var f in b.Flags) o.WriteLine($"  ⚠ {f}");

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
        o.WriteLine($"\n=== ゲート0（機械判定・seeds {string.Join(",", Enumerable.Range((int)seedBase, b.N))}）===");
        foreach (var (nm, ok, val) in gate0) o.WriteLine($"  {(ok ? "緑" : "★赤")} {nm}: {val}");
        // ★忠実度は**丸めない生値**で出す（:P0 では 49.6% と 50.4% がどちらも「50%」になり50%ゲートが原理的に判定不能）。
        // ⚠ 各次元の**参照エントリ数**も並記する＝3件しか定義が無い次元の「57%」は「3カ国中2カ国」でしかない、が読み取れる。
        if (b.Fidelity is { Count: > 0 } fid0)
        {
            o.WriteLine("  --- 忠実度の生値（分子/分母・丸めなし。★参照エントリ数が小さい次元はゲートに載せない）---");
            void Raw(string dim, IEnumerable<double> vals)
            {
                var l = vals.Where(v => !double.IsNaN(v)).ToList();
                o.WriteLine(l.Count == 0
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
                o.WriteLine($"    ⚠ 照合できた国 {fid0.Count} ／ 参照表 {refCount}（差{refCount - fid0.Count}カ国は変名・建国・未登録のいずれかで**黙って落ちている**）");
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
            o.WriteLine($"\n=== 6次元{Target:P0}ゲート（★終了コード2＝未達。硬性ゲートの赤(1)とは別の意味）===");
            if (prevCond is not null) o.WriteLine($"  前回の基線：{prevCond.Replace('\t', '・')}{(condMismatch ? "　⚠条件が違う＝差を出さない" : "")}");
            int gated = 0, passed = 0;
            foreach (var (nm, vals) in dims)
            {
                var l = vals.Where(v => !double.IsNaN(v)).ToList();
                if (l.Count == 0) { o.WriteLine($"  —  {nm}: 参照エントリ0件＝測定不能"); continue; }
                double rate = l.Sum() / l.Count;
                now.Add($"{nm}\t{rate.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}");
                string delta = prev.TryGetValue(nm, out double p0)
                    ? $"　前回比 {(rate - p0) * 100:+0.0;-0.0;±0.0} pt"
                    : condMismatch ? "　前回値なし（条件違い）" : "　前回値なし";
                if (l.Count < MinRefEntriesForGate)
                { o.WriteLine($"  報告 {nm}: {rate:P1}（参照{l.Count}カ国＝{MinRefEntriesForGate}件未満につきゲート外）{delta}"); continue; }
                gated++;
                bool ok = rate >= Target;
                if (ok) passed++; else dimsOk = false;
                o.WriteLine($"  {(ok ? "合格" : "未達")} {nm}: {rate:P1}（参照{l.Count}カ国）{delta}");
            }
            o.WriteLine($"  6次元の到達: {passed}/{gated} 次元が{Target:P0}以上");
            // ★人口次元の内訳（2026-08-01・ユーザー要望）。⚠集計値だけだと「全体が下振れした」のか
            //   「境界にいる1〜2カ国が出入りしている」のか区別できない。次に D4 を拡充するとき
            //   「どの国を足せば安定するか」もこの内訳からしか分からない。
            var popRows = fidG.Where(f => !double.IsNaN(f.PopMatch)).ToList();
            if (popRows.Count > 0)
            {
                o.WriteLine($"  人口次元の内訳（参照{popRows.Count}カ国・1カ国＝{100.0 / popRows.Count:F1}pt。案Y2026-08-21＝倍率は併合の持ち込み人口を除く新定義・旧定義は領土込みで併記）:");
                foreach (var f in popRows.OrderByDescending(f => f.PopMatch))
                    o.WriteLine($"    {f.PopMatch,6:P0}  {f.Nation}（実測の人口倍率 平均{f.PopGrowthMean:F2}・領土込み{f.PopGrowthGrossMean:F2}）");
            }
            if (basePath.Length > 0) { try { File.WriteAllLines(basePath, now); } catch (IOException) { /* 基線が書けなくても測定は成立する */ } }
        }
        int rc = !allGreen ? 1 : dimsOk ? 0 : 2;
        o.WriteLine($"\n  判定: {rc switch {
            0 => "全ゲート緑・6次元も到達（終了コード0）",
            1 => "★硬性ゲートに赤（終了コード1＝差し戻しの理由）",
            _ => "硬性ゲート緑・6次元が未達（終了コード2＝記録して進む）" }}");
        return rc;
        }
    string fidBase = Environment.GetEnvironmentVariable("POB_FIDELITY_BASELINE") ?? "";
    // POB_FIRST5_OUT：5種の報告の〈前回比〉は、この走りの前の基線と比べる（10種の報告が書き換えた後の基線＝条件違いと比べない）
    //   ＝走りの前の基線を 5種の報告の隣（<5種>.fidelity-baseline.tsv）へ写して、5種の報告はそれを読み書きする。
    byte[]? fidBefore = fidBase.Length > 0 && File.Exists(fidBase) ? File.ReadAllBytes(fidBase) : null;
    int rcAll = Report(bAll, fidBase, output);
    if (Environment.GetEnvironmentVariable("POB_FIRST5_OUT") is { Length: > 0 } first5 && matches.Count > 5)
    {
        var b5 = SelfPlayMatch.Summarize([.. matches.Take(5)], gq);
        string fid5 = fidBase.Length > 0 ? first5 + ".fidelity-baseline.tsv" : "";
        if (fid5.Length > 0) { if (fidBefore is not null) File.WriteAllBytes(fid5, fidBefore); else File.Delete(fid5); }
        using (var w5 = new StreamWriter(first5, false, new System.Text.UTF8Encoding(false)))
            Report(b5, fid5, w5);
        // 計算量の測り：件数と推定は5試合の和から（CPU 秒の行は10試合のプロセスの値＝名乗りの行を足す）
        if (Environment.GetEnvironmentVariable("POB_COST_OUT") is { Length: > 0 })
            File.WriteAllText(first5 + ".cost", "# ★POB_FIRST5_OUT：10種の走りの先頭5試合から切り出した計算量（件数・推定は5試合の値・実測の CPU 秒と壁は10種のプロセスの値）\n" + CostSys.Report(b5, costSys0, seedBase, gq));
    }
    return rcAll;
    }
}

/// <summary>★計算量の測り（2026-09-30 作者裁定「計算量の予算」）＝selfplay-batch が帯の報告とは別のファイル（POB_COST_OUT）へ書く1枚。
/// 1試合あたりの CPU 秒（プロセスの CPU÷種の数）・全長の件数の1試合の平均・推定の計算量・覆う割合・予算の上限と目標・「予算の内／超過」の1行。
/// ⚠判定は推定の計算量（決定的）で行い、実測の CPU は負荷（系の稼働・他のプロセスが使ったコア）と一緒に記録だけ（時刻と負荷で約7%揺れる）。</summary>
internal static class CostSys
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

    /// <param name="s0">計算量の測りの始点。null＝selfplay-combine（試合を回していない）＝実測の CPU 秒・壁・負荷と覆う割合は書かない（各種の selfplay-seed が自分の POB_COST_OUT に書く）。</param>
    /// <param name="verb">1行目の名乗り（selfplay-batch・selfplay-seed）。</param>
    public static string Report(BatchSummary b, Snap0? s0, ulong seedBase, int gq, string verb = "selfplay-batch")
    {
        int N = Math.Max(1, b.N);
        var o = new System.Text.StringBuilder();
        double cpuPerMatch = 0;
        if (s0 is { } s00)
        {
        var s1 = Snap();
        var proc = System.Diagnostics.Process.GetCurrentProcess();
        double cpuAll = proc.TotalProcessorTime.TotalSeconds;                         // プロセスの CPU（起動・構築・助走・報告の前まで＝全部）
        double wallBatch = (s1.Ticks - s00.Ticks) / (double)System.Diagnostics.Stopwatch.Frequency;
        double cpuBatch = s1.Cpu - s00.Cpu;
        cpuPerMatch = cpuAll / N;
        o.AppendLine($"# 計算量の測り（{verb}）＝帯の報告とは別のファイル（件数と CPU 秒は揺れる・報告の全行バイト一致の検証を壊さないためここだけに書く）");
        o.AppendLine($"条件: seeds {seedBase}..{seedBase + (ulong)b.N - 1}（{b.N}種）・各{gq}四半期（助走を含む）・SOURCE-HASH {Environment.GetEnvironmentVariable("POB_SOURCE_HASH") ?? "（measure.sh の外）"}・論理コア {Environment.ProcessorCount}・サーバーGC {System.Runtime.GCSettings.IsServerGC}");
        o.AppendLine($"実測: 1試合あたりの CPU {cpuPerMatch:F1} 秒（プロセスの CPU {cpuAll:F1} 秒÷{b.N}種）・バッチの壁 {wallBatch:F1} 秒・バッチの CPU {cpuBatch:F1} 秒（平均 {cpuBatch / Math.Max(1e-9, wallBatch):F2} コア）");
        if (s00.HasSys && s1.HasSys)
        {
            long tot = (s1.Kernel - s00.Kernel) + (s1.User - s00.User), idle = s1.Idle - s00.Idle;
            double busy = tot > 0 ? 1.0 - (double)idle / tot : 0;
            double other = busy * Environment.ProcessorCount - cpuBatch / Math.Max(1e-9, wallBatch);
            o.AppendLine($"負荷: 系の稼働（平均）{busy:P1}・他のプロセスが使ったコア（平均）{other:F2}（⚠他の測りと重なると1試合の CPU 秒は膨らむ＝記録だけ）");
        }
        }
        else
        {
            o.AppendLine("# 計算量の測り（selfplay-combine）＝種ごとの結果を束ねた計数と推定だけ（試合を回していない＝実測の CPU 秒・壁・負荷は書かない。各種の selfplay-seed が自分の POB_COST_OUT に書く）");
            o.AppendLine($"条件: seeds {seedBase}..{seedBase + (ulong)b.N - 1}（{b.N}種）・各{gq}四半期（助走を含む）・SOURCE-HASH {Environment.GetEnvironmentVariable("POB_SOURCE_HASH") ?? "（measure.sh の外）"}");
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
        o.AppendLine(s0 is null
            ? $"推定の計算量（1試合）: {est:F1} 秒　覆う割合: 束ねでは出さない（実測の CPU が無い）"
            : $"推定の計算量（1試合）: {est:F1} 秒　覆う割合（推定÷実測の CPU）: {cover:P1}（★下がったら数えていない重い処理が増えた合図）");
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
