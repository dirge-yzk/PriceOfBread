# (1947) 合流（波275）の腕 1 本（m1943/arm.sh の写し・道だけ m1947 へ）。
# (1943) 合流（波274）の腕 1 本（m1938/arm.sh の写し・道だけ m1947 へ）。
# (1938) 合流（波273）の腕 1 本（m1934/arm.sh の写し・道だけ m1938 へ）。
# (1934) 合流（波272）の腕 1 本（m1930/arm.sh の写し・道だけ m1934 へ）。
# (1930) 合流（波271）の腕 1 本（m1926/arm.sh の写し・道だけ m1934 へ）。
# (1926) 合流（波270）の腕 1 本（m1921/arm.sh の写し・道だけ m1926 へ）。
# (1921) 合流（波269）の腕 1 本（m1916/arm.sh の写し・道だけ m1921 へ）。
# (1916) 合流（波268）の腕 1 本（m1912/arm.sh の写し・道だけ m1916 へ）。
# (1912) 合流（波267）の腕 1 本（m1908/arm.sh の写し・道だけ m1912 へ）。
# (1908) 合流（波266）の腕 1 本（m1904/arm.sh の写し・道だけ m1908 へ）。
# (1904) 合流（波265）の腕 1 本（m1888/arm.sh の写し・道だけ m1904 へ）。
# (1888) 合流（波261）の腕 1 本（m1884/arm.sh の写し・道だけ m1888 へ）。
# (1884) 合流（波260）の腕 1 本（m1880/arm.sh の写し・道だけ m1884 へ）。
# (1880) 合流（波259）の腕 1 本（m1876/arm.sh の写し・道だけ m1884 へ）。
# (1876) 合流（波258）の腕 1 本（m1872/arm.sh の写し・道だけ m1876 へ）。
# (1872) 合流（波257）の腕 1 本（m1868/arm.sh の写し・道だけ m1872 へ）。
# (1868) 合流（波256）の腕 1 本（m1856/arm.sh の写し・道だけ m1868 へ）。
# (1856) 合流（波253）の腕 1 本（m1852/arm.sh の写し・道だけ m1856 へ）。
# (1852) 合流（波252）の腕 1 本（m1848/arm.sh の写し・道だけ m1856 へ）。
# (1848) 合流（波251）の腕 1 本（m1844/arm.sh の写し・道だけ m1848 へ）。
# (1844) 合流（波250）の腕 1 本（m1841/arm.sh の写し・道だけ m1848 へ）。
# (1841) 合流の腕 1 本（m1836/arm.sh の写し・道だけ m1848 へ）。
# (1836) 合流の腕 1 本（m1832/arm.sh の写し・道だけ m1848 へ）。
# (1836) 合流の腕 1 本（m1828/arm.sh の写し・道だけ m1848 へ）。
# (1828) 合流の腕 1 本（m1825/arm.sh の写し・道だけ m1848 へ）。
# (1825) 合流の腕 1 本（m1822/arm.sh の写し・道だけ m1848 へ）。
# (1822) 合流の腕 1 本（m1819/arm.sh の写し・道だけ m1848 へ）。
# (1819) 合流の腕 1 本（m1809/arm.sh の写し・道だけ m1848 へ）。
# (1809) 合流の腕 1 本（m1805/arm.sh の写し・道だけ m1809 へ）。
# (1805) 合流の腕 1 本（m1802/arm.sh の写し・道だけ m1809 へ）。
#!/usr/bin/env bash
# (1802) 合流の腕 1 本（m1799/arm.sh の写し・道だけ m1802 へ）。(1799) 合流の腕 1 本（m1792/arm.sh・m1784/arm.sh・m1747/arm.sh の写し・作業フォルダは WORKD で替えられる〔既定 D:/PoB_work/m1848M_work・E: なら重い仕事の印も E:/PoB_work〕・計器つきの腕は <ドライブ>/PoB_work/heavy_m1848<腕>.run を置く）：bash arm.sh <腕の名> <木の sha> <種の数> <種の起点> <ins 1|0>
#   bash scripts/instruments/tools/bg.sh <作業>/<腕>.mark bash scripts/instruments/m1856/arm.sh ...   （run_in_background で起こす）
#   成績表 $W/b<N>_<腕>_<N>[_s<起点>].txt・生 $W/out_<TAG>/ins。表を絞る腕（S11）は ARM_TABLES で渡す。
export POB_WORK=${WORKD:-D:/PoB_work/m1947M_work}; HV=$(dirname $POB_WORK)
export TEMP=$POB_WORK/tmp TMP=$POB_WORK/tmp
if [ -n "${ARM_TABLES:-}" ]; then export POB_INSTRUMENTS_TABLES="$ARM_TABLES"; else unset POB_INSTRUMENTS_TABLES; fi
mkdir -p $TEMP
A=${1:?腕}; T=${2:?木}; N=${3:?種の数}; SB=${4:?起点}; I=${5:?ins}
S=D:/PoB_work/wt_m1947/scripts/instruments
rm -f $POB_WORK/coef_$A.txt
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('${POB_WORK:0:2}/').free/1e9,2))")
echo "$A start $(date '+%F %T') tree=$T free=${FREE}GB armsfree=$(bash $S/tools/arms.sh free)" >> $POB_WORK/arms_start.txt
[ "$I" = 1 ] && echo "$A $(date '+%F %T')" > $HV/heavy_m1947$A.run
POB_REPO=D:/PoB_work/wt_m1947 bash $S/batch.sh prep $A commit:$T plain || exit 5
if [ "$I" = 1 ]; then INS=1 bash $S/batch.sh run $A $N $SB; else bash $S/batch.sh run $A $N $SB; fi
RC=$?
rm -f $HV/heavy_m1947$A.run
echo "$A end $(date '+%F %T') rc=$RC" >> $POB_WORK/arms_start.txt
exit $RC
