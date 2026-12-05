#!/usr/bin/env bash
# 突然変異の木で番人を回す（使い捨て）。引数＝木の名
m="$1"; W=/d/PoB_work/c193pp_work
cd $W/$m || exit 2
dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path D:/PoB_work/c193pp_work/${m}_art --filter "FullyQualifiedName~SettlePrepParallelTests" --logger "trx;LogFileName=D:/PoB_work/c193pp_work/${m}.trx"
