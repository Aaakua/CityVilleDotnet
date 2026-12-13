// Preliminary isometric coordinate contract; exact legacy tile metrics still need parity testing.
export const TILE_WIDTH = 64, TILE_HEIGHT = 32;
export function project(x,y,z=0) {
    return {x:(x-y)*TILE_WIDTH/2, y:(x+y)*TILE_HEIGHT/2-z*TILE_HEIGHT};
}
export function unproject(x,y,z=0) {
    const h=(y+z*TILE_HEIGHT)/(TILE_HEIGHT/2), w=x/(TILE_WIDTH/2);
    return {x:(h+w)/2,y:(h-w)/2};
}
export function depthOrder(objects) {
    return [...objects].sort((a,b)=>(a.x+a.y)-(b.x+b.y)||a.z-b.z||a.id-b.id);
}
const finitePoint = p => p != null && Number.isFinite(p.x) && Number.isFinite(p.y);
const validView = v => finitePoint(v) && Number.isFinite(v.zoom) && v.zoom > 0;
const validSize = (w,h) => Number.isFinite(w) && Number.isFinite(h) && w > 0 && h > 0;
export function clampZoom(value, minimum=.01) {return Number.isFinite(value) ? Math.max(minimum,Math.min(2.5,value)) : minimum;}
export function zoomAt(view, factor, x,y) {
    if(!validView(view)||!Number.isFinite(factor)||factor<=0||![x,y].every(Number.isFinite))return view;
    const zoom=clampZoom(view.zoom*factor,Math.min(.01,view.zoom)), ratio=zoom/view.zoom;
    if(!Number.isFinite(ratio))return view;
    return {zoom,x:x-(x-view.x)*ratio,y:y-(y-view.y)*ratio};
}
export function hitDiamond(px,py,x,y,zoom) {
    if(![px,py,x,y,zoom].every(Number.isFinite)||zoom<=0)return false;
    return Math.abs(px-x)/(TILE_WIDTH*zoom/2)+Math.abs(py-y)/(TILE_HEIGHT*zoom/2)<=1;
}
export function validateSnapshot(value) {
    if (!value || value.version!==1 || !Array.isArray(value.objects)||!Array.isArray(value.rects) ||
        ![value.sizeX,value.sizeY].every(v=>Number.isSafeInteger(v)&&v>=0) ||
        !value.objects.every(o=>o&&[o.id,o.x,o.y,o.z,o.direction].every(Number.isSafeInteger)&&typeof o.itemName==='string'&&o.itemName.length>0) ||
        !value.rects.every(r=>r&&[r.x,r.y,r.width,r.height,r.x+r.width,r.y+r.height].every(Number.isSafeInteger)&&r.width>=0&&r.height>=0))
        throw new Error('Contrato de ciudad incompatible');
    return value;
}

// Domain size is already orientation-adjusted; never swap it a second time.
// World coordinate as near corner is provisional until historical renderer parity.
export function footprintCorners(o){
    const w=o.footprintWidth,h=o.footprintHeight;
    if(![w,h].every(v=>Number.isSafeInteger(v)&&v>0)||![o.x+w,o.y+h].every(Number.isSafeInteger))return null;
    return [[o.x,o.y],[o.x+w,o.y],[o.x+w,o.y+h],[o.x,o.y+h]].map(([x,y])=>project(x,y,o.z));
}
export function hitFootprint(o,view,px,py){
    if(!validView(view)||![px,py].every(Number.isFinite))return false;
    if(![o.footprintWidth,o.footprintHeight].every(v=>Number.isSafeInteger(v)&&v>0)||![o.x+o.footprintWidth,o.y+o.footprintHeight].every(Number.isSafeInteger))return null;
    const p=unproject((px-view.x)/view.zoom,(py-view.y)/view.zoom,o.z);
    return p.x>=o.x&&p.y>=o.y&&p.x<=o.x+o.footprintWidth&&p.y<=o.y+o.footprintHeight;
}

