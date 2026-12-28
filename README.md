<p align="center">
  <img src="assets/am-logo-wide.png" alt="AM Software: fixed, set up and kept safe" width="480">
</p>

# AM Fix It

AM Fix It finds out why something on a Windows PC isn't working and fixes what Windows itself can fix: no sound, a printer that won't print, no Wi-Fi or internet, and a camera that doesn't work. With Pro it also does the microphone and Bluetooth. It's made by [AM Software](https://www.amsoftware.uk), a small computer repair business.

**[Download AMFixIt.exe](https://github.com/afzalmussa/am-fix-it/releases/latest/download/AMFixIt.exe)**, the latest version. There's nothing to install.

It runs on Windows 10 and 11, and works with no internet, as no internet is one of the problems it fixes.

## How it works

Choose the problem. AM Fix It checks the likely causes one at a time and gives each one an answer:

| Answer | What it means |
| --- | --- |
| Needs fixing | It found a cause. There's usually a **Fix** button, or steps to try |
| Worth a look | Something that might be on purpose, such as sound going to a TV |
| Couldn't check | Windows didn't answer, so AM Fix It won't guess |
| Looks fine | Nothing wrong here |

Nothing changes until you click **Fix** and say yes. After each fix AM Fix It checks again, and it only says "Fixed" when that check passes. Most fixes can be undone with **Undo**. A few need administrator rights, and then Windows asks for your permission first.

When the fault isn't in Windows, such as speakers that are switched off at the wall, AM Fix It says what to try instead.

## No sound

AM Fix It checks Windows' sound service, the sound devices in Device Manager, which speakers or headphones are there, where sound is going, the volume, and each program's own volume in the volume mixer. **Play a test sound** plays a short sound so you can hear whether it works.

| Fix | What it does | Undo |
| --- | --- | --- |
| Use (speakers or headphones) | Sends all sound there, for example away from a monitor with no speakers | Yes |
| Turn it up | Unmutes, and sets a very quiet volume to half way | Yes |
| Turn up a program | Unmutes one program in the volume mixer | Yes |
| Switch an output on | Switches back on speakers that were switched off in Sound settings | Yes |
| Switch a device on | Switches a sound card back on in Device Manager. Windows asks for permission | No |
| Restart Windows' sound service | Windows asks for permission | No |

## Printer won't print

AM Fix It checks Windows' print service, which printers are set up, which one documents go to, and whether that printer is paused, set to work offline, reporting a problem such as no paper, answering on the network, or holding stuck documents. **Print a test page** sends Windows' own test page to it. It counts the documents waiting but never reads their names.

| Fix | What it does | Undo |
| --- | --- | --- |
| Use (a printer) | Makes it the one documents go to, for example instead of Microsoft Print to PDF | Yes |
| Carry on printing | Un-pauses a printer that was paused in Windows. Windows asks for permission | No |
| Use it online | Unticks "Use printer offline". Windows asks for permission | No |
| Clear the queue | Deletes every document waiting to print and restarts the print service. Windows asks for permission | No |
| Restart Windows' print service | Windows asks for permission | No |

Paper, ink, jams and open covers can't be fixed from Windows, so AM Fix It says what to do with the printer itself.

## No Wi-Fi or internet

AM Fix It works along the connection from the PC outwards and stops at the first link that's broken: the Wi-Fi or network cable socket, Wi-Fi itself and its signal, Windows' Wi-Fi service, the network address, the router, looking up website names, a proxy server, and the internet. It tries the internet with the same Microsoft test page Windows uses, so it can also spot a hotel's or café's sign-in page. It never reads your Wi-Fi network's name or password.

| Fix | What it does | Undo |
| --- | --- | --- |
| Switch Wi-Fi on | The same as the Wi-Fi button in the taskbar | Yes |
| Switch it on (adapter) | Switches Wi-Fi or the network socket back on in Windows. Windows asks for permission | No |
| Restart Windows' Wi-Fi service | Windows asks for permission | No |
| Ask again (address) | Asks the router for a network address again. Windows asks for permission | No |
| Look them up again | Makes Windows forget the website addresses it remembered | No |
| Stop using it (proxy) | Turns off "Use a proxy server", keeping its details | Yes |

When the fault is the router or the internet provider, AM Fix It says so and what to try.

## Camera not working

AM Fix It checks the camera in Device Manager, then each of Windows' camera privacy switches in turn: a rule set by an organisation, Camera access for the PC, "Let apps access your camera", "Let desktop apps access your camera", and any app switched off on its own. It also says which programs are using the camera now, as some won't share it. **Open the Camera app** shows whether it works.

| Fix | What it does | Undo |
| --- | --- | --- |
| Allow it (apps, programs or one app) | Switches the privacy switch back on | Yes |
| Switch it on (Camera access) | Switches on camera access for everyone on the PC. Windows asks for permission | No |
| Switch it on (camera) | Switches the camera back on in Device Manager. Windows asks for permission | No |

A sliding cover or a camera key on the keyboard can't be seen from Windows, so AM Fix It always mentions them.

## Microphone not working (Pro)

AM Fix It checks Windows' sound service, then the microphones Windows knows about, which one calls use, whether it's muted or turned right down, and then the microphone's privacy switches in the same order as the camera's. A headset that's plugged in but not chosen is suggested.

| Fix | What it does | Undo |
| --- | --- | --- |
| Use (a microphone) | Makes it the one calls and recordings use | Yes |
| Turn it up | Unmutes it and, if it's very low, sets it to half way | Yes |
| Switch it on (microphone) | Switches it back on in sound settings | Yes |
| Allow it (apps, programs or one app) | Switches the privacy switch back on | Yes |
| Switch it on (Microphone access) | Switches on microphone access for everyone on the PC. Windows asks for permission | No |

## Bluetooth won't connect (Pro)

AM Fix It checks the PC's own Bluetooth in Device Manager, Windows' Bluetooth service, whether Bluetooth is switched on, and which paired devices are connected. Pairing and removing devices stay in Settings, which **Open Bluetooth settings** opens.

| Fix | What it does | Undo |
| --- | --- | --- |
| Switch Bluetooth on | The same as the Bluetooth button in the taskbar | Yes |
| Restart it | Restarts Windows' Bluetooth service. Windows asks for permission | No |
| Switch it on (Bluetooth) | Switches the PC's Bluetooth back on in Device Manager. Windows asks for permission | No |

## Wi-Fi watch (Pro)

For a connection that drops now and then. **Watch the Wi-Fi** on the internet screen looks every 30 seconds while its window is open and lists each drop-out, with whether the PC lost the Wi-Fi itself or only the internet past the router. **Save report** saves the list for your internet provider. It only reads, and stops when the window closes.

## Free and Pro

The free version runs every check and does the fixes you could click yourself in Settings: choosing a printer or speakers, unmuting, un-pausing a printer, switching Wi-Fi on, turning off a proxy and the camera privacy switches. For the fixes that need Windows' permission it says how to do them yourself, step by step.

AM Fix It Pro does those for you: restarting the sound, print and Wi-Fi services, clearing the print queue, turning off offline mode, asking the router for a new address, making Windows look up websites again, switching devices back on, and Camera access for the PC. It adds the microphone and Bluetooth screens, the Wi-Fi watch, **Fix it for me**, which fixes each problem in turn and checks again after each, **Save a report** to send to whoever helps you, and **Past fixes**, which lists every fix with Undo on any that can be undone. It's a one-off payment of £39.99, with no subscription, for up to 3 PCs. **Get Pro** at the top of the window buys it, and **Enter licence key** switches it on.

## What AM Fix It never does

It never changes rules set by an organisation, uninstalls devices or deletes drivers, runs Windows' Network reset, forgets Wi-Fi networks, reads Wi-Fi passwords, changes the firewall, antivirus or Windows Update settings, or downloads drivers. AM Update does the drivers.

## If it gets something wrong

**Save details for support** saves a small file listing what AM Fix It read from Windows, with nothing personal in it. Bluetooth devices, which are often named after their owners, are saved as "Bluetooth device 1" and so on, a printer shared from another PC is saved as "PC 1" rather than that PC's name, Wi-Fi network names and addresses aren't read at all, and programs that used the camera are saved by name only. Email it to contact@amsoftware.uk and it becomes a test, so the next version gets that PC right.

## Is it safe to use?

AM Fix It opens as you, not as administrator. It only asks Windows for permission for the fixes listed above, and the part that has permission only accepts those fixes. Everything it does is written to a log, which **View log** opens. Checking a Pro licence sends only the key, AM Software's account number and a random name for the PC to Polar, AM Software's payment provider.

## "Windows protected your PC"

AM Fix It isn't code-signed yet, so the first time it's opened Windows SmartScreen may say "Windows protected your PC". Click **More info**, check the app is AMFixIt.exe, and click **Run anyway**. To check the download is the real one, run `Get-FileHash AMFixIt.exe` in PowerShell and compare it with the `AMFixIt.exe.sha256` file on the [release page](https://github.com/afzalmussa/am-fix-it/releases/latest).

## Building it

You need the .NET 10 SDK. `dotnet test AMFixIt.sln` builds and tests everything on Windows. On Linux and macOS, `dotnet test tests/AMFixIt.Tests` tests the checks. The Pro licence settings are in `src/AMFixIt.Core/Configuration/appsettings.json`, which holds no secret, and a Debug build run with `AMFIXIT_DEV_PRO=1` shows Pro without a key. [TESTING.md](TESTING.md) lists the checks to do by hand on a real PC, [docs/design.md](docs/design.md) explains the decisions, [docs/releasing.md](docs/releasing.md) says how to publish a version, and [docs/trial.md](docs/trial.md) covers sending out a test version.

## Licence

Free to use. The source code is under the PolyForm Noncommercial License 1.0.0, with extra permission to use the official releases for any purpose. See [LICENSE](LICENSE).
