#!/usr/bin/env bash
# (1743) c221xp 突然変異：使い捨ての木 D:/PoB_work/c221xp_work/mut で 1 本ずつ入れて、名指しの --filter で門を回す。
# 呼び方：bash scripts/instruments/c221xp/mut.sh <線の木のコミット>   出力：measurements/m1743_20261209/mut_<名>.txt（合否の行と失敗した試験の名）
set -u
C="${1:?コミット}"
REPO=D:/PoB_work/wt_c221xp
T=D:/PoB_work/c221xp_work/mut
ART=D:/PoB_work/c221xp_work/mut_art
OUT=$REPO/measurements/m1743_20261209
[ -d "$T" ] || git -C "$REPO" worktree add --detach "$T" "$C" > /dev/null
G="FullyQualifiedName~PriceOfBread.Tests.ExternalPressureRemovalTests.|FullyQualifiedName~PriceOfBread.Tests.RetiredNameRosterTests."
run() {   # $1 名  $2 filter  $3 python の置き換え（ファイル 旧 新 を |@| で区切る）または OLDCORE
  git -C "$T" reset -q --hard "$C" && git -C "$T" clean -q -fd PriceOfBread.SimCore PriceOfBread.Tests   # 使い捨ての木だけ
  if [ "$3" = OLDCORE ]; then git -C "$T" checkout -q 1e7f981a567cf4d08bdb133a734d466b3f677141 -- PriceOfBread.SimCore
  else python -I -X utf8 "$REPO/scripts/instruments/c221xp/mut_apply.py" "$T" "$3" || { echo "APPLY-FAIL $1" > "$OUT/mut_$1.txt"; return; }
  fi
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$ART" --filter "$2" > "$ART.$1.log" 2>&1
  { echo "mutation $1 rc=$?"; grep -E "^  (失敗|Failed) |失敗!|成功!|エラー|error CS" "$ART.$1.log" | sed 's/ \[[0-9. a-z]*\]$//' | sort -u | head -20; } > "$OUT/mut_$1.txt"
}
run mu0_oldcore "$G" OLDCORE
run mu1_politics "$G" 'PriceOfBread.SimCore/Politics.cs|@|        // (1743) 外圧の追い風の倍は消した（行の数を保つ注）|@|        reformist *= 1 + 0.5 * 0.3;'
run mu2_ideology "$G" 'PriceOfBread.SimCore/Ideology.cs|@|+ w.Coef.VictoryNationalism * w.VictoryShock;|@|+ w.Coef.VictoryNationalism * w.VictoryShock + 0.09;'
run mu3_center "$G" 'PriceOfBread.SimCore/Instruments/InstrumentsCenter.cs|@|refW = core * reform * hope;|@|refW = core * reform * (1 + 0.5 * 0.3) * hope;'
run mu4_field "$G" 'PriceOfBread.SimCore/World.cs|@|    // (1743) 外圧の欄は消した（作者 12-09・台帳 A019・A024＝行の数を保つ注）|@|    public double ExternalPressure { get; internal set; }'
run mu5_polity "FullyQualifiedName~PriceOfBread.Tests.PolityTests." 'PriceOfBread.Tests/PolityTests.cs|@|        stagnant.World.Policy.CoercionTarget *= 0.7; stagnant.World.BaseCoercion *= 0.7;|@|        // μ5|@|PriceOfBread.Tests/PolityTests.cs|@|        reformed.World.Policy.CoercionTarget *= 0.7; reformed.World.BaseCoercion *= 0.7;   // (1743) 同じ弱い治安（上と同じ）|@|        // μ5'
git -C "$T" reset -q --hard "$C" && git -C "$T" clean -q -fd PriceOfBread.SimCore PriceOfBread.Tests
echo done
