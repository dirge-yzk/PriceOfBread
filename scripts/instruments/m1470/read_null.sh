#!/usr/bin/env bash
# (1470) 合流：新しいヌル腕 N1・N2 の止める線と記録だけを読む（read_m1470.sh の部分・次の波の基準の写し元〔readN1・readN2 の stop906・stop1330〕）。
#   使い方: bash read_null.sh <ins（D:/ の形）> <タグ> <出力フォルダ（D:/ の形）>
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; TAG=${2:?タグ}; OUT=${3:?出力}; SB=1
mkdir -p "$OUT"; cd "$R"
bash "$S/c78gz/stoplines906.sh" "$INS" "$OUT/stop906.txt" "$SB" > "$OUT/stop906.log" 2>&1; echo "stop906 rc=$?"
bash "$S/c139sl/stoplines1330.sh" "$INS" "$OUT/stop1330.txt" "$SB" > "$OUT/stop1330.log" 2>&1; echo "stop1330 rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$INS" -v4 > "$OUT/hol_v4.txt" 2>&1; echo "hol rc=$?"
python -X utf8 -I "$S/m808/gdp_zero10.py" arm=$INS base=$INS > "$OUT/gdp_zero10.txt" 2>&1; echo "gdpz rc=$?"
python -X utf8 -I "$S/brk693/plvl_seeds.py" "$INS" > "$OUT/plvl.txt" 2>&1; echo "plvl rc=$?"
python -X utf8 -I "$S/m975/ukdef975.py" "$INS" "$SB" > "$OUT/ukdef.txt" 2>&1; echo "ukdef rc=$?"
bash "$S/ng.sh" "$INS" "$TAG" "$OUT/ng" rd:$R/measurements/ng1462_20261130:m1462 > "$OUT/ng.txt" 2>&1; echo "ng rc=$?"
python -X utf8 -I $S/m1470/steam_path.py arm=$INS > "$OUT/steam_path.txt" 2>&1; echo "steam rc=$?"
echo READDONE
