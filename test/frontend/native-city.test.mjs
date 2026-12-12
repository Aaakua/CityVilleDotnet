import test from 'node:test';import assert from 'node:assert/strict';
import {project,unproject,depthOrder,zoomAt,hitDiamond,validateSnapshot} from '../../CityVilleDotnet.Api/wwwroot/native/iso-core.mjs';
test('projection origin and axes',()=>{assert.deepEqual(project(0,0),{x:0,y:0});assert.deepEqual(project(1,0),{x:32,y:16});assert.deepEqual(project(0,1),{x:-32,y:16});});
test('inverse supports negative coordinates and elevation',()=>{for(const p of [[2,8,0],[-9,4,3],[0,-1,4]]){const q=project(...p);assert.deepEqual(unproject(q.x,q.y,p[2]),{x:p[0],y:p[1]});}});
test('depth ordering deterministic and nonmutating',()=>{const a=[{id:2,x:3,y:1,z:0},{id:3,x:1,y:1,z:0},{id:1,x:3,y:1,z:0}];assert.deepEqual(depthOrder(a).map(o=>o.id),[3,1,2]);assert.equal(a[0].id,2);});
test('zoom anchors pointer and clamps',()=>{const v=zoomAt({x:10,y:20,zoom:1},2,100,100);assert.deepEqual(v,{zoom:2,x:-80,y:-60});assert.equal(zoomAt(v,100,0,0).zoom,2.5);assert.equal(zoomAt(v,.001,0,0).zoom,.35);});
test('diamond hit testing',()=>{assert.equal(hitDiamond(0,0,0,0,1),true);assert.equal(hitDiamond(32,0,0,0,1),true);assert.equal(hitDiamond(20,12,0,0,1),false);});
test('version and geometry contract',()=>{const valid={version:1,sizeX:36,sizeY:36,rects:[],objects:[{id:1,x:0,y:0,z:0,direction:0,itemName:'road'}]};assert.equal(validateSnapshot(valid),valid);assert.throws(()=>validateSnapshot({...valid,version:2}));assert.throws(()=>validateSnapshot({...valid,objects:[{id:1,x:'0'}]}));});
