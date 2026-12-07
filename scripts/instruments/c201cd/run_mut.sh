#!/usr/bin/env bash
# (1690) c204fj 注：旗 ConscriptTargetByEnvelope は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1676) c201cd 突然変異を順に回す（使い捨ての木 <木>＝git worktree・隔離ビルド <art>）。μ ごとに Military.cs を置き換え、門の試験を回し、赤の試験の名を <出力>/mut_<μ>.txt に書く。
# 呼び方：bash run_mut.sh <木> <art> <出力のフォルダ> <印> [μ…]（既定 m0 m1 m2 m3 m4）。m0＝旧の Military.cs（4ce6a5d02）＝何もしない実装。
T="$1"; A="$2"; O="$3"; MK="$4"; shift 4
MUS="${*:-m0 m1 m2 m3 m4}"
HERE="$(cd "$(dirname "$0")" && pwd)"
F="FullyQualifiedName~ConscriptDepthRemovalTests|FullyQualifiedName~ConscriptTargetByEnvelopeTests|FullyQualifiedName~WarExitFromCapacityTests.戦時の徴兵の深さ|FullyQualifiedName~MilitaryTests.選抜以上の徴兵制は総動員で徴兵が深まる"
mkdir -p "$O"
for mu in $MUS; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore/Military.cs
  if [ "$mu" = m0 ]; then git -C "$T" show 4ce6a5d02:PriceOfBread.SimCore/Military.cs > "$T/PriceOfBread.SimCore/Military.cs"; else python -I -X utf8 "$HERE/mutants.py" "$T" "$mu" || { echo "rc=2 $mu" > "$MK"; exit 2; }; fi
  (cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "$F" > "$O/mut_${mu}.log" 2>&1)
  rc=$?
  { echo "μ=$mu rc=$rc"; grep -E "^\s+(Failed|失敗) " "$O/mut_${mu}.log" | sed -E 's/^\s+//; s/ \[.*$//' | sort -u; grep -E "(Passed!|Failed!|成功!|失敗!)" "$O/mut_${mu}.log" | tail -1; } > "$O/mut_${mu}.txt"
done
git -C "$T" checkout -q -- PriceOfBread.SimCore/Military.cs
echo "rc=0 mut $MUS" > "$MK"
