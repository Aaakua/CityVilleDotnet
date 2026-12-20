// Local Lab probe. No authentication, writes, or calls to external hosts.
import { readFile } from 'node:fs/promises';
import { createHash } from 'node:crypto';
import assert from 'node:assert/strict';

const [, , root, port] = process.argv;
assert.ok(root && ['5222', '5248'].includes(port), 'Usage: node tools/check-lab-hud.mjs <wwwroot> <5222|5248>');
const paths = [
  'assets/hud/lottery_scratchcard_rhs_icon.png',
  'assets/hud/slot_machine_rhs_icon.png',
  'assets/residences/res_crooked_house/crooked_house_rhs_icon.png',
  'assets/spendReward/rewardForSpend_icon.png',
  'assets/hud/subscriptions_RHSicon_v2.png',
  'assets/hud/boardExpansionSale_RHS_icon.png',
  'assets/hud/gift_city_cash_rhs_icon.png',
  'assets/hud/haunted_house_rhs_icon.png',
  'assets/Halloween2012/growPumpkin/pumpkin_rhs_icon.png',
  'assets/snowman/snowman_rhs_icon.png',
  'assets/Halloween2012/growPumpkin/pumpkin_rhs_icon_action.png',
  'assets/BullThemePartnerMechanic/rhs_BullThemePartnerMechanic.png',
  'assets/Charity2013/heifer.png',
  'assets/GlobalLeaderboard/rhs_globalLeaderboard.png',
  'assets/Holiday2013Sage/saga1/Holiday2013Sage_icon1.png',
  'assets/Lottery/3Dbuilding_icon.png',
  'assets/RenaissanceArtExhibition/rhs_Renaissance.png',
  'assets/bullscountdown/rhs_Runningofthebulls_countdown.png',
  'assets/highClickRadioTower/RHS_highClickRadioTower.png',
  'assets/items_pack/rhs_ClassicItemPack_Classic_International_Pack.png',
  'assets/pickthings/holidays/rhs_mysterygame.png',
  'assets/playerlove15/player_love_rhs_icon.png',
  'assets/snowman/snowman2_rhs_icon.png',
];
const expected = new Map(paths.map(path => [path.toLowerCase(), path]));
assert.equal(expected.size, 23);
const copies = new Map();
for (const line of (await readFile(root + '/lab-assets.manifest', 'utf8')).split(/\r?\n/)) {
  const [path, kind, hash, ...extra] = line.split('\t');
  if (!expected.has(path.toLowerCase())) continue;
  assert.equal(path, expected.get(path.toLowerCase()));
  assert.ok(!copies.has(path), 'Duplicate ' + path);
  assert.equal(extra.length, 0);
  assert.match(kind, /^hud-(generated|adapted)$/);
  assert.match(hash, /^[0-9a-f]{64}$/);
  copies.set(path, {kind, hash});
}
const digests = new Set();
for (const path of paths) {
  assert.ok(copies.has(path), 'Missing HUD entry for ' + path);
  const {kind, hash} = copies.get(path);
  assert.ok(!digests.has(hash), 'Duplicated icon or alternate state at ' + path);
  digests.add(hash);
  const bytes = await readFile(root + '/' + path);
  assert.equal(createHash('sha256').update(bytes).digest('hex'), hash, path);
  assert.equal(bytes.subarray(0, 16).toString('hex'), '89504e470d0a1a0a0000000d49484452');
  assert.equal(bytes.readUInt32BE(16), 64, path);
  assert.equal(bytes.readUInt32BE(20), 64, path);
  assert.equal(bytes[25], 6, 'Expected RGBA PNG at ' + path);
  for (const method of ['GET', 'HEAD']) {
    const response = await fetch('http://127.0.0.1:' + port + '/' + path, {
      method, redirect: 'error', signal: AbortSignal.timeout(15000)
    });
    assert.equal(response.status, 200, path);
    assert.equal(response.headers.get('content-type'), 'image/png', path);
    assert.equal(response.headers.get('x-cityville-asset'), kind, path);
    assert.equal(response.headers.get('cache-control'), 'no-store', path);
    assert.equal(response.headers.get('content-length'), String(bytes.length), path);
    const body = Buffer.from(await response.arrayBuffer());
    if (method === 'GET') assert.ok(body.equals(bytes), path);
    else assert.equal(body.length, 0, path);
  }
}
console.log('Verified', paths.length, 'distinct HUD icons on localhost', port, '(disk, GET and HEAD)');
