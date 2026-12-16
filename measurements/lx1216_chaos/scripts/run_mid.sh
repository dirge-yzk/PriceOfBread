#!/bin/bash
while [ ! -f /home/user/ch/run_short.done ]; do sleep 10; done
for s in 1 2 3; do for a in base_mid dis_mid; do echo "$a $s 40"; done; done | xargs -P 1 -L 1 /home/user/ch/job.sh
echo ALLDONE > /home/user/ch/run_mid.done
