#!/usr/bin/env bash
# 使い捨て：木 $1 をビルドして記録の全行を $2 へ（種 $3・四半期 $4）
set -e
T=$1; O=$2
cd "$T"
dotnet build PriceOfBread.Tests -c Release --artifacts-path "$T/../art_$(basename $T)" -v q -nologo > "$O/build.txt" 2>&1
POB_EVDUMP="$O" POB_EVSEEDS="$3" POB_EVQ="$4" dotnet test PriceOfBread.Tests -c Release --artifacts-path "$T/../art_$(basename $T)" --no-build --filter "FullyQualifiedName~TmpEvDumpTests" > "$O/test.txt" 2>&1
