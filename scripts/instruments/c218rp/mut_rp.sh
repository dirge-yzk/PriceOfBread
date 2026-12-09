#!/usr/bin/env bash
# (1731) 突然変異：項目ごとに 1 つ入れて PlayHarnessRpTests を回し、赤になることを記録する。終わったら元へ戻す（git checkout）。
# 呼び方：bash mut_rp.sh <木> <出力tsv> <印>
T="$1"; OUT="$2"; MARK="$3"; cd "$T" || exit 1
R=scripts/instruments/tools/replace1.py
H=PriceOfBread.Runner/PlayHarness.cs; F=PriceOfBread.Runner/PlayFacts.cs
: > "$OUT"
run() { # 名 テスト絞り込み
  dotnet test PriceOfBread.Tests.Ui -c Release --artifacts-path D:/PoB_work/c218rp_art --filter "FullyQualifiedName~PlayHarnessRpTests" > "D:/PoB_work/c218rp_work/mut_$1.log" 2>&1
  r=$(grep -E "^(成功|失敗)!" "D:/PoB_work/c218rp_work/mut_$1.log" | tail -1 | cut -c1-80)
  f=$(grep -E "^\s+失敗 PriceOfBread" "D:/PoB_work/c218rp_work/mut_$1.log" | sed 's/^ *失敗 //' | cut -d' ' -f1 | tr '\n' ',')
  printf '%s\t%s\t%s\n' "$1" "$r" "$f" >> "$OUT"
  git checkout -- $H $F
}
py() { python -I -X utf8 "$R" "$@" > /dev/null; }
py $F 'size += p.Size;' 'size += 1;'; py $F 'food += p.FoodFill * p.Size;' 'food += p.FoodFill;'; py $F ': 1.0) * p.Size;' ': 1.0);'; run M1_食の重みづけを単純平均
py $F 'double d = w.TreasuryLedger[(int)TreasuryCat.Devalue] - ledBefore[(int)TreasuryCat.Devalue];' 'double d = w.CumulativeDevaluation - ledBefore[(int)TreasuryCat.Devalue];'; run M2_切り下げを記憶の差へ
py $F 'if (w.OnGoldStandard || !w.MonetaryEnabled) return "";' 'return "";'; run M3_理由の行を出さない
py $H 'if (!PlayFacts.HasFactory(w, w.Regions[ri], gi))' 'if (false)'; run M4a_工場の無い補助金を通す
py $H 'if (!double.IsFinite(rate))' 'if (false)'; run M4b_NaNの率を通す
py $H '&& !Enum.IsDefined(typeof(MonetaryStandardLaw), iv))' '&& false)'; run M5_段の外のMonetaryTargetを通す
py $H 'return owner is null ?' 'throw new ArgumentException(val); return owner is null ?'; run M6_段の一覧を例外へ戻す
py $F 'int built = after.State + after.Private + after.Pending;' 'int built = 0;'; run M7_targetの理由を出さない
py $F 'if (!ownIdx.Contains(i)) lines.Add' 'lines.Add'; run M8_二重の行を戻す
py $H 'File.Create(stateTmp)' 'File.Create(statePath)'; py $H 'File.Move(stateTmp, statePath, overwrite: true);' ''; run M9_state.binを直に書く
py $H '{PlayFacts.MoneyN0(led[(int)c])}（' '{led[(int)c]:N0}（'; run M10a_負のゼロ
py $H 'byClass.Where(x => x.Value.size > 0).OrderBy' 'byClass.OrderBy'; run M10b_人数0の階級を出す
echo "rc=0 done" > "$MARK"
