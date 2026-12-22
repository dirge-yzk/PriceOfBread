#!/usr/bin/env bash
# (1426) split_suite.sh が xargs -P で呼ぶ内部の 1 本：split_one.sh <名> <作業フォルダ> <artifacts> <フィルタ>
#   名＝filters.sh の SPLIT_NAMES の名（H1 H2 I1 I2 T1 T2 R か H R）→ 絞り方は 4 つ目・結果は tests_<名>.trx
#   (suite1222) 名が UI・FULL・SL の時は組と同じ枠で回す別の仕事：UI＝画面の試験（ui.trx）・FULL＝全長の試験（full.trx・4 つ目は無視して Category=FullLength）・SL＝savetest と leakhunt（saveleak.sh）。
#   どれも終わると rc_<名>.txt と end_<名>.txt を書く（split_suite.sh が組・UI・FULL の終了コードを見る。SL は rc でなく出力の文で saveleak_ok.sh が判定する）。
N=$1; WK=$2; A=$3; F=$4
date +%s > "$WK/start_$N.txt"   # 始まりの印＝rc が無い時に〈起きていない〉と〈途中で死んだ〉を分ける
mkdir -p "$WK/tmp$N"   # (spd1201) 名が H と R の 2 つでなくなったので、ここで作る
export AVALONIA_TELEMETRY_OPTOUT=1 TEMP=$WK/tmp$N TMP=$WK/tmp$N
cd "$(dirname "$0")/../../.."
case "$N" in
  UI)   dotnet test PriceOfBread.Tests.Ui -c Release --artifacts-path "$A" --no-build --logger "trx;LogFileName=ui.trx" --results-directory "$WK/trx" > "$WK/t_ui.txt" 2>&1 ;;
  FULL) dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --no-build --filter "Category=FullLength" --logger "trx;LogFileName=full.trx" --results-directory "$WK/trx" > "$WK/t_full.txt" 2>&1 ;;
  SL)   POB_WORK=$WK SAVELEAK_SRC=$(pwd) bash "$(pwd)/scripts/instruments/saveleak.sh" > /dev/null 2>&1 ;;
  *)    dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --no-build --filter "$F" --logger "trx;LogFileName=tests_$N.trx" --results-directory "$WK/trx" > "$WK/t_$N.txt" 2>&1 ;;
esac
echo $? > "$WK/rc_$N.txt"; date +%s > "$WK/end_$N.txt"
