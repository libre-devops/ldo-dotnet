#!/usr/bin/env bash
# Draws the app's icon (src/LibreDevOps.Ldo.Desktop/Assets/app.ico) from packaging/icon: the
# bold drawing up to 32 pixels (the taskbar and title bar), the full one above. Then the
# Microsoft Store listing's images (packaging/store), from the same drawing. Needs rsvg-convert
# and python3; run it after changing a drawing, and commit what it writes.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
for size in 16 20 24 32 40 48 64 128 256; do
  drawing=app.svg
  if [ "$size" -le 32 ]; then drawing=app-small.svg; fi
  rsvg-convert -w "$size" -h "$size" "$root/packaging/icon/$drawing" -o "$work/$size.png"
done
# An .ico is a list of images: each entry here holds a PNG, as Windows has read since Vista.
python3 - "$work" "$root/src/LibreDevOps.Ldo.Desktop/Assets/app.ico" <<'PY'
import struct, sys
from pathlib import Path
work, target = Path(sys.argv[1]), Path(sys.argv[2])
sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
images = [(work / f"{size}.png").read_bytes() for size in sizes]
header = struct.pack("<HHH", 0, 1, len(sizes))
offset = len(header) + 16 * len(sizes)
entries = b""
for size, image in zip(sizes, images):
    entries += struct.pack("<BBBBHHII", size % 256, size % 256, 0, 0, 1, 32, len(image), offset)
    offset += len(image)
target.write_bytes(header + entries + b"".join(images))
print(f"{target}: {len(sizes)} sizes, {target.stat().st_size} bytes")
PY

# The Store listing's own images, uploaded by hand in Partner Center (they are not in the package):
# the app tile icon at the three sizes asked for, the square box art and the 2:3 poster art.
store="$root/packaging/store"
mkdir -p "$store"
for size in 300 150 71; do
  rsvg-convert -w "$size" -h "$size" "$root/packaging/icon/app.svg" -o "$store/tile-$size.png"
done
rsvg-convert -w 2160 -h 2160 "$root/packaging/icon/store-square.svg" -o "$store/box-art-2160.png"
rsvg-convert -w 1440 -h 2160 "$root/packaging/icon/store-poster.svg" -o "$store/poster-art-1440x2160.png"
ls -1 "$store"
