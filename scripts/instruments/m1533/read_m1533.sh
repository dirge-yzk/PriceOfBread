#!/usr/bin/env bash
# (1533) 合流の読み手：挙動の線 c171vd（paper_vd.py の R1〜R5・R4Y＝史実の桁の線・KTOP・LATER）と止める線と記録を合わせた木の腕（M・S11）で読む（m1528/read_m1528.sh の写し・rc_read を外し、基準を m1528 へ直した）（m1515/read_m1515.sh の写し・rec_tf と sfbias を rc_read と paper_vd へ替えた・既定の道を今の基線 m1515 と KEEPNULL keep_1515 へ直した）。
#   使い方: bash read_m1533.sh <ins（D:/ か E:/ の形）> <成績表（D:/ の形・無ければ -）> <基準の成績表（measurements/ の名）> <基準の生（D:/ か E:/ の形）> <タグ> <出力フォルダ（D:/ の形）> <種の起点 1|11>
#   止める線の 100 倍の基準（m1515＝種 1〜10 は keep_1523/base_ins と同じ軌道・種 11〜20 は keep_1515/a11）とヌル腕（keep_1515/n1＝m1487 の軌道）は measurements/m1515_20261202/readM・readS11 と measurements/m1487_20261201/readN1 の stop906.txt・stop1330.txt を写す（台本は同じ版）。
#   PVD＝paper_vd.py の道（既定＝c171vd/paper_vd.py）。基準＝m1528（measurements/m1528_20261202/readMrc・readS11rc）・NG の基準 ng1528_20261202。
#   線の門：rc・vd は単体の機構の試験（⓪ のフルスイート）と止める線。vd は史実の桁の線（paper_vd.py の R4Y・読み方は measurements/m1533_20261202/predict.txt [5]）。rc_read と paper_vd のほかの段は記録。空洞化は an_h2 -v4 と -v4 -res。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; CARD=${2:?成績表}; BCARD=${3:?基準の成績表}; BASE=${4:?基準の生}; TAG=${5:?タグ}; OUT=${6:?出力}; SB=${7:?種の起点}
K=${K:-E:/PoB_work/keep_1515}
NGB=${NGB:-ng1528_20261202:m1528}
mkdir -p "$OUT"
cd "$R"
if [ "${COPYBASE:-1}" = 1 ]; then RM=$R/measurements/m1528_20261202; RN=$R/measurements/m1487_20261201/readN1; RD=$RM/$([ "$SB" = 11 ] && echo readS11rc || echo readMrc)
  for t in stop906 stop1330; do cp "$RD/$t.txt" "$OUT/${t}_base.txt"; cp "$RN/$t.txt" "$OUT/${t}_n1.txt"; done; echo "stop base copied from $RD・$RN"; fi
python -X utf8 -I ${PVD:-$S/c171vd/paper_vd.py} "$BASE" "$INS" "$SB" 10 > "$OUT/paper_vd.txt" 2>&1; echo "paper_vd rc=$?"
[ "$SB" = 1 ] && { python -X utf8 -I $S/m1533/mc_nation.py "$BASE" "$INS" "$SB" 10 > "$OUT/mc_nation.txt" 2>&1; echo "mc_nation rc=$?"; }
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
