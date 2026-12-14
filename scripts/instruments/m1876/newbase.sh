#!/usr/bin/env bash
# (1876) 合流（波258）の新しい基線の段（m1872/newbase.sh の写し・道を m1876 へ・NG は ng1872 と比べる）。
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1876; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1876/base_ins $M/m1876_20261214/keepsum_insraw1876.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1876/a11 $M/m1876_20261214/keepsum_a11_1876.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1876/base_ins m1876 D:/PoB_work/wt_m1876/measurements/ng1876_20261214 rd:D:/PoB_work/wt_m1876/measurements/ng1872_20261214:m1872 > $M/m1876_20261214/ng1876_vs1872.txt 2>&1; echo "ng vs1872 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1876/base_ins m1876 D:/PoB_work/m1876_work/ngself rd:D:/PoB_work/wt_m1876/measurements/ng1876_20261214:m1876 > $M/m1876_20261214/ng1876_self.txt 2>&1; echo "ng self rc=$?"
