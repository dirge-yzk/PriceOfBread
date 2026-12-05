#!/usr/bin/env bash
# (1580) 合流の読み手：挙動の線 c178hs・c178im を合わせた木の腕（M・S11）で止める線と記録を読む（m1568/read_m1568.sh の写し・lk と ef の台本〔rec_lk・rec_tf・boom2・elec_lock_read・elec_disc〕を外し、c178hs の world_rec.py を足した・c178im は scripts/instruments/c178im/read_im3.sh を別に掛ける）。
#   使い方: bash read_m1580.sh <ins（D:/ か E:/ の形）> <成績表（D:/ の形・無ければ -）> <基準の成績表（measurements/ の名）> <基準の生（D:/ か E:/ の形）> <タグ> <出力フォルダ（D:/ の形）> <種の起点 1|11>
#   既定の道（指示の 3 つを直した）：K＝D:/PoB_work/keep_1568（n1）・NGB＝ng1568_20261203:m1568・RM＝measurements/m1568_20261203（readM・readS11 の stop906・stop1330 を基準として写す）。
#   ヌル腕の止める線の数は measurements/m1487_20261201/readN1 の stop906.txt・stop1330.txt を写す（台本は同じ版）。
#   基準の生：種 1〜10＝D:/PoB_work/keep_1574/base_ins・種 11〜20＝D:/PoB_work/keep_1568/a11。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; CARD=${2:?成績表}; BCARD=${3:?基準の成績表}; BASE=${4:?基準の生}; TAG=${5:?タグ}; OUT=${6:?出力}; SB=${7:?種の起点}
K=${K:-D:/PoB_work/keep_1568}
NGB=${NGB:-ng1568_20261203:m1568}
SE=$((SB+9))
mkdir -p "$OUT"
cd "$R"
if [ "${COPYBASE:-1}" = 1 ]; then RM=$R/measurements/m1568_20261203; RN=$R/measurements/m1487_20261201/readN1; RD=$RM/$([ "$SB" = 11 ] && echo readS11 || echo readM)
  for t in stop906 stop1330; do cp "$RD/$t.txt" "$OUT/${t}_base.txt"; cp "$RN/$t.txt" "$OUT/${t}_n1.txt"; done; echo "stop base copied from $RD・$RN"; fi
python -X utf8 -I $S/c178hs/world_rec.py "$BASE" "$INS" "$K/n1" "$SB" 10 > "$OUT/world_rec.txt" 2>&1; echo "world_rec rc=$?"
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
