import test from 'node:test';import assert from 'node:assert/strict';
import {project,unproject,depthOrder,zoomAt,hitDiamond,validateSnapshot,footprintCorners,hitFootprint,fitCity,cityBounds,focusBounds,resizeView,dragResult,pickObject,indexVisualItems,restoreSelection,constructionProgress,infrastructureStatus,findCityObjects,focusObject,declaredRequirements,indexMaterialCounts,terrainPlan,visibleTerrainPolygon,buildObjectSearchIndex,searchObjectIndex,summarizeCityDiagnostics,powerClock,harvestClock} from '../../CityVilleDotnet.Api/wwwroot/native/iso-core.mjs';
test('projection origin and axes',()=>{assert.deepEqual(project(0,0),{x:0,y:0});assert.deepEqual(project(1,0),{x:32,y:16});assert.deepEqual(project(0,1),{x:-32,y:16});});
test('inverse supports negative coordinates and elevation',()=>{for(const p of [[2,8,0],[-9,4,3],[0,-1,4]]){const q=project(...p);assert.deepEqual(unproject(q.x,q.y,p[2]),{x:p[0],y:p[1]});}});
test('depth ordering deterministic and nonmutating',()=>{const a=[{id:2,x:3,y:1,z:0},{id:3,x:1,y:1,z:0},{id:1,x:3,y:1,z:0}];assert.deepEqual(depthOrder(a).map(o=>o.id),[3,1,2]);assert.equal(a[0].id,2);});
test('zoom anchors pointer and clamps',()=>{const v=zoomAt({x:10,y:20,zoom:1},2,100,100);assert.deepEqual(v,{zoom:2,x:-80,y:-60});assert.equal(zoomAt(v,100,0,0).zoom,2.5);assert.equal(zoomAt(v,.001,0,0).zoom,.01);});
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

test('large infrastructure fits inside the viewport without a forced minimum zoom',()=>{
 const points=[{x:-200000,y:-10000},{x:200000,y:10000}];
 const v=fitCity(points,1000,600);
 assert.ok(v.zoom<.01);
 for(const p of points){assert.ok(v.x+p.x*v.zoom>=31.999&&v.x+p.x*v.zoom<=968.001);assert.ok(v.y+p.y*v.zoom>=32&&v.y+p.y*v.zoom<=568);}
 assert.ok(zoomAt(v,1.2,500,300).zoom>v.zoom);
});
test('terrain focus excludes distant infrastructure and falls back without positive rectangles',()=>{
 const rect={x:0,y:0,width:10,height:10},o={x:1000,y:1000,z:0,footprintWidth:100,footprintHeight:1};
 const city={rects:[rect],objects:[o]};
 assert.deepEqual(focusBounds(city),cityBounds({rects:[rect],objects:[]}));
 assert.deepEqual(focusBounds({rects:[],objects:[o]}),cityBounds({rects:[],objects:[o]}));
 assert.deepEqual(focusBounds({rects:[{x:0,y:0,width:0,height:0}],objects:[o]}),cityBounds({rects:[{x:0,y:0,width:0,height:0}],objects:[o]}));
});
test('small viewport reduces padding and keeps fit positive',()=>{
 const v=fitCity([{x:-100,y:-100},{x:100,y:100}],20,12);
 assert.ok(v.zoom>0);assert.ok(v.x-100*v.zoom>=0&&v.y-100*v.zoom>=0);
});
test('large point sets avoid spreading arguments into Math.min/max',()=>{
 const points=Array.from({length:150000},(_,i)=>({x:i,y:0}));
 const v=fitCity(points,1000,600);assert.ok(Number.isFinite(v.zoom)&&v.zoom>0);
});
test('viewport resize retains the world point under the center',()=>{
 const v={x:100,y:200,zoom:.5};assert.deepEqual(resizeView(v,800,400,1000,600),{x:200,y:300,zoom:.5});assert.deepEqual(v,{x:100,y:200,zoom:.5});
});