// Bounds are based on the current schematic projection, not original sprite bounds.
export function fitCity(points,width,height,padding=32){
    const fallback={x:Number.isFinite(width)?Math.max(0,width)/2:0,y:Number.isFinite(height)?Math.max(0,height)/2:0,zoom:.65};
    if(!Array.isArray(points)||!points.length||!validSize(width,height))return fallback;
    let minX=Infinity,maxX=-Infinity,minY=Infinity,maxY=-Infinity;
    for(const p of points){if(!finitePoint(p))continue;minX=Math.min(minX,p.x);maxX=Math.max(maxX,p.x);minY=Math.min(minY,p.y);maxY=Math.max(maxY,p.y);}
    if(![minX,maxX,minY,maxY,maxX-minX,maxY-minY].every(Number.isFinite))return fallback;
    const pad=Math.max(0,Math.min(Number.isFinite(padding)?padding:32,(width-1)/2,(height-1)/2));
    // Fitting must not impose a minimum zoom: distant infrastructure can exceed the viewport.
    const zoom=Math.min(.95,Math.max(1,width-2*pad)/Math.max(1,maxX-minX),Math.max(1,height-2*pad)/Math.max(1,maxY-minY));
    return {x:width/2-(minX/2+maxX/2)*zoom,y:height/2-(minY/2+maxY/2)*zoom,zoom};
}
// Cache projected terrain once per snapshot; clip only its schematic polygon,
// never infer the bounds of an original sprite from the ground footprint.
export function terrainPlan(rects){
    return rects.map(r=>{
        const corners=[project(r.x,r.y),project(r.x+r.width,r.y),project(r.x+r.width,r.y+r.height),project(r.x,r.y+r.height)];
        const xs=corners.map(p=>p.x),ys=corners.map(p=>p.y);
        return {corners,minX:Math.min(...xs),maxX:Math.max(...xs),minY:Math.min(...ys),maxY:Math.max(...ys)};
    });
}
export function visibleTerrainPolygon(plan,view,width,height){
    if(!validView(view)||!validSize(width,height))return null;
    if(view.x+plan.maxX*view.zoom < -1 || view.y+plan.maxY*view.zoom < -1 ||
       view.x+plan.minX*view.zoom > width+1 || view.y+plan.minY*view.zoom > height+1)return null;
    return plan.corners.map(p=>({x:view.x+p.x*view.zoom,y:view.y+p.y*view.zoom}));
}
export function cityBounds(city){
    return [...city.rects.flatMap(r=>[project(r.x,r.y),project(r.x+r.width,r.y),project(r.x+r.width,r.y+r.height),project(r.x,r.y+r.height)]),
        ...city.objects.flatMap(o=>footprintCorners(o)??[project(o.x,o.y,o.z)])];
}

// Focus purchased/map rectangles independently from distant infrastructure.
export function focusBounds(city){
    const rects=city.rects.filter(r=>r.width>0&&r.height>0);
    return rects.length?cityBounds({rects,objects:[]}):cityBounds(city);
}
// Preserve the world point under the viewport center across a resize.
export function resizeView(view,oldWidth,oldHeight,width,height){
    if(!validView(view)||!validSize(oldWidth,oldHeight)||!validSize(width,height))return view;
    return {...view,x:view.x+(width-oldWidth)/2,y:view.y+(height-oldHeight)/2};
}


// Pointer-up can arrive without a final pointer-move. Keep the drag threshold
// sticky once crossed, and use the final coordinates to avoid accidental picks.
export function dragResult(drag,point,threshold=4){
    if(!finitePoint(point)||!finitePoint(drag.start)||!validView(drag.view))return {moved:drag.moved,view:drag.view};
    const dx=point.x-drag.start.x,dy=point.y-drag.start.y;
    const moved=drag.moved||Math.hypot(dx,dy)>threshold;
    return {moved,view:moved?{...drag.view,x:drag.view.x+dx,y:drag.view.y+dy}:drag.view};
}
export function pickObject(objects,view,x,y){
    if(!validView(view)||![x,y].every(Number.isFinite))return null;
    for(let i=objects.length-1;i>=0;i--){
        const object=objects[i];
        let hit=hitFootprint(object,view,x,y);
        if(hit===null){const p=project(object.x,object.y,object.z);hit=hitDiamond(x,y,view.x+p.x*view.zoom,view.y+p.y*view.zoom,view.zoom);}
        if(hit)return restoreSelection(objects,object.id);
    }
    return null;
}


