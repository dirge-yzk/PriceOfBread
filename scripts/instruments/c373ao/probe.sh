#!/usr/bin/env bash
# probe.sh <コミット> <写し> <名> <種の並び>
set -e; mkdir -p $2; git -C D:/PoB_work/wt_c373ao archive $1 -- . ':!measurements' ':!docs/history' | tar -x -C $2
cp D:/PoB_work/c373ao_work/ProbeAo.cs $2/PriceOfBread.Tests/; cd $2
export PROBE_OUT=D:/PoB_work/c373ao_work/pr_$3 PROBE_SEEDS=$4; rm -f ${PROBE_OUT}_*.txt
dotnet build PriceOfBread.Tests -c Release -v q -nologo > $PROBE_OUT.build.txt 2>&1 || { grep -m6 "error" $PROBE_OUT.build.txt; exit 1; }
dotnet test PriceOfBread.Tests -c Release --no-build --filter "FullyQualifiedName~ProbeAo" 2>&1 | tail -20
