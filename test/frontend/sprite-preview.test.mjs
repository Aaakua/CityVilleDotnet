import test from 'node:test';import assert from 'node:assert/strict';
import {localPng,atlasGrid,frameRect,previewFit,pngDimensions,staticMapSprite,staticMapRect,originalPngResponse,atlasPlaybackFrame,overlapsViewport,pointBounds,selectSpriteDemand,animatedMapSprite,mapSpriteFrame,declaredAtlasFps,visibleAnimationChanged,animationSampleKey,parkMapSprite,canvasBudget} from '../../CityVilleDotnet.Api/wwwroot/native/sprite-preview.mjs';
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
test('atlas clock accepts bounded diagnostic speeds',()=>{
 assert.equal(atlasPlaybackFrame(0,1000,6,48),6);
 assert.equal(atlasPlaybackFrame(0,1000,12,48),12);
 assert.equal(atlasPlaybackFrame(0,1000,24,48),24);
 assert.equal(atlasPlaybackFrame(0,1000,61,48),null);
});
test('atlas clock rejects invalid frames, elapsed values and excessive counts',()=>{
 for(const args of [[-1,0,12,24],[24,0,12,24],[0,-1,12,24],[0,Infinity,12,24],[0,NaN,12,24],[0,0,12,0],[0,0,12,4097],[0,0,12,1.5]])assert.equal(atlasPlaybackFrame(...args),null);
});
test('single-frame atlas is stable',()=>{
 assert.equal(atlasPlaybackFrame(0,123456,24,1),0);
});

test('shared ALL render group works for both rotations, with exact orientation preferred',()=>{
 const shared={...group,direction:'ALL'};
 assert.deepEqual(staticMapSprite(object,{groups:[shared]}),{path:layer.assets[0]});
 assert.deepEqual(staticMapSprite({...object,direction:1},{groups:[shared]}),{path:layer.assets[0]});
 const specific={...group,layers:[{assets:['assets/house/specific_SW.png']}]};
 assert.deepEqual(staticMapSprite(object,{groups:[shared,specific]}),{path:'assets/house/specific_SW.png'});
 assert.equal(staticMapSprite(object,{groups:[shared,shared]}),null);
});
test('tall decoded sprite can be visible with footprint below viewport',()=>{
 const footprint=pointBounds([{x:50,y:240},{x:100,y:260}]);
 assert.equal(overlapsViewport(footprint,200,200),false);
 const sprite=staticMapRect([{x:50,y:240},{x:100,y:260}],100,160,1);
 assert.equal(overlapsViewport(sprite,200,200),true);
});
test('visibility includes edges and near viewport margin',()=>{
 assert.equal(overlapsViewport({x:-20,y:0,width:20,height:10},100,100),true);
 assert.equal(overlapsViewport({x:120,y:20,width:10,height:10},100,100),false);
 assert.equal(overlapsViewport({x:120,y:20,width:10,height:10},100,100,20),true);
});
test('bounds reject invalid geometry and support negative projected coordinates',()=>{
 assert.deepEqual(pointBounds([{x:-10,y:8},{x:4,y:-2}]),{x:-10,y:-2,width:14,height:10});
 assert.equal(pointBounds([]),null);assert.equal(pointBounds([{x:NaN,y:0}]),null);
 assert.equal(overlapsViewport({x:0,y:0,width:-1,height:1},100,100),false);
 assert.equal(overlapsViewport({x:0,y:0,width:1,height:1},0,100),false);
});

test('sprite demand deduplicates paths and favors nearest visible object',()=>{
 const a='assets/a.png',b='assets/b.png',c='assets/c.png';
 assert.deepEqual(selectSpriteDemand([{path:a,distance:30},{path:b,distance:8},{path:a,distance:2},{path:c,distance:10}],2),[a,b]);
});
test('sprite demand changes with camera instead of permanently reserving first loaded paths',()=>{
 const a='assets/a.png',b='assets/b.png',c='assets/c.png';
 assert.deepEqual(selectSpriteDemand([{path:a,distance:2},{path:b,distance:4}],1),[a]);
 assert.deepEqual(selectSpriteDemand([{path:c,distance:1},{path:b,distance:10}],1),[c]);
});
test('sprite demand deterministic for equal distance and rejects unsafe paths',()=>{
 assert.deepEqual(selectSpriteDemand([{path:'assets/b.png',distance:1},{path:'assets/a.png',distance:1},{path:'assets/../x.png',distance:0},{path:'assets/c.png',distance:NaN}],48),['assets/a.png','assets/b.png']);
 assert.deepEqual(selectSpriteDemand([],0),[]);
});

