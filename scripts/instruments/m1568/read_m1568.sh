#!/usr/bin/env bash
# (1568) 合流の読み手：挙動の線 c176lk・c176ef の記録の台本と止める線を合わせた木の腕（M・S11）で読む（m1562/read_m1562.sh の写し・read_gs.py・compare.py・paper_sc.py を外し、c176lk の rec_lk・rec_tf・boom2 と c176ef の elec_lock_read・m1562 の elec_disc を足した）。
#   使い方: bash read_m1562.sh <ins（D:/ か E:/ の形）> <成績表（D:/ の形・無ければ -）> <基準の成績表（measurements/ の名）> <基準の生（D:/ か E:/ の形）> <タグ> <出力フォルダ（D:/ の形）> <種の起点 1|11>
#   既定の道（指示の 3 つを直した）：K＝E:/PoB_work/keep_1562（n1）・NGB＝ng1562_20261203:m1562・RM＝measurements/m1562_20261203（readM・readS11 の stop906・stop1330 を基準として写す）。
#   ヌル腕の止める線の数は measurements/m1487_20261201/readN1 の stop906.txt・stop1330.txt を写す（台本は同じ版）。
#   基準の生：種 1〜10＝E:/PoB_work/keep_1562/base_ins・種 11〜20＝E:/PoB_work/keep_1562/a11。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; CARD=${2:?成績表}; BCARD=${3:?基準の成績表}; BASE=${4:?基準の生}; TAG=${5:?タグ}; OUT=${6:?出力}; SB=${7:?種の起点}
K=${K:-E:/PoB_work/keep_1562}
NGB=${NGB:-ng1562_20261203:m1562}
SE=$((SB+9))
mkdir -p "$OUT"
cd "$R"
if [ "${COPYBASE:-1}" = 1 ]; then RM=$R/measurements/m1562_20261203; RN=$R/measurements/m1487_20261201/readN1; RD=$RM/$([ "$SB" = 11 ] && echo readS11 || echo readM)
  for t in stop906 stop1330; do cp "$RD/$t.txt" "$OUT/${t}_base.txt"; cp "$RN/$t.txt" "$OUT/${t}_n1.txt"; done; echo "stop base copied from $RD・$RN"; fi
PYTHONIOENCODING=utf-8 python -X utf8 -I $S/c176lk/rec_lk.py --base "$BASE" --arm "$INS" --seeds $SB-$SE --out "$OUT/rec_lk.txt" > "$OUT/rec_lk.log" 2>&1; echo "rec_lk rc=$?"
PYTHONIOENCODING=utf-8 python -X utf8 -I $S/c176lk/rec_tf.py --base "$BASE" --arm "$INS" --seeds $SB-$SE --out "$OUT/rec_tf.txt" > "$OUT/rec_tf.log" 2>&1; echo "rec_tf rc=$?"
PYTHONIOENCODING=utf-8 python -X utf8 -I $S/c176lk/boom2.py --base "$BASE" --arm "$INS" --seeds $SB-$SE --out "$OUT/boom2.txt" > "$OUT/boom2.log" 2>&1; echo "boom2 rc=$?"
PYTHONIOENCODING=utf-8 python -X utf8 -I $S/c176ef/elec_lock_read.py "$BASE" "$INS" "$SB" 10 "$OUT/elec" > "$OUT/elec_lock.txt" 2>&1; echo "elec_lock rc=$?"
PYTHONIOENCODING=utf-8 python -X utf8 -I $S/m1562/elec_disc.py "$INS" "$SB" 10 > "$OUT/elec_disc.txt" 2>&1; echo "elec_disc rc=$?"
python -X utf8 -I $S/m186/an_trade186.py t "$INS" > "$OUT/trade186.txt" 2>&1; echo "trade186 rc=$?"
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
a=[l.rstrip(b'\r') for l in open(sys.argv[1],'rb').read().split(b'\n') if b'SOURCE-HASH' not in l]
b=[l.rstrip(b'\r') for l in open(sys.argv[2],'rb').read().split(b'\n') if b'SOURCE-HASH' not in l]
print(sum(1 for x,y in zip(a,b) if x!=y)+abs(len(a)-len(b)), len(a), len(b))
PY
fi
python -X utf8 -I "$S/brk693/home_break.py" arm=$INS base=$BASE n1=$K/n1 --test arm > "$OUT/home_break.txt" 2>&1; echo "home rc=$?"
bash "$S/ng.sh" "$INS" "$TAG" "$OUT/ng" rd:$R/measurements/$NGB > "$OUT/ng.txt" 2>&1; echo "ng rc=$?"
SB=$SB python -X utf8 -I "$S/m1425/lk_gate_r.py" "$INS" 10 --wars-only > "$OUT/wars.txt" 2>&1; echo "wars rc=$?"
echo READDONE
