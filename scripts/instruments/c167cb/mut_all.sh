#!/usr/bin/env bash
# (1511) c167cb 突然変異 μ0〜μ3：使い捨ての木で 1 本ずつ入れ、ClsflowInstrumentTests だけを回す。結果は $W/mutation.txt。
# 試験の形は 2 つ：new＝この線の試験（木の HEAD）・old＝足す前の試験（d71f08e97 の ClsflowInstrumentTests.cs・記録だけ）。
W=D:/PoB_work/c167cb_work; T=D:/PoB_work/wt_c167cb_mut; O=$W/mutation.txt; S=$(cd "$(dirname "$0")" && pwd)
F=PriceOfBread.Tests/ClsflowInstrumentTests.cs
mkdir -p $W/tmp; export TEMP=$W/tmp TMP=$W/tmp AVALONIA_TELEMETRY_OPTOUT=1
cd $T || exit 1
echo "# (1511) c167cb 突然変異 木=$(git rev-parse --short HEAD) $(date '+%F %T')" > $O
for form in new old; do
  if [ $form = old ]; then git checkout -q d71f08e97 -- $F; else git checkout -q HEAD -- $F; fi
  for m in mu0 mu1 mu2 mu3; do
    git checkout -q HEAD -- PriceOfBread.SimCore
    [ $m != mu0 ] && { python -X utf8 $S/mut.py $m > $W/mut_${form}_$m.edit.txt 2>&1 || { echo "$form $m 編集に失敗" >> $O; continue; }; }
    dotnet build PriceOfBread.Tests -c Release --artifacts-path $W/art_mut -v q -nologo > $W/mut_${form}_$m.build.txt 2>&1 || { echo "$form $m BUILDFAIL" >> $O; continue; }
    dotnet test PriceOfBread.Tests -c Release --artifacts-path $W/art_mut --no-build --filter "FullyQualifiedName~ClsflowInstrumentTests" > $W/mut_${form}_$m.test.txt 2>&1
    echo "$form $m rc=$? $(grep -E '合計:' $W/mut_${form}_$m.test.txt | tail -1 | cut -c1-90)" >> $O
    grep -E "^\s+失敗 " $W/mut_${form}_$m.test.txt | cut -c1-120 >> $O
    grep -E "≠|対照" $W/mut_${form}_$m.test.txt | cut -c1-200 | sed 's/^ */    文 /' >> $O
  done
done
git checkout -q HEAD -- PriceOfBread.SimCore $F
git status --short | head -3 >> $O
