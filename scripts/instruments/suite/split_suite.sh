#!/usr/bin/env bash
# (1426) c153tp：フルスイートの Category!=FullLength を重い組 H と残り R の 2 本の dotnet test に分けて同時に流す（suite_m1425.sh と同じ順・同じ口）。
#   bash scripts/instruments/suite/split_suite.sh <作業フォルダ（D:/…）>        結果は <作業フォルダ>/suite.txt・trx は <作業フォルダ>/trx（tests_<名>.trx・ui.trx＝名は filters.sh の SPLIT_NAMES）
#   口：SKIPINS=0（㊴ の束を先に 1 本ずつ回す・既定 1＝飛ばす〔中身は組に入っている・2026-12-22 に 30 分の無駄を見て既定を替えた〕）・SKIPSCAN=0（走査の束を先に回す）・SKIPFULL=1（FullLength と savetest・leakhunt を飛ばす）・FILTERS_SH=<filters.sh の代わり>・ART=<既にビルドした artifacts>（無ければ <作業フォルダ>/art）
# H と R は --no-build で artifacts を共有し、TEMP・TMP と --results-directory を分ける（Instruments の静的な状態はプロセスごと）。
# (spd1201) 分ける名は filters.sh の SPLIT_NAMES（既定 H1 H2 I1 I2 T1 T2 R＝記録用の試験の組を 6 本に割り（T1・T2 は組に無いクラスを台本が拾う）、残りを R）。POB_SPLIT=2 で旧の H と R の 2 本。各名の絞り方は split_filter。
# (1896) 待つ印は <作業フォルダ>/suite.done（どの終わり方でも 1 行 rc=<終了の値> <時刻> <札 OK|BUILDFAIL|STOP|RED> を 1 回だけ書く・走り始めに前の回の分を消す）。suite.txt が空でも在るだけでは完了ではない。
WK=${1:?作業フォルダ}; mkdir -p $WK/tmp $WK/trx
rm -f $WK/suite.done
trap 'rc=$?; [ $rc = 0 ] && ! grep -q "^SUITEDONE" $WK/suite.txt 2>/dev/null && rc=143; k=OK; if [ $rc != 0 ]; then k=RED; grep -q "^BUILDFAIL" $WK/suite.txt 2>/dev/null && k=BUILDFAIL; grep -q "^STOP" $WK/suite.txt 2>/dev/null && k=STOP; fi; echo "rc=$rc $(date "+%F %T") $k" > $WK/suite.done.tmp && mv -f $WK/suite.done.tmp $WK/suite.done' EXIT
export AVALONIA_TELEMETRY_OPTOUT=1 TEMP=$WK/tmp TMP=$WK/tmp
cd "$(dirname "$0")/../../.."; R=$(pwd); A=${ART:-$WK/art}; O=$WK/suite.txt
export POB_ROOT=$R   # filters.sh の自動の拾いが木の外を見ない（FILTERS_SH で外の写しを渡した時も）
. "${FILTERS_SH:-$R/scripts/instruments/suite/filters.sh}"   # FILTERS_SH＝突然変異の台本が差し替える口
echo "# (1426) split suite 木=$R HEAD=$(git rev-parse --short HEAD) $(date '+%F %T')" > $O
dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $WK/build_t.txt 2>&1 || { echo "BUILDFAIL Tests" >> $O; exit 1; }
dotnet build PriceOfBread.Tests.Ui -c Release --artifacts-path $A -v q -nologo > $WK/build_u.txt 2>&1 || { echo "BUILDFAIL Tests.Ui" >> $O; exit 1; }
LT=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --list-tests --filter "Category!=FullLength" 2>/dev/null | grep -c "^    ")
LSUM=0; LSTR=""; LZERO=""
for n in $SPLIT_NAMES; do
  split_filter $n > $WK/filter_$n.txt || { echo "STOP split_filter $n が字を返さない（filters.sh）" >> $O; exit 1; }
  L=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --list-tests --filter "$(cat $WK/filter_$n.txt)" 2>/dev/null | grep -c "^    ")
  LSUM=$((LSUM+L)); LSTR="$LSTR $n=$L"; [ "$L" = 0 ] && LZERO="$LZERO $n"
