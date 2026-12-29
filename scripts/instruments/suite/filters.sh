#!/usr/bin/env bash
# (1426) c153tp：フルスイートを 2 本の dotnet test に分ける時の、重い組の絞り方（split_suite.sh と ident.sh の腕 t が読む 1 か所）。
# 重い組＝Collection("Instruments")（DisableParallelization）の中で最も長い 2 クラス（選んだ理由は measurements/m1426_*_prereg_tp.txt）。
# クラスの名は末尾に . を付けて頭が同じ別のクラスに当たらないようにする。FullLength は H にも R にも入れない（別に回す）。
HEAVY_CLASSES="InstrumentsTests InstrumentHookClosureTests"
_h=""; _r=""
for c in $HEAVY_CLASSES; do _h="${_h:+$_h|}FullyQualifiedName~PriceOfBread.Tests.$c."; _r="$_r&FullyQualifiedName!~PriceOfBread.Tests.$c."; done
FILTER_H="Category!=FullLength&($_h)"
FILTER_R="Category!=FullLength$_r"
# (1461) c157zf：固定の束（㉘ の走査の番人・走査の束・㊴ の計器の束）の絞り方もここ 1 か所に置く（中身と出どころは measurements/m1461_*_prereg_zf.txt）。
#   pob_filter <束>...   束＝fixed28・scan・ins（1 つ以上・渡した順に 1 つの括弧へ）。返す字＝Category!=FullLength&(FullyQualifiedName~名|…)。知らない束・束なしは 2 で何も出さない。
#   呼び手が自分のクラスを足す形： F="$(pob_filter fixed28)|FullyQualifiedName~自分のクラス"  ＝& が | より先に結ぶので、FullLength を外すのは固定の束だけ（足したクラスは FullLength を含むまま）。
# (1475) c159zs：scan に GoodIdGuardTests・ScalarDeletionTests を足した（README ★(1017)＝㉘ の束の外の走査の番人・10→12 クラス・理由と数の予言は measurements/m1475_*_prereg_zs.txt）。fixed28 は変えていない。
# (1561) c175zf：fixed28・scan の両方に RetiredNameRosterTests を足した（旧 J1・T0c は両方の束で回っていた・廃止した名の名簿の番人・理由と数の予言は measurements/m1561_*_prereg_zf.txt）。
# (2395) c379cg：scan に InstrumentsCollectionGuardTests を足した（札の番人＝計器の口を開く試験のクラスの札の走査・14 クラス〔(2396) 数え直し。(1561) の RetiredNameRosterTests を数え落としていた〕・理由と数の予言は measurements/m2395_*_prereg_cg.txt）。fixed28 は変えていない。
# (1469) c158zp：fixed28 に InstrumentsTests を足した（README ★(818) の走査の番人＋★(1418) の 2 つ＝㉘ の定義のとおり・理由は measurements/m1469_*_prereg_zp.txt）。split_suite.sh の走査の束は pob_filter scan を読む。
FIXED28_CLASSES="DormantIdentityTests WriterRatchetTests UnitTypeTests IndustrializationReaderTests InstrumentsTests ValueCountRatchetTests DerivedValueRatchetTests RetiredNameRosterTests"
SCAN_CLASSES="IndustrializationReaderTests UnitTypeTests InstrumentsTests WriterRatchetTests DormantIdentityTests TechLevelRemovalTests OnDoubleReadScanTests NextCapitalHomeFirstTests TerritoryTests RevoltIgnitionTests GoodIdGuardTests ScalarDeletionTests RetiredNameRosterTests InstrumentsCollectionGuardTests"
INS_PATTERNS="Instrument Famine Fiscal Military Revolt WriterRatchet SecessionTreasuryShare DiscoveryContactMechanism"   # クラスの名でなく名の一部（(1481) c160zh：DiscoveryContactMechanism を足した＝FullLength へ移った〈接触の内訳…〉の代わりの機構の試験・(1475) c159zs：split_suite.sh の ㊴ の束はこの束を pob_filter ins で読む＝古い手書きの字と違い FullLength を外す）
pob_filter() {
  local k c list out=""
  [ $# -ge 1 ] || { echo "pob_filter: 束を 1 つ以上渡す（fixed28・scan・ins）" >&2; return 2; }
  for k in "$@"; do
    case "$k" in
      fixed28) list=$FIXED28_CLASSES ;;
      scan)    list=$SCAN_CLASSES ;;
      ins)     list=$INS_PATTERNS ;;
      *) echo "pob_filter: 知らない束 $k" >&2; return 2 ;;
    esac
    for c in $list; do out="${out:+$out|}FullyQualifiedName~$c"; done
  done
  printf '%s\n' "Category!=FullLength&($out)"
}
# (spd1201) 記録用の試験の組（Collection("Instruments")・DisableParallelization＝プロセスの中で 1 本ずつ）を、時間でプロセスに分けて同時に流す（split_suite.sh と ident.sh の腕 t が読む 1 か所）。
#   名の並び SPLIT_NAMES と、名ごとの絞り方 split_filter <名>。POB_SPLIT=2 で旧の 2 本（H と R＝上の FILTER_H・FILTER_R）へ戻す口。
#   H1・H2＝HEAVY_CLASSES の 2 クラスを 1 本ずつ。I1・I2＝残りの記録用の試験のクラスを、試験の時間で 2 組に分けた物（c160lw・c160im の tests_H/R.trx の平均で約 365 秒ずつ・貪欲法）。
#   R＝それ以外の全て（並べて回る試験）。記録用の試験のクラスで組に無い物は上の T1・T2 が自分で拾う（(suite1222)）。
#   静的な状態はプロセスごと（split_one.sh が TEMP と結果のフォルダを分ける）＝組の中は今までどおり 1 本ずつ。数の確かめは split_suite.sh（名ごとの --list-tests の和＝Category!=FullLength の数）と trx_sum.py。
SPLIT_I1="ArrearsOnePredicateTests ArrearsUnderLimitPrevMonthTests BasisxInstrumentTests CapinvInstrumentTests CedeRuleInstrumentTests ClearingFillInstrumentTests ClearingThrottleScanTests CollapsePeaceTests ColonyPettyEntryTests ConsDepartTests CorncfInstrumentTests CornintInstrumentTests CoupGateNanMarkTests CpeaceColumnsTests CwendInstrumentTests DevaluationCapReliefTests DiscontentReaderTests DiscoveryClockInstrumentTests DiscoveryContactMechanismTests EmptyPopEstateTests FempInstrumentTests FlowMInstrumentTests HabitLogisticTests HyenaBranchTests InheritIntentTests InpFillTests InstrumentsMonTests InstrumentsTablesSelectTests InvadeInstrumentTests LandShareCrownTests LandfixInstrumentTests LandsaleInstrumentTests LrlockInstrumentTests MilitaryWarMultContactTests MintregInstrumentTests MoTrendInitTests NationalismUnificationInstrumentTests NextCapitalHomeFirstTests PopPreferenceTests PriceLevelPressureTests ProdcapInstrumentTests RailByRegionTests RkInstrumentTests RouteKmTests RuleInstrumentTests RuleOnsetInstrumentTests RulePowerAllocTests RulePowerTests SatReadersToDiscontentTests SecessionTreasuryShareTests SilverParityInstrumentTests SoldierToVacantSeatHookTests SubstInstrumentTests TradeInstrumentTests TradeSkipC4Tests TradeSkipC4dTests TradeT1Tests TsregInstrumentTests U4InstrumentTests UrbanFlowRealTests WarExitFromCapacityTests WarInstrumentTests WarWearyPoliticsCutTests WarsVerdictColumnTests"
SPLIT_I2="BillBlockedColumnsTests BuyShadowInstrumentTests CaInstruments1206Tests CapSkipSellerPotentialTests CapacityAnchorTests CearnInstrumentTests CearnTradeColumnsTests CessionInstrumentTests CessionUnifiedTests CivilWarArmsDemandTests ClearingLowerBoundTests ClearingScopePriceTests ConsumptionEntryTests CrownPcInstrumentTests DependencyCycleTests DiscontentSplitTests DiscoveryClockTests FactionFloorRegionTests FactoryIdeologyInstrumentTests FoodLedgerTests ForcedPeaceBlankTests FsxTests HabitTests ImposeAndCrownSourceTests InstrumentsArmsTests InvfinInstrumentTests KmComponentTests LandSaleTests LandShareTests LandbaseInstrumentTests LawPreferenceDirectionTests LawstepInstrumentTests LordstatD1aTests LordstatInstrumentTests MerchInstrumentTests MineCapInstrumentTests NationgoodOutputEventTests NoContactWarExitTests PaySalesMerchantTests PopCloseInstrumentTests PopulationInstrumentTests PortlmInstrumentTests PrdsShadowTests PriceLevelCeilFreeTests RailNeedByOutputTests RecipeoutInstrumentTests ScalarDeletionTests SecessionLaborLawInstrumentTests SinkgoodInstrumentTests SmallFixes471Tests SoldierVacancyFromZeroTests StateProcureLedgerTests TrRailNationalPhiTests TradeBilateralInstrumentTests TradePhase0Tests TransportInstrumentTests TreasLedgerInstrumentTests UrxInstrumentTests WarLuckZeroTests WriterRatchetTests ZeroPopSkipTests"
# (suite1222) 尾の組 T1・T2：記録用の試験のクラス（Collection("Instruments")）のうち H1・H2・I1・I2 のどれにも名の無い物を、台本が試験のソースから自分で拾って 2 組に散らす（手で名簿を持たない＝足したクラスが R の 1 本ずつの尾に落ちない）。
#   尾の 5 クラスは先に固定（T1＝SettlePrepParallelTests DiplomacyParallelTests・T2＝CloseParallelTests DiscoveryParallelTests OpeningGaugeInstrumentTests・測った時間で約 350 秒と 336 秒）。残りは名の順に T1・T2 へ交互。
#   試験のソースの場所は POB_ROOT（無ければこのファイルの 3 つ上＝木の根）。R は T1・T2 のクラスも外す。
SPLIT_T1_PIN="SettlePrepParallelTests DiplomacyParallelTests"
SPLIT_T2_PIN="CloseParallelTests DiscoveryParallelTests OpeningGaugeInstrumentTests"
_pob_root=${POB_ROOT:-$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)}
_instr_classes() {   # Collection("Instruments") の印の次の class の名を 1 行ずつ（名の順・入れ子の class は FullyQualifiedName の形が違うので桁 0 の物だけ）
  grep -rl --include=*.cs 'Collection("Instruments")' "$_pob_root/PriceOfBread.Tests" 2>/dev/null | LC_ALL=C sort | xargs -r awk '
    /\[Collection\("Instruments"\)\]/ { f = 1 }
    f && match($0, /^((public|internal|sealed|static|partial|abstract)[ \t]+)*class +[A-Za-z0-9_]+/) { n = substr($0, RSTART, RLENGTH); sub(/^.*class +/, "", n); print n; f = 0 }' | LC_ALL=C sort -u
}
_known=" $HEAVY_CLASSES $SPLIT_I1 $SPLIT_I2 $SPLIT_T1_PIN $SPLIT_T2_PIN "
SPLIT_T1="$SPLIT_T1_PIN"; SPLIT_T2="$SPLIT_T2_PIN"; _k=0
for _c in $(_instr_classes); do
  case "$_known" in *" $_c "*) continue ;; esac
  if [ $((_k % 2)) = 0 ]; then SPLIT_T1="$SPLIT_T1 $_c"; else SPLIT_T2="$SPLIT_T2 $_c"; fi; _k=$((_k+1))
