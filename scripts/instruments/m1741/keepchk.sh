#!/usr/bin/env bash
# (1741) 合流：基線 m1738 の keep の keepsum を measurements/m1738_20261209 の tsv と突き合わせる（M と S11 の前）。bg.sh から起こす。m1738/keepchk.sh の写し。
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1741; S=$R/scripts/instruments; W=D:/PoB_work/m1741_work
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1738/base_ins $W/ks_base1738.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1738/a11 $W/ks_a11_1738.tsv; echo "keepsum a11 rc=$?"
cmp $W/ks_base1738.tsv $R/measurements/m1738_20261209/keepsum_insraw1738.tsv && echo "base SAME"
cmp $W/ks_a11_1738.tsv $R/measurements/m1738_20261209/keepsum_a11_1738.tsv && echo "a11 SAME"
