#!/usr/bin/env bash
cd /tmp/claude-0/s/651320953502/scratchpad/sewer
log(){ echo "$(date -u +%T) $*" >> chain.log; }
log restart
./run.sh W0_a 0 "" 1 4 4; log W0_a
./run.sh W1_a 1 "" 1 4 4; log W1_a
./run.sh W0_b 0 "" 5 4 4; log W0_b
./run.sh W1_b 1 "" 5 4 4; log W1_b
./run.sh W0_c 0 "" 9 2 2 & ./run.sh W1_c 1 "" 9 2 2 & wait; log W01_c
./run.sh W2 2 "" 1 4 4; log W2
./run.sh W4 1 "InfraBudgetScale=1.5" 1 4 4; log W4
log done
