#!/usr/bin/env bash
# (1465) c158et 腕 B の読み手：止める線と記録（m1462/read_m1462.sh を基準 m1462・keep_1462 で呼ぶ＋この線の記録 et_read.py）。
#   使い方: bash read_et.sh <ins（D:/ の形）> <成績表（D:/ の形）> <出力フォルダ（D:/ の形）>
#   止める線の 100 倍の基準とヌル腕は measurements/m1462_20261130/readM・readN1・readN2 の stop906.txt・stop1330.txt を写す（同じ keep_1462・同じ台本の版）。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; CARD=${2:?成績表}; OUT=${3:?出力}
mkdir -p "$OUT"
RM=$R/measurements/m1462_20261130
for t in stop906 stop1330; do cp "$RM/readM/$t.txt" "$OUT/${t}_base.txt"; cp "$RM/readN1/$t.txt" "$OUT/${t}_n1.txt"; cp "$RM/readN2/$t.txt" "$OUT/${t}_n2.txt"; done
K=D:/PoB_work/keep_1462 NGB=ng1462_20261130:m1462 N1C=b10_20261130_m1462_n1_ins N2C=b10_20261130_m1462_n2_ins COPYBASE=0 \
  bash "$S/m1462/read_m1462.sh" "$INS" "$CARD" b10_20261130_m1462_ins E:/PoB_work/keep_1462/base_ins c158etB "$OUT" 1
python -X utf8 -I "$S/c158et/et_read.py" "$INS" > "$OUT/et_read.txt" 2>&1; echo "et_read rc=$?"
python -X utf8 -I "$S/c158et/et_read.py" E:/PoB_work/keep_1462/base_ins > "$OUT/et_read_base.txt" 2>&1; echo "et_read_base rc=$?"
echo ETREADDONE
