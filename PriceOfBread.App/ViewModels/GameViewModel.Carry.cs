// GameViewModel.Carry.cs ＝ 操作国の付け直しで前の画面の状態を引き継ぐ（(2219) H2）。
//   付け直し（内戦の陣営選択・再併合で親へ・観戦で映す国を替える）は、同じ世界のまま新しい GameViewModel を作る。旧は何も渡さず、日付が 1783/01/01 に戻り、年表と報せが消え、終局の判定が遅れ、この状態でセーブすると狂った日が書かれた。
namespace PriceOfBread.App.ViewModels;

public partial class GameViewModel
{
    /// <summary>前の画面の状態を引き継ぐ。真＝同じ国（旧と新の World が同じ参照＝添字だけずれた付け直し）で、国ごとの物も渡した（年次の採点は続きなので構築子は採り直さない）。偽＝別の国で、国に依らない物だけ渡した。
    /// 国に依らない物（常に渡す）：暦（_simDays・_dayInQuarterUI）・終局を出した印・外交の記録をどこまで配ったか・年表・届いた報せと届く前の報せ（別の国なら、届く前の報せだけ自国の印と遅れを付け直す。届いた報せの印は受けた時の国の物のまま）。
    /// 国ごとの物（同じ国だけ渡す）：戦争の追跡・終わった戦争・戦費の月の印・年次と価格の系列・窓の〈もう出した〉の印と待ち・転機の基準（_prev*・_pf*・法の門の写し＝付け直した四半期の変化を構築子の DetectEvents が比べる）。別の国へ渡すと自国の勝敗と戦費・人口と GDP と販売価格が別の国の数と混ざる。
    /// 渡さない物：_ledgerPrev（InitAfterSimReady が今の国の台帳の写しにする）。別の国へは転機の基準も渡さない（新しい VM が取り直す）。</summary>
    private bool InheritFrom(GameViewModel prev)
    {
        _simDays = prev._simDays;
        _dayInQuarterUI = prev._dayInQuarterUI;
        _endingShown = prev._endingShown;
        _diploLogSeen = prev._diploLogSeen;
        _annals.AddRange(prev._annals);
        _allAlerts.AddRange(prev._allAlerts);
        _pending.AddRange(prev._pending);
        RebuildAlerts();
        if (!ReferenceEquals(prev._player, _player))
        {
            // 別の国：年次系列は新しい国の起点（今の年）から採る。起点の年を替えないと、1 点目が 1783 年のラベルで出る。価格の系列は点数の足りない分を非有限で埋める作り＝長さはずれない。
            _histStartYear = _lastSampledYear = _player.Year;
            RebasePending();   // 届く前の報せの自国の印と遅れは前の国の基準＝新しい国の基準へ
            return false;
        }
        _series = prev._series;
        _histStartYear = prev._histStartYear;
        _lastSampledYear = prev._lastSampledYear;
        _warCostStamp = prev._warCostStamp;
        foreach (var kv in prev._warTracks) _warTracks[kv.Key] = kv.Value;
        foreach (var r in prev.PastWarRows) PastWarRows.Add(r);
        _tensionPrompted.UnionWith(prev._tensionPrompted);
        _crisisShown = prev._crisisShown;
        _lawOpenPending.AddRange(prev._lawOpenPending);
        _sideChoiceRebelId = prev._sideChoiceRebelId;
        InheritTurningPoints(prev);
        return true;
    }

    /// <summary>転機の検出の前回値を引き継ぐ（同じ国の付け直しだけ）。欄を足す時はここにも足す＝欠けると付け直した四半期の報せが落ちるか、余分に出る。</summary>
    private void InheritTurningPoints(GameViewModel prev)
    {
        (_prevPowerIds, _prevPolities, _prevEconState, _prevCivilWarKeys, _prevWars) = (prev._prevPowerIds, prev._prevPolities, prev._prevEconState, prev._prevCivilWarKeys, prev._prevWars);
        (_prevDeval, _prevAusterity, _prevDepression, _prevHeatHot, _prevFamine) = (prev._prevDeval, prev._prevAusterity, prev._prevDepression, prev._prevHeatHot, prev._prevFamine);
        (_pfSuf, _pfEdu, _pfCen, _pfUni, _pfWh) = (prev._pfSuf, prev._pfEdu, prev._pfCen, prev._pfUni, prev._pfWh);
        (_pfChild, _pfWomenRights, _pfCorn, _pfLand, _pfSerf, _pfSS) = (prev._pfChild, prev._pfWomenRights, prev._pfCorn, prev._pfLand, prev._pfSerf, prev._pfSS);
        (_pfColSuf, _pfMigSuf, _pfOrderLow) = (prev._pfColSuf, prev._pfMigSuf, prev._pfOrderLow);
        (_pfGold, _pfDefault, _pfEpidemic, _pfParty, _pfRank) = (prev._pfGold, prev._pfDefault, prev._pfEpidemic, prev._pfParty, prev._pfRank);
        _lawGatePrev = prev._lawGatePrev;
        _lawSeen.UnionWith(prev._lawSeen);
    }
}
