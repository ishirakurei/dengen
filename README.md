# Dengen

A charging screen for Android phones and Wear OS watches. Dengen (電源) is Japanese for "power source".

It shows the battery level with decimals, the time left until full, and the clock, in glowing segment digits on true black. It starts bright, then dims so it can stay on all night.

![Dengen on a phone](docs/phone.png)

![Dengen on a watch](docs/watch.png)

## What you can change

- **When plugged in:** how bright it is at first
- **After dimming:** how bright it stays while charging
- **Dim after:** 5 seconds to 5 minutes, or never
- **Panels or Ring:** two designs, on the phone only

Brightness is shown in nits on the devices it has been measured on (Pixel 9 Pro XL, Pixel 7 Pro, Pixel Watch 4) and as a percentage everywhere else.

## Phone (Android 12 or newer)

1. Install the app and open Dengen.
2. Tap **Turn on in Android settings** and choose Dengen as the screen saver.
3. Charge the phone and let the screen turn off. Touch the screen to close it.

**Android Auto:** Android blocks screen savers while Android Auto is connected. Tap **Turn on for Android Auto** in Dengen and allow it to display over other apps. It then opens when the phone is charging and locked in the car.

## Watch (Wear OS 4 or newer)

1. Install the app and open Dengen.
2. Tap **Turn on** under "When charging" and allow notifications.
3. When the watch charges, tap the alert to open the screen. Tap the screen to make it bright again.

Watches have no setting that lets an app open by itself. You can allow it once from a computer, see [Full setup with adb](docs/ADB.md).

## Support

Dengen is free. If you like it, you can leave a tip:

**[ko-fi.com/ishirastudio](https://ko-fi.com/ishirastudio)**

## Privacy

Dengen has no internet permission. It collects nothing and sends nothing.

## Building

You need the Android SDK (platform 35, build tools 36.0.0) and Java 17 on a Mac.

```
phone/build.sh
watch/build.sh
```

These make test copies signed with Android's debug key.

## Status

Early test version: phone 0.2, watch 0.1. The Android Auto part has been tested with a pretend connection, not yet in a car.

© 2026 ishira Studio. All rights reserved.
