#!/bin/bash
# Usage: ./record.sh start <name>   |   ./record.sh stop
SIM=00C5019F-6409-4E13-A575-80FA5592C7C5
DIR="$(dirname "$0")"
PIDF="$DIR/.rec.pid"
if [ "$1" = "start" ]; then
  xcrun simctl io "$SIM" recordVideo --codec=h264 --force "$DIR/footage/$2.mp4" >/dev/null 2>&1 &
  echo $! > "$PIDF"
  echo "recording -> footage/$2.mp4 (pid $(cat $PIDF))"
elif [ "$1" = "stop" ]; then
  kill -INT "$(cat $PIDF)" 2>/dev/null && echo "stopped" || echo "no active recording"
  sleep 1
fi