// Keep the valid city snapshot usable even when optional visual metadata is
// incomplete. Only structurally valid groups/layers enter the preview pipeline.
export function indexVisualItems(items){
    const result=new Map();
    if(!Array.isArray(items))return result;
    for(const item of items){
        if(!item||typeof item.name!=='string'||!item.name||result.has(item.name))continue;
        // Never turn an incomplete multi-layer image into an apparently valid
        // single-layer sprite by dropping malformed layers or orientations.
        const valid=Array.isArray(item.groups)&&item.groups.every(group=>group&&typeof group==='object'&&Array.isArray(group.layers)&&
            group.layers.every(layer=>layer&&typeof layer==='object'&&Array.isArray(layer.assets)&&layer.assets.every(path=>typeof path==='string')));
        const groups=valid?item.groups:[];
        result.set(item.name,{...item,groups});
    }
    return result;
}

export function restoreSelection(objects,id){
    if(id==null)return null;
    // An ambiguous ID must not select a potentially different saved object.
    let match=null;
    for(const object of objects){
        if(object.id!==id)continue;
        if(match!==null)return null;
        match=object;
    }
    return match;
}


// Never infer completion or grant rewards from an inconsistent saved counter.
export function constructionProgress(object){
    if(!object||typeof object.targetBuildingName!=='string'||!object.targetBuildingName)return null;
    const completed=object.finishedBuilds,required=object.requiredStages;
    if(!Number.isSafeInteger(completed)||!Number.isSafeInteger(required)||required<=0||completed<0||completed>required)
        return {target:object.targetBuildingName,valid:false};
    return {target:object.targetBuildingName,valid:true,completed,required,atGate:completed===required};
}


// Diagnostic only: do not infer live supply readiness without mechanic durations.
export function infrastructureStatus(object){
    if(!object)return null;
    const relevant=String(object.className).toLowerCase()==='powerstation'||object.activationTime!=null||
        object.inactiveTime!=null||Boolean(object.streakLength)||Boolean(object.energyModifier);
    if(!relevant)return null;
    const {streakLength,energyModifier,activationTime,inactiveTime}=object;
    const valid=Number.isSafeInteger(streakLength)&&Number.isSafeInteger(energyModifier)&&energyModifier>=0&&
        [activationTime,inactiveTime].every(v=>v==null||(Number.isSafeInteger(v)&&v>=0))&&
        !(activationTime!=null&&inactiveTime!=null);
    return valid?{valid:true,streakLength,energyModifier,recordedState:activationTime!=null?'active':inactiveTime!=null?'inactive':'unknown'}:{valid:false};
}


// Estimate only from the saved timestamps and explicit XML load durations.
// No currency, energy, quest progress or object state is changed here.
export function powerClock(object,rule,serverTime){
    if(!rule)return null;
    if(rule.status!=='declared')return {status:rule.status==='ambiguous'?'ambiguous':'invalid'};
    const number=v=>typeof v==='string'&&/^\d+$/.test(v)&&Number.isSafeInteger(Number(v))?Number(v):null;
    const active=number(rule.activeDuration),inactive=number(rule.inactiveDuration),cap=number(rule.maxStreakLength),quantity=number(rule.consumableQuantity);
    const metadata={active,inactive,cap,quantity,consumableType:rule.consumableType??null};
    if(active===null||active<=0||inactive===null||inactive<=0||cap===null||
        quantity===null||(quantity>0&&!['goods','premium_goods'].includes(rule.consumableType)))
        return {status:'invalid',...metadata};
    const saved=infrastructureStatus(object);
    if(!saved?.valid||!Number.isSafeInteger(serverTime)||serverTime<0||object.targetBuildingName)
        return {status:'unknown',...metadata};
    const {activationTime:a,inactiveTime:b}=object;
    if(a==null&&b==null)return {status:'unrecorded',...metadata};
    if((a??b)>serverTime)return {status:'future-timestamp',...metadata};
    const ended=a==null?b:a+active;
    if(!Number.isSafeInteger(ended))return {status:'invalid',...metadata};
    if(a!=null&&serverTime<ended)return {status:'active',remaining:ended-serverTime,...metadata};
    const elapsed=serverTime-ended;
    // Same strict inactive boundary as the server: decay starts one second
    // after each full interval, and no supply is implied by the estimate.
    const periods=Math.max(0,Math.floor((elapsed-1)/inactive));
    return {status:'inactive',periods,remaining:inactive-(elapsed===0?0:((elapsed-1)%inactive+1))+1,...metadata};
}

