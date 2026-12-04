#!/usr/bin/env bash
# (1625) c189sw 突然変異（㉚）：使い捨ての木 <木> の FactoryEquipment.WearSlots（と μ4 は World.cs の完成の行）を 1 つずつ書き換えて StateSlotWearTests を回し、
#   門ごとの赤と緑を <出力>/mutation.txt に、変えた行の差分を <出力>/mu<n>.diff に、trx を <出力>/mu<n>.trx に残す。書き換えは python のバイトの置き換え（CR と BOM を保つ）。
#   使い方: bash mut.sh <使い捨ての木（git worktree・D:/ の形）> <出力フォルダ> <隔離ビルドの置き場>
T=${1:?木}; O=${2:?出力}; ART=${3:?置き場}
mkdir -p "$O"; [ -z "$ONLY" ] && : > "$O/mutation.txt"
NEW='if (s.Scale > 0) { s.Scale *= k; s.BuiltScale *= k; }'
FE=PriceOfBread.SimCore/FactoryEquipment.cs; WO=PriceOfBread.SimCore/World.cs
sub() {   # <ファイル> <前> <後>
  python -I -X utf8 - "$T/$1" "$2" "$3" <<'EOF'
import sys
p, a, c = sys.argv[1], sys.argv[2].encode('utf-8'), sys.argv[3].encode('utf-8')
b = open(p, 'rb').read()
assert b.count(a) == 1, ('置き換えの元が 1 つでない', p)
open(p, 'wb').write(b.replace(a, c))
EOF
}
want() { [ -z "$ONLY" ] || [[ " $ONLY " == *" $1 "* ]]; }   # ONLY="mu4 rho base" のように名を渡すと、その名だけを回す（mutation.txt に足す）
run() {   # <名> <ファイル> <前> <後>
  local n=$1; want "$n" || return 0
  sub "$2" "$3" "$4" || { echo "$n 置き換え失敗" >> "$O/mutation.txt"; return; }
  (cd "$T" && git diff -- "$2" > "$O/$n.diff")
  (cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$ART" --filter "FullyQualifiedName~StateSlotWearTests" --logger "trx;LogFileName=$O/$n.trx" > "$O/$n.log" 2>&1)
  python -I -X utf8 - "$O/$n.trx" "$n" >> "$O/mutation.txt" <<'EOF'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
res = {m.group(1).split('.')[-1].split('_')[0]: m.group(2) for m in re.finditer(r'testName="([^"]*)"[^>]*outcome="([A-Za-z]+)"', t)}
print(sys.argv[2], ' '.join(f'{g}={"赤" if res.get(g) == "Failed" else "緑" if res.get(g) == "Passed" else "―"}' for g in ('G1', 'G2', 'G3', 'G4')))
EOF
  (cd "$T" && git checkout -q -- "$2")
}
run mu0 $FE "$NEW" ';'
run mu1 $FE "$NEW" 'double pr = s.Scale - s.BuiltScale; if (pr > 0) s.Scale = s.BuiltScale + pr * (1.0 - dep);'
run mu2 $FE "$NEW" 'if (s.Scale > 0) { double pr = s.Scale - s.BuiltScale; if (pr > 0) s.Scale = s.BuiltScale + pr * k; s.BuiltScale *= k; }'
run mu3 $FE "$NEW" 'if (s.Scale > 0) { double pr = s.Scale - s.BuiltScale; s.BuiltScale *= 1.0 - dep * dep; if (pr > 0) s.Scale = s.BuiltScale + pr * k; }'
MU4A=$'p.StateTarget = Math.Max(p.StateTarget, StateUnitsOf(p, r));
                    if (Instruments.On) Instruments.FacilityCompleted'   # 完成の行（World.cs に同じ式が接収の行にもある＝次の行で 1 つに絞る）
run mu4 $WO "$MU4A" "${MU4A/StateUnitsOf(p, r));/StateUnitsOf(p, r) + 1);}"
run mu5 $FE "$NEW" 'if (s.Scale > 0) { s.Scale *= k; }'
want base && (cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$ART" --filter "FullyQualifiedName~StateSlotWearTests" --logger "trx;LogFileName=$O/base.trx" > "$O/base.log" 2>&1)
want base && python -I -X utf8 - "$O/base.trx" "元の形" >> "$O/mutation.txt" <<'EOF'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
res = {m.group(1).split('.')[-1].split('_')[0]: m.group(2) for m in re.finditer(r'testName="([^"]*)"[^>]*outcome="([A-Za-z]+)"', t)}
print(sys.argv[2], ' '.join(f'{g}={"赤" if res.get(g) == "Failed" else "緑" if res.get(g) == "Passed" else "―"}' for g in ('G1', 'G2', 'G3', 'G4')))
EOF
# ρ：㉜ の書き換えを外す（FactorySlotTests.cs を 9c2b4c61a の版へ戻す）＝新しいエンジンで旧の Assert が赤になるか（T4_α・i_・ii_ を名ごとに）
if want rho; then
(cd "$T" && git checkout -q 9c2b4c61aa8867c2867ca0cd6cae448ecae962bd -- PriceOfBread.Tests/FactorySlotTests.cs && git diff HEAD -- PriceOfBread.Tests/FactorySlotTests.cs > "$O/rho.diff")
(cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$ART" --filter "FullyQualifiedName~FactorySlotTests.T4_|FullyQualifiedName~FactorySlotLinkTests.i_|FullyQualifiedName~FactorySlotLinkTests.ii_" --logger "trx;LogFileName=$O/rho.trx" > "$O/rho.log" 2>&1)
python -I -X utf8 - "$O/rho.trx" >> "$O/mutation.txt" <<'PY'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
for m in re.finditer(r'testName="([^"]*)"[^>]*outcome="([A-Za-z]+)"', t):
    print('ρ 書き換えを外す', m.group(1).split('.')[-1][:40], '赤' if m.group(2) == 'Failed' else '緑')
PY
(cd "$T" && git checkout -q HEAD -- PriceOfBread.Tests/FactorySlotTests.cs)
fi
# ρi：今の i_ の盤面（国営の席を 1 つ置いた）で、傷みの項だけを旧の〈民間の分だけ〉へ戻す＝赤になるか
if want rhoi; then
  sub PriceOfBread.Tests/FactorySlotTests.cs 'double wear = fac.Sum(p => p.Scale > 0 ? p.Scale : 0.0) * 0.003;' 'double wear = fac.Sum(p => Math.Max(0, p.Scale - p.BuiltScale)) * 0.003;'
  (cd "$T" && git diff -- PriceOfBread.Tests/FactorySlotTests.cs > "$O/rhoi.diff")
  (cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$ART" --filter "FullyQualifiedName~FactorySlotLinkTests.i_" --logger "trx;LogFileName=$O/rhoi.trx" > "$O/rhoi.log" 2>&1)
  python -I -X utf8 - "$O/rhoi.trx" >> "$O/mutation.txt" <<'PY'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
for m in re.finditer(r'testName="([^"]*)"[^>]*outcome="([A-Za-z]+)"', t):
    print('ρi 傷みの項を旧へ', m.group(1).split('.')[-1][:40], '赤' if m.group(2) == 'Failed' else '緑')
PY
  (cd "$T" && git checkout -q HEAD -- PriceOfBread.Tests/FactorySlotTests.cs)
fi
