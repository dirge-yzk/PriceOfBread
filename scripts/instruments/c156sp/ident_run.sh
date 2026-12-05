#!/usr/bin/env bash
# (1448) c156sp：ident 段 2 を、起こす直前に D: の空き（35GB＋30GB）と重い仕事の数（2 本まで）を確かめてから回す。
#   Bash の run_in_background で  bash scripts/instruments/tools/bg.sh D:/PoB_work/c156sp_work/ident.mark bash scripts/instruments/c156sp/ident_run.sh
T=D:/PoB_work/wt_c156sp; HV=D:/PoB_work/heavy_c156sp.run
FREE=$(python -c "import shutil;print(int(shutil.disk_usage('D:/').free/1e9))")
N=$(ls D:/PoB_work/heavy_*.run E:/PoB_work/heavy_*.run 2>/dev/null | wc -l)
echo "空き D: ${FREE}GB・重い仕事 ${N} 本・$(date '+%F %T')"
[ "$FREE" -ge 65 ] || { echo "空きが 65GB 未満＝起こさない"; exit 5; }
[ "$N" -lt 2 ] || { echo "重い仕事が 2 本ある＝起こさない"; exit 6; }
echo "c156sp ident $(date '+%F %T')" > $HV
S=$SECONDS
bash $T/scripts/instruments/ident/ident.sh run c156sp --tree $T --work D:/PoB_work/ident_c156sp --stage2 --tests-delta 6
RC=$?
rm -f $HV
echo "ident rc=$RC 壁 $((SECONDS-S)) 秒・$(date '+%F %T')"
exit $RC
