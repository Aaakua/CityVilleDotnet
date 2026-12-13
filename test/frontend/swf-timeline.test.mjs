import test from 'node:test';import assert from 'node:assert/strict';
import {validateMetadata,sampleTimeline,frameAtTime,createTimelineSampler} from '../../CityVilleDotnet.Api/wwwroot/native/swf-timeline.mjs';
const mat=(x,y=0)=>({scaleX:1,scaleY:1,rotateSkew0:0,rotateSkew1:0,translateTwips:[x,y]});
const p=(frame,depth,id,extra={})=>({frame,type:'PlaceObject2',depth,move:false,characterId:id,...extra});
const sample=events=>({symbolId:0,observedFrames:5,events});
test('frame clock loops or clamps',()=>{assert.equal(frameAtTime(1000,60,60),0);assert.equal(frameAtTime(1000,60,60,false),59);assert.equal(frameAtTime(500,60,60),30);assert.throws(()=>frameAtTime(-1,60,60));});
test('placement layers are sorted and move retains character',()=>{const t=sample([p(0,3,8),p(0,1,2,{matrix:mat(419,62)}),{frame:1,type:'PlaceObject2',depth:1,move:true,matrix:mat(402,62)}]);const s=sampleTimeline(t,1);assert.deepEqual(s.layers.map(x=>x.characterId),[2,8]);assert.deepEqual(s.layers[0].matrix.translatePx,[20.1,3.1]);assert.deepEqual(sampleTimeline(t,0).layers[0].matrix.translatePx,[20.95,3.1]);});
test('move replacement retains other fields; fresh placement resets',()=>{const t=sample([p(0,1,2,{matrix:mat(20),name:'old'}),{frame:1,type:'PlaceObject2',depth:1,move:true,characterId:5},p(2,1,7)]);assert.equal(sampleTimeline(t,1).layers[0].name,'old');assert.equal(sampleTimeline(t,1).layers[0].characterId,5);assert.deepEqual(sampleTimeline(t,2).layers[0].matrix.translatePx,[0,0]);assert.equal(sampleTimeline(t,2).layers[0].name,undefined);});
test('removal, masks and color transform retained accurately',()=>{const color={multiply256:[256,128,256,256],add:[0,0,0,0]};const t=sample([p(0,1,2,{clipDepth:4,colorTransform:color}),p(0,2,3),{frame:1,type:'RemoveObject',depth:2,characterId:99},{frame:2,type:'RemoveObject2',depth:2}]);assert.equal(sampleTimeline(t,1).layers.length,2);assert.equal(sampleTimeline(t,1).warnings.length,1);assert.deepEqual(sampleTimeline(t,2).layers[0].colorTransform,color);assert.equal(sampleTimeline(t,2).layers[0].clipDepth,4);assert.equal(sampleTimeline(t,2).layers.length,1);});
test('labels, missing move, unparsed tail and invalid metadata',()=>{const t=sample([{frame:0,type:'FrameLabel',label:'start'},{frame:0,type:'PlaceObject2',depth:1,move:true},p(1,1,7,{unparsedTailBytes:4})]);assert.deepEqual(sampleTimeline(t,1).labels,[{frame:0,label:'start'}]);assert.equal(sampleTimeline(t,1).warnings.length,2);assert.throws(()=>sampleTimeline(t,5));assert.throws(()=>sampleTimeline(sample([p(1,1,1),p(0,2,2)]),2));assert.throws(()=>validateMetadata({schemaVersion:2}));assert.throws(()=>validateMetadata({schemaVersion:1,fps:60,timelines:[t,t]}));assert.equal(validateMetadata({schemaVersion:1,fps:60,timelines:[t]}).timelines[0],t);});


