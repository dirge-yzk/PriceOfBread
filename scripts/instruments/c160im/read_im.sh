#!/usr/bin/env bash
# (1479) c160im 腕 B の読み手：止める線・記録・線の門（c159pr/read_pr.sh の写し・基線を keep_1476 へ・線の記録を im へ差し替えた）。
#   使い方: bash read_im.sh <ins（D:/ の形）> <成績表（D:/ の形）> <タグ> <出力フォルダ（D:/ の形）>
#   止める線の 100 倍の基準は measurements/m1476_20261130/readM の stop906.txt・stop1330.txt（keep_1476/base_ins で数えた物）を写す。
#   ヌル腕 N1 は keep_1476/n1 を同じ台本で数え直した物（D:/PoB_work/c160im_work/readN1・readM の *_n1.txt は m1462 の N1 なので使わない）。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; CARD=${2:?成績表}; TAG=${3:?タグ}; OUT=${4:?出力}; SB=1
K=D:/PoB_work/keep_1476; BASE=$K/base_ins
BCARD=b10_20261130_m1476_ins
NGB=ng1476_20261130:m1476
mkdir -p "$OUT"
cd "$R"
RM=$R/measurements/m1476_20261130
for t in stop906 stop1330; do cp "$RM/readM/$t.txt" "$OUT/${t}_base.txt"; cp "D:/PoB_work/c160im_work/readN1/${t}_n1.txt" "$OUT/${t}_n1.txt"; done; echo "stop base copied"
python -X utf8 -I $S/m1017/popjump1017.py B=$INS base=$BASE N1=$K/n1 > "$OUT/popjump.txt" 2>&1; echo "popjump rc=$?"
bash "$S/c78gz/stoplines906.sh" "$INS" "$OUT/stop906.txt" "$SB" > "$OUT/stop906.log" 2>&1; echo "stop906 rc=$?"
bash "$S/c139sl/stoplines1330.sh" "$INS" "$OUT/stop1330.txt" "$SB" > "$OUT/stop1330.log" 2>&1; echo "stop1330 rc=$?"
python -X utf8 -I $S/c11fl/pxjump.py arm=$INS base=$BASE n1=$K/n1 > "$OUT/pxjump.txt" 2>&1; echo "pxjump rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$INS" -v4 > "$OUT/hol_v4.txt" 2>&1; echo "hol rc=$?"
cp "$RM/readM/hol_v4.txt" "$OUT/hol_v4_base.txt"; cp "D:/PoB_work/c160im_work/readN1/hol_v4_n1.txt" "$OUT/hol_v4_n1.txt"
python -X utf8 -I "$S/m808/gdp_zero10.py" arm=$INS base=$BASE > "$OUT/gdp_zero10.txt" 2>&1; echo "gdpz rc=$?"
python -X utf8 -I "$S/brk693/plvl_seeds.py" "$INS" > "$OUT/plvl.txt" 2>&1; echo "plvl rc=$?"
python -X utf8 -I "$S/m975/ukdef975.py" "$INS" "$SB" > "$OUT/ukdef.txt" 2>&1; echo "ukdef rc=$?"
grep -h "推定" "$CARD.cost" > "$OUT/cost.txt" 2>&1
diff <(grep -v SOURCE-HASH "$CARD") <(grep -v SOURCE-HASH "$R/measurements/$BCARD") | grep -c '^[<>]' > "$OUT/card_difflines.txt"
python -X utf8 -I "$S/brk693/home_break.py" arm=$INS base=$BASE n1=$K/n1 --test arm > "$OUT/home_break.txt" 2>&1; echo "home rc=$?"
bash "$S/ng.sh" "$INS" "$TAG" "$OUT/ng" rd:$R/measurements/$NGB > "$OUT/ng.txt" 2>&1; echo "ng rc=$?"
# 線 im の門と記録（門 1・4・5・5′・1′・帯に触れる年・1790 年の値＝paper_im.py／パリとリヨンの米とパン＝ricebread_im.py）
python -X utf8 -I $S/c160im/paper_im.py $BASE $INS B > "$OUT/paper_im_armB.txt" 2>&1; echo "paper rc=$?"
python -X utf8 -I $S/c160im/ricebread_im.py $INS > "$OUT/ricebread_armB.txt" 2>&1; echo "ricebread rc=$?"
SB=$SB python -X utf8 -I "$S/m1425/lk_gate_r.py" "$INS" 10 --wars-only > "$OUT/wars.txt" 2>&1; echo "wars rc=$?"
echo READDONE
