#!/usr/bin/env bash
# (1457) c157lg：paper_lg.py の変数の改名（g→gf）の後の確かめ＝GoodIdGuardTests を回し直し、読みの出力が同じかを比べる
cd /d/PoB_work/wt_c157lg || exit 9
export PYTHONUTF8=1 TEMP=D:/PoB_work/c157lg_work/suite/tmp TMP=D:/PoB_work/c157lg_work/suite/tmp
dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c157lg_work/suite/art --no-build --filter "FullyQualifiedName~GoodIdGuardTests" --logger "trx;LogFileName=goodid.trx" --results-directory D:/PoB_work/c157lg_work/suite/trx > D:/PoB_work/c157lg_work/goodid.txt 2>&1
R1=$?
python -X utf8 -I scripts/instruments/c157lg/paper_lg.py B=D:/PoB_work/c157lg_work/out_c157lgB_10/ins M=D:/PoB_work/keep_1454/base_ins > D:/PoB_work/c157lg_work/paper_re.txt 2>&1
cmp D:/PoB_work/c157lg_work/paper_re.txt D:/PoB_work/c157lg_work/readB/paper.txt
R2=$?
echo "goodid rc=$R1 paper_cmp rc=$R2"
[ $R1 = 0 ] && [ $R2 = 0 ]
