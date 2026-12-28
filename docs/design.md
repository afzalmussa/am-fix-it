# AM Fix It: design decisions

The agreed brief and phased plan is kept outside the repository. This file records the decisions made while building it. Update it whenever a decision changes.

## Agreed before phase 1 (28 December 2026)

**Name and repository.** AM Fix It, in `afzalmussa/am-fix-it`.

**Four problems.** No sound, printer won't print, no Wi-Fi or internet, camera not working. Each is a list of checks run from the likeliest cause to the least likely.

**Why now.** Microsoft is retiring the old built-in troubleshooters and the tool that ran them (MSDT). The sound, printer, network and camera ones were moved into the Get Help app rather than removed, so AM Fix It's difference is that it shows every check, explains it, asks first and can undo.

**Free and Pro.** The line is administrator rights. Free: every check, and the fixes a person could click in Settings themselves. Pro (£39.99 one-off, 3 PCs): the fixes that need Windows' permission, fixing everything in one go, Bluetooth, microphone, a Wi-Fi watch, a report to send a helper and the full history. Phase 1 has no licence yet, so every fix works; phase 5 adds the line.

**Phases.** 1 Groundwork and sound. 2 Printer. 3 Wi-Fi and internet. 4 Camera. 5 Licence. 6 Pro extras. 7 Trial version (0.9). 8 Release.

**Shape of the solution.** Follows AM Update: a Core project with no Windows calls, a Windows project for the real services, and the WPF app. Logging, wording rules and theme are copied rather than shared.

**Never.** Uninstall a device or delete a driver, run Windows' Network reset, forget a Wi-Fi network, read Wi-Fi passwords, change the firewall, antivirus or Windows Update settings, apply registry tweaks from the web, or download drivers.

**No PowerShell or WMIC.** Windows PowerShell 5.1 was marked deprecated in November 2026 and WMIC was removed in August 2026. The app uses Windows' own interfaces directly.

## Phase 1: groundwork and sound

**A check has four answers.** Fine, needs fixing, worth a look, and couldn't check. "Worth a look" is for things that may be on purpose, like sound going to a TV, so they never count as a problem. "Couldn't check" is for Windows not answering, and is never shown as fine. An empty list from Windows that didn't answer is kept apart from an empty list that's really empty.

**Only checking again can say it worked.** A fix makes its change and the screen checks again. It says "Fixed" only if the same check now passes. Otherwise it says the change was made but didn't help, with what to try next.

**Undo.** The fixes that change a setting (output, volume, a program's volume, an output switched on) save what was there before in `last-fix.json`, so Undo works after the app is closed. Only the last fix is kept. Fixes with permission can't be undone, because switching a device off again or stopping a service would only bring the fault back.

**Permission.** The window always runs as the person, because sound, camera privacy and the default printer are per-person settings. A fix that needs administrator rights starts a second copy of the app with Windows' permission, which connects back over a named pipe, does one fix and closes. It only accepts the fixes on a fixed list (`PermissionRules`), and checks a device exists and is a sound device before touching it. The idea and most of the code come from AM Update's driver installer.

**Sound is read through Core Audio,** Windows' documented interface for outputs, volumes and the volume mixer. Choosing the default output and switching an output on use an interface Microsoft hasn't documented, the same one Windows' Sound settings and many well-known tools use. If it ever stops working the fix fails cleanly and the screen has a button for Sound settings.

**Which output to choose.** When there's a choice, headphones the person has connected come first, then speakers, then anything else. A monitor is last, because many have no speakers.

**Sound devices come from Device Manager** (`Win32_PnPEntity`, class MEDIA). Code 22 means switched off and has a fix. Any other code points to the driver and AM Update, with no fix.

**The test sound is made by the app.** Two soft notes, about a second, so it works even if Windows' own sounds are switched off. The person says whether they heard it, and if not, the app explains the fault is probably outside Windows.

**Support file.** "Save details for support" writes exactly what the checks read, in the same shape the tests read. Bluetooth names, which are often people's names, become "Bluetooth device 1" and so on, everywhere they appear. Each file sent in goes into `tests/AMFixIt.Tests/States/sound` with what the app should have found, and becomes a test.

**Testing without hardware.** Recorded states cover the decisions. The build server reads its own sound settings through the real interfaces, and on Windows 11 restarts the sound services through the part with permission. Every fix has a step in TESTING.md that causes the fault on purpose on any PC.
