#!/bin/bash
# try.sh hero N "defs" ...   -> one line per set of numbers
h=$1; n=$2; shift 2
i=0
for d in "$@"; do i=$((i+1)); b=/tmp/t_${h}_$i; gcc -O3 -march=native -ffast-math $d -o $b DuelSim.c -lm 2>&1 | grep error; done
i=0
for d in "$@"; do i=$((i+1)); echo "$i"; done | xargs -P2 -I{} sh -c "/tmp/t_${h}_{} new $n $h $((h+1)) > /tmp/o_${h}_{}"
i=0
for d in "$@"; do i=$((i+1)); echo "$d :: $(cat /tmp/o_${h}_$i)"; done
