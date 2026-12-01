// Assembles the game into www/ for Electron (Windows) and Capacitor (Android). No dependencies needed;
// if node_modules is present it also bundles JSZip and the Barlow fonts so the apps work fully offline.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const src = p => path.join(root, 'src', p);
const out = p => path.join(root, 'www', p);
const nm = p => path.join(root, 'node_modules', p);

fs.rmSync(path.join(root, 'www'), { recursive: true, force: true });
fs.mkdirSync(out('vendor'), { recursive: true });
fs.mkdirSync(out('fonts'), { recursive: true });

// game code: plain scripts sharing one scope, concatenated in load order
const game = ['data.js', 'engine.js', 'booking.js', 'backstage.js', 'legacy.js', 'world.js', 'ui.js', 'ui-booking.js', 'ui-backstage.js', 'ui-legacy.js'].map(f => `// ---- ${f} ----\n` + fs.readFileSync(src(f), 'utf8')).join('\n');
fs.writeFileSync(out('game.js'), game);
fs.copyFileSync(src('style.css'), out('style.css'));
fs.copyFileSync(src('index.template.html'), out('index.html'));
fs.copyFileSync(path.join(root, 'build', 'icon-256.png'), out('icon.png'));

// world data as a script (works from file:// where fetch() is blocked)
const world = fs.readFileSync(path.join(root, 'data', 'world.json'), 'utf8');
JSON.parse(world); // validate
fs.writeFileSync(out('world-data.js'), 'window.WORLD_DATA=' + world + ';\n');

// vendor: JSZip
const jszip = nm('jszip/dist/jszip.min.js');
if (fs.existsSync(jszip)) fs.copyFileSync(jszip, out('vendor/jszip.min.js'));
else console.warn('! jszip not installed — the .zip picture import will try the CDN instead');

// fonts
const faces = [['barlow', 'Barlow', [400, 500, 600, 700]], ['barlow-condensed', 'Barlow Condensed', [500, 600, 700, 800]]];
let css = '';
for (const [pkg, family, weights] of faces) {
  for (const w of weights) {
    const file = `${pkg}-latin-${w}-normal.woff2`;
    const from = nm(`@fontsource/${pkg}/files/${file}`);
    if (!fs.existsSync(from)) continue;
    fs.copyFileSync(from, out('fonts/' + file));
    css += `@font-face{font-family:'${family}';font-style:normal;font-weight:${w};font-display:swap;src:url(fonts/${file}) format('woff2')}\n`;
  }
}
if (!css) console.warn('! fonts not installed — falling back to system fonts');
fs.writeFileSync(out('fonts.css'), css);

const size = f => (fs.statSync(out(f)).size / 1024).toFixed(0) + ' KB';
console.log(`www/ built: game.js ${size('game.js')}, world-data.js ${size('world-data.js')}, fonts ${css ? 'bundled' : 'system'}`);