test('pointer release uses final displacement even without a move event',()=>{
 const d={start:{x:10,y:10},view:{x:100,y:200,zoom:1},moved:false};
 assert.deepEqual(dragResult(d,{x:20,y:30}),{moved:true,view:{x:110,y:220,zoom:1}});
 assert.deepEqual(dragResult(d,{x:12,y:10}),{moved:false,view:d.view});
});
test('drag remains a drag after returning to the starting point',()=>{
 const d={start:{x:10,y:10},view:{x:100,y:200,zoom:1},moved:true};
 assert.deepEqual(dragResult(d,{x:10,y:10}),{moved:true,view:d.view});
});
test('picking visits topmost object first and does not reorder source',()=>{
 const objects=[{id:1,x:0,y:0,z:0},{id:2,x:0,y:0,z:0}],view={x:100,y:200,zoom:1};
 assert.equal(pickObject(objects,view,100,200)?.id,2);
 assert.equal(pickObject(objects,view,900,900),null);
 assert.deepEqual(objects.map(x=>x.id),[1,2]);
});
test('picking honors full footprint and camera zoom',()=>{
 const objects=[{id:1,x:2,y:2,z:0,footprintWidth:3,footprintHeight:3}],view={x:100,y:200,zoom:2};
 const p=project(4,4);
 assert.equal(pickObject(objects,view,100+2*p.x,200+2*p.y)?.id,1);
});

test('optional visual metadata preserves valid ordered layers',()=>{
 const item={name:'house',groups:[{name:'static',layers:[{assets:['assets/a.png']},{assets:['assets/b.png']}]}]};
 const index=indexVisualItems([item,null,{name:'house',groups:[]}]);
 assert.deepEqual(index.get('house'),item);
 assert.equal(index.size,1);
});
test('malformed visual groups keep objects schematic instead of dropping individual layers',()=>{
 const index=indexVisualItems([{name:'house',groups:[{layers:[{assets:['assets/a.png']},null]}]},{name:'other',groups:null}]);
 assert.deepEqual(index.get('house').groups,[]);
 assert.deepEqual(index.get('other').groups,[]);
 assert.equal(indexVisualItems(null).size,0);
});
test('refresh keeps an unambiguous selected object with its updated metadata',()=>{
 const item={id:3,itemName:'upgraded'};
 assert.equal(restoreSelection([{id:1},item],3),item);
 assert.equal(restoreSelection([{id:1}],3),null);
 assert.equal(restoreSelection([item,{id:3}],3),null);
 assert.equal(restoreSelection([item],null),null);
});

test('construction progress keeps the actual saved target and count',()=>{
 assert.deepEqual(constructionProgress({targetBuildingName:'power_station',finishedBuilds:3,requiredStages:5}),{target:'power_station',valid:true,completed:3,required:5,atGate:false});
});
test('completed construction stages are not a claim that the material gate is satisfied',()=>{
 assert.deepEqual(constructionProgress({targetBuildingName:'bridge',finishedBuilds:5,requiredStages:5}),{target:'bridge',valid:true,completed:5,required:5,atGate:true});
});
test('missing and inconsistent construction counters are not guessed',()=>{
 for(const pair of [[null,5],[1,null],[-1,5],[6,5],[1,0],[1.5,5]])assert.deepEqual(constructionProgress({targetBuildingName:'airport',finishedBuilds:pair[0],requiredStages:pair[1]}),{target:'airport',valid:false});
 assert.equal(constructionProgress({itemName:'house'}),null);
});

