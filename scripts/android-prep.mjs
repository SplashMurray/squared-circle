// Creates/updates the Android (Capacitor) project, generates icons, locks landscape and sets the version.
import fs from 'node:fs';
import path from 'node:path';
import { execSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const run = cmd => { console.log('> ' + cmd); execSync(cmd, { cwd: root, stdio: 'inherit' }); };
const pkg = JSON.parse(fs.readFileSync(path.join(root, 'package.json'), 'utf8'));

if (!fs.existsSync(path.join(root, 'android'))) run('npx cap add android');
run('npx cap sync android');
run('npx capacitor-assets generate --android --iconBackgroundColor "#16181d" --iconBackgroundColorDark "#16181d" --splashBackgroundColor "#16181d" --splashBackgroundColorDark "#16181d"');

// Landscape on phones and tablets (either way up), big heap for picture-pack zips
const manifest = path.join(root, 'android/app/src/main/AndroidManifest.xml');
let m = fs.readFileSync(manifest, 'utf8');
if (!m.includes('android:screenOrientation')) m = m.replace(/<activity\b/, '<activity android:screenOrientation="sensorLandscape"');
if (!m.includes('android:largeHeap')) m = m.replace(/<application\b/, '<application android:largeHeap="true"');
fs.writeFileSync(manifest, m);

// Version: name from package.json, code from CI run number (or 1)
const gradle = path.join(root, 'android/app/build.gradle');
let g = fs.readFileSync(gradle, 'utf8');
const code = parseInt(process.env.GITHUB_RUN_NUMBER || '1', 10);
g = g.replace(/versionCode\s+\d+/, `versionCode ${code}`).replace(/versionName\s+"[^"]*"/, `versionName "${pkg.version}"`);
fs.writeFileSync(gradle, g);
console.log(`Android project ready: version ${pkg.version} (${code}), landscape, large heap.`);
