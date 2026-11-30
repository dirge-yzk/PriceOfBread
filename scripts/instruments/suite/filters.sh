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
# (1469) c158zp：fixed28 に InstrumentsTests を足した（README ★(818) の走査の番人＋★(1418) の 2 つ＝㉘ の定義のとおり・理由は measurements/m1469_*_prereg_zp.txt）。split_suite.sh の走査の束は pob_filter scan を読む。
FIXED28_CLASSES="DormantIdentityTests WriterRatchetTests UnitTypeTests IndustrializationReaderTests InstrumentsTests ValueCountRatchetTests DerivedValueRatchetTests"
SCAN_CLASSES="IndustrializationReaderTests UnitTypeTests InstrumentsTests WriterRatchetTests DormantIdentityTests TechLevelRemovalTests OnDoubleReadScanTests NextCapitalHomeFirstTests TerritoryTests RevoltIgnitionTests GoodIdGuardTests ScalarDeletionTests"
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
