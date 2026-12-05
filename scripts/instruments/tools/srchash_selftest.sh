#!/usr/bin/env bash
# 2026-11-28：SOURCE-HASH（measure.sh の src_manifest）の自己試験。小さい偽の木で、指紋が〈効くべき所で動き・動かない所で動かない〉を確かめる。
#   bash srchash_selftest.sh [measure.sh のパス]   全部通れば 0
#   ①.cs を 1 字変える→変わる　②埋め込みの .bin を 1 バイト変える→変わる（旧式の find では変わらなかった＝旧式の値も出して赤を示す）
#   ③docs の .md を変える→変わらない　④csproj に足した新しい埋め込み（別の拡張子）も数える
M="${1:-$(cd "$(dirname "$0")/../../.." && pwd)/measure.sh}"
T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
mkdir -p "$T/Sim" "$T/docs"
printf 'class A{}\n' > "$T/Sim/a.cs"
printf 'BIN0123456789' > "$T/Sim/mask.bin"
printf '<Project><ItemGroup><EmbeddedResource Include="mask.bin" /></ItemGroup></Project>\n' > "$T/Sim/Sim.csproj"
printf 'memo\n' > "$T/docs/memo.md"; printf 'top\n' > "$T/README.md"
new() { bash "$M" --src-manifest "$T" | sha256sum | cut -c1-16; }
old() { ( cd "$T" && find . \( -name bin -o -name obj -o -name docs -o -name dist -o -name .vs -o -name .git -o -name measurements -o -name uishot \) -prune \
    -o -type f \( -name '*.cs' -o -name '*.json' -o -name '*.axaml' -o -name '*.csproj' -o -name '*.slnx' \) -print | sort | xargs sha256sum ) | sha256sum | cut -c1-16; }
rc=0
chk() { if [ "$2" = "$3" ]; then r=変わらない; else r=変わった; fi
        if [ "$r" = "$4" ]; then echo "通る：$1＝$r"; else echo "赤：$1＝$r（期待は $4）"; rc=1; fi; }
B=$(new); BO=$(old)
printf 'class B{}\n' > "$T/Sim/a.cs";            chk "①.cs を変える" "$B" "$(new)" 変わった; printf 'class A{}\n' > "$T/Sim/a.cs"
printf 'BIN0123456780' > "$T/Sim/mask.bin";      chk "②埋め込みの .bin を 1 バイト変える（新式）" "$B" "$(new)" 変わった
                                                  chk "②旧式の find は .bin を見ない（旧式が不変＝穴の証拠）" "$BO" "$(old)" 変わらない
printf 'BIN0123456789' > "$T/Sim/mask.bin"
printf 'memo2\n' > "$T/docs/memo.md"; printf 'top2\n' > "$T/README.md"; chk "③docs と README の .md を変える" "$B" "$(new)" 変わらない
chk "戻すと元の指紋" "$B" "$(new)" 変わらない
printf 'x' > "$T/Sim/other.dat"; printf '<Project><ItemGroup><EmbeddedResource Include="mask.bin" /><EmbeddedResource Include="other.dat" /></ItemGroup></Project>\n' > "$T/Sim/Sim.csproj"
B2=$(new); printf 'y' > "$T/Sim/other.dat"; chk "④csproj に足した別の拡張子の埋め込みも数える" "$B2" "$(new)" 変わった
[ $rc = 0 ] && echo "srchash_selftest：全部通った" || echo "srchash_selftest：赤あり"
exit $rc