// Read-only estimate of a timed harvest; never grants a reward or changes a state.
export function harvestClock(object,serverTimeMs){
    const rule=object?.harvestRule;
    if(!rule||object.targetBuildingName||object.constructionState!=null||
       !['municipal','residence','plot'].includes(String(object.className).toLowerCase())||
       !['planted','grown'].includes(object.state))return null;
    const {durationMs,energyCost,baseCoinYield}=rule;
    if(!Number.isFinite(durationMs)||durationMs<=0||
       (energyCost!=null&&(!Number.isSafeInteger(energyCost)||energyCost<0))||
       (baseCoinYield!=null&&(!Number.isSafeInteger(baseCoinYield)||baseCoinYield<0)))return {status:'invalid'};
    const metadata={durationMs,energyCost,baseCoinYield};
    if(object.state==='grown')return {status:'recorded-grown',remainingMs:0,...metadata};
    const time=object.plantTime;
    if(!Number.isSafeInteger(serverTimeMs)||serverTimeMs<0||!Number.isFinite(time)||time<0)
        return {status:'unknown',...metadata};
    if(time>serverTimeMs)return {status:'future-timestamp',...metadata};
    const elapsed=serverTimeMs-time,remainingMs=Math.max(0,durationMs-elapsed);
    return {status:remainingMs>0?'growing':'estimated-ready',remainingMs,...metadata};
}

// Read-only navigator for special buildings and construction sites. Duplicate
// IDs are not selectable, even if only one of the duplicates matches a filter.
// Snapshot diagnostics only; no live readiness, corrections or write actions.
export function summarizeCityDiagnostics(objects){
    const ids=new Map();
    for(const object of objects)ids.set(object.id,(ids.get(object.id)??0)+1);
    const result={objects:objects.length,ambiguousObjects:0,construction:0,atGate:0,invalidConstruction:0,
        infrastructure:0,invalidInfrastructure:0,recordedActive:0,recordedInactive:0,recordedUnknown:0,recordedEnergy:0};
    for(const object of objects){
        if(ids.get(object.id)!==1){result.ambiguousObjects++;continue;}
        const construction=constructionProgress(object), infrastructure=infrastructureStatus(object);
        if(construction){result.construction++;if(!construction.valid)result.invalidConstruction++;else if(construction.atGate)result.atGate++;}
        if(infrastructure){
            result.infrastructure++;
            if(!infrastructure.valid){result.invalidInfrastructure++;continue;}
            if(infrastructure.recordedState==='active')result.recordedActive++;
            else if(infrastructure.recordedState==='inactive')result.recordedInactive++;
            else result.recordedUnknown++;
            result.recordedEnergy=Math.min(Number.MAX_SAFE_INTEGER,result.recordedEnergy+infrastructure.energyModifier);
        }
    }
    return result;
}
export function buildObjectSearchIndex(objects){
    const counts=new Map();
    for(const o of objects)counts.set(o.id,(counts.get(o.id)??0)+1);
    const entries=[];
    for(const o of objects){
        if(counts.get(o.id)!==1)continue;
        const construction=constructionProgress(o),infrastructure=infrastructureStatus(o);
        entries.push({object:o,construction:construction!==null,infrastructure:infrastructure!==null,
            inconsistent:construction?.valid===false||infrastructure?.valid===false,
            text:[o.id,o.itemName,o.effectiveItemName,o.targetBuildingName,o.className].filter(v=>v!=null).join(' ').toLowerCase()});
    }
    return entries.sort((a,b)=>a.object.id-b.object.id);
}
export function searchObjectIndex(index,query='',category='all',limit=200){
    if(!Number.isSafeInteger(limit)||limit<1||limit>500||!['all','construction','infrastructure','inconsistent'].includes(category))return {total:0,items:[]};
    const terms=String(query).trim().toLowerCase().split(/\s+/).filter(Boolean);
    const items=[];let total=0;
    for(const entry of index){
        if(category==='construction'&&!entry.construction || category==='infrastructure'&&!entry.infrastructure || category==='inconsistent'&&!entry.inconsistent)continue;
        if(!terms.every(term=>entry.text.includes(term)))continue;
        ++total;if(items.length<limit)items.push(entry.object);
    }
    return {total,items};
}
export function findCityObjects(objects,query='',category='all',limit=200){
    return searchObjectIndex(buildObjectSearchIndex(objects),query,category,limit);
}
export function focusObject(object,width,height){
    if(!object)return null;
    return fitCity(footprintCorners(object)??[project(object.x,object.y,object.z)],width,height,48);
}


