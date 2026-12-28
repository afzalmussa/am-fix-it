# AM Fix It trial (version 0.9)

A test version for a handful of people with different printers, laptops and broadband, before 1.0. Every printer and PC is different, and this is how AM Fix It meets more of them than we own.

## Before sending it out

1. Merge everything up to this version into main.
2. Work through TESTING.md on your own PC, at least 0.1 to 0.4 and the free version checks in 0.5. Note anything that didn't behave as written.
3. On the Releases page, draft a new release with the tag `v0.9.0-trial.1` and tick **Set as a pre-release**. The release workflow builds `AMFixIt.exe` and attaches it with its checksum. A tag with a dash is marked as a pre-release even if the box is missed, so the main download link keeps pointing at the last full version.
4. Make a Pro key for each tester in Polar, so they can try the Pro screens. A key used in the trial keeps working in 1.0.

## Who to ask

Five to ten people is enough. Aim for a spread rather than a number:

- a laptop and a desktop
- at least one network printer, one USB printer and one all-in-one with a scanner
- Bluetooth headphones or a headset with a microphone
- someone on a different broadband provider, and someone who uses a work or school laptop at home (to see the "rule set by an organisation" lines)
- Windows 10 as well as Windows 11, if anyone still has it

## What to send each tester

> Thanks for trying AM Fix It. It's a test version, so it may get things wrong, and that's what I want to hear about.
>
> Download AMFixIt.exe from the link below. Windows may say it protected your PC, because the app is new: click **More info** and then **Run anyway**.
>
> Next time your printer, sound, Wi-Fi, camera, microphone or Bluetooth plays up, open AM Fix It before you try anything else and choose the problem. If it gets it wrong, misses something or says something confusing, click **Save details for support** at the bottom of that screen and email the file to contact@amsoftware.uk, with a line on what was really wrong and what fixed it. The file has nothing personal in it: no network names, passwords, addresses, documents or user names.
>
> Your Pro key is below. Click **Enter licence key** at the top of the window to switch Pro on.

## What to do with what comes back

- **Each support file becomes a test.** Copy it into `tests/AMFixIt.Tests/States/<problem>/`, give it a short name, write what was really wrong in `note`, and correct `found` to what the app should have said. The test then fails until the checks are right.
- **Wording that confused someone** goes into the matching `...Text.cs` file. The wording tests check the new words.
- **Anything that crashed** shows in the log, which **View log** opens. Ask for the log file as well as the support file.
- Fixes go out as `v0.9.0-trial.2` and so on, until a week passes with nothing new. Then version 1.0.

## What we don't know yet

- Whether Windows' own Get Help network troubleshooter works with no internet at all (TESTING.md 0.3, step 13). It decides how strongly the Wi-Fi screen can be described against it.
- How common printers are that report problems Windows can't see, such as out of paper, and whether AM Fix It's "the printer itself" hand-off is clear enough for them.
- Whether Bluetooth adapters from all makers use the Bluetooth class in Device Manager, as Intel, Realtek and MediaTek do.
