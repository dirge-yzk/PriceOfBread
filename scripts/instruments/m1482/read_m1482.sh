#!/usr/bin/env bash
# (1482) 合流の読み手：挙動の線 c160sx の門と止める線と記録、恒等の線 c160tw の trrail_s の検算を合わせた木の腕（M・S11・N1）で読む（m1476/read_m1476.sh の写し・線 pr・qc の門と記録を外し、sx の発火の数え・an_h2 -res・tw の trrail_check を足した・基準は keep_1476 と m1476）。
#   使い方: bash read_m1482.sh <ins（D:/ か E:/ の形）> <成績表（D:/ の形・無ければ -）> <基準の成績表（measurements/ の名）> <基準の生（D:/ か E:/ の形）> <タグ> <出力フォルダ（D:/ の形）> <種の起点 1|11>
#   止める線の 100 倍の基準とヌル腕（keep_1476 の base_ins・a11・n1）は measurements/m1476_20261130/readM・readS11・readN1 の stop906.txt・stop1330.txt を写す（同じ keep・台本は同じ版）。
#   線の門：sx＝機構の試験（絞った試験）・発火の数え count_fire.py・count_cpop_any.py（記録）・空洞化は an_h2 -v4 と -v4 -res。tw＝trrail_check.py（基準の生と腕の生の trrail_s を種ごと）。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; CARD=${2:?成績表}; BCARD=${3:?基準の成績表}; BASE=${4:?基準の生}; TAG=${5:?タグ}; OUT=${6:?出力}; SB=${7:?種の起点}
K=${K:-D:/PoB_work/keep_1476}
NGB=${NGB:-ng1476_20261130:m1476}
mkdir -p "$OUT"
cd "$R"
if [ "${COPYBASE:-1}" = 1 ]; then RM=$R/measurements/m1476_20261130; RD=$RM/$([ "$SB" = 11 ] && echo readS11 || echo readM)
  for t in stop906 stop1330; do cp "$RD/$t.txt" "$OUT/${t}_base.txt"; cp "$RM/readN1/$t.txt" "$OUT/${t}_n1.txt"; done; echo "stop base copied from $RD・readN1"; fi
python -X utf8 -I $S/c160sx/count_fire.py "$INS" > "$OUT/fire.txt" 2>&1; echo "fire rc=$?"
python -X utf8 -I $S/c160sx/count_cpop_any.py "$INS" > "$OUT/cpop_any.txt" 2>&1; echo "cpop_any rc=$?"
: > "$OUT/trrail_check.txt"; for f in "$INS"/trrail_s*.tsv; do b=$(basename "$f"); [ -f "$BASE/$b" ] || continue
  echo "== $b" >> "$OUT/trrail_check.txt"; python -X utf8 -I $S/c160tw/trrail_check.py "$BASE/$b" "$f" >> "$OUT/trrail_check.txt" 2>&1; echo "rc=$?" >> "$OUT/trrail_check.txt"; done; echo "trrail rc_nonzero=$(grep -c '^rc=[^0]' "$OUT/trrail_check.txt")"
python -X utf8 -I $S/m1017/popjump1017.py B=$INS base=$BASE N1=$K/n1 > "$OUT/popjump.txt" 2>&1; echo "popjump rc=$?"
bash "$S/c78gz/stoplines906.sh" "$INS" "$OUT/stop906.txt" "$SB" > "$OUT/stop906.log" 2>&1; echo "stop906 rc=$?"
bash "$S/c139sl/stoplines1330.sh" "$INS" "$OUT/stop1330.txt" "$SB" > "$OUT/stop1330.log" 2>&1; echo "stop1330 rc=$?"
python -X utf8 -I $S/c11fl/pxjump.py arm=$INS base=$BASE n1=$K/n1 > "$OUT/pxjump.txt" 2>&1; echo "pxjump rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$INS" -v4 > "$OUT/hol_v4.txt" 2>&1; echo "hol rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$INS" -v4 -res > "$OUT/hol_v4res.txt" 2>&1; echo "holres rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$BASE" -v4 > "$OUT/hol_v4_base.txt" 2>&1; echo "holbase rc=$?"
python -X utf8 -I "$S/m808/gdp_zero10.py" arm=$INS base=$BASE > "$OUT/gdp_zero10.txt" 2>&1; echo "gdpz rc=$?"
python -X utf8 -I "$S/brk693/plvl_seeds.py" "$INS" > "$OUT/plvl.txt" 2>&1; echo "plvl rc=$?"
python -X utf8 -I "$S/m975/ukdef975.py" "$INS" "$SB" > "$OUT/ukdef.txt" 2>&1; echo "ukdef rc=$?"
if [ "$CARD" != "-" ]; then
  [ -f "$CARD.cost" ] && grep -h "推定" "$CARD.cost" > "$OUT/cost.txt" 2>&1
  python -X utf8 -I - "$CARD" "$R/measurements/$BCARD" > "$OUT/card_difflines.txt" <<'PY'
import sys
a=[l for l in open(sys.argv[1],'rb').read().split(b'\n') if b'SOURCE-HASH' not in l]
b=[l for l in open(sys.argv[2],'rb').read().split(b'\n') if b'SOURCE-HASH' not in l]
print(sum(1 for x,y in zip(a,b) if x!=y)+abs(len(a)-len(b)), len(a), len(b))
PY
fi
python -X utf8 -I "$S/brk693/home_break.py" arm=$INS base=$BASE n1=$K/n1 --test arm > "$OUT/home_break.txt" 2>&1; echo "home rc=$?"
bash "$S/ng.sh" "$INS" "$TAG" "$OUT/ng" rd:$R/measurements/$NGB > "$OUT/ng.txt" 2>&1; echo "ng rc=$?"
SB=$SB python -X utf8 -I "$S/m1425/lk_gate_r.py" "$INS" 10 --wars-only > "$OUT/wars.txt" 2>&1; echo "wars rc=$?"
echo READDONE
