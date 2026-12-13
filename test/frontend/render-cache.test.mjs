import test from 'node:test';
import assert from 'node:assert/strict';
import {buildRenderCache,cachedRenderSource} from '../../CityVilleDotnet.Api/wwwroot/native/render-cache.mjs';
import {footprintCorners,terrainPlan} from '../../CityVilleDotnet.Api/wwwroot/native/iso-core.mjs';
const view={x:100,y:100,zoom:1};
const make=(id,x,y,kind='decoration')=>({id,x,y,z:0,className:kind,footprintWidth:1,footprintHeight:1});
const cache=(objects,plans=new Map(),bitmaps=new Map(),v=view)=>buildRenderCache(objects,new Map(objects.map(o=>[o.id,footprintCorners(o)])),terrainPlan([{x:0,y:0,width:3,height:3}]),v,200,200,plans,bitmaps);
test('cache excludes offscreen entries, preserves painter order and visible terrain',()=>{
 const objects=[make(1,0,0,'road'),make(2,100,100),make(3,1,1,'business')];
 const result=cache(objects);
 assert.deepEqual(result.entries.map(e=>e.object.id),[1,3]);
 assert.equal(result.entries[0].road,true);
 assert.equal(result.entries[1].fill,'#75a8d1');
 assert.equal(result.terrainPolygons.length,1);
 assert.equal(objects.length,3);
});
test('tall loaded sprites are retained even when their ground is outside viewport',()=>{
 const o=make(1,10,10),plans=new Map([[1,{path:'assets/a.png'}]]),bitmaps=new Map([['assets/a.png',{bitmap:{width:100,height:400}}]]);
 assert.equal(cache([o]).entries.length,0);
 const entry=cache([o],plans,bitmaps).entries[0];
 assert.ok(entry.rect);assert.equal(entry.animated,false);
 assert.equal(cachedRenderSource(entry,500,new Map()),entry.source);
});
test('shared animated frames reuse one source per draw, with distinct clocks separated',()=>{
 const objects=[make(1,0,0),make(2,1,1),make(3,2,2)];
 const atlas={frameWidth:'20',frameHeight:'20',numFrames:'4'};
 const plan={path:'assets/a.png',atlas,fps:6};
 const plans=new Map([[1,plan],[2,{...plan}],[3,{...plan,fps:12}]]);
 const bitmaps=new Map([[plan.path,{bitmap:{width:80,height:20}}]]);
 const result=cache(objects,plans,bitmaps),frames=new Map();
 assert.equal(result.entries.length,3);
 assert.ok(result.entries.every(e=>e.animated));
 const first=cachedRenderSource(result.entries[0],200,frames);
 assert.equal(first,cachedRenderSource(result.entries[1],200,frames));
 assert.notEqual(first.x,cachedRenderSource(result.entries[2],200,frames).x);
 assert.equal(frames.size,2);
 assert.equal(cachedRenderSource(result.entries[0],400,new Map()).x,40);
});
test('invalid atlas falls back to schematic and invalid viewport has no entries',()=>{
 const o=make(1,0,0),plan={path:'assets/a.png',atlas:{frameWidth:'13',frameHeight:'20',numFrames:'4'}};
 const result=cache([o],new Map([[1,plan]]),new Map([[plan.path,{bitmap:{width:80,height:20}}]]));
 assert.equal(result.entries[0].rect,null);
 assert.equal(cachedRenderSource(result.entries[0],0,new Map()),null);
 assert.deepEqual(cache([o],new Map(),new Map(),{...view,zoom:NaN}),{entries:[],terrainPolygons:[]});
});
test('rebuilding after pan or sprite eviction does not retain stale bitmap',()=>{
 const o=make(1,0,0),plan={path:'assets/a.png'},plans=new Map([[1,plan]]);
 assert.ok(cache([o],plans,new Map([[plan.path,{bitmap:{width:80,height:20}}]])).entries[0].bitmap);
 assert.equal(cache([o],plans).entries[0].bitmap,undefined);
 assert.equal(cache([o],plans,new Map(),{x:-2000,y:-2000,zoom:1}).entries.length,0);
});
