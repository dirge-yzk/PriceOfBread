# (2135) c322cu 突然変異：腕の .cost の〈生産：生産者×月〉の単価を 2 倍にした写しを作り、costcmp.py の宣言なしの比べが赤（終了コード 1）になるかを見る。
#   bash scripts/instruments/c322cu/mut_unit.sh <腕の .cost> <基準の .cost> <出力フォルダ>
A=$1; B=$2; O=$3; mkdir -p $O
python -I -X utf8 - "$A" "$O/mut.cost" <<'PY'
import sys
t = open(sys.argv[1], 'rb').read().decode('utf-8').split('\n')
out = []
for ln in t:
    f = ln.rstrip('\r').split('\t')
    if f[0].strip() == '生産：生産者×月' and len(f) >= 3:
        f[2] = '%.5f' % (float(f[2]) * 2)
        ln = '\t'.join(f)
    out.append(ln)
open(sys.argv[2], 'wb').write('\n'.join(out).encode('utf-8'))
PY
echo "--- 宣言なし（元の腕と基準：この行の単価が違う＝予言どおりの宣言が要る）"
python -I -X utf8 scripts/instruments/m2131/costcmp.py "$A" "$B" | tail -4; echo "rc=${PIPESTATUS[0]}"
echo "--- 宣言あり・元の腕（旧の単価 0.44848 を宣言）"
python -I -X utf8 scripts/instruments/m2131/costcmp.py "$A" "$B" 0.44848 | tail -3; echo "rc=${PIPESTATUS[0]}"
echo "--- 2 倍の写しに同じ宣言（単価が宣言と別の値でも行の名前だけで通るかを見る）"
python -I -X utf8 scripts/instruments/m2131/costcmp.py "$O/mut.cost" "$B" 0.44848 | tail -3; echo "rc=${PIPESTATUS[0]}"
echo "--- 2 倍の写しに宣言なし"
python -I -X utf8 scripts/instruments/m2131/costcmp.py "$O/mut.cost" "$B" | tail -3; echo "rc=${PIPESTATUS[0]}"
