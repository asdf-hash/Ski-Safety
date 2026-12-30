#!/bin/sh
# Copies the itch.io web build (Builds/WebGL) into the website, for "Try it here" (docs/play/).
# Leaves out the Firebase config, which must never be committed: no Account button on the site.
set -e
cd "$(dirname "$0")/../.."
[ -f Builds/WebGL/Build/WebGL.loader.js ] || { echo "No build: run Ski Safe > Build WebGL (itch.io) first"; exit 1; }
rm -rf docs/play/Build
cp -r Builds/WebGL/Build docs/play/Build
du -sh docs/play/Build
