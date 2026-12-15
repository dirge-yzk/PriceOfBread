#!/usr/bin/env bash
B=/tmp/claude-0/s/651320953502/scratchpad/band2
bash $B/run_arm.sh C12 "WageClampMax=1e12"
bash $B/run_arm.sh D "PriceFactorMin=0"
bash $B/run_arm.sh E "WageClampMin=1e-9;WageClampMax=1e12;PriceFactorMin=0"
echo done > $B/chain_done
