#!/bin/bash
# job.sh ARM SEED QUARTERS TABLES
arm=$1; s=$2; q=$3; tb=$4; d=/home/user/ch/runs/$arm/s$s
rm -rf $d; mkdir -p $d
export POB_INSTRUMENTS=$d/ins POB_INSTRUMENTS_NATIONS=フランス,日本,イギリス,アメリカ,ロシア,プロイセン,オーストリア,サルデーニャ＝ピエモンテ,清
[ -n "$tb" ] && export POB_INSTRUMENTS_TABLES=$tb
case $arm in
  base*) ;;
  pas*) export POB_COEF="PriceAdjustSpeed=0.13000000013";;
  ffs*) export POB_COEF="FoodFillSmoothing=0.2000000002";;
  dis*) export POB_COEF="DiscoveryOwnHalfPerMonth=12.5677000125677";;
  exb*) export POB_COEF="ExpansionWillBourgeois=0.4000000004";;
  ies*) export POB_COEF="InflationExpectationSmoothing=0.34000000034";;
esac
cd /home/user/PriceOfBread/PriceOfBread.Runner
t0=$(date +%s)
dotnet run -c Release --no-build -- selfplay-batch 1 - 0 $s $q > $d/rep.txt 2> $d/err.txt
echo "exit=$? sec=$(( $(date +%s)-t0 ))" > $d/done.txt
