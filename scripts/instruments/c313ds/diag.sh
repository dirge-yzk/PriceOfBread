#!/usr/bin/env bash
# (2100) c313ds 使い捨ての数え：基線（c52a83fd1）と線（同じ木に new）の 2 つの使い捨ての木を作り、数えの盤を順に回す。印 $W/diag.done。
#   呼び方：bash diag.sh <基の commit>
W=D:/PoB_work/c313ds_work; S=$(cd "$(dirname "$0")" && pwd); BASE=${1:?基の commit}
REPO=C:/Users/dirge/Documents/PriceOfBread
rm -f $W/diag.done
for m in base line; do
  T=$W/diag_$m
  [ -d $T ] || git -C $REPO worktree add -q --detach $T $BASE || { echo "WTFAIL $m" > $W/diag.done; exit 1; }
  if [ $m = line ]; then python -I -X utf8 $S/apply_ds.py $T new > $W/diag_apply_$m.txt || { echo "APPLYFAIL" > $W/diag.done; exit 1; }; fi
  python -I -X utf8 $S/diag_patch.py $T $m > $W/diag_patch_$m.txt || { echo "PATCHFAIL $m" > $W/diag.done; exit 1; }
  DSDIAG_OUT=$W/diag_$m.txt TREE=$T ART=$W/art_diag_$m TAG=diagrun_$m W=$W F="FullyQualifiedName~DsDiagProbeTests" bash $S/t.sh
done
echo "rc=0 $(date +%T)" > $W/diag.done
