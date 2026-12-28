# Releasing AM Fix It

How to publish a new version. The release workflow does the building, so a release is mostly checking.

## Do these first: only a real PC can test them

GitHub's Windows 11 build machine has a real print service, so the printer fixes and the restarts of Windows' services run there on every change. It has no speakers, microphone, camera, Wi-Fi or Bluetooth, and no real licence key, so the automated tests stop short of these. None of them had been done on a real PC when 1.0.0 was prepared. After any change to one of them, do it again before releasing.

1. **Sound.** ([TESTING.md](../TESTING.md), version 0.1.) Especially muting, choosing the output with headphones plugged in, and restarting Windows Audio with permission.
2. **A real printer.** ([TESTING.md](../TESTING.md), version 0.2.) A paused printer, offline mode, a stuck document cleared with Clear the queue, and a network printer switched off.
3. **Wi-Fi and the internet.** ([TESTING.md](../TESTING.md), version 0.3.) Wi-Fi switched off, the router unplugged, a fake proxy, and step 13: what Windows' own Get Help does with no internet.
4. **The camera.** ([TESTING.md](../TESTING.md), version 0.4.) Each privacy switch off and back on, and the camera disabled in Device Manager.
5. **A real AM Fix It Pro key.** Make a key in Polar with a 100% discount code on the AM Fix It Pro product (never a real card). Enter the key: the header changes to "Pro" and the Pro buttons change without checking again. **Remove this PC** goes back to "Free version" and the activation goes in Polar. **Get Pro** opens the right checkout page, showing £39.99. An AM Update or AM New PC key is refused. ([TESTING.md](../TESTING.md), version 0.5.)
6. **Fix it for me, reports and past fixes.** ([TESTING.md](../TESTING.md), version 0.6.)
7. **Microphone, Bluetooth and the Wi-Fi watch.** ([TESTING.md](../TESTING.md), version 0.7.) Bluetooth needs a PC with Bluetooth and something paired with it.

Write down anything that looked wrong, and fix it on `main` before releasing. If the trial (see [trial.md](trial.md)) went out, every support file that came back should already be a recorded state test.

## Before you release

1. Make sure `main` has everything you want in the release, and the latest **Build and test** run on `main` is green on the [Actions page](https://github.com/afzalmussa/am-fix-it/actions), including **Fixes on Windows 11**.
2. Download **AMFixIt-exe** from that run, or use the trial build, for the checks above.
3. Check the shipped settings in `src/AMFixIt.Core/Configuration/appsettings.json`: the Polar organisation id, the AM Fix It Pro benefit id (`09dc391e-56e4-44e9-87cb-c5bd33f19d6f`) and the checkout link. `sandbox` must be `false`. The tests check all of this too.
4. In Polar, check the AM Fix It Pro benefit has **Limit Activations** on and set to 3.
5. Copy the notes for this version from [release-notes.md](release-notes.md), ready to paste.

## Choosing the version number

Versions look like `1.0.0`: the first number for big changes, the second for new features, the last for fixes. A version with a dash, like `1.1.0-trial.1`, is published as a pre-release, which the "latest download" link skips.

You don't need to change any file to set the version. The workflow takes it from the tag and builds it into the app, where it shows in the window and in the log.

## Publishing

On GitHub, open **Releases**, then **Draft a new release**. Type `v1.0.0` in **Choose a tag** and pick **Create new tag on publish**, keep the target as `main`, paste the notes, and click **Publish release** (not **Save draft**: a draft doesn't create the tag).

Or from a terminal in the repository, on an up-to-date `main`:

```
git tag v1.0.0
git push origin v1.0.0
```

Either way the **Release** workflow:

1. checks the tag looks like `v1.2.3` or `v1.2.3-trial.1`,
2. runs every test,
3. builds the single-file `AMFixIt.exe`,
4. writes `AMFixIt.exe.sha256` with its fingerprint,
5. attaches both files to the release. A release made on the Releases page keeps its notes; one made by pushing a tag gets notes generated from the merged pull requests.

A release made on the Releases page has no files for the few minutes the workflow takes, so the download link only works once the run on the [Actions page](https://github.com/afzalmussa/am-fix-it/actions) has finished.

The file is always called `AMFixIt.exe`, so [the download link](https://github.com/afzalmussa/am-fix-it/releases/latest/download/AMFixIt.exe) in the README always gets the newest release.

## After it's published

1. Open the release page and check both files are there.
2. Download `AMFixIt.exe` with the README's download link, run `Get-FileHash AMFixIt.exe` in PowerShell and check it matches the `.sha256` file.
3. Open it on a clean PC. Windows SmartScreen will show "Windows protected your PC" until the app is code-signed or enough people have run it. That's expected, and the README explains it.

## If something goes wrong

- **The release has no files.** Check the [Actions page](https://github.com/afzalmussa/am-fix-it/actions) for a **Release** run. If there isn't one, GitHub didn't start it (this can happen with a release first saved as a draft). Open **Release** on the left, click **Run workflow**, type the release's tag (for example `v1.0.0`) and click the green **Run workflow** button. It builds that tag and adds the files, keeping the notes.
- **The workflow failed.** Nothing is published. Open the run, fix the problem on `main`, delete the tag (on the Releases page, or `git push origin :refs/tags/v1.0.0` and `git tag -d v1.0.0`) and tag again.
- **A bad release went out.** Don't change it in place. Fix it on `main` and release the next fix version, for example `v1.0.1`. If it's serious, mark the bad release as a pre-release so the download link goes back to the one before.

## Code signing

The app isn't code-signed yet. When there's a certificate, signing goes in the release workflow after **Publish single-file app** and before the checksum is written, so the checksum matches the signed file. The part that runs with permission is the same AMFixIt.exe, so signing it covers both.
