#!/usr/bin/env bash
# (1728) 合流：基線 m1726 の keep の keepsum を measurements/m1726_20261209 の tsv と突き合わせる（M と S11 の前）。bg.sh から起こす。
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1728; S=$R/scripts/instruments; W=D:/PoB_work/m1728_work
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1726/base_ins $W/ks_base1726.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1726/a11 $W/ks_a11_1726.tsv; echo "keepsum a11 rc=$?"
cmp $W/ks_base1726.tsv $R/measurements/m1726_20261209/keepsum_insraw1726.tsv && echo "base SAME"
cmp $W/ks_a11_1726.tsv $R/measurements/m1726_20261209/keepsum_a11_1726.tsv && echo "a11 SAME"
