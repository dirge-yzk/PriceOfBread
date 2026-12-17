#!/usr/bin/env bash
# (2017) c291wk2 線の頭の読み（使い捨て）：zdfill_act.py を写しの木に当て、隔離ビルドで selfplay-batch を回す（計器は zdfill_s だけ）。
#   bash probe.sh <写しの木> <作業フォルダ> <名> <種の数> <四半期>   待つ印は <作業フォルダ>/<名>.done
T=${1:?木}; W=${2:?作業フォルダ}; N=${3:?名}; S=${4:?種}; Q=${5:?四半期}
SP=$(cd "$(dirname "$0")" && pwd)
A=$W/p_art; O=$W/$N
rm -f $W/$N.done; rm -rf $O; mkdir -p $O/ins
echo "$N $(date '+%F %T')" > D:/PoB_work/heavy_c291wk2_$N.run
git -C $T checkout -q -- PriceOfBread.SimCore/Instruments/InstrumentsZdFill.cs
python -I -X utf8 $SP/zdfill_act.py $T/PriceOfBread.SimCore/Instruments/InstrumentsZdFill.cs && { [ -z "$ACT2" ] || python -I -X utf8 $SP/zdfill_act2.py $T/PriceOfBread.SimCore/Instruments/InstrumentsZdFill.cs; } || { echo "rc=9 patch" > $W/$N.done; rm -f D:/PoB_work/heavy_c291wk2_$N.run; exit 9; }
dotnet build $T/PriceOfBread.Runner -c Release --artifacts-path $A -v q -nologo > $O/build.log 2>&1 || { echo "rc=8 build" > $W/$N.done; rm -f D:/PoB_work/heavy_c291wk2_$N.run; exit 8; }
DLL=$(ls $A/bin/PriceOfBread.Runner/release/PriceOfBread.Runner.dll)
echo "START $(date '+%F %T')" > $O/run.log
POB_INSTRUMENTS=$O/ins POB_INSTRUMENTS_TABLES=zdfill_s dotnet $DLL selfplay-batch $S - $S 1 $Q > $O/batch.txt 2>> $O/run.log
RC=$?
echo "rc=$RC END $(date '+%F %T')" >> $O/run.log
rm -f D:/PoB_work/heavy_c291wk2_$N.run
echo "rc=$RC $(date '+%F %T')" > $W/$N.done
