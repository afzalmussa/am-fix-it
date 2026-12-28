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

## Phase 2: printer

**One screen for every problem.** The sound screen became a problem screen that any problem fills in (`IProblem`): its checks, its fixes, its own buttons such as the test page, and its support file. Wi-Fi and camera use the same screen.

**Only the printer documents go to is looked at closely.** That's the one that isn't printing. When it's Microsoft Print to PDF or another file printer and there's only one real printer, that one is looked at instead. Print to PDF as the default is "Worth a look", not a problem, since some people choose it on purpose. The printer offered in its place is one with documents waiting, then one plugged in by cable, then one on the network.

**Printers are read through WMI** (`Win32_Printer`, `Win32_PrintJob`, `Win32_TCPIPPrinterPort`), never through PowerShell or WMIC. Paused is read from both the new and the old status, because some drivers only fill in one. A document counts as stuck if Windows says it went wrong or it has waited ten minutes without printing. Documents are counted, never named.

**Reaching a network printer.** When Windows knows a printer's address, the app tries to connect to its print port for three seconds. Printers Windows found itself (WSD) have no address the app can try, so they're "Couldn't check" rather than fine, and the test page is the way to find out.

**Which printer fixes need permission.** Choosing the default printer is the person's own setting and needs nothing. Pausing, offline mode and the queue belong to the printer, which Windows only lets administrators change, so those go through the part with permission. That part finds the printer by reading every printer's name and comparing, so a name sent to it can't change the query, and it only ever deletes `.SPL` and `.SHD` files in Windows' own spool folder. If anything goes wrong while the print service is stopped, it starts it again before giving up.

**Clearing the queue deletes everyone's documents,** on every printer, because that's the only way to clear one that won't cancel. The confirm box says so and that they'll need printing again.

**Free or Pro.** The plan puts un-pausing a printer in Free, but it needs permission like the Pro fixes. Phase 5 decides this per fix rather than by whether it needs permission.

**Support file.** Shared printers are named after the PC they're on, which is often a person's name, so that becomes "PC 1". Network ports carry home network addresses, so they become "network port". The printer's own name stays, as it's usually the maker and model. Recorded states are in `tests/AMFixIt.Tests/States/printer`.

**Testing without a printer.** The build server always has Microsoft Print to PDF. On Windows 11 the build pauses it, ticks "Use printer offline" and stops the print service, then fixes each through the part with permission, and clears the queue. Everything needing a real printer is in TESTING.md.

## Phase 3: Wi-Fi and internet

**Link by link, stopping at the first break.** Adapter, Wi-Fi, address, router, names, proxy, internet. Everything after a broken link fails too, so listing it would only bury the cause. When the internet works, the router and names lines are left out, as they've plainly worked.

**A cable comes first.** When both a cable and Wi-Fi are connected, Windows sends traffic down the cable, so that's the connection checked. A switched-off Wi-Fi adapter only counts as a problem when nothing else is connected, because people on a cable switch Wi-Fi off on purpose.

**How each link is read.** Adapters come from WMI (`Win32_NetworkAdapter`, physical only) joined to .NET's network interfaces by id, which give the address, whether it came from the router and the router's address. A switched-off adapter isn't in .NET's list, so its name decides whether it's Wi-Fi. The Wi-Fi radio and signal come from Windows' own Radios and Connectivity interfaces, the ones the taskbar uses. The router is pinged twice. Names are looked up with `www.msftconnecttest.com`, and the internet is tried by loading Microsoft's `connecttest.txt`, the same page Windows loads, through the person's proxy settings. Anything else coming back means a sign-in page.

**Nothing personal is read.** The Wi-Fi network's name is never asked for, addresses are used only to ping the router and are never kept, and the support file needs nothing taken out.

**Which fixes need permission.** Switching Wi-Fi on, turning off the proxy and forgetting saved website addresses are the person's own settings, so they need nothing. Switching an adapter on, restarting WLAN AutoConfig and asking for a new address need administrator rights. The part with permission finds the connection by reading every connection's id and comparing, refuses one whose address was typed in, and accepts only sound, network and camera devices to switch on.

**Never:** Network reset, forgetting networks, reading Wi-Fi passwords, the firewall, or changing DNS servers. Each either can't be undone or has a better home in AM Keep Safe.

**Get Help with no internet.** Microsoft's own network fix now lives in the Get Help app. Whether it works with no internet hasn't been checked, because it needs a real PC with the internet cut. It's step 13 of TESTING.md's version 0.3 list.

**Testing without Wi-Fi.** The build machines are on a cable, so the build reads the real connection and expects the internet to work, forgets saved addresses for real, and on Windows 11 checks the part with permission refuses a connection that isn't there. Asking for a new address isn't tried there, as it could cut the build machine off. Recorded states cover every link.

## Phase 4: camera

**The device, then the privacy switches, outermost first.** A rule set by an organisation overrides everything under it, and so does Camera access for the PC, so nothing under either is shown while it's off. With "Let apps access your camera" off, Settings greys out the switches under it, programs included, so they're left out too.

**Cameras come from Device Manager** (`Win32_PnPEntity`, classes Camera and Image). The Image class also holds scanners, so only names with camera or video in them count. Windows Hello's face camera is listed but can't be used for video, so it never counts as the camera. Code 22 is switched off and has a fix. Any other code points to the driver and AM Update.

**The privacy switches are the registry values Settings itself writes** under `CapabilityAccessManager\ConsentStore\webcam`, for the PC and for the person. Missing means Windows was never told, which means allowed. Programs using the camera now are the ones whose last stop time is 0. They're kept by the program's name only, because the full path holds the person's user name.

