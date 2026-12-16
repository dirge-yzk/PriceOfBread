#!/bin/bash
while [ ! -f /home/user/ch/run_mid.done ]; do sleep 10; done
for s in 1 2 3; do echo "exb_mid $s 40"; done | xargs -P 1 -L 1 /home/user/ch/job.sh
echo ALLDONE > /home/user/ch/run_mid2.done
