#!/usr/bin/env bash
cd D:/PoB_work/wt_c287hc
source scripts/instruments/suite/filters.sh
W=D:/PoB_work/c287hc_work; A=D:/PoB_work/c287hc_art
rm -f $W/t1.done
F="$(pob_filter fixed28 scan)|FullyQualifiedName~DayParallelTests|FullyQualifiedName~FiscalTests.外資の貸し手は低金利の国ほど深い|FullyQualifiedName~FlagLifeTableTests"
dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --filter "$F" --logger "trx;LogFileName=t1.trx" --results-directory $W/t1res > $W/t1.log 2>&1
echo "rc=$? $(date +%H:%M)" > $W/t1.done
