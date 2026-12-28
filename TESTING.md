# Trying AM Fix It by hand

The automated tests run on every push. These are the checks worth doing yourself on a real PC, because the build server has no speakers, printer, Wi-Fi or camera.

Get the latest build from the **Actions** tab: open the newest "Build and test" run and download **AMFixIt-exe** from the bottom of its Summary page.

Each fault below can be caused on purpose on any PC, whatever its hardware. Cause it, open AM Fix It, check it finds the fault, click **Fix**, check it says "Fixed", then try **Undo** where there is one. If AM Fix It gets one wrong, click **Save details for support** and keep the file: it can be turned into a test.

## Version 0.1 (phase 1): sound

Before you start, open Settings > System > Sound next to AM Fix It.

1. **Opens without asking for administrator permission.** Double-click `AMFixIt.exe`. You may see the blue SmartScreen box (More info, Run anyway). You shouldn't see the "allow this app to make changes" box.
2. **The first screen** lists No sound, Printer won't print, No Wi-Fi or internet and Camera not working. The ones not built yet say "Not ready yet".
3. **All fine.** With sound working, choose **No sound**. Every line says "Looks fine". **Play a test sound**: you hear two notes and it asks whether you heard them. Answer **No** and it explains what to try.
4. **Muted** (`TurnUpOutput`). Mute with the keyboard or the taskbar. **Check again**: Volume says "Needs fixing". Click **Turn it up**, say yes. It unmutes and says "Fixed". **Undo** mutes it again.
5. **Too quiet** (`TurnUpOutput`). Set the volume to 1 or 2. It finds it, and **Turn it up** sets it to 50. **Undo** puts it back.
6. **A muted program** (`TurnUpApp`). Play a video in a browser, open Settings > System > Sound > Volume mixer and mute the browser. **Check again**: the browser is listed as muted. **Turn it up** unmutes only that one. **Undo** mutes it again.
7. **Wrong output** (`ChooseOutput`). With headphones plugged in or Bluetooth headphones connected, choose the speakers in Sound settings. It says the headphones are connected but sound is going elsewhere, as "Worth a look". **Use** switches to them. **Undo** switches back. If you have a monitor with HDMI or DisplayPort, choose it as the output: it says many monitors have no speakers.
8. **Output switched off** (`SwitchOnOutput`). In Settings > System > Sound > More sound settings, right-click the speakers and choose Disable (do it for every output if there's more than one). **Check again**: it says nothing is there to play through, with **Switch it on**. **Undo** switches it off again, so switch it back on yourself afterwards.
9. **Sound card switched off** (`SwitchOnDevice`). In Device Manager, open Sound, video and game controllers, right-click the sound card and choose Disable device. **Check again**: it says the card is switched off, and the button says Windows will ask for permission. Click it and choose **Yes** when Windows asks. The card comes back and it says "Fixed".
10. **Say no to Windows.** Disable the card again, click the fix and choose **No** when Windows asks. It says nothing was changed. Switch the card back on.
11. **Sound service stopped** (`RestartSoundService`). Open Services, find Windows Audio and click Stop. **Check again**: Windows' sound service says "Needs fixing". **Restart it**, say yes to Windows, and it says "Fixed".
12. **Not now.** Cause any fault, click its fix and choose **Not now**. Nothing changes.
13. **Save details for support.** Click it and save the file to Documents. Open it in Notepad: it lists the outputs, devices and programs, and Bluetooth headphones are "Bluetooth device 1" rather than their real name.
14. **Test mode.** Run `AMFixIt.exe --dry-run`, cause a fault and fix it. It says test mode is on and nothing changes.
15. **Undo after closing.** Fix something that can be undone, close AM Fix It, open it again and choose No sound. The Undo bar is still there.
16. **Log.** **View log** has a line for every check and every fix.

Note anything that looks wrong, with what Sound settings showed at the time.

## Version 0.2 (phase 2): printer

Printer won't print now opens from the first screen too. Before you start, open Settings > Bluetooth & devices > Printers & scanners next to AM Fix It. Steps 1 to 6 need a real printer, plugged in or on Wi-Fi. Steps 7 to 10 work on any PC.

1. **All fine.** With your printer working and chosen in Windows, choose **Printer won't print**. Every line says "Looks fine", and the last one names your printer. **Print a test page**: a page comes out, and the screen says it was sent.
2. **Print to PDF chosen** (`ChoosePrinter`). In Printers & scanners, turn off "Let Windows manage my default printer", open Microsoft Print to PDF and click Set as default. **Check again**: Where documents go says "Worth a look" and names your real printer. **Use** switches to it. **Undo** switches back to Print to PDF, so set your printer back afterwards.
3. **Paused** (`ResumePrinter`). Open your printer, click Open print queue, then Printer > Pause printing. **Check again**: it says the printer is paused. **Carry on printing**, say yes to Windows, and it says "Fixed".
4. **Use printer offline** (`UsePrinterOnline`). In the same print queue window, tick Printer > Use printer offline. **Check again**: it says it's set to work offline. **Use it online**, say yes to Windows, and the tick goes.
5. **A stuck document** (`ClearPrintQueue`). Pause the printer, print a page from Notepad, and wait ten minutes. **Check again**: it says documents are stuck, and the button says every waiting document will be deleted. Click it, say yes, and the print queue is empty. Carry on printing afterwards if it's still paused.
6. **Switched off.** Switch a Wi-Fi printer off at the wall and **Check again**: it says the printer isn't answering, with what to try. A USB printer switched off shows as fine or offline, depending on the printer: note which.
7. **Print service stopped** (`RestartPrintService`). Open Services, find Print Spooler and click Stop. **Check again**: Windows' print service says "Needs fixing", and nothing else is checked. **Restart it**, say yes, and it says "Fixed".
8. **No printer.** On a PC with no printer set up, it says only file printers are there and explains how to add one.
9. **Save details for support.** Save the file and open it in Notepad: it lists the printers, and a printer shared from another PC is shown as "PC 1" rather than that PC's name. No document names appear.
10. **Test page with no printer.** On a PC with only Print to PDF, **Print a test page** says there's no printer to send one to.

## Version 0.3 (phase 3): Wi-Fi and internet

No Wi-Fi or internet now opens too. A laptop with Wi-Fi is best. Some steps cut the connection, so have this page open on a phone. Before you start, open Settings > Network & internet next to AM Fix It.

1. **All fine.** On a working connection, choose **No Wi-Fi or internet**. Every line says "Looks fine", the Wi-Fi line gives the number of bars, and The internet says it was reached. It takes no more than about half a minute.
2. **Wi-Fi switched off** (`TurnOnWifi`). Click the Wi-Fi button in the taskbar to switch it off. **Check again**: Wi-Fi says "Needs fixing". **Switch Wi-Fi on**: it comes on, with no permission box. Windows may take a moment to join your network, so if it says the change didn't help yet, wait ten seconds and **Check again**. Then turn Wi-Fi off and on with airplane mode instead and check the same.
3. **Undo.** After step 2, **Undo** switches Wi-Fi off again. Switch it back on yourself.
4. **Not joined.** Click Wi-Fi in the taskbar and disconnect from your network. **Check again**: it says Wi-Fi isn't joined, with what to do. **Show Wi-Fi networks** opens the list. Join again.
5. **Adapter switched off** (`SwitchOnDevice`). Open Settings > Network & internet > Advanced network settings and click Disable next to Wi-Fi. **Check again**: it names the adapter and says it's switched off. **Switch it on**, say yes to Windows, and it says "Fixed" once Wi-Fi joins.
6. **Wi-Fi service stopped** (`RestartWifiService`). Open Services, find WLAN AutoConfig and click Stop. **Check again**: Windows' Wi-Fi service says "Needs fixing". **Restart it**, say yes, and Wi-Fi joins again.
7. **Router switched off.** Switch the router off at the wall. **Check again**: Wi-Fi isn't joined, or on a cable the cable line says nothing is plugged in. Switch it back on.
8. **No internet past the router.** Unplug the router's phone or fibre cable, leaving it on. **Check again** after a minute: Your router says "Looks fine" and The internet says "Needs fixing" with what to try.
9. **A broken proxy** (`TurnOffProxy`). In Settings > Network & internet > Proxy, under Use a proxy server, click Set up, switch it on, type `127.0.0.1` and port `9`, and save. **Check again**: Proxy server says "Needs fixing". **Stop using it** turns it off and web pages load. **Undo** puts it back, so turn it off again yourself.
10. **Website names** (`ForgetSavedAddresses`). This is hard to cause on purpose. On a working connection, look for the line in the log after any check that says "names yes". If you ever see Looking up websites say "Needs fixing", click **Look them up again** and note whether it helped.
11. **New address** (`RenewAddress`). Also hard to cause. If you ever see Network address say "Needs fixing", click **Ask again**, say yes to Windows, and note whether it helped. The log says "Asked the router for a new address".
12. **Hotel or café Wi-Fi.** If you're on a network with a sign-in page, The internet says "Worth a look". **Open the sign-in page** brings it up.
13. **Get Help with no internet.** With the internet cut as in step 8, open Windows' own Get Help app and search for "network troubleshooter". Note what it does, because Windows' own fix for no internet needs the internet. AM Fix It should still work.
14. **Save details for support.** Save the file and open it in Notepad: it lists the adapters by make and model. Your Wi-Fi network's name, its password and your addresses aren't anywhere in it.

## Version 0.4 (phase 4): camera

Camera not working now opens too, so all four problems work. A laptop with a built-in camera is best. Before you start, open Settings > Privacy & security > Camera next to AM Fix It.

1. **All fine.** Choose **Camera not working**. Cameras names your camera, and the privacy lines say "Looks fine". **Open the Camera app** shows your picture.
2. **Programs blocked** (`AllowCameraForDesktopApps`). In camera privacy settings, switch off "Let desktop apps access your camera". **Check again**: Let programs use your camera says "Needs fixing". **Allow it**, with no permission box, and Zoom, Teams or the browser can use the camera again. **Undo** switches it off.
3. **Apps blocked** (`AllowCameraForApps`). Switch off "Let apps access your camera". **Check again**: it says apps aren't allowed, and the programs line isn't shown. **Allow it**. **Undo** switches it off again, so switch it back on yourself.
4. **One app blocked** (`AllowCameraForApp`). Under "Let apps access your camera", switch off Camera only. **Check again**: Camera says "Worth a look". **Allow it**. **Undo** switches it off.
5. **Camera access off for the PC** (`AllowCameraForPc`). Switch off "Camera access" at the top. **Check again**: Camera access says "Needs fixing" and the button says Windows will ask for permission. Say yes, and it comes back on.
6. **Camera switched off** (`SwitchOnDevice`). In Device Manager, open Cameras, right-click the camera and choose Disable device. **Check again**: it names the camera and says it's switched off. **Switch it on**, say yes to Windows, and it says "Fixed".
7. **In use.** Open the Camera app, leave it open, and **Check again**: Programs using the camera says "Worth a look" and names it. Close it and check again.
8. **Camera cover or key.** If your laptop has a sliding cover or a camera key, close it and open the Camera app. Note whether AM Fix It's first line still says fine: Windows can't see a closed cover, so the tip under it is what helps here.
9. **No camera.** On a desktop with no webcam, it says it can't find one and what to try. Plug a USB webcam in and **Check again**.
10. **Save details for support.** Save the file and open it in Notepad: programs using the camera are listed by name only, with no folders or user names.

## Version 0.5 (phase 5): Pro licence

The header now shows Free version, **Get Pro** and **Enter licence key**. You need a real AM Fix It Pro key for steps 3 to 6: buy one through **Get Pro** with a 100% discount code, or create one in Polar.

1. **Free version.** Stop the Windows Audio service as in 0.1 step 11 and choose **No sound**. The service line's button says **Fix it with Pro**, with no permission note, and under it are the steps to restart Windows Audio yourself. Click it: the licence window opens, and nothing else happens.
2. **Free fixes still work.** Mute the volume. **Turn it up** works without Pro. Do the same with Print to PDF chosen (0.2 step 2) and Wi-Fi switched off (0.3 step 2).
3. **Get Pro.** Opens the AM Fix It Pro checkout page in the browser, at £39.99.
4. **Enter licence key.** Paste the key and click Activate. It says Pro is on, the header says Pro, **Get Pro** goes, and the service line's button changes to **Restart it** without checking again. Restart it and it says "Fixed".
5. **Activations.** The licence window says it's used on 1 of 3 PCs. **Remove this PC** puts it back to Free and frees the space.
6. **Wrong key.** An AM Update or AM New PC Pro key says it's for a different product. A made-up key says it wasn't recognised.
7. **Test mode.** `AMFixIt.exe --dry-run` lets every fix be tried without Pro, and changes nothing.

## Version 0.6 (phase 6, part 1): Fix it for me, reports and past fixes

These need Pro switched on, except step 4.

1. **Fix it for me.** Stop Windows Audio and mute the volume. Choose **No sound**: only the service line shows a problem, as it hides the rest. Click **Fix it for me** and say **Fix everything**. Windows asks for permission once. Afterwards it says both the sound service and the volume were fixed, and sound plays.
2. **It stops when told no.** Stop Windows Audio again, click **Fix it for me**, and say **No** when Windows asks. It stops and says nothing was changed.
3. **Worth a look is left alone.** Choose a monitor as the sound output with headphones plugged in, then **Fix it for me**. The button isn't shown, as there's nothing that needs fixing.
4. **Free version.** Remove Pro from this PC. **Fix it for me (Pro)**, **Save a report (Pro)** and **Past fixes (Pro)** each open the licence window and do nothing else.
5. **Save a report.** On any screen, **Save a report** and save it to Documents. Open it in Notepad: it lists each check and what was changed today, in plain words.
6. **Past fixes.** **Past fixes** at the bottom of the window lists every fix, newest first, across all four problems, with when it was made. Choose Print to PDF as in 0.2 step 2, fix it, then mute the volume and fix that. In Past fixes, **Undo** on the printer one puts Print to PDF back even though it wasn't the last fix. It then shows as undone with no Undo button.
7. **After closing.** Close AM Fix It and open it again: Past fixes still lists everything.

## Version 0.7 (phase 6, part 2): microphone, Bluetooth and Wi-Fi watch

All three are Pro. Switch Pro on first, except for step 1. A laptop with a microphone and Bluetooth is best, plus Bluetooth headphones or a mouse.

1. **Free version.** Remove Pro from this PC. The **Microphone not working** and **Bluetooth won't connect** tiles say Pro, and clicking either opens the licence window. On **No Wi-Fi or internet**, **Watch the Wi-Fi** does the same. Put Pro back and the tiles open without checking again.
2. **Microphone all fine.** Choose **Microphone not working**. Microphones, Which microphone is used and Microphone level say "Looks fine", with a note about mute keys on headsets.
3. **Muted microphone** (`TurnUpInput`). In Settings > System > Sound, open your microphone and turn its volume to 0, or mute it in the old Sound control panel's Recording tab. **Check again**, **Turn it up**, and it says "Fixed". **Undo** puts it back.
4. **Headset not chosen** (`ChooseInput`). Plug in a headset with a microphone, then choose the laptop's own microphone in sound settings. **Check again**: Which microphone is used says "Worth a look" and offers the headset. **Use** it. **Undo** goes back.
5. **Microphone switched off** (`SwitchOnInput`). In the Sound control panel's Recording tab, right-click the microphone and choose Disable. **Check again**: it names it and says it's switched off. **Switch it on**. **Undo** switches it off again, so switch it back on yourself.
6. **Apps blocked** (`AllowMicrophoneForApps`). In Settings > Privacy & security > Microphone, switch off "Let apps access your microphone". **Check again**, **Allow it**, with no permission box. **Undo** switches it off again.
7. **Programs blocked** (`AllowMicrophoneForDesktopApps`). Switch off "Let desktop apps access your microphone". **Check again**, **Allow it**. A call in Teams, Zoom or the browser can hear you again.
8. **One app blocked** (`AllowMicrophoneForApp`). Switch off one app, such as Camera or Voice Recorder, in the list. **Check again**: it's named and says "Worth a look". **Allow it**.
9. **Microphone access off for the PC** (`AllowMicrophoneForPc`). Switch off "Microphone access" at the top. **Check again**: it says "Needs fixing" and Windows will ask for permission. Say yes and it comes back on.
10. **Bluetooth all fine.** Connect your Bluetooth headphones or mouse. Choose **Bluetooth won't connect**: it names the PC's Bluetooth and says the device is connected.
11. **Bluetooth off** (`TurnOnBluetooth`). Switch Bluetooth off from the taskbar. **Check again**, **Switch Bluetooth on**, with no permission box. **Undo** switches it off again.
12. **Not connected.** Switch the headphones off, or put them in their case. **Check again**: Paired devices says "Worth a look", with what to try. **Open Bluetooth settings** opens Settings at Bluetooth & devices.
13. **Bluetooth service stopped** (`RestartBluetoothService`). In Services, stop Bluetooth Support Service. **Check again**, **Restart it**, say yes to Windows, and it says "Fixed".
14. **Bluetooth switched off in Device Manager** (`SwitchOnDevice`). Open Bluetooth in Device Manager, right-click the PC's own Bluetooth (usually Intel, Realtek, MediaTek or Qualcomm, not a device you paired) and choose Disable device. **Check again**, **Switch it on**, say yes, and Bluetooth comes back.
15. **Save details for support.** Save Bluetooth details and open them in Notepad: paired devices are "Bluetooth device 1" and so on, never their own names.
16. **Wi-Fi watch.** On **No Wi-Fi or internet**, click **Watch the Wi-Fi**. A window opens and says it's watching. Leave it for 2 minutes, then switch Wi-Fi off for a minute and on again. Within 30 seconds of switching off it says "not connected". After it's back, it lists 1 drop-out with its time. **Save report** saves a text file that lists it. **Stop watching** stops, and closing the window stops it too.

## Version 0.9 (phase 7): the trial

Nothing new to break on purpose. Before sending it out, follow [docs/trial.md](docs/trial.md):

1. **Version.** The bottom of the window says Version 0.9.0, or the trial tag's version.
2. **Download.** The pre-release's `AMFixIt.exe` matches its `.sha256` file, and the Releases page's main download still points at the last full release.
3. **First run on a new PC.** On a PC that has never had AM Fix It, the SmartScreen message appears and **More info**, **Run anyway** opens the app, as the tester message says.
4. **Every screen opens** in the free version and with a tester's Pro key.
5. **A support file from each screen** opens in Notepad and has no names, network names or addresses in it.

## Version 1.0 (phase 8): release

Do the real-PC checks at the top of [docs/releasing.md](docs/releasing.md) first, then follow the rest of it. After publishing, the README's download link gets 1.0.0, its checksum matches, and the window says Version 1.0.0.