test('power infrastructure reports saved state, not calculated readiness',()=>{
 assert.deepEqual(infrastructureStatus({className:'PowerStation',streakLength:3,energyModifier:5,activationTime:123}),{valid:true,streakLength:3,energyModifier:5,recordedState:'active'});
 assert.deepEqual(infrastructureStatus({className:'PowerStation',streakLength:-2,energyModifier:0,inactiveTime:456}),{valid:true,streakLength:-2,energyModifier:0,recordedState:'inactive'});
 assert.deepEqual(infrastructureStatus({className:'PowerStation',streakLength:0,energyModifier:0}),{valid:true,streakLength:0,energyModifier:0,recordedState:'unknown'});
});
test('invalid saved infrastructure data is explicit',()=>{
 for(const patch of [{energyModifier:-1},{streakLength:1.5},{activationTime:-1},{activationTime:1,inactiveTime:2}])assert.deepEqual(infrastructureStatus({className:'PowerStation',streakLength:0,energyModifier:0,...patch}),{valid:false});
 assert.equal(infrastructureStatus({className:'Residence',streakLength:0,energyModifier:0}),null);
});

const navigatorObjects=[
 {id:3,itemName:'pow_dam',className:'PowerStation',x:10,y:12,z:0,streakLength:1,energyModifier:5},
 {id:1,itemName:'construction_3x3',targetBuildingName:'mun_airport',className:'ConstructionSite',finishedBuilds:2,requiredStages:5},
 {id:2,itemName:'mun_area51',className:'Municipal'},
 {id:4,itemName:'pow_windmill',className:'PowerStation',streakLength:0,energyModifier:0}
];
test('navigator finds target buildings and multiple case-insensitive search terms',()=>{
 assert.deepEqual(findCityObjects(navigatorObjects,'AIRPORT construction').items.map(o=>o.id),[1]);
 assert.deepEqual(findCityObjects(navigatorObjects,'pow_dam powerstation').items.map(o=>o.id),[3]);
});
test('navigator filters construction and infrastructure independently',()=>{
 assert.deepEqual(findCityObjects(navigatorObjects,'','construction').items.map(o=>o.id),[1]);
 assert.deepEqual(findCityObjects(navigatorObjects,'','infrastructure').items.map(o=>o.id),[3,4]);
});
test('navigator reports total, caps results and excludes duplicate IDs globally',()=>{
 assert.deepEqual(findCityObjects(navigatorObjects,'','all',2),{total:4,items:[navigatorObjects[1],navigatorObjects[2]]});
 assert.equal(findCityObjects([...navigatorObjects,{id:3,itemName:'other'}],'pow_dam').total,0);
 assert.equal(findCityObjects(navigatorObjects,'','unknown').total,0);
});
test('focusObject centers a distant object without modifying the city',()=>{
 const obj={id:1,x:1000,y:500,z:0,footprintWidth:3,footprintHeight:3};
 const v=focusObject(obj,800,400),center=project(1001.5,501.5);
 assert.ok(Math.abs(v.x+center.x*v.zoom-400)<1e-6);
 assert.ok(Math.abs(v.y+center.y*v.zoom-200)<1e-6);
 assert.equal(obj.x,1000);
});

test('declared requirements preserve references and distinguish gate types',()=>{
 const result=declaredRequirements({gates:[{name:'build',type:'composite',keys:[{name:'materials',amount:'1'}]},{name:'materials',type:'inventory',keys:[{name:'wood',amount:'12',removeAllOnComplete:'true'}]}],upgradeTarget:'station_2',upgradePrice:'50'});
 assert.deepEqual(result,{gates:[{title:'build · composite',keys:['materials · cantidad declarada 1']},{title:'materials · inventory',keys:['wood · cantidad declarada 12 · removeAllOnComplete=true']}],upgrade:'station_2 · cashcost=50'});
});
test('declared requirements do not invent unavailable quantities or gate types',()=>{
 assert.deepEqual(declaredRequirements({gates:[{name:'build',keys:[{name:'wood'},{name:'glass',amount:'invalid'},null]}]}),{gates:[{title:'build · ?',keys:['wood · cantidad declarada ?','glass · cantidad declarada invalid']}],upgrade:null});
 assert.equal(declaredRequirements({gates:null}),null);
 assert.equal(declaredRequirements(null),null);
});

