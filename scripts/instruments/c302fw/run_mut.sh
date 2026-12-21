#!/bin/bash
# (2059) 使い捨ての木で mu1〜mu3 を新旧の T3 で回す。引数：木 出力
T=$1; OUT=$2; : >> $OUT
for form in new old; do
  cd $T && git checkout -q -- . 
  if [ $form = old ]; then git show dfd33d7d0:PriceOfBread.Tests/OpeningGaugeInstrumentTests.cs > PriceOfBread.Tests/OpeningGaugeInstrumentTests.cs; fi
  for m in ${MUTS:-mu1 mu2 mu3}; do
    git checkout -q -- PriceOfBread.SimCore; python -I -X utf8 /d/PoB_work/wt_c302fw/scripts/instruments/c302fw/mut.py $T $m || { echo "$form $m 適用失敗" >> $OUT; continue; }
    dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c302fw_mutart --filter "FullyQualifiedName~OpeningGaugeInstrumentTests.T3" > $T/../mut_${form}_$m.log 2>&1
    echo "$form $m: $(grep -E '^(成功|失敗)!' $T/../mut_${form}_$m.log | head -1 | cut -c1-80)" >> $OUT
  done
done
echo finished >> $OUT; touch $T/../mut.done
