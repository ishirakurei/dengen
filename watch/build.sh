#!/bin/zsh
# Builds the test copy, Dengen-watch-test.apk, signed with Android's ordinary debug key. A release needs its own private key.
set -eu; cd "${0:A:h}"; K=${ANDROID_HOME:-~/android-sdk}; B=$K/build-tools/36.0.0; J=$K/platforms/android-35/android.jar; [ -d $K/jdk-17.0.21+9 ] && export JAVA_HOME=$K/jdk-17.0.21+9/Contents/Home; export PATH=${JAVA_HOME:+$JAVA_HOME/bin:}$PATH
T=$(mktemp -d); mkdir -p $T/c $T/g; $B/aapt2 compile --dir res -o $T/res.zip; $B/aapt2 link -o $T/u.apk -I $J --manifest AndroidManifest.xml --java $T/g $T/res.zip
javac -nowarn --release 11 -cp $J -d $T/c $T/g/studio/ishira/dengen/R.java src/studio/ishira/dengen/*.java
$B/d8 --min-api 33 --lib $J --output $T $T/c/studio/ishira/dengen/*.class; (cd $T && zip -q u.apk classes.dex); $B/zipalign -f 4 $T/u.apk $T/a.apk
$B/apksigner sign --ks ~/.android/debug.keystore --ks-pass pass:android --out Dengen-watch-test.apk $T/a.apk; $B/apksigner verify Dengen-watch-test.apk; ls -l Dengen-watch-test.apk