const imported=events=>({schemaVersion:1,fps:24,timelines:[sample(events)]});
test('import rejects null timeline and event records',()=>{
    assert.throws(()=>validateMetadata({schemaVersion:1,fps:24,timelines:[null]}),/Invalid timeline/);
    assert.throws(()=>validateMetadata(imported([null])),/timeline event/);
});
test('import validates chronology even after the initial frame',()=>{
    assert.throws(()=>validateMetadata(imported([p(0,1,1),p(4,1,2),p(3,2,3)])),/unordered/);
    assert.throws(()=>validateMetadata(imported([p(6,1,1)])),/timeline event/);
});
test('import rejects unsupported tags, bad depths and malformed labels',()=>{
    assert.throws(()=>validateMetadata(imported([{frame:4,type:'Unknown',depth:1}])),/Unsupported/);
    assert.throws(()=>validateMetadata(imported([p(4,0,1)])),/depth/);
    assert.throws(()=>validateMetadata(imported([{frame:4,type:'FrameLabel',label:null}])),/label/);
});
test('import validates future placement matrices, colors and identifiers',()=>{
    assert.throws(()=>validateMetadata(imported([p(4,1,1,{matrix:{}})])),/matrix/);
    assert.throws(()=>validateMetadata(imported([p(4,1,1,{colorTransform:{}})])),/color/);
    assert.throws(()=>validateMetadata(imported([p(4,1,0)])),/character ID/);
    assert.throws(()=>validateMetadata(imported([p(4,1,1,{move:null})])),/move flag/);
    assert.throws(()=>validateMetadata(imported([{frame:4,type:'RemoveObject',depth:1}])),/removal character ID/);
});
test('valid trailing events and incomplete placements retain prior sampling semantics',()=>{
    const t=sample([p(0,1,1),{frame:1,type:'PlaceObject2',depth:2,move:true},{frame:5,type:'FrameLabel',label:'trailing'}]);
    assert.equal(validateMetadata({schemaVersion:1,fps:24,timelines:[t]}).timelines[0],t);
    assert.equal(sampleTimeline(t,4).warnings.length,1);
    assert.equal(sampleTimeline(t,4).labels.length,0);
});


test('incremental playback matches independent samples after seeking and looping',()=>{
 const t=sample([p(0,2,5,{matrix:mat(20)}),{frame:0,type:'FrameLabel',label:'start'},
   p(1,1,3),{frame:2,type:'RemoveObject2',depth:1},{frame:3,type:'PlaceObject2',depth:2,move:true,matrix:mat(80)},
   {frame:4,type:'RemoveObject2',depth:99}]);
 const evaluate=createTimelineSampler(t);
 for(const frame of [0,1,1,4,0,3,2,4])assert.deepEqual(evaluate(frame),sampleTimeline(t,frame));
});
test('returned frames are independent of sampler state',()=>{
 const t=sample([p(0,1,3,{matrix:mat(20),colorTransform:{multiply256:[256,256,256],add:[0,0,0]}}),
 {frame:0,type:'FrameLabel',label:'a'}]);
 const evaluate=createTimelineSampler(t),first=evaluate(0);
 first.layers[0].matrix.translatePx[0]=999;first.layers[0].colorTransform.add[0]=999;first.labels[0].label='changed';first.warnings.push('changed');
 assert.deepEqual(evaluate(1),sampleTimeline(t,1));
});
test('forward samples do not revisit previously processed events',()=>{
 let reads=0;
 const events=Array.from({length:4},(_,i)=>({...p(i,1,i+1),get frame(){reads++;return i;}}));
 const evaluate=createTimelineSampler(sample(events));
 evaluate(2);reads=0;evaluate(3);
 assert.equal(reads,1);
});
test('sampler rejects malformed metadata before playback and invalid seek',()=>{
 assert.throws(()=>createTimelineSampler(sample([null])),/timeline event/);
 const evaluate=createTimelineSampler(sample([]));assert.throws(()=>evaluate(-1),/Invalid frame/);assert.throws(()=>evaluate(5),/Invalid frame/);
});
