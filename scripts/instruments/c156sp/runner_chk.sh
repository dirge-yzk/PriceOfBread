#!/usr/bin/env bash
# (1448) Runner の 2 つの命令（eduprobe・wages＝AgeShare(0, 15) を呼ぶ）の出力を 1 本の木で取る。  runner_chk.sh <木> <名>
T=$1; N=$2; W=/d/PoB_work/c156sp_work; A=D:/PoB_work/c156sp_work/art_$N
export AVALONIA_TELEMETRY_OPTOUT=1
cd "$T" && dotnet build PriceOfBread.Runner -c Release --artifacts-path $A -v q -nologo > $W/rb_$N.txt 2>&1 || { echo BUILDFAIL; exit 1; }
X=$(find $A/bin/PriceOfBread.Runner -name "PriceOfBread.Runner.dll" | head -1)
S=$SECONDS; dotnet "$X" eduprobe 1789 1800 > $W/edu_$N.txt 2>&1; echo "eduprobe rc=$? $((SECONDS-S))s"
S=$SECONDS; dotnet "$X" wages 60 > $W/wages_$N.txt 2>&1; echo "wages rc=$? $((SECONDS-S))s"
sha256sum $W/edu_$N.txt $W/wages_$N.txt; wc -l $W/edu_$N.txt $W/wages_$N.txt
