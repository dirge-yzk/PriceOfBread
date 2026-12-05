#!/usr/bin/env bash
# μ5・μ6：番人 P1 と機構の試験 P2 の両方を回す（使い捨て）
m="$1"; cd /d/PoB_work/c193pp_work/$m || exit 2
dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path D:/PoB_work/c193pp_work/${m}_art --filter "FullyQualifiedName~SettlePrepParallelTests" --logger "trx;LogFileName=D:/PoB_work/c193pp_work/${m}.trx"