done
LF=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --list-tests --filter "Category=FullLength" 2>/dev/null | grep -c "^    ")
LU=$(dotnet test PriceOfBread.Tests.Ui -c Release --artifacts-path $A --no-build --list-tests 2>/dev/null | grep -c "^    ")
echo "list-tests Tests(Category!=FullLength)=$LT 分け:$LSTR 分けの和=$LSUM 自動の拾い=${SPLIT_AUTO:-0} Tests.Ui=$LU 和=$((LT+LU)) FullLength=$LF" >> $O
if [ $LSUM != $LT ] || [ -n "$LZERO" ]; then echo "STOP 分けの和が list-tests と合わない（重なりか欠け）か、空の組がある：$LZERO" >> $O; exit 1; fi
# (2123) 0 件の走りを緑にしない：list-tests が 0 の組は赤（札 RED＝行の頭は RED で STOP ではない）
ZS_RED=0; zs_red() { echo "RED $*" >> $O; ZS_RED=1; }
[ "$LT" != 0 ] || zs_red "list-tests の Tests(Category!=FullLength) が 0"
[ "$LU" != 0 ] || zs_red "list-tests の Tests.Ui が 0"
[ "${SKIPFULL:-0}" = 1 ] || [ "$LF" != 0 ] || zs_red "list-tests の FullLength が 0"
[ $ZS_RED = 0 ] || exit 1
# 出力の確かめ：0 バイトか 合計 の行が無ければ赤（走りは続ける）
zs_chk() { if [ ! -s "$2" ] || ! grep -q '合計' "$2"; then zs_red "$1 の出力が 0 バイトか 合計 の行が無い（$2）"; fi; }
if [ "${SKIPSCAN:-1}" != 1 ]; then FS="$(pob_filter scan 2>/dev/null)"; [ -n "$FS" ] || { echo "STOP 走査の束の字が空（filters.sh に束の関数が無い）" >> $O; exit 1; }; LS=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --list-tests --filter "$FS" 2>/dev/null | grep -c "^    "); echo "走査の束 list-tests=$LS（filters.sh の関数の束・(1469) より前の手書きの字は FullLength 1 本を余分に含んだ）" >> $O; [ "$LS" != 0 ] || { echo "STOP 走査の束の list-tests が 0（束の字がどの試験にも当たらない）" >> $O; exit 1; }; dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "$FS" > $WK/t_scan.txt 2>&1; RS=$?
echo "㉘ 走査の番人＋T1・T2 rc=$RS $(grep -E '合計' $WK/t_scan.txt | tail -1)" >> $O
if [ $RS != 0 ]; then grep -E "^\s+失敗 " $WK/t_scan.txt >> $O; echo "STOP 走査の番人が赤" >> $O; exit 1; fi
fi
if [ "${SKIPINS:-1}" = 1 ]; then echo "㊴ は先に別に回した（SKIPINS=1）" > $WK/t_ins.txt; RC=0; else FI="$(pob_filter ins 2>/dev/null)"; [ -n "$FI" ] || { echo "STOP ㊴ の束の字が空（filters.sh に束の関数が無い）" >> $O; exit 1; }; LI=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --list-tests --filter "$FI" 2>/dev/null | grep -c "^    "); echo "㊴ の束 list-tests=$LI（filters.sh の関数の束）" >> $O; [ "$LI" != 0 ] || { echo "STOP ㊴ の束の list-tests が 0（束の字がどの試験にも当たらない）" >> $O; exit 1; }; dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "$FI" > $WK/t_ins.txt 2>&1; RC=$?; fi
echo "㊴ 計器の束 rc=$RC $(grep -E '合計' $WK/t_ins.txt | tail -1)" >> $O
if [ $RC != 0 ]; then grep -E "^\s+失敗 " $WK/t_ins.txt >> $O; echo "STOP 計器の束が赤" >> $O; exit 1; fi
# 分けた名と、画面の試験（UI）・全長の試験（FULL）・savetest と leakhunt（SL）を 1 つの同時の枠で回す（(suite1222)）。
#   同時のプロセスの数の上限は POB_PAR（既定＝分けた名の数）。上限より仕事が多い分は、先に終わった枠の後へ順につながる（組を実測の長い順に先に・SL FULL UI は後）。POB_PAR=1 なら全部 1 本ずつ。
#   (spd1201) プロセスごとに TEMP を分ける・絞り方は $WK/filter_<名>.txt から読む。SKIPFULL=1 では FULL と SL を入れない。
T0=$(date +%s); NP=$(echo $SPLIT_NAMES | wc -w); PAR=${POB_PAR:-$NP}
case "$PAR" in ''|*[!0-9]*|0) echo "STOP POB_PAR は 1 以上の整数（$PAR）" >> $O; exit 1 ;; esac
# 並び：組を先に全部（実測の長い順 R T1 T2 I2 H1 I1 H2・POB_SPLIT=2 なら R H）、その後に SL FULL UI。枠が足りない分は先に終わった枠の後へつながる。
JOBS=""; for n in R T1 T2 I2 H1 I1 H2; do case " $SPLIT_NAMES " in *" $n "*) JOBS="$JOBS $n" ;; esac; done
for n in $SPLIT_NAMES; do case " $JOBS " in *" $n "*) ;; *) JOBS="$JOBS $n" ;; esac; done
[ "${SKIPFULL:-0}" = 1 ] || { rm -f $WK/savetest.txt $WK/leakhunt.txt; JOBS="$JOBS SL FULL"; }   # (spd1201) 前の回の出力を先に消す＝出力の前で止まった回が古い OK で通らない
JOBS="${JOBS# } UI"
for n in $JOBS; do rm -f $WK/rc_$n.txt $WK/end_$n.txt $WK/start_$n.txt; done
for n in $JOBS; do   # 前の回の出力を先に消す＝途中で死んだ仕事に前の合計が残らない
  case "$n" in UI) rm -f $WK/t_ui.txt $WK/trx/ui.trx ;; FULL) rm -f $WK/t_full.txt $WK/trx/full.trx ;; SL) ;; *) rm -f $WK/t_$n.txt $WK/trx/tests_$n.trx ;; esac
