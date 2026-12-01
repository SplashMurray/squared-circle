# The Squared Circle

A wrestling booking simulation in the spirit of Total Extreme Wrestling, with a Football Manager-style interface.
This repository builds two apps from the same game code:

- **Windows**: an installer (`SquaredCircle-Setup-x.y.z.exe`) and a no-install portable version (`SquaredCircle-Portable-x.y.z.exe`), made with Electron.
- **Android**: an APK for phones and tablets, in landscape, made with Capacitor.

Both work fully offline. Saves are stored on the device.

## What you can do
- Take over any of the world's promotions, from WWE down to a local British indy, or found your own and grow it from a back room into a global brand.
- Book every show segment by segment: singles, tag, triple threats, fatal 4-ways, trios, multi-man matches, battle royals and rumbles, with stipulations such as ladder, cage, street fight, last man standing and I Quit.
- Set each wrestler's push (main event down to enhancement talent), gimmick and manager. Wins and losses count for more the higher the push, and wrestlers held below their level get unhappy.
- Run storylines that build through promos, angles and matches towards a blow-off at a chosen major event. Betrayals split teams and stables, and challenges and contract signings make the match official.
- Hold the world's annual tournaments as real multi-week events, or create your own: Royal Rumble, Money in the Bank (with briefcase cash-ins), G1 Climax, Best of the Super Juniors, Continental Classic, the British J Cup and more. Tournaments can be knockout brackets, round-robin leagues, rumbles, ladder matches or gauntlets.
- Win #1 contender matches, defend titles, manage contracts and finances, and climb the TV ladder.
- Run the locker room: morale has visible causes (pay, push, air time, results, titles, friends and enemies, storylines, merch sales), and real-life relationships from the data affect chemistry, heat and backstage trouble.
- Hire road agents, a head trainer and a creative team; open a dojo that graduates a class of homegrown trainees every year; watch young talent develop towards their hidden potential.
- Grow the business: per-wrestler merchandise, negotiated TV deals (fee, length, quality clauses), sponsors with conditions, multi-city tours of real venues, and Raw/SmackDown-style brand splits.
- Live in a world that keeps moving: wrestlers retire (with farewell runs and career-ending injuries), legends come back, a new class graduates from wrestling schools every June, and the world's history is kept — end-of-year awards, an annual Hall of Fame class, full title lineages back to the 1960s, records, and a dirt sheet with weekly ratings and rumours.

## Getting the apps (no tools needed on your PC)

1. Create a new **private** repository on GitHub and push this folder to it (or upload the files through the GitHub website).
2. GitHub Actions builds both apps automatically on every push to `main`. It takes about 10 minutes.
3. Open the repository's **Actions** tab, click the latest **Build apps** run, and download:
   - **SquaredCircle-Windows**: contains the installer and the portable .exe.
   - **SquaredCircle-Android**: contains `SquaredCircle-debug.apk`.
4. To publish a proper release with downloadable files, create a tag: `git tag v1.0.0 && git push --tags`. The files appear under **Releases**.

### Installing on Windows
Run the setup .exe. Windows SmartScreen will warn that the app is from an unknown publisher, because it isn't code-signed: choose **More info → Run anyway**. The portable .exe runs without installing.

### Installing on Android
Copy the .apk to the device (or download it there) and open it. Android will ask you to allow installs from that source (Settings → Apps → Special access → Install unknown apps).
The debug APK is fine for personal use. For Google Play, or to update the app without uninstalling, use a signed release build (see below).

## Picture packs
The apps don't include wrestler photos or logos. Load a TEW picture pack (e.g. SAMPP) from **Save & Settings → Picture pack**:
- **Windows**: choose the unzipped pack folder, or the .zip.
- **Android**: choose a .zip. The full 400 MB pack is heavy for a phone, so load it on Windows first and use **Export trimmed pack (.zip)**. That gives you a zip of only the ~3,500 images the game uses (about 45 MB), which you can copy to the phone and load there.

## Signed Android release (optional)
Create a keystore once on any PC with Java:
```
keytool -genkeypair -v -keystore release.jks -alias squaredcircle -keyalg RSA -keysize 2048 -validity 10000
```
Keep it safe: you need the same keystore for every future update. In GitHub go to **Settings → Secrets and variables → Actions** and add:
- `ANDROID_KEYSTORE_BASE64`: the keystore file, base64-encoded (`base64 -w0 release.jks` on Linux/macOS, `[Convert]::ToBase64String([IO.File]::ReadAllBytes("release.jks"))` in PowerShell)
- `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS` (`squaredcircle`), `ANDROID_KEY_PASSWORD`

The next build will also produce `SquaredCircle.apk` (signed) and `SquaredCircle.aab` (for Google Play).

## Working on it locally (optional)
Needs Node 20+.
```
npm install
npm start               # runs the Windows/desktop app
npm run dist:win        # builds the Windows installers into dist/ (on Windows)
npm run android:open    # prepares the Android project and opens it in Android Studio (needs Android Studio + JDK 21)
```
The game itself lives in `src/` (`data.js`, `engine.js`, `booking.js`, `backstage.js`, `legacy.js`, `world.js`, `ui.js`, `ui-booking.js`, `ui-backstage.js`, `ui-legacy.js`, `style.css`; the `ui-*.js` files continue the block opened in `ui.js`, so they must stay in that order). `scripts/build-web.mjs` assembles it into `www/` for both apps.

## Updating the wrestling world
The world (promotions, wrestlers, champions, TV deals, gimmicks, managers, annual tournaments, relationships, road agents, dojos, brands, venues, title lineages, past awards, the Hall of Fame, retired legends and wrestling schools) is in `data/world.json`, converted from a TEW IX real-world database:
```
python3 scripts/convert_tew.py "path/to/TEW9.mdb" data/world.json
```
`scripts/jet4.py` reads the Access database directly, so nothing else needs installing. To also derive promotion colours from logos, unzip the picture pack's `Logos` folder to `pack/<pack name>/Logos` first.
Note: the converter revives ICW and OTT, which the current Real World Chronicles release marks as closed.

## Credits
World data converted from **Real World Chronicles** (RWC August 2026) by Team RWC (Questlove & Regulus), with thanks to Fleisch, southside_hitmen, Devil_Cyborg & NLG.
Unofficial fan-made game. Ratings, storylines and results are simulated and don't describe real events.
If you plan to share the apps publicly, check with the RWC team about using their data.
