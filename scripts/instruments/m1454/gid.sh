#!/usr/bin/env bash
# (1454) 合流：フルスイートの赤 GoodIdGuardTests（r1451/q23_market.py の GOODS＝財の名の表）を名だけ替えて直した後の、そのクラスだけの回し直し。
W=D:/PoB_work/m1454_work/gid; mkdir -p $W/tmp; export TEMP=$W/tmp TMP=$W/tmp
cd D:/PoB_work/wt_m1454
dotnet build PriceOfBread.Tests -c Release --artifacts-path $W/art -v q -nologo > $W/build.txt 2>&1 || { echo BUILDFAIL; exit 1; }
dotnet test PriceOfBread.Tests -c Release --artifacts-path $W/art --no-build --filter "FullyQualifiedName~GoodIdGuardTests" --logger "trx;LogFileName=gid.trx" --results-directory $W/trx > $W/t.txt 2>&1
RC=$?; grep -E "成功|失敗" $W/t.txt | tail -3; exit $RC
