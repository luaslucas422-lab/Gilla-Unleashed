# Get the Quest APK without a gaming PC

GitHub builds the APK for you on its own computers, free for public repos. You only need one quick step on *any* computer, even a slow one, to make a Unity license file. After that, everything can be done from your phone.

## 1. Make your free Unity license file (once, about 10 minutes, any computer)
Unity Hub is a small launcher, not the full editor, so it runs on slow PCs too. A friend's or a school computer works as well.

1. Install **Unity Hub** from unity.com/download. You do **not** need to install the Unity Editor.
2. Sign in with a free Unity account.
3. Go to **Preferences > Licenses > Add**, then pick **Get a free personal license**.
4. Copy the license file from:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - Mac: `/Library/Application Support/Unity/Unity_lic.ulf`
5. Sign out of Unity Hub afterwards, so the license is free for GitHub to use.

## 2. Add 3 secrets to the repo (works on your phone)
On github.com, go to **Gilla-Unleashed > Settings > Secrets and variables > Actions > New repository secret**:

| Name | Value |
|---|---|
| `UNITY_LICENSE` | The **whole text** of `Unity_lic.ulf`. Open it in Notepad and copy everything. |
| `UNITY_EMAIL` | Your Unity account email |
| `UNITY_PASSWORD` | Your Unity account password |

## 3. Build
Go to **Actions > Build Quest APK > Run workflow**. The first build takes about 30–60 minutes; later builds are faster.

When it finishes, the APK is under **Releases** (e.g. `build-1`) as `GillaUnleashed.apk`. It also builds automatically every time new code is pushed.

## 4. Put it on your Quest
1. **Turn on Developer Mode:** in the **Meta Horizon** phone app, go to Devices > your Quest > Headset settings > Developer Mode. You may need to create a free developer organisation at developers.meta.com first.
2. **Install the APK.** Pick whichever you have:
   - **Android phone, no PC:** install **Bugjaeger** from the Play Store and connect the phone to the Quest with a USB-C cable. Allow USB debugging in the headset, then install the APK from the phone.
   - **Any PC, even a slow one:** install **SideQuest** (it's light), plug in the Quest, and drag the APK in.
   - iPhones can't install APKs onto a Quest.
3. **Open it:** on the Quest, go to **Library > Unknown Sources > Gilla Unleashed**.

## If a build fails
Open the failed run in **Actions**, copy the red error lines, and send them to Claude to fix.
