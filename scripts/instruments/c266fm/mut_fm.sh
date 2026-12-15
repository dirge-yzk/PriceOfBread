#!/usr/bin/env bash
# (1905) c266fm 突然変異：使い捨ての木で 1 本ずつ SimCore を壊し、FormationRevertTests の 4 本の赤と緑を書く（読むだけ・木は捨てる）。
# 呼び方：bash scripts/instruments/c266fm/mut_fm.sh <使い捨ての木> <出力の表> <artifacts の道>
set -u
T="$1"; OUT="$2"; ART="$3"
cd "$T" || exit 2
F=PriceOfBread.SimCore/Formations.cs; S=PriceOfBread.SimCore/SecessionNames.cs
run() {   # $1＝名
  dotnet test PriceOfBread.Tests -c Release --artifacts-path "$ART" --filter "FullyQualifiedName~FormationRevertTests" --logger "trx;LogFileName=$1.trx" --results-directory "$ART/res" > "$ART/$1.log" 2>&1
  python -I -X utf8 - "$ART/res/$1.trx" "$1" >> "$OUT" <<'PY'
import sys, re
t = open(sys.argv[1], encoding="utf-8").read()
res = {}
for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="(\w+)"', t):
    k = m.group(1).split(".")[-1].split("_")[0]
    res[k] = "緑" if m.group(2) == "Passed" else "赤"
print(sys.argv[2] + "\t" + "\t".join(res.get(k, "無") for k in ("新1", "新2", "新3", "新4")))
PY
}
rep() {   # $1 ファイル $2 旧 $3 新
  python -I -X utf8 scripts/instruments/tools/replace1.py "$1" "$2" "$3" || exit 3
}
printf '突然変異\t新1\t新2\t新3\t新4\n' > "$OUT"
run M0_そのまま
rep "$F" 'if (!held) floor = 0;' ';'
run M1_戻りの枝を消す
git checkout -q -- "$F"
rep "$F" 'if (rule.PolityAnyOf is { } pols && (power.Nation is not { } pw || System.Array.IndexOf(pols, pw.Polity) < 0)) return false;' ';'
run M2_政体の条件を外す
git checkout -q -- "$F"
rep "$S" '[("ロシア", Polity.ProletarianDictatorship)] = "ソ連",' ''
rep "$S" '[("清", Polity.Republic)] = "中華民国",' ''
rep "$S" '[("オスマン", Polity.Republic)] = "トルコ共和国",' ''
run M3_別名の表を外す
git checkout -q -- "$S"
git status --short > "$ART/status_after.txt"
echo done > "$ART/mut.done"
