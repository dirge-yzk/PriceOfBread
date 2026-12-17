# (1950) 直した形と突然変異 4 本：出力は measurements/m1950_20261216_ah_cases.txt
R=$(cd "$(dirname "$0")/../../.." && pwd); S=$R/scripts/instruments/ident/ident_check.py; W=${C277_TMP:-D:/PoB_work/c277ah_work}; mkdir -p "$W"; export C277_TMP=$W
run() { python -I -X utf8 "$R/scripts/instruments/c277ah/cases.py" "$1" "$R" 2>&1 | grep -v '^\['; }
echo "== 直した形"; run "$S"
echo "== 旧（HEAD~ の形＝事前登録のコミットの木）"; git -C "$R" show ee50d88ce:scripts/instruments/ident/ident_check.py > "$W/old.py"; run "$W/old.py"
mut() { python -I -X utf8 "$R/scripts/instruments/c277ah/mut.py" "$S" "$W/mut.py" "$1"; echo "== $1"; run "$W/mut.py"; }
mut M1; mut M2; mut M3; mut M4
