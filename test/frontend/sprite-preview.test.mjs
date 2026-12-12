import test from 'node:test';import assert from 'node:assert/strict';
import {localPng,atlasGrid,frameRect,previewFit,pngDimensions,staticMapSprite,staticMapRect,originalPngResponse,atlasPlaybackFrame} from '../../CityVilleDotnet.Api/wwwroot/native/sprite-preview.mjs';
test('local PNG path policy',()=>{assert.equal(localPng('assets/house/SW.PNG'),true);for(const p of ['https://x/a.png','assets/../a.png','assets/%2e%2e/a.png','assets/a.png?x=1','assets//a.png','assets/a\\b.png','assets/a.jpg'])assert.equal(localPng(p),false);});
test('atlas uses exact cell divisibility and declared capacity',()=>{const layer={frameWidth:'10',frameHeight:'20',numFrames:'5'};assert.deepEqual(atlasGrid(30,40,layer),{fw:10,fh:20,count:5,columns:3});assert.equal(atlasGrid(31,40,layer),null);assert.equal(atlasGrid(30,40,{...layer,numFrames:'7'}),null);assert.equal(atlasGrid(30,40,{...layer,frameWidth:'0'}),null);});
test('frame coordinate range',()=>{const grid={fw:10,fh:20,count:5,columns:3};assert.deepEqual(frameRect(grid,4),{x:10,y:20,width:10,height:20});assert.equal(frameRect(grid,5),null);assert.equal(frameRect(grid,-1),null);});
test('preview never stretches or enlarges source',()=>{assert.deepEqual(previewFit(480,240),{width:240,height:120});assert.deepEqual(previewFit(10,20),{width:10,height:20});assert.equal(previewFit(0,20),null);});

test('PNG preflight validates signature, IHDR and bounded dimensions',()=>{
 const b=new Uint8Array(33);b.set([137,80,78,71,13,10,26,10]);const d=new DataView(b.buffer);d.setUint32(8,13);d.setUint32(12,0x49484452);d.setUint32(16,256);d.setUint32(20,128);
 assert.deepEqual(pngDimensions(b),{width:256,height:128});d.setUint32(16,9000);assert.equal(pngDimensions(b),null);d.setUint32(16,0);assert.equal(pngDimensions(b),null);assert.equal(pngDimensions(b.slice(0,20)),null);
});

const object={className:'Residence',state:'closed',direction:0};
const layer={assets:['assets/house/house_SW.png']};
const group={name:'static',direction:'SW',layers:[layer]};
const item={groups:[group]};
test('static overlay selects only matching ordinary orientations',()=>{
 assert.deepEqual(staticMapSprite(object,item),{path:layer.assets[0]});
 assert.equal(staticMapSprite({...object,direction:1},item),null);
 assert.equal(staticMapSprite({...object,direction:2},item),null);
 assert.deepEqual(staticMapSprite({...object,direction:1},{groups:[{...group,direction:'1'}]}),{path:layer.assets[0]});
});
test('directionless single group is allowed but ambiguous groups are not',()=>{
 assert.deepEqual(staticMapSprite(object,{groups:[{...group,direction:null}]}),{path:layer.assets[0]});
 assert.equal(staticMapSprite(object,{groups:[group,group]}),null);
 assert.equal(staticMapSprite(object,{groups:[{...group,name:'construction'}]}),null);
});
test('static overlay excludes construction, crops, specials and unknown states',()=>{
 for(const patch of [{targetBuildingName:'house'},{constructionState:0},{className:'Plot'},{className:'RainbowDecoration'},{state:'planted'}])
  assert.equal(staticMapSprite({...object,...patch},item),null);
});
test('static overlay excludes animated, layered, ambiguous and portrait metadata',()=>{
 for(const l of [{...layer,numFrames:'24'},{...layer,className:'AnimatedBitmap'},{...layer,assets:['assets/a.png','assets/b.png']},{assets:['assets/house/icon.png']},{assets:['assets/a_24_130x104.png']},{assets:['assets/../a.png']}])
  assert.equal(staticMapSprite(object,{groups:[{...group,layers:[l]}]}),null);
 assert.equal(staticMapSprite(object,{groups:[{...group,layers:[layer,layer]}]}),null);
});
test('static sprite placement retains aspect ratio and bottom center',()=>{
 assert.deepEqual(staticMapRect([{x:0,y:10},{x:100,y:50}],80,40,.5),{x:30,y:30,width:40,height:20});
 assert.equal(staticMapRect([],80,40,1),null);
 assert.equal(staticMapRect([{x:0,y:0}],80,0,1),null);
});
test('original PNG policy rejects fallback art and non-PNG MIME',()=>{
 assert.equal(originalPngResponse('image/png',null),true);
 assert.equal(originalPngResponse('IMAGE/PNG; charset=x','case-recovered'),true);
 for(const source of ['default-fallback','same-item-thumbnail','same-object-icon-map','alternate-angle','folder-alias'])assert.equal(originalPngResponse('image/png',source),false);
 assert.equal(originalPngResponse('text/html',null),false);
});

test('atlas clock begins at selected frame and uses elapsed time',()=>{
 assert.equal(atlasPlaybackFrame(5,0,12,24),5);
 assert.equal(atlasPlaybackFrame(5,250,12,24),8);
 assert.equal(atlasPlaybackFrame(5,249,12,24),7);
});
test('atlas clock wraps without losing selected start',()=>{
 assert.equal(atlasPlaybackFrame(23,1000/12,12,24),0);
 assert.equal(atlasPlaybackFrame(5,2000,12,24),5);
 assert.equal(atlasPlaybackFrame(5,6000250,12,24),8);
});
test('atlas clock only accepts the three explicit preview speeds',()=>{
 assert.equal(atlasPlaybackFrame(0,1000,6,48),6);
 assert.equal(atlasPlaybackFrame(0,1000,12,48),12);
 assert.equal(atlasPlaybackFrame(0,1000,24,48),24);
 assert.equal(atlasPlaybackFrame(0,1000,60,48),null);
});
test('atlas clock rejects invalid frames, elapsed values and excessive counts',()=>{
 for(const args of [[-1,0,12,24],[24,0,12,24],[0,-1,12,24],[0,Infinity,12,24],[0,NaN,12,24],[0,0,12,0],[0,0,12,4097],[0,0,12,1.5]])assert.equal(atlasPlaybackFrame(...args),null);
});
test('single-frame atlas is stable',()=>{
 assert.equal(atlasPlaybackFrame(0,123456,24,1),0);
});
