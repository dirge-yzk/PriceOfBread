#!/usr/bin/env bash
# (1747) 合流：基線の keep の keepsum を measurements の tsv と突き合わせる（M と S11 の前）。bg.sh から起こす。m1741/keepchk.sh の写し（INSRAW は keep_1744・a11 は keep_1741）。
export PYTHONUTF8=1
R=D:/PoB_work/wt_m1747; S=$R/scripts/instruments; W=D:/PoB_work/m1747_work
python -I -X utf8 $S/tools/keepsum.py D:/PoB_work/keep_1744/base_ins $W/ks_base1744.tsv; echo "keepsum base rc=$?"
python -I -X utf8 $S/tools/keepsum.py E:/PoB_work/keep_1741/a11 $W/ks_a11_1741.tsv; echo "keepsum a11 rc=$?"
cmp $W/ks_base1744.tsv $R/measurements/m1744_20261209/keepsum_insraw1744.tsv && echo "base SAME"
cmp $W/ks_a11_1741.tsv $R/measurements/m1741_20261209/keepsum_a11_1741.tsv && echo "a11 SAME"
