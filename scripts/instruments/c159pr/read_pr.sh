#!/usr/bin/env bash
# (1473) c159pr 腕 B の読み手：止める線・記録・線の門（c158ro/read_ro.sh の写し・N2 と nullgate を外した〔2026-11-30 に消した〕・線の門 gate_pr.py は腕 B 自身の trnation_s で分ける〔腕の前の反証の中 1〕）。
#   使い方: bash read_pr.sh <ins（D:/ の形）> <成績表（D:/ の形）> <タグ> <出力フォルダ（D:/ の形）>
#   止める線の 100 倍の基準とヌル腕（keep_1462 の base・n1）は measurements/m1462_20261130/readM・readN1 の stop906.txt・stop1330.txt を写す（同じ keep・数え直しを省く）。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; CARD=${2:?成績表}; TAG=${3:?タグ}; OUT=${4:?出力}; SB=1
K=D:/PoB_work/keep_1462; BASE=E:/PoB_work/keep_1462/base_ins
BCARD=b10_20261130_m1462_ins
NGB=ng1462_20261130:m1462
mkdir -p "$OUT"
cd "$R"
RM=$R/measurements/m1462_20261130
for t in stop906 stop1330; do cp "$RM/readM/$t.txt" "$OUT/${t}_base.txt"; cp "$RM/readN1/$t.txt" "$OUT/${t}_n1.txt"; done; echo "stop base copied"
python -X utf8 -I $S/c159pr/gate_pr.py $INS B > "$OUT/gate_pr.txt" 2>&1; echo "gate rc=$?"
python -X utf8 -I $S/m1017/popjump1017.py B=$INS base=$BASE N1=$K/n1 > "$OUT/popjump.txt" 2>&1; echo "popjump rc=$?"
bash "$S/c78gz/stoplines906.sh" "$INS" "$OUT/stop906.txt" "$SB" > "$OUT/stop906.log" 2>&1; echo "stop906 rc=$?"
bash "$S/c139sl/stoplines1330.sh" "$INS" "$OUT/stop1330.txt" "$SB" > "$OUT/stop1330.log" 2>&1; echo "stop1330 rc=$?"
python -X utf8 -I $S/c11fl/pxjump.py arm=$INS base=$BASE n1=$K/n1 > "$OUT/pxjump.txt" 2>&1; echo "pxjump rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$INS" -v4 > "$OUT/hol_v4.txt" 2>&1; echo "hol rc=$?"
cp "$RM/readM/hol_v4.txt" "$OUT/hol_v4_base.txt"
python -X utf8 -I "$S/m808/gdp_zero10.py" arm=$INS base=$BASE > "$OUT/gdp_zero10.txt" 2>&1; echo "gdpz rc=$?"
python -X utf8 -I "$S/brk693/plvl_seeds.py" "$INS" > "$OUT/plvl.txt" 2>&1; echo "plvl rc=$?"
python -X utf8 -I "$S/m975/ukdef975.py" "$INS" "$SB" > "$OUT/ukdef.txt" 2>&1; echo "ukdef rc=$?"
grep -h "推定" "$CARD.cost" > "$OUT/cost.txt" 2>&1
diff <(grep -v SOURCE-HASH "$CARD") <(grep -v SOURCE-HASH "$R/measurements/$BCARD") | grep -c '^[<>]' > "$OUT/card_difflines.txt"
python -X utf8 -I "$S/brk693/home_break.py" arm=$INS base=$BASE n1=$K/n1 --test arm > "$OUT/home_break.txt" 2>&1; echo "home rc=$?"
bash "$S/ng.sh" "$INS" "$TAG" "$OUT/ng" rd:$R/measurements/$NGB > "$OUT/ng.txt" 2>&1; echo "ng rc=$?"
# 線 pr の記録（門ではない）
python -X utf8 -I $S/c159pr/paper_pr.py $INS B > "$OUT/paper_pr_armB.txt" 2>&1; echo "paper rc=$?"
python -X utf8 -I $S/c157lg/stock_lg.py $INS 機関車,線路 > "$OUT/stock.txt" 2>&1; echo "stock rc=$?"
python -X utf8 -I $S/c159pr/rec_pr.py 線路,機関車 B=$INS M=$BASE N1=$K/n1 > "$OUT/rec_pr.txt" 2>&1; echo "rec rc=$?"
SB=$SB python -X utf8 -I "$S/m1425/lk_gate_r.py" "$INS" 10 --wars-only > "$OUT/wars.txt" 2>&1; echo "wars rc=$?"
echo READDONE