test('saved material quantities show zero but never treat crew or composite references as inventory',()=>{
 const counts=indexMaterialCounts([{name:'wood',amount:0},{name:'staff',amount:99},{name:'materials',amount:5}]);
 const key=name=>({name,amount:'2'});
 const result=declaredRequirements({gates:[{name:'build',type:'composite',keys:[key('materials')]},{name:'materials',type:'inventory',keys:[key('wood'),key('glass')]},{name:'crew',type:'crew',keys:[key('staff')]}]},counts);
 assert.deepEqual(result.gates.map(g=>g.keys),[['materials · cantidad declarada 2'],['wood · cantidad declarada 2 · inventario guardado 0','glass · cantidad declarada 2 · inventario guardado ?'],['staff · cantidad declarada 2']]);
});
test('material counts reject negative, duplicate and noninteger quantities',()=>{
 const map=indexMaterialCounts([{name:'a',amount:2},{name:'a',amount:3},{name:'b',amount:-1},{name:'c',amount:1.2},{name:'d',amount:null}]);
 assert.deepEqual([...map],[['a',null],['b',null],['c',null],['d',null]]);
 assert.equal(indexMaterialCounts(null).size,0);
});


test('cached terrain projects the original corners and clips offscreen rectangles',()=>{
 const plan=terrainPlan([{x:0,y:0,width:4,height:4},{x:1000,y:1000,width:2,height:2}]);
 const view={x:200,y:100,zoom:1};
 assert.deepEqual(visibleTerrainPolygon(plan[0],view,400,300),plan[0].corners.map(p=>({x:p.x+200,y:p.y+100})));
 assert.equal(visibleTerrainPolygon(plan[1],view,400,300),null);
 assert.ok(visibleTerrainPolygon(plan[1],{x:200,y:-32000,zoom:1},400,300));
});
test('terrain edge strokes and camera scaling are preserved',()=>{
 const plan=terrainPlan([{x:0,y:0,width:1,height:1}])[0];
 assert.ok(visibleTerrainPolygon(plan,{x:-33,y:0,zoom:1},100,100));
 assert.equal(visibleTerrainPolygon(plan,{x:-34,y:0,zoom:1},100,100),null);
 assert.deepEqual(visibleTerrainPolygon(plan,{x:10,y:20,zoom:.5},100,100)[1],{x:26,y:28});
});
test('cached navigator matches existing results and retains only bounded matches',()=>{
 const index=buildObjectSearchIndex(navigatorObjects);
 for(const [query,category,limit] of [['','all',2],['AIRPORT','construction',1],['pow','infrastructure',10],['','unknown',2],['','all',0]])
  assert.deepEqual(searchObjectIndex(index,query,category,limit),findCityObjects(navigatorObjects,query,category,limit));
 assert.equal(searchObjectIndex(buildObjectSearchIndex([...navigatorObjects,{id:3,itemName:'other'}]),'pow_dam').total,0);
 const many=Array.from({length:1000},(_,id)=>({id,itemName:'road'}));
 const result=searchObjectIndex(buildObjectSearchIndex(many),'road','all',5);
 assert.equal(result.total,1000);assert.equal(result.items.length,5);
});
test('picking skips unnecessary footprint generation and retains fallback',()=>{
 const o={id:1,x:0,y:0,z:0,footprintWidth:0,footprintHeight:3};
 assert.equal(hitFootprint(o,{x:0,y:0,zoom:1},0,0),null);
 assert.equal(pickObject([o],{x:0,y:0,zoom:1},0,0),o);
});


