# (1856) 合流（波253）の ⓪（m1852/suite0.sh の写し・道だけ m1856 へ）。
# (1852) 合流（波252）の ⓪（m1848/suite0.sh の写し・道だけ m1856 へ）。
# (1848) 合流（波251）の ⓪（m1844/suite0.sh の写し・道だけ m1848 へ）。
# (1844) 合流（波250）の ⓪（m1841/suite0.sh の写し・道だけ m1848 へ）。
# (1841) ⓪（m1836/suite0.sh の写し・道だけ m1848 へ）。
# (1836) ⓪（m1832/suite0.sh の写し・道だけ m1848 へ）。
# (1836) ⓪（m1828/suite0.sh の写し・道だけ m1848 へ）。
# (1828) ⓪（m1825/suite0.sh の写し・道だけ m1848 へ）。
# (1825) ⓪（m1822/suite0.sh の写し・道だけ m1848 へ）。
# (1822) ⓪（m1819/suite0.sh の写し・道だけ m1848 へ）。
# (1819) ⓪（m1809/suite0.sh の写し・道だけ m1848 へ）。
# (1809) ⓪（m1805/suite0.sh の写し・道だけ m1809 へ）。
# (1805) ⓪（m1802/suite0.sh の写し・木を wt_m1809 へ・⓪ の作業フォルダを E:/PoB_work/m1809s0_work へ＝D: の床を M に残す）。
#!/usr/bin/env bash
# (1802) ⓪（m1802/suite0.sh の写し・道だけ m1802 へ）。(1799) ⓪ 合わせた木（木 B）のフルスイート：先に Category!=FullLength（SKIPINS=1・SKIPFULL=1）・緑の後に FullLength と savetest・leakhunt（FULLPART=1）。
#   bash scripts/instruments/tools/bg.sh E:/PoB_work/m1856s0_work/suite0.mark bash scripts/instruments/m1856/suite0.sh
#   bash scripts/instruments/tools/bg.sh E:/PoB_work/m1856s0_work/suite0f.mark env FULLPART=1 bash scripts/instruments/m1856/suite0.sh
cd D:/PoB_work/wt_m1856 || exit 2
WK=E:/PoB_work/m1856s0_work/suite0
if [ "${FULLPART:-0}" != 1 ]; then SKIPINS=1 SKIPFULL=1 bash scripts/instruments/suite/split_suite.sh $WK; exit $?; fi
export TEMP=$WK/tmp TMP=$WK/tmp
dotnet test PriceOfBread.Tests -c Release --artifacts-path $WK/art --no-build --filter "Category=FullLength" > $WK/t_full2.txt 2>&1; R3=$?
rm -f $WK/savetest.txt $WK/leakhunt.txt
POB_WORK=$WK SAVELEAK_SRC=D:/PoB_work/wt_m1856 bash scripts/instruments/saveleak.sh > /dev/null 2>&1
bash scripts/instruments/suite/saveleak_ok.sh $WK/savetest.txt $WK/leakhunt.txt > $WK/saveleak_ok.txt; R4=$?
echo "FullLength rc=$R3 $(grep -E '合計|成功|失敗' $WK/t_full2.txt | tail -2 | tr '\n' ' ') saveleak rc=$R4" > $WK/full_done.txt
exit $((R3+R4))
