#!/usr/bin/env bash
# (1486) c161cp 腕 B の読み手：止める線と記録（c159qc/read_qc.sh の写し・基準を keep_1482 と m1482 へ・an_h2 -res を足し、線 qc の台本を paper1486.py へ）。
#   使い方: bash read_cp.sh <ins（D:/ か E:/ の形）> <成績表（D:/ の形）> <タグ> <出力フォルダ（D:/ の形）>
#   止める線の 100 倍の基準とヌル腕（keep_1482 の base_ins・n1）は measurements/m1482_20261201/readM・readN1 の stop906.txt・stop1330.txt を写す（同じ keep・同じ台本の出力）。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; CARD=${2:?成績表}; TAG=${3:?タグ}; OUT=${4:?出力}; SB=1
K=E:/PoB_work/keep_1482; BASE=D:/PoB_work/keep_1482/base_ins
BCARD=b10_20261201_m1482_ins
NGB=ng1482_20261201:m1482
mkdir -p "$OUT"
cd "$R"
RM=$R/measurements/m1482_20261201
for t in stop906 stop1330; do cp "$RM/readM/$t.txt" "$OUT/${t}_base.txt"; cp "$RM/readN1/$t.txt" "$OUT/${t}_n1.txt"; done; echo "stop base copied"
python -X utf8 -I $S/m1017/popjump1017.py B=$INS base=$BASE N1=$K/n1 > "$OUT/popjump.txt" 2>&1; echo "popjump rc=$?"
bash "$S/c78gz/stoplines906.sh" "$INS" "$OUT/stop906.txt" "$SB" > "$OUT/stop906.log" 2>&1; echo "stop906 rc=$?"
bash "$S/c139sl/stoplines1330.sh" "$INS" "$OUT/stop1330.txt" "$SB" > "$OUT/stop1330.log" 2>&1; echo "stop1330 rc=$?"
python -X utf8 -I $S/c11fl/pxjump.py arm=$INS base=$BASE n1=$K/n1 > "$OUT/pxjump.txt" 2>&1; echo "pxjump rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$INS" -v4 > "$OUT/hol_v4.txt" 2>&1; echo "hol rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$INS" -v4 -res > "$OUT/hol_v4res.txt" 2>&1; echo "holres rc=$?"
cp "$RM/readM/hol_v4.txt" "$OUT/hol_v4_base.txt"
python -X utf8 -I "$S/m808/gdp_zero10.py" arm=$INS base=$BASE > "$OUT/gdp_zero10.txt" 2>&1; echo "gdpz rc=$?"
python -X utf8 -I "$S/brk693/plvl_seeds.py" "$INS" > "$OUT/plvl.txt" 2>&1; echo "plvl rc=$?"
python -X utf8 -I "$S/m975/ukdef975.py" "$INS" "$SB" > "$OUT/ukdef.txt" 2>&1; echo "ukdef rc=$?"
grep -h "推定" "$CARD.cost" > "$OUT/cost.txt" 2>&1
python -X utf8 -I - "$CARD" "$R/measurements/$BCARD" > "$OUT/card_difflines.txt" <<'PY'
import sys
a=[l for l in open(sys.argv[1],'rb').read().split(b'\n') if b'SOURCE-HASH' not in l]
b=[l for l in open(sys.argv[2],'rb').read().split(b'\n') if b'SOURCE-HASH' not in l]
print(sum(1 for x,y in zip(a,b) if x!=y)+abs(len(a)-len(b)), len(a), len(b))
PY
python -X utf8 -I "$S/brk693/home_break.py" arm=$INS base=$BASE n1=$K/n1 --test arm > "$OUT/home_break.txt" 2>&1; echo "home rc=$?"
bash "$S/ng.sh" "$INS" "$TAG" "$OUT/ng" rd:$R/measurements/$NGB > "$OUT/ng.txt" 2>&1; echo "ng rc=$?"
# 線 cp の門と記録（G-W〈データが入った確かめ〉・L-H・旧の都の持ち主・州の持ち数・露の 1913 年の順位）
python -X utf8 -I $S/c161cp/paper1486.py $INS > "$OUT/paper_armB.txt" 2>&1; echo "paper rc=$?"
SB=$SB python -X utf8 -I "$S/m1425/lk_gate_r.py" "$INS" 10 --wars-only > "$OUT/wars.txt" 2>&1; echo "wars rc=$?"
echo READDONE
