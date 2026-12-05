#!/usr/bin/env bash
# (1621) c188vb の紙の台本（合流が M と S11 にそのまま掛ける・全て記録＝採否は合流の M と S11 の止める線と単体の機構の試験）：
#   選びの段（vi_aib.py＝aib_s の pickRegions・pickDiff・oldOutside・newOutside）・着工の段（aib_rgo.py＝startedGoods の器の外の財の割合）・
#   建設と席と資本家の層（c186vb/head_read.py＝国営の席の割合・資本家の層）・世界の実質 GDP の伸び（m1609/gdpgrow.py）・vb_extra（工業化度の和・英の小銃の在庫・国営の席の州）・
#   §0 の頭の読み（c188vb/head22.py＝民間の建設の望みと支出÷名目 GDP・国営の着工÷名目 GDP）を、腕の生と基線の生に当てる。
#   使い方: bash read_vb_m1621.sh <腕の ins（D:/ か E:/ の形）> <基線の ins> <種の起点> <種の終わり> <出力フォルダ>
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
A=${1:?腕}; B=${2:?基線}; S0=${3:?起点}; S1=${4:?終わり}; O=${5:?出力}
mkdir -p "$O"
python -X utf8 -I $S/m1620/vi_aib.py "$A" $S0 $S1 > "$O/vi_aib_arm.txt" 2>&1; echo "vi_aib arm rc=$?"
python -X utf8 -I $S/m1620/vi_aib.py "$B" $S0 $S1 > "$O/vi_aib_base.txt" 2>&1; echo "vi_aib base rc=$?"
python -X utf8 -I $S/m1617/aib_rgo.py base="$B" arm="$A" $S0 $S1 > "$O/aib_rgo.txt" 2>&1; echo "aib_rgo rc=$?"
python -X utf8 -I $S/c186vb/head_read.py base="$B" arm="$A" $S0 $S1 > "$O/head_read.txt" 2>&1; echo "head_read rc=$?"
python -X utf8 -I $S/m1609/gdpgrow.py arm="$A" base="$B" $S0 $S1 > "$O/gdpgrow.txt" 2>&1; echo "gdpgrow rc=$?"
python -X utf8 -I $S/m1617/vb_extra.py base="$B" arm="$A" $S0 $S1 > "$O/vb_extra.txt" 2>&1; echo "vb_extra rc=$?"
python -X utf8 -I $S/c188vb/head22.py "$A" "$B" $S0 $S1 > "$O/head22.txt" 2>&1; echo "head22 rc=$?"