test('diagnostic summary distinguishes incomplete, at gate and inconsistent construction',()=>{
 const objects=[
  {id:1,targetBuildingName:'bridge',finishedBuilds:1,requiredStages:2},
  {id:2,targetBuildingName:'airport',finishedBuilds:2,requiredStages:2},
  {id:3,targetBuildingName:'park',finishedBuilds:3,requiredStages:2}
 ];
 const result=summarizeCityDiagnostics(objects);
 assert.equal(result.construction,3);assert.equal(result.atGate,1);assert.equal(result.invalidConstruction,1);
 assert.deepEqual(findCityObjects(objects,'','inconsistent').items.map(o=>o.id),[3]);
});
test('diagnostic summary uses recorded energy only, excludes ambiguous and invalid rows',()=>{
 const station=(id,patch)=>({id,className:'PowerStation',streakLength:1,energyModifier:5,...patch});
 const objects=[station(1,{activationTime:10}),station(2,{inactiveTime:10}),station(3,{}),
  station(4,{energyModifier:-1}),station(5,{}),station(5,{energyModifier:100})];
 const result=summarizeCityDiagnostics(objects);
 assert.equal(result.infrastructure,4);assert.equal(result.invalidInfrastructure,1);
 assert.equal(result.recordedActive,1);assert.equal(result.recordedInactive,1);assert.equal(result.recordedUnknown,1);
 assert.equal(result.recordedEnergy,15);assert.equal(result.ambiguousObjects,2);
 assert.deepEqual(findCityObjects(objects,'','inconsistent').items.map(o=>o.id),[4]);
});
test('empty city has zero diagnostic counts and no inferred states',()=>{
 assert.ok(Object.values(summarizeCityDiagnostics([])).every(n=>n===0));
});

test('invalid snapshot rows and unsafe dimensions fail with the contract error',()=>{
 const valid={version:1,sizeX:36,sizeY:36,rects:[],objects:[{id:1,x:0,y:0,z:0,direction:0,itemName:'road'}]};
 for(const patch of [{objects:[null]},{objects:[{...valid.objects[0],itemName:''}]},{rects:[null]},
  {sizeX:-1},{sizeY:1.5},{rects:[{x:Number.MAX_SAFE_INTEGER,y:0,width:1,height:1}]}]){
  assert.throws(()=>validateSnapshot({...valid,...patch}),/Contrato de ciudad incompatible/);
 }
});
test('invalid camera input never moves or selects a city object',()=>{
 const v={x:10,y:20,zoom:1}, o={id:1,x:0,y:0,z:0};
 for(const factor of [0,-1,NaN,Infinity]) assert.equal(zoomAt(v,factor,0,0),v);
 assert.equal(zoomAt(v,2,NaN,0),v);
 assert.equal(hitDiamond(0,0,0,0,-1),false);
 assert.equal(hitFootprint({...o,footprintWidth:1,footprintHeight:1}, {...v,zoom:0},0,0),false);
 assert.equal(pickObject([o],v,NaN,0),null);
 assert.equal(pickObject([o],{...v,zoom:NaN},0,0),null);
 assert.equal(resizeView(v,800,400,NaN,600),v);
 const drag={start:{x:0,y:0},view:v,moved:false};
 assert.deepEqual(dragResult(drag,{x:NaN,y:0}),{moved:false,view:v});
});
test('unsafe footprint sums fall back without corrupting geometry',()=>{
 const o={x:Number.MAX_SAFE_INTEGER,y:0,z:0,footprintWidth:1,footprintHeight:1};
 assert.equal(footprintCorners(o),null);
 assert.equal(hitFootprint(o,{x:0,y:0,zoom:1},0,0),null);
});
test('fit ignores nonfinite points and protects invalid viewport and bounds',()=>{
 const valid=[{x:10,y:20},{x:30,y:40}];
 assert.deepEqual(fitCity([...valid,null,{x:NaN,y:1}],800,400),fitCity(valid,800,400));
 assert.deepEqual(fitCity(valid,NaN,400),{x:0,y:200,zoom:.65});
 assert.deepEqual(fitCity([{x:NaN,y:0}],800,400),{x:400,y:200,zoom:.65});
 assert.deepEqual(fitCity(valid,800,400,NaN),fitCity(valid,800,400));
 const plan=terrainPlan([{x:0,y:0,width:1,height:1}])[0];
 assert.equal(visibleTerrainPolygon(plan,{x:0,y:0,zoom:0},800,400),null);
});
test('picking refuses a duplicated ID rather than opening the wrong saved object',()=>{
 const a={id:1,x:0,y:0,z:0}, b={id:1,x:50,y:50,z:0};
 assert.equal(pickObject([a,b],{x:0,y:0,zoom:1},0,0),null);
 assert.equal(pickObject([a],{x:0,y:0,zoom:1},0,0),a);
});

