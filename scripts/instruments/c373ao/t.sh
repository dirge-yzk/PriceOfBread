#!/usr/bin/env bash
# 使い方：t.sh <木> <artifacts> <出力の頭> <Tests の絞り> <Tests.Ui の絞り（空なら回さない）>
cd "$1" || exit 9; A=$2; O=$3
dotnet build PriceOfBread.Tests -c Release --artifacts-path $A -v q -nologo > $O.build.txt 2>&1 || { echo BUILDFAIL; grep -m12 "error" $O.build.txt; exit 1; }
dotnet test PriceOfBread.Tests -c Release --artifacts-path $A --no-build --filter "$4" > $O.t.txt 2>&1; R=$?
if [ -n "$5" ]; then dotnet build PriceOfBread.Tests.Ui -c Release --artifacts-path $A -v q -nologo > $O.buildu.txt 2>&1 || { echo BUILDFAIL-UI; grep -m12 "error" $O.buildu.txt; exit 1; }
dotnet test PriceOfBread.Tests.Ui -c Release --artifacts-path $A --no-build --filter "$5" > $O.u.txt 2>&1; R=$((R+$?)); fi
grep -hE "^\s+(失敗|Failed) |合計:|Total:|成功!|失敗!|Passed!|Failed!" $O.t.txt $O.u.txt 2>/dev/null
exit $R
