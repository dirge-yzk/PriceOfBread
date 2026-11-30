#!/usr/bin/env bash
# (1484) c161ob：突然変異 μ1〜μ4 を使い捨ての木で 1 つずつ当て、触れた試験のクラスだけを回して赤と緑を表に書く。
#   bash scripts/instruments/c161ob/mut.sh <使い捨ての木（線の HEAD の worktree）> <作業フォルダ> <出力の表>
#   μ ごとに：当てる→Tests をビルド→絞った試験→git checkout で戻す。表の行＝μ・合格と失敗の数・赤の試験の名。
T=${1:?木}; WK=${2:?作業フォルダ}; OUT=${3:?出力}
HERE="$(cd "$(dirname "$0")" && pwd)"; A=$WK/mut_art; mkdir -p $WK/mut
f() { local o="" c; for c in "$@"; do o="${o:+$o|}FullyQualifiedName~PriceOfBread.Tests.$c."; done; printf '%s' "$o"; }
F_mu1=$(f ImmigrationDemandSaveObTests)
F_mu2=$(f StartWarmupTests StartWarmupTests2 StartWarmupTests3 StartWarmupTests4)
F_mu3=$(f MobilityTests MobilityPushTests UrxInstrumentTests MerchInstrumentTests ForcedExitEmptyPopSxTests SoldierVacancyFromZeroTests ScalarDeletionTests ConservationTests WarmupCallSiteObTests)
F_mu4=$(f UrbanFlowRealTests RdhInstrumentTests UrxInstrumentTests FamineGateReturnsRuralTests HousingGateSharedTests EmptyUrbanValueTests MigrationPairTests WarmupCallSiteObTests)
: > $OUT
echo "# (1484) c161ob 突然変異の表　木の HEAD $(git -C $T rev-parse --short HEAD)　$(date '+%F %T')" >> $OUT
for mu in ${MUS:-mu0 mu1 mu2 mu3 mu4}; do
  git -C $T checkout -q -- PriceOfBread.SimCore
  if [ $mu = mu0 ]; then FL="$F_mu1|$F_mu2|$F_mu3|$F_mu4"; else python -I -X utf8 $HERE/mut.py $T $mu >> $WK/mut/apply.txt || { echo "$mu 当てられない" >> $OUT; continue; }; v=F_$mu; FL=${!v}; fi
  ( cd $T && dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $WK/mut/build_$mu.txt 2>&1 ) || { echo "$mu BUILDFAIL" >> $OUT; continue; }
  ( cd $T && dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "Category!=FullLength&($FL)" --logger "trx;LogFileName=$mu.trx" --results-directory $WK/mut/trx > $WK/mut/test_$mu.txt 2>&1 )
  echo "$mu rc=$? $(grep -a '合計:' $WK/mut/test_$mu.txt | tr -s ' ' | cut -c1-120)" >> $OUT
  python -I -X utf8 -c "
import sys,re
b=open(sys.argv[1],'rb').read().decode('utf-8','replace')
for m in re.finditer(r'<UnitTestResult [^>]*testName=\"([^\"]+)\"[^>]*outcome=\"Failed\"',b): print('   赤 '+m.group(1))
" $WK/mut/trx/$mu.trx >> $OUT
done
git -C $T checkout -q -- PriceOfBread.SimCore
echo "END" >> $OUT
