#!/usr/bin/env bash
# (1506) c166cu 突然変異 μ0〜μ4：使い捨ての木で 1 本ずつ入れ、ClsflowInstrumentTests だけを回す。結果は $W/mutation.txt。
W=D:/PoB_work/c166cu_work; T=D:/PoB_work/wt_c166cu_mut; O=$W/mutation.txt; S=$(cd "$(dirname "$0")" && pwd)
mkdir -p $W/tmp; export TEMP=$W/tmp TMP=$W/tmp AVALONIA_TELEMETRY_OPTOUT=1
cd $T || exit 1
echo "# (1506) c166cu 突然変異 木=$(git rev-parse --short HEAD) $(date '+%F %T')" > $O
for m in mu0 mu1 mu2 mu3 mu4; do
  git checkout -q -- PriceOfBread.SimCore
  [ $m != mu0 ] && { python -X utf8 $S/mut.py $m > $W/mut_$m.edit.txt 2>&1 || { echo "$m 編集に失敗" >> $O; continue; }; }
  dotnet build PriceOfBread.Tests -c Release --artifacts-path $W/art_mut -v q -nologo > $W/mut_$m.build.txt 2>&1 || { echo "$m BUILDFAIL" >> $O; continue; }
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $W/art_mut --no-build --filter "FullyQualifiedName~ClsflowInstrumentTests" > $W/mut_$m.test.txt 2>&1
  echo "$m rc=$? $(grep -E '合計:' $W/mut_$m.test.txt | tail -1 | cut -c1-90)" >> $O
  grep -E "^\s+失敗 " $W/mut_$m.test.txt | cut -c1-120 >> $O
done
git checkout -q -- PriceOfBread.SimCore