**Which fixes need permission.** The person's own switches need nothing and can be undone. Camera access for the PC and switching a camera on in Device Manager need administrator rights. Rules set by an organisation or a security program are never changed: AM Fix It says who to ask.

**Allowing one app only works on an app Windows already lists,** and an id can't contain a backslash, so it can't reach any other key.

**What Windows can't see.** A sliding cover and a camera key don't show anywhere in Windows, so the camera line always carries a short tip about them, even when it looks fine.

**Testing without a camera.** The build machine has none, so it reads the real switches, turns "Let desktop apps access your camera" off and on, switches Camera access for the PC off and back on through the part with permission, and checks an app Windows doesn't list is refused.

## Phase 5: Pro licence

**Copied from AM Update.** The licence manager, Polar service, encrypted store and licence window are AM Update's, renamed. A key only counts if Polar finds it in AM Software's organisation and it came from AM Fix It Pro's licence key benefit, so another AM app's key can't switch it on. 3 activations per key, set in Polar. It keeps working for 30 days without the internet, which matters more here than anywhere, since no internet is one of the four problems.

**Where the line is.** `ProFixes.IsPro` lists the Pro fixes: everything that needs Windows' permission, except un-pausing a printer, which the plan put with the free fixes. Forgetting saved website addresses needs no permission, but the plan lists clearing DNS with the deeper fixes, so it's Pro too. A test fails if a fix that needs permission is added without deciding.

**The free version still helps.** A Pro fix's button says "Fix it with Pro" and opens the licence window, and the line shows how to do the same by hand. Nothing is hidden: every check runs in both.

**Switching Pro on changes the buttons straight away,** without checking again, because a check can take half a minute on the internet screen.

**Checkout link live.** The plan kept it out until a Pro fix works. The Pro fixes are the ones built in phases 1 to 4, and they work, so the link is in `appsettings.json` from this phase.

**Test mode** treats every fix as available, so the whole app can be tried without a key, as it changes nothing.

## Phase 6, part 1: Fix it for me, reports and past fixes

**Fix it for me picks again after every fix.** The checks stop at the first broken link, so fixing one often uncovers the next. It asks once, then fixes the first problem that has a fix, checks again, and repeats, never trying the same check twice. It stops at the first fix that doesn't happen, such as a no to Windows. "Worth a look" is never touched, as it may be on purpose. Each fix still says "Fixed" only if checking again agrees.

**Past fixes are always recorded,** in `history.json`, the newest 200. The free version only shows the last one, as the Undo bar. Pro lists them all and can undo any that can be undone, even if it wasn't the last. Undoing an old fix puts back what was there before that fix, which the history says.

**The report is plain text,** what the screen showed and what was changed today, so it can be read on a phone. It's for a person helping, while "Save details for support" stays the file for AM Software.

## Phase 6, part 2: microphone, Bluetooth and Wi-Fi watch

**Microphones are sound inputs.** Windows lists them with the same functions as speakers, and the same functions choose, unmute and switch them on, so the microphone screen reuses the sound code with Windows' capture list. Calls use Windows' communications choice, so that's the one checked.

**One privacy reader for every privacy page.** The microphone's switches sit beside the camera's in the registry, with the same values, so `WindowsPrivacySwitches` reads any page by name. The camera keeps its own reader from phase 4, which already passed its tests on Windows.

**Bluetooth's own part only.** Device Manager's Bluetooth list also holds every paired device and Windows' own Bluetooth parts, all with ids starting BTH. Only the others are the PC's Bluetooth. The helper may now switch on the Bluetooth class as well as sound, network and camera.

**Not connected is worth a look, not a problem.** Headphones in their case aren't connected on purpose. Pairing, removing and re-pairing aren't done by the app: Windows' own pairing screens handle PIN codes and the like, and a wrong guess there can't be undone.

**Paired devices are anonymised** in support files, as they're often named after their owner.

**Whole screens are Pro.** The plan lists Bluetooth and the microphone as Pro, so their tiles say Pro in the free version and open the licence window. Test mode opens them.

**The Wi-Fi watch only reads,** using the same checks as the internet screen, every 30 seconds while its window is open. It's kept in memory, a day at most, and nothing runs once the window closes. Drop-outs are sorted into "lost the Wi-Fi" and "connected but no internet", because the first points at the Wi-Fi and the second at the router or the provider.

## Phase 7: the trial

**A pre-release, not a different app.** The trial is the same build with a tag like `v0.9.0-trial.1`, which the release workflow marks as a pre-release, so the public download link isn't moved. Testers get a normal Pro key, which keeps working after 1.0.

**Support files are the feedback.** The app already saves what it read with nothing personal in it, and each one becomes a recorded state test. Nothing is sent from the app by itself: the tester emails the file, so they see what's in it first.

**The Wi-Fi watch overnight.** The plan says the watch logs drop-outs overnight. It does, as long as the PC stays on with the watch window open; it doesn't run once the window closes, so nothing runs in the background without the person knowing. If testers want it to run without the window, that's a 1.x change.

## Phase 8: release 1.0

**The real-PC checks come first** in docs/releasing.md, because the build machine has no sound, camera, Wi-Fi or Bluetooth, and none of those had been tried on a real PC when 1.0.0 was prepared.

**Nothing new in the app.** The release workflow was there from phase 1. This phase adds the release notes, the releasing steps and the SmartScreen note in the README.

