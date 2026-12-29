# Full setup with adb

The **phone** app works without a computer; the phone commands below are only a shortcut. The **watch** needs adb twice: to install the app, and to let it open by itself.

adb is Google's tool for sending commands to an Android device from a computer.

## 1. Get adb

Download [Android SDK Platform-Tools](https://developer.android.com/tools/releases/platform-tools) from Google and unzip it. Open a terminal in that folder.

On a Mac or Linux, type `./adb` in place of `adb` below. In Windows PowerShell, type `.\adb`.

## 2. Phone

### Connect

1. On the phone, open **Settings > About phone** and tap **Build number** seven times.
2. Open **Developer options** and turn on **USB debugging**.
3. Plug the phone into the computer and accept the question on the phone.
4. Check that it is listed as `device`:

```
adb devices
```

If more than one device is listed, add its name to every command: `adb -s NAME shell ...`

### Make Dengen the screen saver

These replace the screen saver you use now.

```
adb shell settings put secure screensaver_components studio.ishira.dengen/.Dream
adb shell settings put secure screensaver_enabled 1
adb shell settings put secure screensaver_activate_on_sleep 1
```

### Android Auto

Android blocks screen savers while Android Auto is connected, so Dengen opens as a normal screen over the lock screen instead. That needs the "display over other apps" permission:

```
adb shell appops set studio.ishira.dengen SYSTEM_ALERT_WINDOW allow
```

Then open Dengen on the phone, scroll down and tap **Turn on for Android Auto**.

It opens when all three are true: Android Auto is connected, the phone is charging, and the phone is locked or its screen turns off. Touch the screen or unplug to close it.

You can do this without adb too: tap **Turn on for Android Auto** and allow the permission on the page that opens. If it says Disabled, the app shows what to do.

### Try it without a car

This makes Dengen act as if Android Auto is connected. Charge the phone and press the power button to see it.

```
adb shell am broadcast -n studio.ishira.dengen/.TestReceiver --ez car true
```

Turn the test off again:

```
adb shell am broadcast -n studio.ishira.dengen/.TestReceiver --ez car false
```

## 3. Watch

### Connect

The watch and the computer must be on the same Wi-Fi.

1. On the watch, open **Settings > System > About > Versions** and tap **Build number** seven times. The names differ a little between watches.
2. Open **Settings > Developer options**, turn on **ADB debugging**, then **Wireless debugging**.
3. Tap **Pair new device**. The watch shows a code, and an address with a port.
4. Pair, using that address, then type the code:

```
adb pair ADDRESS:PORT
```

5. Go back one page. The watch shows a second address with a **different port**. Connect to that one:

```
adb connect ADDRESS:PORT
```

### Install Dengen

Download **Dengen-watch** from the latest release, put it in the folder you opened the terminal in, then:

```
adb install Dengen-watch-0.2.apk
```

### Let Dengen open by itself

Wear OS has no setting for this permission, so it can only be given with adb:

```
adb shell appops set studio.ishira.dengen SYSTEM_ALERT_WINDOW allow
```

Then open Dengen on the watch, scroll down to "When charging" and tap **Turn on**. If it was already on, turn it off and on again.

When you finish, turn **Wireless debugging** off on the watch. It uses battery.

## 4. Undo

Take the permission away (same command for the phone and the watch):

```
adb shell appops set studio.ishira.dengen SYSTEM_ALERT_WINDOW default
```

Turn the phone's screen saver off:

```
adb shell settings put secure screensaver_enabled 0
```

Uninstalling Dengen removes its permissions too. You will need to give them again if you reinstall it. Updating the app keeps them.

## If something doesn't work

| Problem | Try |
| --- | --- |
| `unauthorized` in `adb devices` | Unlock the device and accept the question on its screen |
| `failed to connect` on the watch | Check the port again. It changes when Wireless debugging restarts |
| The phone screen saver doesn't open | Charge the phone, then press the power button. Low battery can stop it on some phones |
| Nothing happens in the car | Lock the phone, and check that it is charging. Some cars charge too slowly over USB to count |
| The watch still shows an alert | Run the watch command again, then turn "When charging" off and on |
