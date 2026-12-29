#!/bin/zsh
# Builds both apps and signs them with the private release key, which is kept outside this project.
# KEY_DIR must hold ishira-studio.keystore and password.txt.
set -eu; cd "${0:A:h}"; K=${ANDROID_HOME:-~/android-sdk}; B=$K/build-tools/36.0.0; KEY_DIR=${KEY_DIR:-"$PWD/../Signing Key (private)"}
[ -d $K/jdk-17.0.21+9 ] && export JAVA_HOME=$K/jdk-17.0.21+9/Contents/Home; export PATH=${JAVA_HOME:+$JAVA_HOME/bin:}$PATH
mkdir -p release; phone/build.sh >/dev/null 2>&1; watch/build.sh >/dev/null 2>&1
for p in "phone phone/Dengen-test.apk" "watch watch/Dengen-watch-test.apk"; do
  n=${p%% *}; f=${p#* }; v=$(sed -nE 's/.*versionName="([^"]+)".*/\1/p' $n/AndroidManifest.xml); o=release/Dengen-$n-$v.apk
  $B/apksigner sign --ks "$KEY_DIR/ishira-studio.keystore" --ks-pass file:"$KEY_DIR/password.txt" --out $o $f; rm -f $o.idsig
  echo "$o"; $B/apksigner verify --print-certs $o | grep -E "DN|SHA-256"; done
(cd release && shasum -a 256 *.apk)
