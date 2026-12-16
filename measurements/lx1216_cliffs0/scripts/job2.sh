#!/bin/bash
# job2.sh CODE COEF SEED QUARTERS  … CODE＝組み上げの腕（base/g831/g1040/g1965）、COEF＝0（ずらさない）/ffs/pas
code=$1; cf=$2; s=$3; q=$4; d=/home/user/ch2/runs/$code/$cf/s$s
rm -rf $d; mkdir -p $d
export POB_INSTRUMENTS=$d/ins POB_INSTRUMENTS_NATIONS=フランス,日本,イギリス,アメリカ,ロシア,プロイセン,オーストリア,サルデーニャ＝ピエモンテ,清
case $cf in
  0) ;;
  ffs) export POB_COEF="FoodFillSmoothing=0.2000000002";;
  pas) export POB_COEF="PriceAdjustSpeed=0.13000000013";;
esac
cd /home/user/PriceOfBread/PriceOfBread.Runner
t0=$(date +%s)
dotnet /home/user/ch2/bin/$code/PriceOfBread.Runner.dll selfplay-batch 1 - 0 $s $q > $d/rep.txt 2> $d/err.txt
echo "exit=$? sec=$(( $(date +%s)-t0 ))" > $d/done.txt
