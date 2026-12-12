#!/usr/bin/env bash
# (1833) c248bs 突然変異の台本（c247hy/mut_hy.sh を写して試験と門の名を替えた）：使い捨ての木 <木> に突然変異を 1 本ずつ当て、ビルドして門の試験（BasinPresenceFrozenHoldTests）を名指しで回し、門ごとの赤と緑を <出力> に書く。
# 使い方: bash mut_bs.sh <使い捨ての木> <ビルドの置き場> <出力の表>
# 突然変異は python の 1 か所の置き換え（旧の字が 1 回だけあることを確かめる）。回した後は git checkout で戻す。
set -u
T="${1:?木}"; ART="${2:?置き場}"; OUT="${3:?出力}"
cd "$T" || exit 2
: > "$OUT"
echo -e "tree\t$(git rev-parse --short HEAD)" >> "$OUT"
mut() {   # mut <名> <ファイル> <旧> <新>
  local name="$1" f="$2" old="$3" new="$4"
  python -I -X utf8 - "$f" "$old" "$new" <<'EOF'
import sys
p, a, b = sys.argv[1], sys.argv[2], sys.argv[3]
t = open(p, 'rb').read().decode('utf-8')
assert t.count(a) == 1, ('旧の字の数', t.count(a))
open(p, 'wb').write(t.replace(a, b).encode('utf-8'))
EOF
  [ $? = 0 ] || { echo -e "$name\tMUT_FAILED（旧の字が 1 回でない＝当たっていない）" >> "$OUT"; return; }   # 当たらない突然変異を緑と読まない
  git diff -- "$f" > "$ART.diff_$name.txt"
  if ! dotnet build PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path "$ART" -v q -nologo > "$ART.build_$name.log" 2>&1; then
    echo -e "$name\tBUILD_FAILED" >> "$OUT"
  else
    dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path "$ART" --no-build --filter "FullyQualifiedName~BasinPresenceFrozenHoldTests" > "$ART.test_$name.log" 2>&1
    for g in G1_ G2_ G2b_ G3_; do
      if grep -q "失敗 PriceOfBread.Tests.BasinPresenceFrozenHoldTests.$g" "$ART.test_$name.log"; then r=赤; else r=緑; fi
      echo -e "$name\t$g\t$r" >> "$OUT"
    done
    grep -E '合計' "$ART.test_$name.log" | sed "s/^/$name\t/" >> "$OUT"
  fi
  git checkout -q -- "$f"
}
D=PriceOfBread.SimCore/Diplomacy.cs
mut base $D 'bool hasPrev = prevSum > 1e-9;' 'bool hasPrev = prevSum > 1e-9;'
# μ0 旧の式に戻す（(b) を外す＝前の値を読まない）→ G1・G2 が赤
mut mu0 $D 'bool hasPrev = prevSum > 1e-9;' 'bool hasPrev = false;'
# μ1 凍った海盆も取扱高で置き直す（(b) の配り直しを外す）→ G1・G2 が赤
mut mu1 $D 'if (hold is null) return;' 'return;'
# μ2（反証役の指摘で (a) を消した後の置き直し）(b) の保つ対象から、全ての港が凍り取扱高の和が 0 の国を外す → G2 が赤
mut mu2 $D 'if (hasPrev && frozenCount > 0)' 'if (hasPrev && frozenCount > 0 && tpSum > 1e-9)'
# μ3 前の値が無い時も保つ（零の確かめを外す）→ G2b が赤
mut mu3 $D 'bool hasPrev = prevSum > 1e-9;' 'bool hasPrev = true;'
echo -e "end\t$(date +%T)" >> "$OUT"