const atlasObject={className:'RainbowDecoration',state:'static',direction:0};
const atlasLayer={className:'AnimatedBitmap',assets:['assets/whale/animation_SW.png'],frameWidth:'68',frameHeight:'48',numFrames:'30'};
const atlasGroup={name:'static',direction:'SW',layers:[atlasLayer]};
test('map atlas accepts a single declared animated decoration layer',()=>{
 const plan=animatedMapSprite(atlasObject,{groups:[atlasGroup]});
 assert.deepEqual(plan,{path:atlasLayer.assets[0],atlas:{frameWidth:'68',frameHeight:'48',numFrames:'30'}});
 assert.equal(animatedMapSprite({...atlasObject,direction:1},{groups:[atlasGroup]}),null);
 assert.ok(animatedMapSprite({...atlasObject,direction:1},{groups:[{...atlasGroup,direction:'ALL'}]}));
});
test('map atlas rejects multi-layer, construction, ambiguous and unrelated metadata',()=>{
 for(const patch of [{constructionState:0},{targetBuildingName:'x'},{className:'Business'},{state:'open'}])assert.equal(animatedMapSprite({...atlasObject,...patch},{groups:[atlasGroup]}),null);
 assert.equal(animatedMapSprite(atlasObject,{groups:[atlasGroup,atlasGroup]}),null);
 assert.equal(animatedMapSprite(atlasObject,{groups:[{...atlasGroup,layers:[atlasLayer,atlasLayer]}]}),null);
});
test('map atlas rejects malformed and excessive frame metadata',()=>{
 for(const patch of [{numFrames:'257'},{frameWidth:'0'},{frameHeight:'2049'},{numFrames:'6.5'},{assets:['assets/whale/icon.png']},{assets:['assets/../a.png']}])assert.equal(animatedMapSprite(atlasObject,{groups:[{...atlasGroup,layers:[{...atlasLayer,...patch}]}]}),null);
});
test('map frames crop to one cell and wrap at the provisional clock',()=>{
 const plan=animatedMapSprite(atlasObject,{groups:[atlasGroup]}),bitmap={width:408,height:240};
 assert.deepEqual(mapSpriteFrame(plan,bitmap,0),{x:0,y:0,width:68,height:48});
 assert.deepEqual(mapSpriteFrame(plan,bitmap,1000),{x:0,y:48,width:68,height:48});
 assert.deepEqual(mapSpriteFrame(plan,bitmap,5000),{x:0,y:0,width:68,height:48});
 assert.equal(mapSpriteFrame(plan,{width:409,height:240},0),null);
 assert.deepEqual(mapSpriteFrame({path:'assets/a.png'},bitmap,0),{x:0,y:0,width:408,height:240});
});


test('archive whole decimal atlas dimensions are accepted without rounding fractional cells',()=>{
 assert.deepEqual(atlasGrid(1236,650,{frameWidth:'206.0',frameHeight:'130.0',numFrames:'30.0'}),{fw:206,fh:130,count:30,columns:6});
 for(const v of ['206.5','0','1e2',' 206','-206','Infinity'])assert.equal(atlasGrid(1236,650,{frameWidth:v,frameHeight:'130',numFrames:'30'}),null);
 const plan=animatedMapSprite(atlasObject,{groups:[{...atlasGroup,layers:[{...atlasLayer,frameWidth:'68.0',frameHeight:'48.0'}]}]});
 assert.ok(plan);
});
test('historical atlas FPS includes fractional and high declared rates',()=>{
 for(const [raw,value] of [['0.5',.5],['9.0',9],['18',18],['45.0',45],['49',49]])assert.equal(declaredAtlasFps(raw),value);
 for(const raw of [null,'0','61','NaN',' 9','9e0','-1'])assert.equal(declaredAtlasFps(raw),null);
 assert.equal(atlasPlaybackFrame(0,2000,.5,30),1);
 assert.equal(atlasPlaybackFrame(0,1000,18,30),18);
 assert.equal(atlasPlaybackFrame(0,1000,49,60),49);
});
test('phase-specific assets are not used as unconditional city sprites',()=>{
 assert.equal(staticMapSprite(object,{groups:[{...group,phase:'contract'}]}),null);
 assert.equal(animatedMapSprite(atlasObject,{groups:[{...atlasGroup,phase:'contract'}]}),null);
});


test('map uses declared atlas clock, retaining six FPS fallback for absent or invalid metadata',()=>{
 const plan=animatedMapSprite(atlasObject,{groups:[{...atlasGroup,layers:[{...atlasLayer,fps:'18'}]}]});
 const bitmap={width:408,height:240};
 assert.equal(plan.fps,18);
 assert.deepEqual(mapSpriteFrame(plan,bitmap,1000),{x:0,y:144,width:68,height:48});
 assert.deepEqual(mapSpriteFrame(plan,bitmap,5000),{x:0,y:0,width:68,height:48});
 for(const fps of [null,'0','bad','61']){
   const fallback=animatedMapSprite(atlasObject,{groups:[{...atlasGroup,layers:[{...atlasLayer,fps}]}]});
   assert.deepEqual(mapSpriteFrame(fallback,bitmap,1000),{x:0,y:48,width:68,height:48});
 }
});
test('map clock handles fractional historical rates',()=>{
 const plan=animatedMapSprite(atlasObject,{groups:[{...atlasGroup,layers:[{...atlasLayer,fps:'0.5'}]}]});
 assert.deepEqual(mapSpriteFrame(plan,{width:408,height:240},2000),{x:68,y:0,width:68,height:48});
});
test('audited original PNG aliases are accepted but generic replacements remain rejected',()=>{
 assert.equal(originalPngResponse('image/png','audited-archive-alias'),true);
 assert.equal(originalPngResponse('image/png','folder-alias'),false);
 assert.equal(originalPngResponse('text/html','audited-archive-alias'),false);
});