done
SPLIT_AUTO=$_k   # 台本が自分で拾った数（split_suite.sh が list-tests の行に出す）
[ "$SPLIT_AUTO" != 0 ] || echo "注意：filters.sh の自動の拾いが 0 件（POB_ROOT=$_pob_root の PriceOfBread.Tests に組に無い記録用のクラスが無い、か読めない）＝T1・T2 は固定の 5 クラスだけ" >&2
if [ "${POB_SPLIT:-7}" = 2 ]; then SPLIT_NAMES="H R"; else SPLIT_NAMES="H1 H2 I1 I2 T1 T2 R"; fi
_split_or() { local c o=""; for c in $1; do o="${o:+$o|}FullyQualifiedName~PriceOfBread.Tests.$c."; done; printf '%s' "$o"; }
_split_not() { local c o=""; for c in $1; do o="$o&FullyQualifiedName!~PriceOfBread.Tests.$c."; done; printf '%s' "$o"; }
split_filter() {
  local h1 h2
  h1=${HEAVY_CLASSES%% *}; h2=${HEAVY_CLASSES#* }
  case "$1" in
    H)  printf '%s\n' "$FILTER_H" ;;
    H1) printf 'Category!=FullLength&(%s)\n' "$(_split_or "$h1")" ;;
    H2) printf 'Category!=FullLength&(%s)\n' "$(_split_or "$h2")" ;;
    I1) printf 'Category!=FullLength&(%s)\n' "$(_split_or "$SPLIT_I1")" ;;
    I2) printf 'Category!=FullLength&(%s)\n' "$(_split_or "$SPLIT_I2")" ;;
    T1) printf 'Category!=FullLength&(%s)\n' "$(_split_or "$SPLIT_T1")" ;;
    T2) printf 'Category!=FullLength&(%s)\n' "$(_split_or "$SPLIT_T2")" ;;
    R)  if [ "$SPLIT_NAMES" = "H R" ]; then printf '%s\n' "$FILTER_R"; else printf 'Category!=FullLength%s\n' "$(_split_not "$HEAVY_CLASSES $SPLIT_I1 $SPLIT_I2 $SPLIT_T1 $SPLIT_T2")"; fi ;;
    *) echo "split_filter: 知らない名 $1" >&2; return 2 ;;
  esac
}
