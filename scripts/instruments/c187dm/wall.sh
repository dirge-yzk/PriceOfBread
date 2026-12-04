#!/usr/bin/env bash
# (1618) c187dm の壁時計の比べ：selfplay-batch 1 種（種 1・668 四半期・計器なし）を main の木（A）と dm の木（B）で交互に A・B・A・B。
#   呼び方：bash scripts/instruments/c187dm/wall.sh <A の Runner.dll> <A の木> <B の Runner.dll> <B の木> <出力のフォルダ> [回数=2]
#   出力：<出力>/wall.tsv（順・腕・秒・報告の sha256）と各回の報告 <腕>_<順>.txt。報告は名乗り行も含めて同じ腕どうしで一致するはず（決定論）。
#   記録だけ（門ではない）。同時に走っている他の重い仕事は <出力>/load.txt に書く（tasklist の dotnet の数）。
set -u
AD="$1"; AT="$2"; BD="$3"; BT="$4"; O="$5"; K="${6:-2}"
mkdir -p "$O"
printf '順\t腕\t秒\t報告のsha256\t他のdotnetの数\n' > "$O/wall.tsv"
i=0
for r in $(seq 1 "$K"); do
  for arm in A B; do
    i=$((i + 1))
    if [ "$arm" = A ]; then D="$AD"; T="$AT"; else D="$BD"; T="$BT"; fi
    nd=$(tasklist 2>/dev/null | grep -ci '^dotnet')
    t0=$(date +%s.%N)
    ( cd "$T" && dotnet "$D" selfplay-batch 1 - 0 1 > "$O/${arm}_$i.txt" 2>&1 )
    t1=$(date +%s.%N)
    h=$(sha256sum "$O/${arm}_$i.txt" | cut -c1-16)
    printf '%s\t%s\t%s\t%s\t%s\n' "$i" "$arm" "$(awk "BEGIN{printf \"%.1f\", $t1 - $t0}")" "$h" "$nd" >> "$O/wall.tsv"
  done
done
cat "$O/wall.tsv"
