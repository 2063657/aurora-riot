#!/bin/zsh
set -eu
cd "${0:A:h}/Control"
exec /opt/homebrew/opt/python@3.13/bin/python3.13 -B -S console_face.py --game
