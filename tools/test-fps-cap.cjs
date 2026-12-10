const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const source = fs.readFileSync('CityVilleDotnet.Api/Pages/Game.cshtml', 'utf8');
const start = source.indexOf('            const requestedFps =');
const end = source.indexOf('</script>', start);
assert.ok(start >= 0 && end > start);
const code = source.slice(start, end);
function run(query, rate, scriptRate = rate) {
    const player = { frameRate: rate, scripting: { frameRate: scriptRate } };
    let observed = 0;
    const movie = { player, performanceMeter: false, frameListener: () => observed++,
        addEventListener(name, fn) { this[name] = fn; } };
    vm.runInNewContext(code, { cvOptions: new URLSearchParams(query), replaceFlash: () => [movie] });
    return { player, movie, observed: () => observed };
}
let x = run('', 120);
assert.equal(x.player.frameRate, 60);
assert.equal(x.player.scripting.frameRate, 60);
x.player.scripting.frameRate = 90;
x.player.frameRate = 90;
x.movie.frameListener({});
assert.equal(x.player.frameRate, 60);
assert.equal(x.player.scripting.frameRate, 60);
assert.equal(x.observed(), 1);
assert.equal(run('', 24).player.frameRate, 24);
assert.equal(run('fps=30', 60).player.frameRate, 30);
assert.equal(run('fps=45', 60).player.frameRate, 45);
assert.equal(run('fps=999', 120).player.frameRate, 60);
assert.equal(run('fps=native', 120).player.frameRate, 120);
assert.equal(run('stats=1', 24).movie.performanceMeter, true);
console.log('FPS policy tests passed (mock player; no real rendering benchmark)');
