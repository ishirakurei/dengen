#!/bin/zsh
# builds Dengen.app for Apple silicon and Intel Macs into build/ (needs only Apple's command line tools)
set -eu; cd "${0:A:h}"; A=build/Dengen.app; B="$(mktemp -d)"; rm -rf "$A"; mkdir -p "$A/Contents/MacOS" "$A/Contents/Resources"
for a in ${=ARCHS:-arm64 x86_64}; do swiftc -O -swift-version 5 -parse-as-library -target $a-apple-macosx14.4 -module-cache-path "$B/$a" *.swift -o "$B/Dengen-$a" & done; wait
lipo -create "$B"/Dengen-* -output "$A/Contents/MacOS/Dengen"
cp res/* "$A/Contents/Resources/"; cp Info.plist "$A/Contents/"; codesign -s - --force "$A" 2>/dev/null; echo "built $PWD/$A"
