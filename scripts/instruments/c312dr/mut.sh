#!/usr/bin/env bash
# (2098) c312dr 突然変異の束：使い捨ての木（枝の直しのコミットから作った木）で形を 1 つずつ当てて絞った試験を回す。事前登録 6.。
#   呼び方：TREE=<使い捨ての木> ART=<成果物> bash mut.sh [形 …]（既定は事前登録 6. の表の全ての形＋new）・印 $W/mutall.done
W=${W:-D:/PoB_work/c312dr_work}; S=$(cd "$(dirname "$0")" && pwd)
TREE=${TREE:?使い捨ての木}; ART=${ART:?成果物}
FORMS=${*:-new noop m549_9 m549_12 m203_9 m203_12 m174_9 m174_12 m63_9 m63_12 m2319_12 m2319_9 m294_9 m294_12 mgot mret}
F="FullyQualifiedName~TransferDustRootTests|FullyQualifiedName~LandsaleInstrumentTests.T8|FullyQualifiedName~LandsaleInstrumentTests.T9|FullyQualifiedName~TakeDustFloorTests|FullyQualifiedName~HeirDebtSettledMovedTests|FullyQualifiedName~ConservationTests.按分の本体は符号つきで微小な額も配り切る|FullyQualifiedName~ConservationTests.移し方の1本は動いた額を両側に書き受け手不在なら動かさない"
rm -f $W/mutall.done
for f in $FORMS; do
  python -I -X utf8 $S/apply_dr.py $TREE $f > $W/apply_$f.txt 2>&1 || { echo "APPLYFAIL $f" > $W/mutall.done; exit 1; }
  TREE=$TREE ART=$ART TAG=mut_$f W=$W F="$F" bash $S/t.sh
done
python -I -X utf8 $S/apply_dr.py $TREE new > /dev/null
echo "rc=0 $(date +%T)" > $W/mutall.done
