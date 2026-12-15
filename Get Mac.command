#!/bin/sh
set -eu
cd "$(dirname "$0")"
out="Strada-Mac.zip"
verify() {
    if command -v shasum >/dev/null 2>&1; then shasum -a 256 "$out" | cut -d' ' -f1
    else sha256sum "$out" | cut -d' ' -f1; fi
}
if [ ! -e "$out" ]; then
    echo "Assembling the Intel and Apple silicon package..."
    set -C
    while IFS= read -r p; do cat "$p"; done < Mac.list > "$out"
fi
if [ "$(verify)" != "$(cat Mac.sha256)" ]; then
    echo "Checksum mismatch. Use a fresh extraction of the complete download."
    exit 1
fi
echo "Verified. Extract Strada-Mac.zip in Finder. Read MAC-README.txt before launch."
