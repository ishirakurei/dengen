# Dengen

A charging screen for Android phones and Wear OS watches, and a desktop for Macs and Windows PCs. Dengen (電源) is Japanese for "power source".

It shows the battery level with decimals, the time left until full, and the clock, in glowing segment digits on true black. It starts bright, then dims so it can stay on all night.

![Dengen on a phone, a watch and a Mac](docs/devices.png)

![Dengen on a phone](docs/phone.png)

![Dengen on a watch](docs/watch.png)

![Dengen on a Mac](docs/mac.png)

![Dengen on a Windows PC](docs/windows.png)

## What you can change on the phone and watch

- **When plugged in:** how bright it is at first. **Auto** follows the light in the room, or pick a fixed level yourself
- **After dimming:** how bright it stays. **Auto** or a fixed level, the same way
- **Dim after:** 5 seconds to 5 minutes, or never
- **Panels or Ring:** two designs, on the phone only

Brightness is shown in nits on the devices it has been measured on (Pixel 9 Pro XL, Pixel 7 Pro, Pixel Watch 4) and as a percentage everywhere else.

## Phone (Android 12 or newer)

1. On the phone, open the [latest release](../../releases/latest) and download **Dengen-phone**. Open the file to install it. Android asks you to allow installs from your browser the first time.
2. Open Dengen, tap **Turn on in Android settings** and choose Dengen as the screen saver.
3. Charge the phone and let the screen turn off. Touch the screen to close it.

**Samsung and others:** some phones only start a screen saver when the screen turns off by itself. Tap **Turn on** under "Open right away" in Dengen and allow it to display over other apps. It then also opens when you plug in or press the power button while charging. It stays off when the front of the phone is covered, like in a pocket.

**Android Auto:** Android blocks screen savers while Android Auto is connected. Tap **Turn on for Android Auto** in Dengen and allow it to display over other apps. It then opens when the phone is charging and locked in the car.

If Android shows that permission as **Disabled**, which it does for apps downloaded outside Google Play: tap it once and close the message, open **App info** for Dengen, tap the three dots at the top, choose **Allow restricted settings**, then try again.

## Watch (Wear OS 4 or newer)

1. Download **Dengen-watch** from the [latest release](../../releases/latest) to a computer and install it with adb, see [Full setup with adb](docs/ADB.md). A watch can't install a downloaded file by itself.
2. Open Dengen on the watch, tap **Turn on** under "When charging" and allow notifications.
3. When the watch charges, tap the alert to open the screen. Tap the screen to make it bright again.

Watches have no setting that lets an app open by itself. You can allow it with one more adb command, which is in the same guide.

## Mac (macOS 14.4 or newer)

Dengen for Mac puts the clock, battery ring, system status, weather, uptime and busiest apps on your desktop. It also has a screen saver, a low battery warning and a small control panel.

1. Download **Dengen-mac-0.1.1.zip** from the [Mac test release](../../releases/tag/mac-v0.1.1), open it, and move **Dengen** to your Applications folder.
2. Open Dengen. macOS says it can't check the app, because it isn't registered with Apple. Close that message.
3. Open **System Settings > Privacy & Security**, scroll down, click **Open Anyway** next to Dengen, and confirm.
4. Dengen asks for a city for the weather. You can skip this.

Click the bolt icon in the menu bar, or press **Control + Option + D**, for the control panel. Right-click the icon for the settings:

- **Black background:** covers your wallpaper with black. Turn it off to see your own wallpaper
- **Open at login**
- **Screen saver** and how long to wait before it starts. It needs to be shorter than the time your Mac takes to turn the screen off
- **Low battery alert:** a full-screen warning at 10%
- **Right side panels** and **Weather city**

To remove it, turn off **Open at login**, quit Dengen and move it to the Trash.

## Windows (Windows 11)

Dengen for Windows puts the clock, a ring, system status, weather, uptime and busiest apps on your desktop, with a screen saver and a small control panel. The ring shows the battery on a laptop, and how hard the processor is working on a PC without one.

1. Download **Dengen-windows-0.1.zip** from the [Windows test release](../../releases/tag/windows-v0.1). Right-click it, choose **Extract All**, and keep the folder somewhere permanent.
2. Open **Dengen.exe** in that folder. There is nothing to install, and it needs no administrator rights.
3. Dengen isn't signed, so Windows will probably show "Windows protected your PC". If you want to run it, click **More info**, then **Run anyway**. On PCs with **Smart App Control** turned on, Windows blocks it completely, and Dengen can't be used there.
4. For the weather, click **SET CITY** on the weather panel. You can skip this.

Click the icon by the clock (look behind the **^** arrow if you don't see it), or press **Ctrl + Alt + D**, for the control panel. Right-click the icon for the settings:

- **Black background:** covers your wallpaper with black. Turn it off to see your own wallpaper
- **Right side panels**
- **Screen saver** and how long to wait before it starts
- **Low battery alert,** on laptops only
- **Weather city** and **Open at sign-in**

The processor temperature only shows while MSI Afterburner is running. Without it, that box is left out.

To remove it, turn off **Open at sign-in**, choose **Quit Dengen** and delete the folder.

## Support

Dengen is free, with no ads. If you enjoy it on your desk or nightstand, a tip helps ishira Studio make more like it.

[![Leave a tip on Ko-fi](docs/kofi.svg)](https://ko-fi.com/ishirastudio)

[ko-fi.com/ishirastudio](https://ko-fi.com/ishirastudio)

## Privacy

**Phone and watch:** Dengen has no internet permission. It collects nothing and sends nothing.

**Mac and Windows:** Dengen collects nothing. If you choose a weather city, it sends the city name you search for, and then that city's position, to [open-meteo.com](https://open-meteo.com) to get the weather. Without a city it sends nothing.

## Building

You need the Android SDK (platform 35, build tools 36.0.0) and Java 17 on a Mac.

```
phone/build.sh
watch/build.sh
```

For the Mac app you only need Apple's command line tools: `mac/build.sh`

For the Windows app you only need Windows itself: see [windows/BUILDING.txt](windows/BUILDING.txt)

The phone and watch scripts make test copies signed with Android's debug key. `release.sh` makes the signed copies and needs the private key, which is not in this project.

## Status

**Phone and watch:** early test version, phone 0.6 and watch 0.4. The charging screens and Auto dimming were tested on a Pixel 9 Pro XL and a Pixel Watch 4 with simulated charging. In the car, Dengen 0.5 uses a fix that worked with real Android Auto in another ishira Studio app. Dengen itself has only been tested with a pretend car connection. Samsung only starts a screen saver when the screen turns off by itself, so Dengen 0.6 adds "Open right away", which also opens it when you plug in or press the power button. That was tested on a Pixel 7 Pro with simulated charging. We have not tried it on a Samsung or other brands ourselves.

**Mac:** early test version, 0.1.1. Tested on one Apple silicon MacBook. It is built for Intel Macs too, but has not been tried on one, or on older versions of macOS.

**Windows:** first test version, 0.1. Tested on one Windows 11 desktop PC with an NVIDIA graphics card. It has not been tried on a real laptop, on Windows 10, with AMD or Intel graphics, or with several screens.

The Japanese characters in the Windows app come from Noto Serif JP, under the [SIL Open Font License](windows/licences/NotoSerifJP-OFL.txt).

© 2026 ishira Studio. All rights reserved.
