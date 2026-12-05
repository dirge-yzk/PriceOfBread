#!/usr/bin/env bash
# (1620) 合流の記録の読み手（dm と vi・採否に使わない）：dm の紙の台本 rowdiff.py（成績表の行の一致）と tabcmp.py（表のバイトの一致・任意）・
#   世界の値（gdpgrow・foodmet・statefac）・vb の反証役の量（aib_rgo）・vi の計器の初読み（vi_aib）を腕と基線に掛ける。
#   使い方: bash read_dm_m1620.sh <腕の ins> <基線の ins> <腕の成績表> <基線の成績表> <種の起点> <種の終わり> <出力フォルダ> [tabcmp=1]
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
A=${1:?腕}; B=${2:?基線}; CA=${3:?腕の成績表}; CB=${4:?基線の成績表}; S0=${5:?起点}; S1=${6:?終わり}; O=${7:?出力}; TC=${8:-0}
mkdir -p "$O"
python -X utf8 -I $S/c187dm/rowdiff.py "$CB" "$CA" "$O/rowdiff.tsv" > "$O/rowdiff.txt" 2>&1; echo "rowdiff rc=$?"
python -X utf8 -I $S/m1609/gdpgrow.py arm="$A" base="$B" $S0 $S1 > "$O/gdpgrow.txt" 2>&1; echo "gdpgrow rc=$?"
python -X utf8 -I $S/m1605/foodmet.py arm="$A" base="$B" $S0 $S1 > "$O/foodmet.txt" 2>&1; echo "foodmet rc=$?"
python -X utf8 -I $S/m1605/statefac.py arm="$A" base="$B" $S0 $S1 > "$O/statefac.txt" 2>&1; echo "statefac rc=$?"
python -X utf8 -I $S/m1617/aib_rgo.py base="$B" arm="$A" $S0 $S1 > "$O/aib_rgo.txt" 2>&1; echo "aib_rgo rc=$?"
python -X utf8 -I $S/m1620/vi_aib.py "$A" $S0 $S1 > "$O/vi_aib.txt" 2>&1; echo "vi_aib rc=$?"
if [ "$TC" = 1 ]; then python -X utf8 -I $S/c187dm/tabcmp.py "$B" "$A" $S0 $S1 > "$O/tabcmp.txt" 2>&1; echo "tabcmp rc=$?"; fi
echo DMREADDONE