done
printf '%s\n' $JOBS | xargs -P $PAR -I{} bash -c 'bash "$2/scripts/instruments/suite/split_one.sh" "$1" "$3" "$4" "$(cat "$3/filter_$1.txt" 2>/dev/null)"' _ {} "$R" "$WK" "$A"
T1=$(date +%s)
rcof() { if [ -s $WK/rc_$1.txt ]; then cat $WK/rc_$1.txt; else if [ -s $WK/start_$1.txt ]; then echo "RED $1 は途中で死んだ（始まりの印は有るが終了の値が無い）" >> $O; else echo "RED $1 は起きていない（xargs が止まった）" >> $O; fi; echo 99; fi; }
wall() { if [ -s $WK/end_$1.txt ] && [ -s $WK/start_$1.txt ]; then echo $(( $(cat $WK/end_$1.txt)-$(cat $WK/start_$1.txt) )); else echo -; fi; }   # 仕事ごとの壁＝その仕事の始まりから終わりまで（起動の待ちを含まない）
endmax() { local m=0 n e; for n in "$@"; do e=$(cat $WK/end_$n.txt 2>/dev/null || echo $T1); [ "$e" -le "$m" ] || m=$e; done; echo $((m-T0)); }
R1=0; TRXS=""
for n in $SPLIT_NAMES; do
  rc=$(rcof $n); R1=$((R1+rc)); TRXS="$TRXS $WK/trx/tests_$n.trx"
  echo "Tests $n rc=$rc $(grep -E '合計' $WK/t_$n.txt | tail -1) 壁 $(wall $n) 秒" >> $O
  zs_chk "Tests $n" $WK/t_$n.txt
done
echo "Tests(分けた $SPLIT_NAMES・同時 $PAR) 壁 $(endmax $SPLIT_NAMES) 秒（並べて回し始めてから分けた組の最後の終わりまで）・枠全体（全長・画面・savetest と leakhunt を含む）壁 $((T1-T0)) 秒" >> $O
for n in $SPLIT_NAMES; do grep -E "^\s+失敗 " $WK/t_$n.txt >> $O; done
R2=$(rcof UI)
echo "Tests.Ui rc=$R2 $(grep -E '合計' $WK/t_ui.txt | tail -1) 壁 $(wall UI) 秒" >> $O
zs_chk "Tests.Ui" $WK/t_ui.txt
grep -E "^\s+失敗 " $WK/t_ui.txt >> $O
if [ "${SKIPFULL:-0}" = 1 ]; then echo "SKIPFULL=1：同じ SimCore の木で先に回した" > $WK/t_full.txt; R3=0; echo "FullLength は数えない（SKIPFULL=1）" >> $O; else R3=$(rcof FULL); zs_chk "FullLength" $WK/t_full.txt; fi
echo "FullLength rc=$R3 $(grep -E '合計' $WK/t_full.txt | tail -1) 壁 $([ "${SKIPFULL:-0}" = 1 ] || wall FULL) 秒" >> $O
grep -E "^\s+失敗 " $WK/t_full.txt >> $O
echo "savetest・leakhunt 壁 $([ "${SKIPFULL:-0}" = 1 ] || wall SL) 秒" >> $O
echo "savetest: $(grep -h 'savetest' $WK/savetest.txt 2>/dev/null | tail -1)" >> $O
echo "leakhunt: $(tail -3 $WK/leakhunt.txt 2>/dev/null | tr '\n' ' ')" >> $O
# (spd1201) savetest と leakhunt の結果で止める（前は表示だけで終了の値に入らず、(1362) は savetest の値の違い 303 を出したまま記録に OK と写して push した）。
#   判定は saveleak_ok.sh の 1 か所（ident_check.py の cmp_saveleak と同じ規則・split_selftest.sh が見本で確かめる）。SKIPFULL=1 の時は回していないので判定しない。
SL=0
if [ "${SKIPFULL:-0}" != 1 ]; then bash "$R/scripts/instruments/suite/saveleak_ok.sh" $WK/savetest.txt $WK/leakhunt.txt >> $O || SL=1; fi
ZF=""; [ "${SKIPFULL:-0}" = 1 ] || ZF="--full $WK/trx/full.trx --list-full $LF"
PYTHONUTF8=1 python "$R/scripts/instruments/suite/trx_sum.py" --trx $TRXS --ui $WK/trx/ui.trx --list-total $((LT+LU)) $ZF --out $WK/trx_sum.txt >> $O 2>&1; RS2=$?
[ $ZS_RED = 0 ] || echo "RED 0 バイト・合計の行なしの走りがある（上の RED の行）" >> $O
echo "SUITEDONE $(date '+%F %T')" >> $O
[ $R1 = 0 ] && [ $R2 = 0 ] && [ $R3 = 0 ] && [ $RS2 = 0 ] && [ $SL = 0 ] && [ $ZS_RED = 0 ]
