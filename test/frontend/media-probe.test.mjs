import {test} from 'node:test';
import assert from 'node:assert/strict';
import {identifyMedia,validMediaSize,MEDIA_LIMIT,mediaErrorText} from '../../CityVilleDotnet.Api/wwwroot/native/media-probe.mjs';
const bytes=s=>new Uint8Array([...s].map(c=>c.charCodeAt(0)));
test('recognizes legacy containers without executing them',()=>{
 assert.equal(identifyMedia(bytes('FLV123456')).format,'FLV');
 for(const sig of ['FWS','CWS','ZWS'])assert.equal(identifyMedia(bytes(sig+'12345')).preview,false);
 assert.equal(identifyMedia(bytes('FLV')).preview,false);
});
test('distinguishes ISO containers and QuickTime',()=>{
 assert.equal(identifyMedia(bytes('0000ftypisom')).mime,'video/mp4');
 assert.equal(identifyMedia(bytes('0000ftypqt  ')).mime,'video/quicktime');
 assert.equal(identifyMedia(bytes('0000ftyp')).preview,false);
});
test('recognizes EBML and Ogg without claiming codec support',()=>{
 assert.equal(identifyMedia(new Uint8Array([26,69,223,163])).mime,'video/webm');
 assert.equal(identifyMedia(bytes('OggS')).mime,'video/ogg');
 assert.equal(identifyMedia(bytes('<html>')).preview,false);
});
test('rejects empty, oversized and invalid lengths',()=>{
 for(const n of [0,-1,NaN,Infinity,1.5,MEDIA_LIMIT+1])assert.equal(validMediaSize(n),false);
 assert.equal(validMediaSize(MEDIA_LIMIT),true);
 assert.equal(mediaErrorText(3),'Error de decodificación');
});
