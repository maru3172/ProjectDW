#!/usr/bin/env bash
# 사용: RunPlayerMeasure.sh <빌드폴더> <라벨>  (프로젝트 루트에서 실행)
# Development Player를 1920x1080 창 모드로 새로 띄워 MeasureCrowdedRoundPlayer.cs를 실행한다.
# 정리: 이 빌드 폴더의 ProjectDW.exe 경로와 일치하는 프로세스만 종료한다(다른 프로그램·에디터는 건드리지 않음).
set -u
build="$1"; label="$2"
dir="$(cd "$(dirname "$0")" && pwd -W)"
exe="$(cd "$build" && pwd -W)/ProjectDW.exe"
mkdir -p "$dir/Runs"
PROJECTDW_PERF_DIR="$dir" PROJECTDW_PERF_LABEL="$label" "$build/ProjectDW.exe" -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "$dir/Runs/$label.player.log" > /dev/null 2>&1 &
echo "launched label=$label exe=$exe at $(date +%T)"
ok=0
for i in $(seq 1 60); do
  if unity command --runtime-path "$build" script eval "return UnityEngine.Application.isPlaying;" --timeout 10 >/dev/null 2>&1; then ok=1; break; fi
  sleep 2
done
[ $ok = 1 ] || echo "runtime server not reachable"
unity command --runtime-path "$build" script eval --file "Docs/WorkLogs/Evidence/2026-12-12/Performance/MeasureCrowdedRoundPlayer.cs" --timeout 300 2>&1 | tail -4
unity command --runtime-path "$build" runtime quit >/dev/null 2>&1
sleep 5
EXE="$exe" powershell -NoProfile -Command '$p=$env:EXE -replace "/","\"; Get-Process ProjectDW -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $p } | ForEach-Object { Stop-Process -Id $_.Id -Force; "stopped own player pid=" + $_.Id }'