test('whale nested gates preserve timing and distinguish material inventory from references',()=>{
 const item={gates:[{name:'build',type:'multigate',loadType:'dynamic',references:[{name:'time_unlock',amount:'1'},{name:'pre_upgrade',amount:'1'}]},
 {name:'time_unlock',type:'timed',time:'09/12/2012 00:00:00 PDT',cashCost:'10'},
 {name:'pre_upgrade',type:'inventory',dynamicTuning:'player_love',keys:[{name:'krill',amount:'20'}]}]};
 const result=declaredRequirements(item,indexMaterialCounts([{name:'krill',amount:19},{name:'pre_upgrade',amount:999}]));
 assert.equal(result.gates[0].title,'build · multigate · loadType=dynamic');
 assert.deepEqual(result.gates[0].keys,['Referencia a requisito: time_unlock · cantidad declarada 1','Referencia a requisito: pre_upgrade · cantidad declarada 1']);
 assert.match(result.gates[1].title,/Fecha XML=09\/12\/2012 00:00:00 PDT/);
 assert.match(result.gates[1].title,/cashCost=10/);
 assert.match(result.gates[2].title,/dynamicTuning=player_love/);
 assert.equal(result.gates[2].keys[0],'krill · cantidad declarada 20 · inventario guardado 19');
});
test('nested gate diagnostics reject assumptions about missing, ambiguous and self-references',()=>{
 const result=declaredRequirements({gates:[{name:'build',type:'multigate',references:[{name:'missing'},{name:'dup',amount:'1'},{name:'build',amount:'1'},{name:'dup',amount:'1'},{amount:'1'}]},
 {name:'dup'},{name:'dup'}]});
 const keys=result.gates[0].keys;
 assert.match(keys[0],/referencia ausente/);
 assert.match(keys[1],/referencia ambigua.*referencia repetida/);
 assert.match(keys[2],/autorreferencia/);
 assert.match(keys[4],/sin nombre/);
});

const powerRule={status:'declared',activeDuration:'43200',inactiveDuration:'86400',maxStreakLength:'7',consumableType:'goods',consumableQuantity:'600'};
const savedPower={className:'PowerStation',streakLength:1,energyModifier:1,activationTime:100,inactiveTime:null};
test('power clock estimates active boundary using server snapshot rather than browser time',()=>{
 const active=powerClock(savedPower,powerRule,43299);
 assert.equal(active.status,'active');assert.equal(active.remaining,1);assert.equal(active.quantity,600);
 const inactive=powerClock(savedPower,powerRule,43300);
 assert.equal(inactive.status,'inactive');assert.equal(inactive.periods,0);assert.equal(inactive.remaining,86401);
 assert.equal(savedPower.activationTime,100);
});
test('power clock observes strict inactive decay boundary and multiple missed periods',()=>{
 const inactive={...savedPower,activationTime:null,inactiveTime:100};
 assert.equal(powerClock(inactive,powerRule,86500).periods,0);
 assert.equal(powerClock(inactive,powerRule,86500).remaining,1);
 assert.equal(powerClock(inactive,powerRule,86501).periods,1);
 assert.equal(powerClock(inactive,powerRule,172901).periods,2);
});
test('power clock refuses unknown dates, malformed metadata and ambiguous declarations',()=>{
 assert.equal(powerClock(savedPower,powerRule,99).status,'future-timestamp');
 assert.equal(powerClock(savedPower,powerRule,null).status,'unknown');
 assert.equal(powerClock({...savedPower,inactiveTime:100},powerRule,100).status,'unknown');
 assert.equal(powerClock({...savedPower,activationTime:null},powerRule,100).status,'unrecorded');
 assert.equal(powerClock(savedPower,{...powerRule,activeDuration:'0'},100).status,'invalid');
 assert.equal(powerClock(savedPower,{...powerRule,consumableType:'unsupported'},100).status,'invalid');
 assert.equal(powerClock(savedPower,{status:'ambiguous'},100).status,'ambiguous');
 assert.equal(powerClock(savedPower,null,100),null);
});

