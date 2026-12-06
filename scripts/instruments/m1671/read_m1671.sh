#!/usr/bin/env bash
# (1671) 合流の読み手：m1666/read_m1666.sh の写し（既定の道を今の基線へ直した＝K＝E:/PoB_work/keep_1661〔n1 は今ここ〕・NGB＝ng1666_20261206:m1666・RM＝measurements/m1666_20261206）＋末に ce の紙 paper_ce.py（事前登録 measurements/m1667_20261206_prereg_ce.txt）と合流の P1 の読み直し p1fix_ce.py・rp の紙 paper_rp.py（measurements/m1668_20261206_prereg_rp.txt・S11 の生には cearn_s が無い＝読めない）を腕と基準の生に掛ける（どれも記録・門は単体の機構の試験と止める線）。
#   (1674) 頭で CARD と BCARD の在るかを確かめ、無ければ 4 で止まる（雛形の頭の注・写す時もこの確かめを残す）。
#   使い方: bash read_m1671.sh <ins（D:/ か E:/ の形）> <成績表（D:/ の形・無ければ -）> <基準の成績表（measurements/ の名）> <基準の生（D:/ か E:/ の形）> <タグ> <出力フォルダ（D:/ の形）> <種の起点 1|11>
#   既定の道：K＝E:/PoB_work/keep_1661（n1）・NGB＝ng1666_20261206:m1666・RM＝measurements/m1666_20261206（readM・readS11 の stop906・stop1330 を基準として写す）。
#   ヌル腕の止める線の数は measurements/m1487_20261201/readN1 の stop906.txt・stop1330.txt を写す（台本は同じ版）。
#   基準の生：種 1〜10＝D:/PoB_work/keep_1666/base_ins・種 11〜20＝E:/PoB_work/keep_1666/a11。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$D0/../../.." && pwd -W)"; S=$R/scripts/instruments
INS=${1:?ins}; CARD=${2:?成績表}; BCARD=${3:?基準の成績表}; BASE=${4:?基準の生}; TAG=${5:?タグ}; OUT=${6:?出力}; SB=${7:?種の起点}
K=${K:-E:/PoB_work/keep_1661}
NGB=${NGB:-ng1666_20261206:m1666}
SE=$((SB+9))
# (1674) 成績表の引数の確かめ：CARD（- 以外）の成績表と measurements/$BCARD が在るか先に ls で確かめ、無ければ 4 で止める（(1657)・(1666) で 2 度取り違えた）。合流はこの雛形を写す＝この確かめも写す。
if [ "$CARD" != "-" ]; then ls "$CARD" > /dev/null 2>&1 || { echo "成績表が無い: $CARD"; exit 4; }; fi
ls "$R/measurements/$BCARD" > /dev/null 2>&1 || { echo "基準の成績表が無い: measurements/$BCARD"; exit 4; }
mkdir -p "$OUT"
echo "args INS=$INS CARD=$CARD BCARD=$BCARD BASE=$BASE TAG=$TAG OUT=$OUT SB=$SB K=$K NGB=$NGB $(date '+%F %T')" > "$OUT/args.txt"
cat "$OUT/args.txt"
[ -d "$K/n1" ] || { echo "K/n1 が無い: $K/n1"; exit 3; }
cd "$R"
if [ "${COPYBASE:-1}" = 1 ]; then RM=$R/measurements/m1666_20261206; RN=$R/measurements/m1487_20261201/readN1; RD=$RM/$([ "$SB" = 11 ] && echo readS11 || echo readM)
  for t in stop906 stop1330; do cp "$RD/$t.txt" "$OUT/${t}_base.txt"; cp "$RN/$t.txt" "$OUT/${t}_n1.txt"; done; echo "stop base copied from $RD・$RN"; fi
python -X utf8 -I $S/m1585/cap_abroad.py "$BASE" "$INS" "$SB" 10 > "$OUT/capabroad.txt" 2>&1; echo "capabroad rc=$?"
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
SR=$SB-$SE
python -X utf8 -I "$S/c199ce/paper_ce.py" "$BASE" "$INS" --seeds $SR --out "$OUT/paper_ce.txt" > "$OUT/paper_ce.log" 2>&1; echo "paper_ce rc=$?"
python -X utf8 -I "$S/m1671/p1fix_ce.py" "$INS" $SR > "$OUT/p1fix_ce.txt" 2>&1; echo "p1fix rc=$?"
python -X utf8 -I "$S/m1671/p1fix_ce.py" "$BASE" $SR > "$OUT/p1fix_ce_base.txt" 2>&1; echo "p1fix_base rc=$?"
python -X utf8 -I "$S/c199rp/paper_rp.py" "$BASE" "$INS" --seeds $SR --out "$OUT/paper_rp.txt" > "$OUT/paper_rp.log" 2>&1; echo "paper_rp rc=$?"
echo READDONE
