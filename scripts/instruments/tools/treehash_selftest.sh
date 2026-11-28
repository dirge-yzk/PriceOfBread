#!/usr/bin/env bash
# 2026-11-28：ident.sh の tree_hash（測る木の SOURCE-HASH）と、腕（測る木の measure.sh）の SOURCE-HASH の一致の確かめ。偽の木と偽の dotnet（シミュは回さない）。
#   bash treehash_selftest.sh   全部通れば 0
#   木 {新しい measure.sh・古い measure.sh（0f019b959）} × ROOT の measure.sh {新・古} の 4 通りで、ident.sh の tree_hash ＝ 腕が名乗る SOURCE-HASH。
#   参考の赤：直す前の式（測る木が --src-manifest を持たないとき ROOT の式で数える）は、古い木×新しい ROOT で腕と食い違う（ident_check.py の偽の赤の型）。
SPD="$(cd "$(dirname "$0")/.." && pwd)"; REPO="$(cd "$SPD/../.." && pwd)"
T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
cp "$REPO/measure.sh" "$T/measure_new.sh"; ( cd "$REPO" && git show 0f019b959:measure.sh ) > "$T/measure_old.sh"
cat > "$T/fakedotnet" <<'EOS'
#!/usr/bin/env bash
case "$1" in build) d="$(dirname "$2")/bin/Release/net10.0"; mkdir -p "$d"; echo x > "$d/PriceOfBread.Runner.dll" ;; esac
exit 0
EOS
chmod +x "$T/fakedotnet"
mktree() { local d="$T/tree_$1"; mkdir -p "$d/PriceOfBread.Runner" "$d/PriceOfBread.SimCore" "$d/docs"
  cp "$T/measure_$1.sh" "$d/measure.sh"; printf '<Project/>\n' > "$d/PriceOfBread.Runner/PriceOfBread.Runner.csproj"
  printf '<Project><ItemGroup><EmbeddedResource Include="mask.bin" /></ItemGroup></Project>\n' > "$d/PriceOfBread.SimCore/PriceOfBread.SimCore.csproj"
  printf 'MASKDATA' > "$d/PriceOfBread.SimCore/mask.bin"; printf 'class A{}\n' > "$d/a.cs"; printf 'm\n' > "$d/docs/m.md"; }
mktree new; mktree old
mkroot() { local r="$T/root_$1"; mkdir -p "$r/scripts/instruments/ident"; cp "$REPO/scripts/instruments/ident/ident.sh" "$r/scripts/instruments/ident/"; cp "$T/measure_$1.sh" "$r/measure.sh"; }
mkroot new; mkroot old
arm_hash() { rm -rf "$T/snap_$1"; DOTNET="$T/fakedotnet" SNAP_DIR="$T/snap_$1" MEASURE_BUILD_ONLY=1 bash "$T/tree_$1/measure.sh" "$T/out_$1.txt" fakecmd 2>&1 | grep -o 'SOURCE-HASH=[0-9a-f]*' | head -1 | cut -d= -f2; }
# 直す前の式（a82f796d0）：測る木に --src-manifest が無ければ ROOT の measure.sh の式
prev_hash() { local tree="$T/tree_$1" root="$T/root_$2" MS; MS="$tree/measure.sh"; grep -q -- '--src-manifest' "$MS" 2>/dev/null || MS="$root/measure.sh"; bash "$MS" --src-manifest "$tree" | sha256sum | cut -c1-16; }
rc=0; ok() { if [ "$2" = 1 ]; then echo "通る：$1"; else echo "赤：$1"; rc=1; fi; }
AN=$(arm_hash new); AO=$(arm_hash old)
ok "腕の名乗りが取れた（新 $AN・旧 $AO）かつ新旧で違う（.bin を数えるかの差）" $([ -n "$AN" ] && [ -n "$AO" ] && [ "$AN" != "$AO" ] && echo 1 || echo 0)
for t in new old; do for r in new old; do
  H=$(bash "$T/root_$r/scripts/instruments/ident/ident.sh" treehash "$T/tree_$t"); A=$([ $t = new ] && echo "$AN" || echo "$AO")
  ok "木=$t・ROOT の measure=$r：tree_hash $H ＝ 腕 $A" $([ "$H" = "$A" ] && echo 1 || echo 0)
done; done
# 参考：直す前の式は古い木×新しい ROOT で食い違う（＝偽の赤）。この 1 行は〈食い違うこと〉が通り
P=$(prev_hash old new); ok "参考：直す前の式は 古い木×新しい ROOT で腕と食い違う（式 $P・腕 $AO）" $([ "$P" != "$AO" ] && echo 1 || echo 0)
[ $rc = 0 ] && echo "treehash_selftest：全部通った" || echo "treehash_selftest：赤あり"
exit $rc
