#!/bin/bash
# Usage: ./shot.sh <name>   -> saves shots/<name>.png
SIM=00C5019F-6409-4E13-A575-80FA5592C7C5
xcrun simctl io "$SIM" screenshot "$(dirname "$0")/shots/$1.png" && echo "saved shots/$1.png"
