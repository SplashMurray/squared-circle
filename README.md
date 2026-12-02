# The Squared Circle

A wrestling booking simulation in the spirit of Total Extreme Wrestling, with a Football Manager-style interface.
This repository builds:

- **Windows (native)**: a single `SquaredCircle.exe`, built with C# and WPF in the style of Football Manager. No install needed. Source in `native/`.

The older web-based versions (Electron for Windows, Capacitor for Android) are still in the repository but are no longer built.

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

The app comes with the Real World Chronicles database (August 2026) and the SAMPP picture pack (May 2026) built in. You can also import your own:
- **Databases**: on the start screen choose **Import TEW database…** and pick a TEW IX `TEW9.mdb`, a .zip containing one, or a Squared Circle world `.json`. Imported databases appear in the Database list.
- **Picture packs**: in the Picture pack panel (start screen or Save / Load) choose a pack folder or .zip. Only the pictures the current database uses are copied, and they take priority over the built-in ones.

To rebuild the built-in pictures from a newer SAMPP release: `python3 scripts/build_pack.py path/to/SAMPP.zip native/SquaredCircle.App/DefaultPics.zip`.

## Getting the app (no tools needed on your PC)
Every push to `main` builds the app on GitHub:
1. Open the repository's **Actions** tab and click the latest **Build Windows app** run.
2. Under **Artifacts**, download **SquaredCircle-Windows**. It contains `SquaredCircle.exe`.
3. Unzip it and run `SquaredCircle.exe`. Windows SmartScreen may warn about an unsigned app: choose **More info → Run anyway**.

Saves are kept in `%APPDATA%\SquaredCircle\saves`.

Pushing a tag such as `v0.10.0` also publishes the exe as a GitHub release.

### Working on the native app
Needs the .NET 8 SDK.
```
dotnet run --project native/SquaredCircle.App            # play
dotnet run --project native/SquaredCircle.Sim -- 2 WWE    # headless 2-year simulation report
dotnet run --project native/SquaredCircle.App -- --shots out   # render every screen to PNGs
```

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
