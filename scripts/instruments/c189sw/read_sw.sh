#!/usr/bin/env bash
# (1625) c189sw の紙の台本（合流が M と S11 にそのまま掛ける・全て記録＝採否は合流の M と S11 の止める線と単体の機構の試験）：
#   §0 の頭の読み（head24.py＝国営と民間の席・国営の着工と完成・民間の建った単位と傷み・建て直し 0 の下界）・
#   国営の席の割合と資本家の層（c186vb/head_read.py）・世界の実質 GDP の伸び（m1609/gdpgrow.py）・国営が過半の州（m1617/vb_extra.py）・
#   extra_sw.py（反証役の中 1・中 2 の記録：目標 1 の割合・待ち・AI の着工・建設の支出）・
#   国庫の国営の建設の支出と国営の赤字の請求（m1605/statefac.py）を腕の生と基線の生に当て、judge_sw.py で予言の当たり外れを並べる。
#   使い方: bash read_sw.sh <腕の ins（D:/ か E:/ の形）> <基線の ins> <種の起点> <種の終わり> <出力フォルダ> [band=lo,hi]
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
A=${1:?腕}; B=${2:?基線}; S0=${3:?起点}; S1=${4:?終わり}; O=${5:?出力}; BAND=${6:-}
mkdir -p "$O"
python -X utf8 -I $S/c189sw/head24.py base="$B" arm="$A" $S0 $S1 > "$O/head24.txt" 2>&1; echo "head24 rc=$?"
python -X utf8 -I $S/c186vb/head_read.py base="$B" arm="$A" $S0 $S1 > "$O/head_read.txt" 2>&1; echo "head_read rc=$?"
python -X utf8 -I $S/m1609/gdpgrow.py arm="$A" base="$B" $S0 $S1 > "$O/gdpgrow.txt" 2>&1; echo "gdpgrow rc=$?"
python -X utf8 -I $S/m1617/vb_extra.py base="$B" arm="$A" $S0 $S1 > "$O/vb_extra.txt" 2>&1; echo "vb_extra rc=$?"
python -X utf8 -I $S/m1605/statefac.py arm="$A" base="$B" $S0 $S1 > "$O/statefac.txt" 2>&1; echo "statefac rc=$?"
python -X utf8 -I $S/c189sw/extra_sw.py base="$B" arm="$A" $S0 $S1 > "$O/extra_sw.txt" 2>&1; echo "extra_sw rc=$?"
python -X utf8 -I $S/c189sw/judge_sw.py "$O" $BAND > "$O/judge.txt" 2>&1; echo "judge rc=$?"
