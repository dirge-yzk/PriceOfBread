#!/usr/bin/env bash
# (1476) 合流の読み手：挙動の線 c159pr・c159qc の門と止める線と記録を合わせた木の腕（M・S11・N1）で読む（m1470/read_m1470.sh の写し・N2 の読み・nullgate の呼び・rec_ro.py・paper_ro.py・steam_path の呼びを外した〔N2 と nullgate は 2026-11-30 に消した・ro の台本は main に無い〕・基準は keep_1462 と m1462）。
#   使い方: bash read_m1476.sh <ins（D:/ か E:/ の形）> <成績表（D:/ の形・無ければ -）> <基準の成績表（measurements/ の名）> <基準の生（D:/ か E:/ の形）> <タグ> <出力フォルダ（D:/ の形）> <種の起点 1|11>
#   止める線の 100 倍の基準とヌル腕（keep_1462 の base・a11・n1）は measurements/m1462_20261130/readM・readS11・readN1 の stop906.txt・stop1330.txt を写す（同じ keep・台本は同じ版）。
#   線の門：pr＝gate_pr_sb.py（腕自身の trnation_s で f0・f1 を分ける）・qc＝paper1474_sb.py（G-W・L-P・L-H）。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; CARD=${2:?成績表}; BCARD=${3:?基準の成績表}; BASE=${4:?基準の生}; TAG=${5:?タグ}; OUT=${6:?出力}; SB=${7:?種の起点}
K=${K:-D:/PoB_work/keep_1462}
NGB=${NGB:-ng1462_20261130:m1462}
mkdir -p "$OUT"
cd "$R"
if [ "${COPYBASE:-1}" = 1 ]; then RM=$R/measurements/m1462_20261130; RD=$RM/$([ "$SB" = 11 ] && echo readS11 || echo readM)
  for t in stop906 stop1330; do cp "$RD/$t.txt" "$OUT/${t}_base.txt"; cp "$RM/readN1/$t.txt" "$OUT/${t}_n1.txt"; done; echo "stop base copied from $RD・readN1"; fi
SB=$SB python -X utf8 -I $S/m1476/gate_pr_sb.py $INS $TAG > "$OUT/gate_pr.txt" 2>&1; echo "gate_pr rc=$?"
SB=$SB python -X utf8 -I $S/m1476/paper1474_sb.py $INS > "$OUT/paper_qc.txt" 2>&1; echo "paper_qc rc=$?"
python -X utf8 -I $S/m1017/popjump1017.py B=$INS base=$BASE N1=$K/n1 > "$OUT/popjump.txt" 2>&1; echo "popjump rc=$?"
bash "$S/c78gz/stoplines906.sh" "$INS" "$OUT/stop906.txt" "$SB" > "$OUT/stop906.log" 2>&1; echo "stop906 rc=$?"
bash "$S/c139sl/stoplines1330.sh" "$INS" "$OUT/stop1330.txt" "$SB" > "$OUT/stop1330.log" 2>&1; echo "stop1330 rc=$?"
python -X utf8 -I $S/c11fl/pxjump.py arm=$INS base=$BASE n1=$K/n1 > "$OUT/pxjump.txt" 2>&1; echo "pxjump rc=$?"
python -X utf8 "$S/hol/an_h2.py" "$INS" -v4 > "$OUT/hol_v4.txt" 2>&1; echo "hol rc=$?"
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
# 線 pr・qc の記録（門ではない・種 1〜10 の台本は M だけ）
if [ "$SB" = 1 ]; then
  python -X utf8 -I $S/c159pr/paper_pr.py $INS $TAG > "$OUT/paper_pr.txt" 2>&1; echo "paper_pr rc=$?"
  python -X utf8 -I $S/c157lg/stock_lg.py $INS 機関車,線路 > "$OUT/stock.txt" 2>&1; echo "stock rc=$?"
  python -X utf8 -I $S/c159pr/rec_pr.py 線路,機関車 B=$INS M=$BASE N1=$K/n1 > "$OUT/rec_pr.txt" 2>&1; echo "rec_pr rc=$?"
  python -X utf8 -I $S/c159qc/qwars1474.py $INS $BASE $K/n1 > "$OUT/qwars.txt" 2>&1; echo "qwars rc=$?"
fi
SB=$SB python -X utf8 -I "$S/m1425/lk_gate_r.py" "$INS" 10 --wars-only > "$OUT/wars.txt" 2>&1; echo "wars rc=$?"
echo READDONE
