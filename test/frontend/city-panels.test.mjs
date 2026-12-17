import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import vm from 'node:vm';

const page = readFileSync(new URL('../../CityVilleDotnet.Api/Pages/Game.cshtml', import.meta.url), 'utf8');
const panels = page.slice(page.indexOf('let cvCityPanelBusy'), page.indexOf('async function cvOpenWall'))
    .replace(/@Url\.Content\("[^"]+"\)/g, '/preview');

function setup(fetch, spanish = true) {
    const calls = [];
    const dialog = { open: false };
    const context = vm.createContext({
        cvSocialFetch: fetch, cvSocialDialog: dialog, cvFeedBusy: false, cvEs: spanish,
        cvSocial: {7:'Close', 12:'Error'}, cvDialog(...args) { calls.push(args); dialog.open = true; }
    });
    vm.runInContext(panels, context);
    return { context, dialog, calls };
}

test('Tutorial uses Town Hall title and releases the lock for Neighbors', async () => {
    const { context, dialog, calls } = setup(async () => ({level:0, friends:[]}));
    await context.cvTownHall();
    assert.deepEqual(calls[0].slice(0,2), ['Mejoras del ayuntamiento','Coloca el ayuntamiento en tu ciudad.']);
    dialog.open = false;
    await context.cvNeighbors();
    assert.equal(calls[1][0], 'Vecinos');
    assert.match(calls[1][1], /Aún no tienes vecinos confirmados/);
});

test('Double clicks and late responses cannot replace an open dialog', async () => {
    let finish, count = 0;
    const { context, dialog, calls } = setup(() => new Promise(resolve => { finish = resolve; count++; }));
    const first = context.cvTownHall();
    await context.cvNeighbors();
    await context.cvTownHall();
    assert.equal(count, 1);
    dialog.open = true;
    finish({level:0});
    await first;
    assert.equal(calls.length, 0);
});

test('Failed requests stay in the right panel and a later retry works', async () => {
    const { context, dialog, calls } = setup(async () => { throw Error(); }, false);
    await context.cvNeighbors();
    dialog.open = false;
    await context.cvTownHall();
    assert.deepEqual(calls.map(c => c[0]), ['Neighbors','Town hall upgrades']);
    dialog.open = false;
    context.cvSocialFetch = async () => ({friends:[{name:'Neighbor A'}]});
    await context.cvNeighbors();
    assert.match(calls[2][1], /^Neighbor A\n/);
});
