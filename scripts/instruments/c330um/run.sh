#!/bin/bash
# 使い方：bash run.sh <M1|M2>（出力は D:/PoB_work/c330um_work/<名>.txt・戻した後の差は <名>.diff）
cd D:/PoB_work/wt_c330um || exit 1
python -I -X utf8 scripts/instruments/c330um/mut.py $1 apply
dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c330um_art --filter "FullyQualifiedName~SbBargainTests" > D:/PoB_work/c330um_work/$1.txt 2>&1
python -I -X utf8 scripts/instruments/c330um/mut.py $1 revert
git diff --stat > D:/PoB_work/c330um_work/$1.diff
echo done > D:/PoB_work/c330um_work/$1.done
