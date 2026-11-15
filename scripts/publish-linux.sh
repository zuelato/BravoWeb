#!/usr/bin/env bash
# Self-contained linux-x64 folder plus a tarball. Docs are not included.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
project="$root/BravoWeb/BravoWeb.csproj"
out="$root/publish/linux-x64"
archive="$root/publish/atria-linux-x64.tar.gz"

rm -rf "$out"
mkdir -p "$root/publish"

dotnet publish "$project" \
    -c Release \
    -r linux-x64 \
    --self-contained true \
    -o "$out" \
    /p:PublishReadyToRun=true \
    /p:DebugType=None \
    /p:DebugSymbols=false

find "$out" -type d -name Docs -print0 | xargs -0 -r rm -rf
find "$out" -type f \( -name '*.md' -o -name '*.pdb' \) -delete

if [ ! -f "$out/appsettings.json" ]; then
    cp "$root/BravoWeb/appsettings.Example.json" "$out/appsettings.json"
fi

cp "$root/scripts/run-linux.sh" "$out/run.sh"
chmod +x "$out/run.sh" "$out/BravoWeb"

tar -C "$root/publish" -czf "$archive" linux-x64

echo "Folder:  $out"
echo "Package: $archive"
