#!/usr/bin/env bash
# (2168) c332we 突然変異（使い捨ての木で 1 本ずつ当て、WarEntryLandSurplusTests を回す）
# 呼び方: bash mutate_we.sh <使い捨ての木> <出力のフォルダ>
set -u
T="$1"; O="$2"; mkdir -p "$O"
PY="python -I -X utf8"
R="$T/../rep_mut.py"
cat > "$R" <<'EOF'
import sys
p, old, new = sys.argv[1], sys.argv[2], sys.argv[3]
b = open(p, 'rb').read().decode('utf-8')
if '\r\n' in b:
    old = old.replace('\n', '\r\n'); new = new.replace('\n', '\r\n')
assert b.count(old) == 1, (p, old, b.count(old))
open(p, 'wb').write(b.replace(old, new).encode('utf-8'))
EOF
run() {
  name="$1"; file="$2"; old="$3"; new="$4"
  git -C "$T" checkout -q -- .
  $PY "$R" "$T/$file" "$old" "$new" || { echo "$name 当て損ね" > "$O/mut_$name.txt"; return; }
  dotnet build "$T/PriceOfBread.Tests" -c Release --artifacts-path "$T/../mut_art" -v q > "$O/mut_${name}_build.log" 2>&1
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$T/../mut_art" --no-build --filter "FullyQualifiedName~WarEntryLandSurplusTests" > "$O/mut_${name}_test.log" 2>&1
  { echo "== $name ($file)"; grep -E "^\s+(失敗|Failed) |合計|Total|成功|Passed!|Failed!" "$O/mut_${name}_test.log" | sed 's/^ *//' | head -20; } > "$O/mut_$name.txt"
}
run M1 PriceOfBread.SimCore/Diplomacy.cs "double reach = self.LandSurplus / (Fronts(self) + 1) * Projection(self, target, c);" "double reach = self.LandSurplus * Projection(self, target, c);"
run M2 PriceOfBread.SimCore/Diplomacy.cs "double reach = self.LandSurplus / (Fronts(self) + 1) * Projection(self, target, c);" "double reach = self.LandSurplus / (Fronts(self) + 1);"
run M3 PriceOfBread.SimCore/Diplomacy.cs "        return reach >= need;" "        return !(reach < need);"
run M4 PriceOfBread.SimCore/ArmyShape.cs "p.LandSurplus = p.LandPower - needLp[i] - p.NeedInternal;" "p.LandSurplus = p.LandPower - p.NeedInternal;"
run M5 PriceOfBread.SimCore/Diplomacy.cs "if (!(g.LandSurplus / (Fronts(g) + 1)" "if (false && !(g.LandSurplus / (Fronts(g) + 1)"
git -C "$T" checkout -q -- .
cat "$O"/mut_M?.txt > "$O/mutations.txt"
echo done > "$O/mut.done"
