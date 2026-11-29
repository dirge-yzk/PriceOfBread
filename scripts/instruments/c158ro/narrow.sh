#!/usr/bin/env bash
# (1466) c158ro 旗 1 の木の絞った試験（㉜）：差分で変えた名の grep で当たったクラス＋㉘ の束＋DiscoveryContactMechanismTests（InstrumentsTests の接触の内訳の FullLength 1 本は外す）→ savetest と leakhunt。
# bash narrow.sh <木> <出力フォルダ> <タグ>
T="${1:?木}"; O="${2:?出力}"; TAG="${3:?タグ}"; mkdir -p "$O"; export PYTHONUTF8=1
C="RailOpsFromTrackTests FuelOperatingCostTests RailInfraTransportTests DiscoveryScoreTests RailByRegionTests BillBlockedColumnsTests CearnTradeColumnsTests ClearingFillInstrumentTests ClearingScopeTests ConservationTests ImportPayerLiveTests RailBuyGateWorldTests RailNeedByOutputTests RailProcureNationalTests RkInstrumentTests TakeDustFloorTests TradeClearingTests TransitTests TransportInstrumentTests IndustrializationReaderTests UnitTypeTests InstrumentsTests WriterRatchetTests DormantIdentityTests ValueCountRatchetTests GoodIdGuardTests DiscoveryContactMechanismTests"
F=""; for c in $C; do F="$F${F:+|}FullyQualifiedName~PriceOfBread.Tests.$c."; done
F="($F)&FullyQualifiedName!~接触の内訳は売り手の解禁済みと買い手の未解禁にだけ記帳される"
cd "$T" || exit 9
echo "start $(date '+%F %T')" > "$O/$TAG.time"
dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c158ro_work/art --filter "$F" --logger "trx;LogFileName=$TAG.trx" --results-directory "$O" > "$O/$TAG.log" 2>&1
RC1=$?
echo "tests_end $(date '+%F %T') rc=$RC1" >> "$O/$TAG.time"
POB_WORK=$O SAVELEAK_SRC=$T bash scripts/instruments/saveleak.sh
echo "saveleak_end $(date '+%F %T')" >> "$O/$TAG.time"
tail -1 "$O/savetest.txt" > "$O/savetest_last.txt" 2>/dev/null
grep -E "合計|成功!|失敗!" "$O/$TAG.log" | tail -2
exit $RC1
