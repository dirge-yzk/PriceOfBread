#!/usr/bin/env bash
# (1872) 合流（波257）の新しい基線の段（m1868/newbase.sh の写し・道を m1872 へ・NG は ng1868 と比べる）。
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1872; S=$R/scripts/instruments; M=$R/measurements
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1872/base_ins $M/m1872_20261214/keepsum_insraw1872.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1872/a11 $M/m1872_20261214/keepsum_a11_1872.tsv; echo "keepsum a11 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1872/base_ins m1872 D:/PoB_work/wt_m1872/measurements/ng1872_20261214 rd:D:/PoB_work/wt_m1872/measurements/ng1868_20261214:m1868 > $M/m1872_20261214/ng1872_vs1868.txt 2>&1; echo "ng vs1868 rc=$?"
bash $S/ng.sh D:/PoB_work/keep_1872/base_ins m1872 D:/PoB_work/m1872_work/ngself rd:D:/PoB_work/wt_m1872/measurements/ng1872_20261214:m1872 > $M/m1872_20261214/ng1872_self.txt 2>&1; echo "ng self rc=$?"
