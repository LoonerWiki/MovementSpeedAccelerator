#!/bin/bash
# Exercise the actual player with a private profile and muted audio.
set -eu
cd "$(dirname "$0")/../.."
root=$PWD
tmp=$(mktemp -d "${TMPDIR:-/tmp/opencode}/movement-speed-accelerator.XXXXXXXX")
trap 'rm -rf "$tmp"' EXIT
plugins=$tmp/BepInEx/plugins
mkdir -p "$plugins" "$tmp/BepInEx/config"
cp -a --reflink=auto BalloonPumpSimulator.x86_64 UnityPlayer.so libdecor*.so* \
    BalloonPumpSimulator_Data libdoorstop.so "Play Modded.sh" "$tmp/"
cp -a BepInEx/core "$tmp/BepInEx/"
cp BepInEx/config/BepInEx.cfg "$tmp/BepInEx/config/"
if [[ ${1:-} == --installed ]]; then
    cp BepInEx/plugins/*.dll "$plugins/"
    cp -a --reflink=auto CustomCharacters "$tmp/"
else
    MovementSpeedAccelerator/build.sh "$plugins"
fi
refs=(-r:BepInEx/core/BepInEx.dll -r:BepInEx/core/0Harmony.dll)
for dll in mscorlib System System.Core netstandard Assembly-CSharp UnityEngine \
           UnityEngine.CoreModule Unity.InputSystem; do
    refs+=("-r:BalloonPumpSimulator_Data/Managed/$dll.dll")
done
mcs -noconfig -nostdlib -langversion:7.2 -target:library "${refs[@]}" \
    -out:"$plugins/CheckMovement.dll" MovementSpeedAccelerator/tests/CheckMovement.cs
cd "$tmp"
if ! timeout 90 bash "$root/CharacterTools/tests/quiet-game.sh" "./Play Modded.sh" -batchmode \
    -noaudio -screen-fullscreen 0 -screen-width 800 -screen-height 600 -logFile "$tmp/player.log" \
    >console.log 2>&1 || ! grep -q '^PASS' result.txt; then
    tail -n 35 console.log player.log BepInEx/LogOutput.log result.txt
    exit 1
fi
grep -E 'Movement speed accelerator|Check Movement|Carousel:' BepInEx/LogOutput.log
cat result.txt
