#!/bin/bash
set -euo pipefail

if [[ $# -ne 1 || "$1" != /* ]]; then
    echo "Usage: $0 /absolute/path/to/new-output-directory" >&2
    exit 2
fi

output="$1"
if [[ -e "$output" || -L "$output" ]]; then
    echo "Output path already exists: $output" >&2
    exit 1
fi
mkdir "$output"

root="$(cd "$(dirname "$0")/../.." && pwd)"
derived="$output/DerivedData"
app="$derived/Build/Products/Release/DronaAnnotator.app"
archive="$output/DronaAnnotator-unsigned.zip"

xcodebuild build \
    -project "$root/macos/DronaAnnotator.xcodeproj" \
    -scheme DronaAnnotator \
    -configuration Release \
    -destination 'generic/platform=macOS' \
    -derivedDataPath "$derived" \
    ARCHS='arm64 x86_64' ONLY_ACTIVE_ARCH=NO CODE_SIGNING_ALLOWED=NO

test -d "$app"
lipo -verify_arch arm64 "$app/Contents/MacOS/DronaAnnotator"
lipo -verify_arch x86_64 "$app/Contents/MacOS/DronaAnnotator"
ditto -c -k --sequesterRsrc --keepParent "$app" "$archive"
echo "Unsigned, unnotarized package: $archive"
echo "Build products retained in: $derived"
