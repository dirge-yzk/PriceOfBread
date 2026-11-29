#!/usr/bin/env bash
# (1454) 合流の読み手：挙動の線 c156mp・c156fx の門と止める線と記録を合わせた木の腕（M・S11・ヌル腕）で読む（m1446/read_m1446.sh の写し・基準を keep_1446 と m1446 へ・門を mp へ・fx は記録の読み手 fx_rec）。
#   使い方: bash read_m1446.sh <ins（D:/ の形）> <成績表（D:/ の形・無ければ -）> <基準の成績表（measurements/ の名）> <基準の生（D:/ の形）> <タグ> <出力フォルダ（D:/ の形）> <種の起点 1|11>
#   止める線の 100 倍の基準とヌル腕（keep_1446 の base・a11・n1・n2）は measurements/m1446_20261129/readM（種 1〜10）・readS11（種 11〜20）の stop906.txt・stop1330.txt と readN1・readN2 の同じ名を写す（同じ keep・数え直しを省く）。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; CARD=${2:?成績表}; BCARD=${3:?基準の成績表}; BASE=${4:?基準の生}; TAG=${5:?タグ}; OUT=${6:?出力}; SB=${7:?種の起点}
K=${K:-D:/PoB_work/keep_1446}
NGB=${NGB:-ng1446_20261129:m1446}
N1C=${N1C:-b10_20261129_m1446_n1_ins}; N2C=${N2C:-b10_20261129_m1446_n2_ins}
mkdir -p "$OUT"
cd "$R"
if [ "${COPYBASE:-1}" = 1 ]; then RM=$R/measurements/m1446_20261129; RD=$RM/$([ "$SB" = 11 ] && echo readS11 || echo readM)
  for t in stop906 stop1330; do cp "$RD/$t.txt" "$OUT/${t}_base.txt"; cp "$RM/readN1/$t.txt" "$OUT/${t}_n1.txt"; cp "$RM/readN2/$t.txt" "$OUT/${t}_n2.txt"; done; echo "stop base copied from $RD・readN1・readN2"; fi
python -X utf8 -I $S/m1017/popjump1017.py B=$INS base=$BASE N1=$K/n1 N2=$K/n2 > "$OUT/popjump.txt" 2>&1; echo "popjump rc=$?"
bash "$S/c78gz/stoplines906.sh" "$INS" "$OUT/stop906.txt" "$SB" > "$OUT/stop906.log" 2>&1; echo "stop906 rc=$?"
bash "$S/c139sl/stoplines1330.sh" "$INS" "$OUT/stop1330.txt" "$SB" > "$OUT/stop1330.log" 2>&1; echo "stop1330 rc=$?"
python -X utf8 -I $S/c11fl/pxjump.py arm=$INS base=$BASE n1=$K/n1 n2=$K/n2 > "$OUT/pxjump.txt" 2>&1; echo "pxjump rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$INS" -v4 > "$OUT/hol_v4.txt" 2>&1; echo "hol rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$BASE" -v4 > "$OUT/hol_v4_base.txt" 2>&1; echo "holbase rc=$?"
python -X utf8 -I "$S/m808/gdp_zero10.py" arm=$INS base=$BASE > "$OUT/gdp_zero10.txt" 2>&1; echo "gdpz rc=$?"
python -X utf8 -I "$S/brk693/plvl_seeds.py" "$INS" > "$OUT/plvl.txt" 2>&1; echo "plvl rc=$?"
python -X utf8 -I "$S/m975/ukdef975.py" "$INS" "$SB" > "$OUT/ukdef.txt" 2>&1; echo "ukdef rc=$?"
if [ "$CARD" != "-" ]; then
  python -X utf8 "$S/tools/nullgate.py" "$CARD" "$R/measurements/$BCARD" "$R/measurements/$N1C" "$R/measurements/$N2C" > "$OUT/nullgate.txt" 2>&1; echo "nullgate rc=$?"
  [ -f "$CARD.cost" ] && grep -h "推定" "$CARD.cost" > "$OUT/cost.txt" 2>&1
  diff <(grep -v SOURCE-HASH "$CARD") <(grep -v SOURCE-HASH "$R/measurements/$BCARD") | grep -c '^[<>]' > "$OUT/card_difflines.txt"
fi
python -X utf8 -I "$S/brk693/home_break.py" arm=$INS base=$BASE n1=$K/n1 --test arm > "$OUT/home_break.txt" 2>&1; echo "home rc=$?"
bash "$S/ng.sh" "$INS" "$TAG" "$OUT/ng" rd:$R/measurements/$NGB > "$OUT/ng.txt" 2>&1; echo "ng rc=$?"
# 線 mp の門（事前登録 m1449_20261129_prereg_mp.txt：種ごとに越境の移民の和 ≧ 基線の 1/10・米の 1850〜1913 年の受け入れは記録）・線 fx は記録の読み手（fx_rec・門ではない）
SB=$SB python -X utf8 -I $S/m1454/mp_gate_r.py $INS $BASE 10 > "$OUT/gate_mp.txt" 2>&1; echo "mp gate rc=$?"
python -X utf8 -I $S/c156fx/fx_rec.py arm=$INS base=$BASE > "$OUT/fx_rec.txt" 2>&1; echo "fxrec rc=$?"
SB=$SB python -X utf8 -I $S/m1446/ri_gate_r.py $INS $BASE > "$OUT/rec_ri.txt" 2>&1; echo "ri rec rc=$?"
SB=$SB python -X utf8 -I $S/m1446/ha2_gate_r.py $INS $BASE 10 > "$OUT/rec_ha2.txt" 2>&1; echo "ha2 rec rc=$?"
python -X utf8 -I $S/m1454/disc_loco2.py $INS $SB > "$OUT/disc_loco.txt" 2>&1; echo "disc rc=$?"
python -X utf8 -I $S/m1454/disc_loco2.py $BASE $SB > "$OUT/disc_loco_base.txt" 2>&1; echo "discb rc=$?"
python -X utf8 -I $S/m1439/sbu_sum.py arm=$INS base=$BASE n1=$K/n1 n2=$K/n2 SB=$SB > "$OUT/sbu.txt" 2>&1; echo "sbu rc=$?"
SB=$SB python -X utf8 -I "$S/m1425/lk_gate_r.py" "$INS" 10 --wars-only > "$OUT/wars.txt" 2>&1; echo "wars rc=$?"
SB=$SB python -X utf8 -I "$S/m1425/lk_gate_r.py" "$BASE" 10 --wars-only > "$OUT/wars_base.txt" 2>&1; echo "wars base rc=$?"
python -X utf8 -I $S/r1424/q2_rematch_fix.py $INS $SB-$((SB+9)) > "$OUT/rematch.txt" 2>&1; echo "rematch rc=$?"
echo READDONE