import {indexMacros,inspectMacro} from '../../CityVilleDotnet.Api/wwwroot/native/macro-integrity.mjs';
test('macro integrity compares exact visible child names including construction targets',()=>{
 const objects=[{id:1,itemName:'a',parentMacroObjectId:'m'},{id:2,itemName:'site',targetBuildingName:'a',parentMacroObjectId:'m'},{id:3,itemName:'c',parentMacroObjectId:'m'}];
 const layout={status:'declared',children:[{itemName:'a'},{itemName:'a'},{itemName:'b'}]};
 const result=inspectMacro(indexMacros([{name:'m',childIds:[1,2,3]}],objects),'m',layout);
 assert.equal(result.children.length,3);
 assert.deepEqual(result.missingItems,[{item:'b',count:1}]);
 assert.deepEqual(result.extraItems,[{item:'c',count:1}]);
 assert.equal(objects[1].itemName,'site');
});
test('macro integrity reports ambiguous parents and children, duplicate and wrong links',()=>{
 const objects=[{id:1,parentMacroObjectId:'m'},{id:1,parentMacroObjectId:'m'},{id:2,parentMacroObjectId:'other'},{id:3,parentMacroObjectId:'m'}];
 const record={name:'m',childIds:[1,1,2,9,null]};
 const index=indexMacros([record],objects);
 const r=inspectMacro(index,'m',null);
 assert.deepEqual(r.duplicateIds,[1]);assert.deepEqual(r.ambiguousIds,[1]);
 assert.deepEqual(r.wrongParentIds,[2]);assert.deepEqual(r.missingIds,[9]);assert.deepEqual(r.invalidIds,[null]);assert.deepEqual(r.unlistedIds,[3]);
 assert.equal(r.comparable,false);
 assert.equal(inspectMacro(index,'absent',null).status,'missing-parent');
 assert.equal(inspectMacro(indexMacros([record,record],objects),'m',null).status,'ambiguous-parent');
});

const timedPark={className:'Municipal',state:'planted',plantTime:100000,harvestRule:{durationMs:999.999999504,energyCost:3,baseCoinYield:100}};
test('short harvest clock preserves milliseconds and exact declared cycle',()=>{
 const before=harvestClock(timedPark,100999);
 assert.equal(before.status,'growing');assert.ok(before.remainingMs>0&&before.remainingMs<1);
 const ready=harvestClock(timedPark,101000);
 assert.equal(ready.status,'estimated-ready');assert.equal(ready.remainingMs,0);
 assert.equal(ready.energyCost,3);assert.equal(ready.baseCoinYield,100);
 assert.equal(timedPark.state,'planted');assert.equal(timedPark.plantTime,100000);
});
test('harvest clock distinguishes saved grown, unknown, future and invalid metadata',()=>{
 assert.equal(harvestClock({...timedPark,state:'grown',plantTime:null},null).status,'recorded-grown');
 assert.equal(harvestClock({...timedPark,plantTime:null},101000).status,'unknown');
 assert.equal(harvestClock(timedPark,99999).status,'future-timestamp');
 assert.equal(harvestClock({...timedPark,harvestRule:{durationMs:0}},101000).status,'invalid');
 assert.equal(harvestClock({...timedPark,harvestRule:{durationMs:1000,energyCost:-1}},101000).status,'invalid');
 assert.equal(harvestClock({...timedPark,targetBuildingName:'park'},101000),null);
 assert.equal(harvestClock({...timedPark,className:'Business'},101000),null);
 assert.equal(harvestClock({...timedPark,state:'static'},101000),null);
});
