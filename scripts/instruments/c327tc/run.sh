#!/usr/bin/env bash
# (2151) c327tc 突然変異と記録の手順（使い捨ての木で回す・コミットは台本だけ）。使い方：bash scripts/instruments/c327tc/run.sh <木の根=今の木の写し> <作業フォルダ>
#   1) git worktree add --detach <作業>/mut <コミット> で木を作り、python -I -X utf8 scripts/instruments/c327tc/mkmut.py <作業>/mut でソースの突然変異（旗つき）を書く。
#   2) PolicyPoliticsTests.cs・scripts/instruments/c136tc/C136Mut.cs・scripts/instruments/c327tc/C327MutTree.cs・C327Window.cs を <作業>/mut/PriceOfBread.Tests/ へ写す。
#   3) 係数の突然変異（M0・M1・M3・M4・PollTaxRate0）と環の試験の本体：下の 1 本目。旗つきの突然変異：2 本目（旗は静的＝別のクラスと同じ回に混ぜない）。記録の窓：3 本目（C327_TAG で木の名前）。
set -e
W="${1:?木の根}"; O="${2:?作業フォルダ}"; export C136_OUT="$O/out"; cd "$W"
dotnet test PriceOfBread.Tests -c Release --artifacts-path "$O/art" --filter "FullyQualifiedName~C327M_|FullyQualifiedName~C136M_M0|FullyQualifiedName~C136M_M1|FullyQualifiedName~C136M_M3|FullyQualifiedName~C136M_M4|FullyQualifiedName~PolicyPoliticsTests.環" > "$O/mut1.log" 2>&1 || true
dotnet test PriceOfBread.Tests -c Release --artifacts-path "$O/art" --no-build --filter "FullyQualifiedName~C327MutTree" > "$O/mut2.log" 2>&1 || true
C327_TAG="${3:-tree}" dotnet test PriceOfBread.Tests -c Release --artifacts-path "$O/art" --no-build --filter "FullyQualifiedName~C327Window" > "$O/win.log" 2>&1 || true
echo "出力：$O/out/mutreal.tsv（世界の盤）・mutrings.tsv（環 1〜3）・muttree.tsv（ソースの写し）・window_<木>.tsv（11 窓）"
