#!/usr/bin/env bash
# (2086) c309ds 突然変異の束：使い捨ての木で new と 1 か所ずつ戻した形を順に（OpeningTransportTests・DustBoundaryTests・StateProcureLedgerTests）。
#   呼び方：TREE=<使い捨ての木> bash mut.sh [形 …]（既定 new mu131 mu189 mu123 mu119 mu270 mu322）・印 $W/mutall.done
W=D:/PoB_work/c309ds_work; S=$(cd "$(dirname "$0")" && pwd)
TREE=${TREE:?使い捨ての木}
FORMS=${*:-new mu131 mu189 mu123 mu119 mu270 mu322}
rm -f $W/mutall.done
for f in $FORMS; do
  python -I -X utf8 $S/apply_ds.py $TREE $f > $W/apply_$f.txt 2>&1 || { echo "APPLYFAIL $f" > $W/mutall.done; exit 1; }
  TREE=$TREE ART=$W/art_mut TAG=mut_$f W=$W F="FullyQualifiedName~OpeningTransportTests|FullyQualifiedName~DustBoundaryTests|FullyQualifiedName~StateProcureLedgerTests" bash $S/t.sh
done
python -I -X utf8 $S/apply_ds.py $TREE new > /dev/null
echo "rc=0 $(date +%T)" > $W/mutall.done
