#!/usr/bin/env bash
# (1462) 合流の読み手：挙動の線 c157lg・c157sl の止める線と記録を合わせた木の腕（M・S11・ヌル腕）で読む（m1454/read_m1454.sh の写し・基準を keep_1454 と m1454 へ・
#   lg の記録＝r1451/q1_terms.py・c157lg/paper_lg.py・stock_lg.py・m1454/prussia_rail0.py・disc_loco2.py／sl の記録＝c157sl/paper_sl.py・sl_read.py〔xmig_s・lawstep_s を読む〕。
#   lg・sl の門は止める線と単体の機構の試験（フルスイート）＋sl の史実の桁の線（米の受け入れ＝sl_read.py の行）＝ここは止める線と記録）。
#   使い方: bash read_m1462.sh <ins（D:/ の形）> <成績表（D:/ の形・無ければ -）> <基準の成績表（measurements/ の名）> <基準の生（D:/ の形）> <タグ> <出力フォルダ（D:/ の形）> <種の起点 1|11>
#   止める線の 100 倍の基準とヌル腕（keep_1454 の base・a11・n1・n2）は measurements/m1454_20261129/readM（種 1〜10）・readS11（種 11〜20）の stop906.txt・stop1330.txt と readN1・readN2 の同じ名を写す（同じ keep・数え直しを省く＝台本は同じ版）。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; CARD=${2:?成績表}; BCARD=${3:?基準の成績表}; BASE=${4:?基準の生}; TAG=${5:?タグ}; OUT=${6:?出力}; SB=${7:?種の起点}
K=${K:-D:/PoB_work/keep_1454}
NGB=${NGB:-ng1454_20261129:m1454}
N1C=${N1C:-b10_20261129_m1454_n1_ins}; N2C=${N2C:-b10_20261129_m1454_n2_ins}
mkdir -p "$OUT"
cd "$R"
if [ "${COPYBASE:-1}" = 1 ]; then RM=$R/measurements/m1454_20261129; RD=$RM/$([ "$SB" = 11 ] && echo readS11 || echo readM)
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
# 線 lg の記録（門ではない）＝種 11〜20 は --seeds で腕と基準（a11）だけ・種 1〜10 だけ数える台本（stock_lg・paper_sl・sl_read）は SB=1 のときだけ
if [ "$SB" = 1 ]; then
python -X utf8 -I $S/r1451/q1_terms.py B=$INS M=$BASE N1=$K/n1 N2=$K/n2 > "$OUT/q1.txt" 2>&1; echo "q1 rc=$?"
python -X utf8 -I $S/c157lg/paper_lg.py B=$INS M=$BASE > "$OUT/paper_lg.txt" 2>&1; echo "paper_lg rc=$?"
python -X utf8 -I $S/c157lg/stock_lg.py $INS 機関車,線路 > "$OUT/stock_lg.txt" 2>&1; echo "stock rc=$?"
else
python -X utf8 -I $S/r1451/q1_terms.py B=$INS M=$BASE --seeds=$SB-$((SB+9)) > "$OUT/q1.txt" 2>&1; echo "q1 rc=$?"
python -X utf8 -I $S/c157lg/paper_lg.py B=$INS M=$BASE --seeds=$SB-$((SB+9)) > "$OUT/paper_lg.txt" 2>&1; echo "paper_lg rc=$?"
fi
python -X utf8 -I $S/m1454/prussia_rail0.py $INS@$SB $BASE@$SB $K/n1@1 $K/n2@1 > "$OUT/prussia_rail0.txt" 2>&1; echo "pr0 rc=$?"
python -X utf8 -I $S/m1454/disc_loco2.py $INS $SB > "$OUT/disc_loco.txt" 2>&1; echo "disc rc=$?"
python -X utf8 -I $S/m1454/disc_loco2.py $BASE $SB > "$OUT/disc_loco_base.txt" 2>&1; echo "discb rc=$?"
# 線 sl の記録と史実の桁の線（米の受け入れ・sl_read.py）
if [ "$SB" = 1 ]; then
python -X utf8 -I $S/c157sl/paper_sl.py $INS "$OUT/paper_sl.txt" 10 > "$OUT/paper_sl.log" 2>&1; echo "paper_sl rc=$?"
python -X utf8 -I $S/c157sl/sl_read.py $INS $BASE > "$OUT/sl_read.txt" 2>&1; echo "slread rc=$?"
fi
SB=$SB python -X utf8 -I $S/m1454/mp_gate_r.py $INS $BASE 10 > "$OUT/rec_mp.txt" 2>&1; echo "mp rec rc=$?"   # 越境の移民の和と米の 1850〜1913 年の受け入れ（region_s・種 11〜20 も読める）
SB=$SB python -X utf8 -I "$S/m1425/lk_gate_r.py" "$INS" 10 --wars-only > "$OUT/wars.txt" 2>&1; echo "wars rc=$?"
echo READDONE
