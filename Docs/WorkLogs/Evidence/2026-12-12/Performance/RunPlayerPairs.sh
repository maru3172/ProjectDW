#!/usr/bin/env bash
# 변경 전/후 Player를 번갈아 N쌍 측정한다. 사용: RunPlayerPairs.sh <쌍 수> (프로젝트 루트에서)
for n in $(seq 1 "$1"); do
  bash Docs/WorkLogs/Evidence/2026-12-12/Performance/RunPlayerMeasure.sh Builds/PerfBefore PlayerBefore-Run$n
  bash Docs/WorkLogs/Evidence/2026-12-12/Performance/RunPlayerMeasure.sh Builds/PerfAfter PlayerAfter-Run$n
done
echo ALL-DONE
