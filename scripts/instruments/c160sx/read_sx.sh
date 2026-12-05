#!/usr/bin/env bash
# (1480) sx 腕 B の読み手（読むだけ・read_m1476.sh の写しから線 pr・qc の門を外し、主の判定 cmp_armb.py・発火の数え・an_h2 -res を足した）。
#   bash read_sx.sh <腕の作業フォルダ（POB_WORK・D:/ か E:/ の形）> <タグ（例 c160sxB_10）> <出力フォルダ（D:/ か E:/ の形）>
#   bash read_sx.sh --stop <ins> <出力フォルダ>   … 止める線の 2 本だけ（基準とヌル腕を同じ台本で数え直す）
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
K=D:/PoB_work/keep_1476
cd "$R"
if [ "$1" = --stop ]; then INS=$2; OUT=$3; mkdir -p "$OUT"
  bash "$S/c78gz/stoplines906.sh" "$INS" "$OUT/stop906.txt" 1 > "$OUT/stop906.log" 2>&1; echo "stop906 rc=$?"
  bash "$S/c139sl/stoplines1330.sh" "$INS" "$OUT/stop1330.txt" 1 > "$OUT/stop1330.log" 2>&1; echo "stop1330 rc=$?"
  exit 0; fi
W=${1:?作業フォルダ}; TAG=${2:?タグ}; OUT=${3:?出力}; INS=$W/out_$TAG/ins; mkdir -p "$OUT"
python -X utf8 -I -u $D0/cmp_armb.py "$R" "$W" "$TAG" > "$OUT/cmp.txt" 2>&1; echo "cmp rc=$?"
python -X utf8 -I $D0/count_fire.py "$INS" > "$OUT/fire.txt" 2>&1; echo "fire rc=$?"
python -X utf8 -I $D0/count_cpop_any.py "$INS" > "$OUT/cpop_any.txt" 2>&1; echo "cpop_any rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$INS" -v4 > "$OUT/hol_v4.txt" 2>&1; echo "hol rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$INS" -v4 -res > "$OUT/hol_v4res.txt" 2>&1; echo "holres rc=$?"
bash "$S/c78gz/stoplines906.sh" "$INS" "$OUT/stop906.txt" 1 > "$OUT/stop906.log" 2>&1; echo "stop906 rc=$?"
bash "$S/c139sl/stoplines1330.sh" "$INS" "$OUT/stop1330.txt" 1 > "$OUT/stop1330.log" 2>&1; echo "stop1330 rc=$?"
python -X utf8 -I $S/m1017/popjump1017.py B=$INS base=$K/base_ins N1=$K/n1 > "$OUT/popjump.txt" 2>&1; echo "popjump rc=$?"
python -X utf8 -I $S/c11fl/pxjump.py arm=$INS base=$K/base_ins n1=$K/n1 > "$OUT/pxjump.txt" 2>&1; echo "pxjump rc=$?"
python -X utf8 -I "$S/m808/gdp_zero10.py" arm=$INS base=$K/base_ins > "$OUT/gdp_zero10.txt" 2>&1; echo "gdpz rc=$?"
python -X utf8 -I "$S/brk693/plvl_seeds.py" "$INS" > "$OUT/plvl.txt" 2>&1; echo "plvl rc=$?"
python -X utf8 -I "$S/m975/ukdef975.py" "$INS" 1 > "$OUT/ukdef.txt" 2>&1; echo "ukdef rc=$?"
grep -h "推定" "$W/b10_$TAG.txt.cost" > "$OUT/cost.txt" 2>&1
bash "$S/ng.sh" "$INS" "$TAG" "$OUT/ng" rd:$R/measurements/ng1476_20261130:m1476 > "$OUT/ng.txt" 2>&1; echo "ng rc=$?"
