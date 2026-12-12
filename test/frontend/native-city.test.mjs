import test from 'node:test';import assert from 'node:assert/strict';
import {project,unproject,depthOrder,zoomAt,hitDiamond,validateSnapshot,footprintCorners,hitFootprint,fitCity,cityBounds} from '../../CityVilleDotnet.Api/wwwroot/native/iso-core.mjs';
test('projection origin and axes',()=>{assert.deepEqual(project(0,0),{x:0,y:0});assert.deepEqual(project(1,0),{x:32,y:16});assert.deepEqual(project(0,1),{x:-32,y:16});});
test('inverse supports negative coordinates and elevation',()=>{for(const p of [[2,8,0],[-9,4,3],[0,-1,4]]){const q=project(...p);assert.deepEqual(unproject(q.x,q.y,p[2]),{x:p[0],y:p[1]});}});
test('depth ordering deterministic and nonmutating',()=>{const a=[{id:2,x:3,y:1,z:0},{id:3,x:1,y:1,z:0},{id:1,x:3,y:1,z:0}];assert.deepEqual(depthOrder(a).map(o=>o.id),[3,1,2]);assert.equal(a[0].id,2);});
test('zoom anchors pointer and clamps',()=>{const v=zoomAt({x:10,y:20,zoom:1},2,100,100);assert.deepEqual(v,{zoom:2,x:-80,y:-60});assert.equal(zoomAt(v,100,0,0).zoom,2.5);assert.equal(zoomAt(v,.001,0,0).zoom,.35);});
test('diamond hit testing',()=>{assert.equal(hitDiamond(0,0,0,0,1),true);assert.equal(hitDiamond(32,0,0,0,1),true);assert.equal(hitDiamond(20,12,0,0,1),false);});
test('version and geometry contract',()=>{const valid={version:1,sizeX:36,sizeY:36,rects:[],objects:[{id:1,x:0,y:0,z:0,direction:0,itemName:'road'}]};assert.equal(validateSnapshot(valid),valid);assert.throws(()=>validateSnapshot({...valid,version:2}));assert.throws(()=>validateSnapshot({...valid,objects:[{id:1,x:'0'}]}));});

test('oriented domain footprint uses all four projected corners',()=>{
    const o={x:1,y:2,z:0,direction:1,footprintWidth:3,footprintHeight:2};
    assert.deepEqual(footprintCorners(o),[project(1,2),project(4,2),project(4,4),project(1,4)]);
    assert.equal(footprintCorners({...o,footprintWidth:null}),null);
});
test('footprint picking respects camera, elevation and full footprint',()=>{
    const o={x:1,y:2,z:3,footprintWidth:3,footprintHeight:2};
    const view={x:100,y:200,zoom:2};
    const p=project(3,3,3), q=project(5,3,3);
    assert.equal(hitFootprint(o,view,100+2*p.x,200+2*p.y),true);
    assert.equal(hitFootprint(o,view,100+2*q.x,200+2*q.y),false);
    assert.equal(hitFootprint({...o,footprintHeight:0},view,100,200),null);
});

test('fit includes remote footprints, map edges and centered camera',()=>{
 const city={rects:[{x:0,y:0,width:4,height:4}],objects:[{x:10,y:2,z:0,footprintWidth:3,footprintHeight:2}]};
 const points=cityBounds(city);assert.equal(points.length,8);
 const view=fitCity(points,1000,600);for(const p of points){assert.ok(view.x+p.x*view.zoom>=32&&view.x+p.x*view.zoom<=968);assert.ok(view.y+p.y*view.zoom>=32&&view.y+p.y*view.zoom<=568);}
 assert.deepEqual(fitCity([],100,100),{x:50,y:50,zoom:.65});
});
