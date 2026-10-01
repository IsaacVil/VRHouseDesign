#!/usr/bin/env bash
set -euo pipefail
project_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
unity_editor="${UNITY_EDITOR:-/home/taqui/Unity/Hub/Editor/6000.5.8f1/Editor/Unity}"
mkdir -p "$project_root/Logs"
"$unity_editor" -batchmode -nographics -quit -projectPath "$project_root" -buildTarget Android -executeMethod BuildCasaPatio.BuildAndroid -logFile "$project_root/Logs/android-build.log"
