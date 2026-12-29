# Dengen

A charging screen for Android phones and Wear OS watches. Dengen (電源) is Japanese for "power source".

It shows the battery level with decimals, the time left until full, and the clock, in glowing segment digits on true black. It starts bright, then dims so it can stay on all night.

![Dengen on a phone](docs/phone.png)

![Dengen on a watch](docs/watch.png)

## What you can change

- **When plugged in:** how bright it is at first. **Auto** follows the light in the room, or pick a fixed level yourself
- **After dimming:** how bright it stays. **Auto** or a fixed level, the same way
- **Dim after:** 5 seconds to 5 minutes, or never
- **Panels or Ring:** two designs, on the phone only

Brightness is shown in nits on the devices it has been measured on (Pixel 9 Pro XL, Pixel 7 Pro, Pixel Watch 4) and as a percentage everywhere else.

## Phone (Android 12 or newer)

1. On the phone, open the [latest release](../../releases/latest) and download **Dengen-phone**. Open the file to install it. Android asks you to allow installs from your browser the first time.
2. Open Dengen, tap **Turn on in Android settings** and choose Dengen as the screen saver.
3. Charge the phone and let the screen turn off. Touch the screen to close it.

**Android Auto:** Android blocks screen savers while Android Auto is connected. Tap **Turn on for Android Auto** in Dengen and allow it to display over other apps. It then opens when the phone is charging and locked in the car.

If Android shows that permission as **Disabled**, which it does for apps downloaded outside Google Play: tap it once and close the message, open **App info** for Dengen, tap the three dots at the top, choose **Allow restricted settings**, then try again.

## Watch (Wear OS 4 or newer)

1. Download **Dengen-watch** from the [latest release](../../releases/latest) to a computer and install it with adb, see [Full setup with adb](docs/ADB.md). A watch can't install a downloaded file by itself.
2. Open Dengen on the watch, tap **Turn on** under "When charging" and allow notifications.
3. When the watch charges, tap the alert to open the screen. Tap the screen to make it bright again.

Watches have no setting that lets an app open by itself. You can allow it with one more adb command, which is in the same guide.

## Support

Dengen is free, with no ads. If you enjoy it on your desk or nightstand, a tip helps ishira Studio make more like it.

[![Leave a tip on Ko-fi](docs/kofi.svg)](https://ko-fi.com/ishirastudio)

[ko-fi.com/ishirastudio](https://ko-fi.com/ishirastudio)

## Privacy

Dengen has no internet permission. It collects nothing and sends nothing.

## Building

You need the Android SDK (platform 35, build tools 36.0.0) and Java 17 on a Mac.

```
phone/build.sh
watch/build.sh
```

These make test copies signed with Android's debug key. `release.sh` makes the signed copies and needs the private key, which is not in this project.

## Status

Early test version, 0.4. The charging screens and Auto dimming were tested on a Pixel 9 Pro XL and a Pixel Watch 4 with simulated charging. The Android Auto part has only been tested with a pretend connection, not yet in a car. It has not been tried on Samsung or other brands.

© 2026 ishira Studio. All rights reserved.