test('visible animation sampling skips unchanged frames and static sprites',()=>{
 const plan=animatedMapSprite(atlasObject,{groups:[{...atlasGroup,layers:[{...atlasLayer,fps:'0.5'}]}]});
 const bitmap={width:408,height:240},source=mapSpriteFrame(plan,bitmap,0);
 const entries=[{plan,bitmap,source}];
 assert.equal(visibleAnimationChanged(entries,1999),false);
 assert.equal(visibleAnimationChanged(entries,2000),true);
 assert.equal(visibleAnimationChanged(entries,60000),false);
 assert.equal(visibleAnimationChanged([],2000),false);
 assert.equal(visibleAnimationChanged([{plan:{path:'assets/a.png'},bitmap,source}],2000),false);
 assert.equal(visibleAnimationChanged([{plan,bitmap:null,source}],2000),false);
});
test('single cell animation does not trigger needless map redraws',()=>{
 const plan={path:'assets/a.png',atlas:{frameWidth:'10',frameHeight:'10',numFrames:'1'},fps:60};
 const bitmap={width:10,height:10};
 assert.equal(visibleAnimationChanged([{plan,bitmap,source:mapSpriteFrame(plan,bitmap,0)}],99999),false);
});


test('canvas budget preserves normal high DPI and bounds large screens',()=>{
 assert.deepEqual(canvasBudget(1000,500,2),{scale:2,width:2000,height:1000});
 for(const [w,h,r] of [[3840,2160,2],[7680,4320,3],[100000,20,2],[20,100000,2]]){
   const result=canvasBudget(w,h,r);assert.ok(result);assert.ok(result.width<=8192&&result.height<=8192);
   assert.ok(result.width*result.height<=8_000_000);assert.ok(result.scale<=2);
 }
 for(const args of [[0,100,1],[100,NaN,1],[100,100,0],[Infinity,100,1]])assert.equal(canvasBudget(...args),null);
});

test('special buildings may use an explicit single static atlas in the optional animated map',()=>{
 for(const className of ['Municipal','PowerStation','PartnerBuild']){
   const o={...atlasObject,className};
   const l={...atlasLayer,type:'building',offsetX:'0.0',offsetY:'0',hotX:'0',fps:'18'};
   const plan=animatedMapSprite(o,{groups:[{...atlasGroup,layers:[l]}]});
   assert.ok(plan);assert.equal(plan.fps,18);
   for(const patch of [{offsetX:'-10'},{hotY:'1'},{type:'overlay'},{assetRoles:[{name:'shadow'}]}])
      assert.equal(animatedMapSprite(o,{groups:[{...atlasGroup,layers:[{...l,...patch}]}]}),null);
   assert.equal(animatedMapSprite({...o,state:'open'},{groups:[atlasGroup]}),null);
 }
});
test('animation sampling keys distinguish dimensions, grid and declared clocks',()=>{
 const plan=animatedMapSprite(atlasObject,{groups:[atlasGroup]}),bitmap={width:408,height:240};
 assert.equal(animationSampleKey(plan,bitmap),animationSampleKey({...plan},bitmap));
 assert.notEqual(animationSampleKey(plan,bitmap),animationSampleKey({...plan,fps:18},bitmap));
 assert.notEqual(animationSampleKey(plan,bitmap),animationSampleKey(plan,{width:408,height:288}));
 assert.notEqual(animationSampleKey(plan,bitmap),animationSampleKey({...plan,atlas:{...plan.atlas,numFrames:'12'}},bitmap));
 assert.equal(animationSampleKey(plan,null),null);
 assert.equal(animationSampleKey({path:'assets/a.png'},bitmap),null);
});

test('park map uses only surviving original SE reference and labels approximate levels',()=>{
 const park={itemName:'mun_national_park_hq_1',className:'Municipal',state:'planted',direction:1};
 const path='assets/municipals/mun_national_park_hq/mun_national_park_hq_lv1_SE.png';
 assert.deepEqual(parkMapSprite(park),{path,approximate:false});
 assert.deepEqual(parkMapSprite({...park,direction:0}),{path,approximate:true});
 for(const stage of [2,3,4])assert.deepEqual(parkMapSprite({...park,itemName:'mun_national_park_hq_'+stage}),{path,approximate:true});
 for(const patch of [{itemName:'mun_national_park_hq_5'},{direction:2},{className:'Business'},{targetBuildingName:'park'},{constructionState:0},{state:'open'},{contractName:'other'}])
    assert.equal(parkMapSprite({...park,...patch}),null);
});
