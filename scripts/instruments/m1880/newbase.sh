#!/usr/bin/env bash
# (1880) 合流（波259）の新しい基線の段（m1876/newbase.sh の写し・道を m1880 へ・NG は ng1876 と比べる）。
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1880; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1880/base_ins $M/m1880_20261214/keepsum_insraw1880.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1880/a11 $M/m1880_20261214/keepsum_a11_1880.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1880/base_ins m1880 D:/PoB_work/wt_m1880/measurements/ng1880_20261214 rd:D:/PoB_work/wt_m1880/measurements/ng1876_20261214:m1876 > $M/m1880_20261214/ng1880_vs1876.txt 2>&1; echo "ng vs1876 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1880/base_ins m1880 D:/PoB_work/m1880_work/ngself rd:D:/PoB_work/wt_m1880/measurements/ng1880_20261214:m1880 > $M/m1880_20261214/ng1880_self.txt 2>&1; echo "ng self rc=$?"
