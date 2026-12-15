#!/usr/bin/env bash
cd /tmp/claude-0/s/651320953502/scratchpad/sewer
done_list=" W0_a "
while true; do
  for a in W1_a W0_b W1_b W0_c W1_c W2 W4; do
    case "$done_list" in *" $a "*) continue;; esac
    if [ -f arm_$a/ins_gz_size ]; then
      PYTHONUTF8=1 python3 -I agg4.py arm_$a/ins ext/$a > ext/$a.log 2>&1 && echo "$(date -u +%T) agg $a ok" >> watch.log || echo "$(date -u +%T) agg $a FAIL" >> watch.log
      done_list="$done_list$a "
    fi
  done
  grep -q done chain.log && [ "$(echo $done_list | wc -w)" -ge 8 ] && { echo "$(date -u +%T) all" >> watch.log; break; }
  sleep 30
done
