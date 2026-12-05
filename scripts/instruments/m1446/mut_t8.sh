#!/usr/bin/env bash
# (1446) 合流：ReceiveCapRoomTests.T8 の突然変異（使い捨ての木 D:/PoB_work/wt_m1446_mut）。M0＝変異なし・M4＝越境で AbsorbFoodHousing を AbsorbCap へ戻す・MB0＝旗 CrossBorderCapByRoom を読まない（常に旧の形）。
#   bash mut_t8.sh <出力ファイル（D:/…）>
OUT=${1:?出力}; MT=D:/PoB_work/wt_m1446_mut; A=D:/PoB_work/m1446_work/mut_art; WK=D:/PoB_work/m1446_work
export TEMP=$WK/tmp TMP=$WK/tmp; mkdir -p $TEMP
MN=$MT/PriceOfBread.SimCore/MultiNationSim.cs; R1=$MT/scripts/instruments/tools/replace1.py
: > $OUT
run() {
  name=$1
  dotnet build $MT/PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $WK/mut_build_$name.txt 2>&1 || { echo "$name BUILDFAIL" >> $OUT; return; }
  dotnet test $MT/PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "FullyQualifiedName~ReceiveCapRoomTests" --logger "trx;LogFileName=$name.trx" --results-directory $WK/mut_trx > $WK/mut_t_$name.txt 2>&1
  echo "== $name rc=$?" >> $OUT
  python -X utf8 -I - "$WK/mut_trx/$name.trx" >> $OUT <<'PY'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', t):
    print(m.group(2), m.group(1).split('.')[-1])
PY
}
cd $MT && git checkout -q -- PriceOfBread.SimCore
run M0
python -I $R1 $MN "lawCap * Territory.AbsorbFoodHousing(r, _coef)" "lawCap * Territory.AbsorbCap(r, _coef)" >> $OUT && run M4
cd $MT && git checkout -q -- PriceOfBread.SimCore
python -I $R1 $MN "double recvCap = _coef.CrossBorderCapByRoom > 0" "double recvCap = false" >> $OUT && run MB0
cd $MT && git checkout -q -- PriceOfBread.SimCore
git -C $MT status --short | head -3 >> $OUT
echo MUTDONE >> $OUT
