import test from 'node:test';import assert from 'node:assert/strict';
import {compositionPlan,compositionFrame} from '../../CityVilleDotnet.Api/wwwroot/native/composition-preview.mjs';
const base={type:'base',assets:['assets/bases/base.png'],offsetX:'-1',offsetY:'43'};
const building={type:'building',assets:['assets/buildings/shop.png'],offsetX:'5',offsetY:'-5'};
const group={layers:[base,building]};
test('preserves XML order and negative offsets in a two-layer composition',()=>{
 const p=compositionPlan(group);assert.deepEqual(p.map(l=>l.path),[base.assets[0],building.assets[0]]);
 const frame=compositionFrame(p,[{width:160,height:60},{width:140,height:100}]);
 assert.equal(frame.width,160);assert.equal(frame.height,108);
 assert.deepEqual(frame.layers.map(l=>[l.x,l.y]),[[0,48],[6,0]]);
});
test('animated overlay uses its declared cell and clock',()=>{
 const p=compositionPlan({layers:[base,{...building,className:'AnimatedBitmap',numFrames:'4',frameWidth:'20.0',frameHeight:'10',fps:'2'}]});
 const f=compositionFrame(p,[{width:160,height:60},{width:40,height:20}],1000);
 assert.deepEqual(f.layers[1].cell,{x:0,y:10,width:20,height:10});
});
test('rejects unsupported shaders, anchors, roles, paths and offsets',()=>{
 for(const patch of [{className:'AnimatedShaderBitmap'},{hotX:'1'},{assetRoles:[{name:'mask'}]},{assets:['https://x/a.png']},{offsetX:'Infinity'},{offsetX:'4097'},{type:'unknown'},{numFrames:'4'}])
  assert.equal(compositionPlan({layers:[base,{...building,...patch}]}),null);
 assert.equal(compositionPlan({layers:[base]}),null);
 assert.equal(compositionPlan({layers:Array(9).fill(base)}),null);
});
test('rejects inconsistent atlas geometry and excessive composite bounds',()=>{
 const p=compositionPlan({layers:[base,{...building,className:'AnimatedBitmap',numFrames:'4',frameWidth:'20',frameHeight:'10'}]});
 assert.equal(compositionFrame(p,[{width:160,height:60},{width:41,height:20}]),null);
 assert.equal(compositionFrame(compositionPlan(group),[{width:8192,height:8192},{width:140,height:100}]),null);
 const far=compositionPlan({layers:[{...base,offsetX:'-4096'},{...building,offsetX:'4096'}]});
 assert.equal(compositionFrame(far,[{width:1,height:1},{width:1,height:1}]),null);
});
