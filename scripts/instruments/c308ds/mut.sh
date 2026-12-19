#!/usr/bin/env bash
# (2081) c308ds 突然変異の束（TAGP で名の頭を替える・切り分けの回は boardh）：盤の木で new・mu131・mu189・mu123・mu119 を順に（TE2 と D1〜D4）
W=D:/PoB_work/c308ds_work; S=D:/PoB_work/wt_c308ds/scripts/instruments/c308ds
P=${TAGP:-board}; rm -f $W/${P}_mutall.done
for f in new mu131 mu189 mu123 mu119; do
  python -I -X utf8 $S/apply_ds.py $W/board_tree $f > $W/apply_$f.txt 2>&1 || { echo "APPLYFAIL $f" > $W/${P}_mutall.done; exit 1; }
  TREE=$W/board_tree ART=$W/art_board TAG=${P}_$f F="FullyQualifiedName~OpeningTransportTests|FullyQualifiedName~DsDustBoardTests" bash $S/t.sh
done
python -I -X utf8 $S/apply_ds.py $W/board_tree new > /dev/null
echo "rc=0 $(date +%T)" > $W/${P}_mutall.done