// Display declared XML only. Composite references, coupons, crew and material
// gates are not interchangeable; never flatten or compute eligibility here.
export function indexMaterialCounts(entries){
    const counts=new Map();
    if(!Array.isArray(entries))return counts;
    for(const e of entries){
        if(!e||typeof e.name!=='string'||!e.name)continue;
        const amount=Number.isSafeInteger(e.amount)&&e.amount>=0?e.amount:null;
        counts.set(e.name,counts.has(e.name)?null:amount);
    }
    return counts;
}
function isMaterialGate(g){
    return g.type==null||g.type===''||['inventory','upgrade_inventory'].includes(g.type)||
        (g.type==='mechanic_inventory'&&g.data==='currentInventory');
}
export function declaredRequirements(item,materialCounts=null){
    if(!item)return null;
    const value=v=>typeof v==='string'&&v.length?v:'?';
    const raw=Array.isArray(item.gates)?item.gates.filter(g=>g&&typeof g==='object'):[];
    const names=new Map();
    for(const g of raw)if(typeof g.name==='string'&&g.name)names.set(g.name,(names.get(g.name)??0)+1);
    const gates=raw.map(g=>{
        const references=Array.isArray(g.references)?g.references.filter(r=>r&&typeof r==='object'):[];
        const counts=new Map();
        for(const r of references)counts.set(r.name,(counts.get(r.name)??0)+1);
        const keys=Array.isArray(g.keys)?g.keys.filter(k=>k&&typeof k==='object').map(k=>
            value(k.name)+' · cantidad declarada '+value(k.amount)+
            (typeof k.viral==='string'&&k.viral?' · viral='+k.viral:'')+
            (typeof k.keepOnComplete==='string'?' · keepOnComplete='+k.keepOnComplete:'')+
            (typeof k.removeAllOnComplete==='string'?' · removeAllOnComplete='+k.removeAllOnComplete:'')+
            (materialCounts instanceof Map&&isMaterialGate(g)?
                ' · inventario guardado '+(materialCounts.get(k.name)??'?'):'') ):[];
        for(const r of references){
            const n=names.get(r.name)??0;
            const notes=[];
            if(!r.name)notes.push('sin nombre');
            else if(n===0)notes.push('referencia ausente');
            else if(n>1)notes.push('referencia ambigua');
            if(r.name===g.name&&r.name)notes.push('autorreferencia');
            if(counts.get(r.name)>1)notes.push('referencia repetida');
            keys.push('Referencia a requisito: '+value(r.name)+' · cantidad declarada '+value(r.amount)+(notes.length?' · '+notes.join(' · '):''));
        }
        const extra=[['Fecha XML',g.time],['cashCost',g.cashCost],['dynamicTuning',g.dynamicTuning],['loadType',g.loadType]]
            .filter(([,v])=>typeof v==='string'&&v.length).map(([label,v])=>label+'='+v);
        return {title:value(g.name)+' · '+value(g.type)+(typeof g.data==='string'&&g.data?' · '+g.data:'')+
            (extra.length?' · '+extra.join(' · '):''),keys};
    });
    const upgrade=typeof item.upgradeTarget==='string'&&item.upgradeTarget?
        item.upgradeTarget+(typeof item.upgradePrice==='string'?' · cashcost='+item.upgradePrice:''):null;
    return gates.length||upgrade?{gates,upgrade}:null;
}
