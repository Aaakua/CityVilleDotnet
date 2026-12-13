import {districtSprite,mapPng,drawOrder,mapMetrics} from './district-sprites.mjs';
const metrics=mapMetrics();
let loadMs=0;
import {compositionPlan,compositionFrame} from './composition-preview.mjs';
import {indexMacros,inspectMacro} from './macro-integrity.mjs';
import {buildRenderCache,cachedRenderSource} from './render-cache.mjs';
import {localPng,atlasGrid,frameRect,previewFit,pngDimensions,staticMapSprite,staticMapRect,originalPngResponse,atlasPlaybackFrame,overlapsViewport,pointBounds,selectSpriteDemand,animatedMapSprite,mapSpriteFrame,declaredAtlasFps,visibleAnimationChanged,animationSampleKey,parkMapSprite,canvasBudget} from './sprite-preview.mjs';
import {project,depthOrder,zoomAt,hitDiamond,validateSnapshot,TILE_WIDTH,TILE_HEIGHT,footprintCorners,hitFootprint,fitCity,cityBounds,focusBounds,resizeView,dragResult,pickObject,indexVisualItems,restoreSelection,constructionProgress,infrastructureStatus,buildObjectSearchIndex,searchObjectIndex,summarizeCityDiagnostics,terrainPlan,visibleTerrainPolygon,focusObject,declaredRequirements,indexMaterialCounts,powerClock,harvestClock} from './iso-core.mjs';
const canvas=document.querySelector('#city'), ctx=canvas.getContext('2d');
const status=document.querySelector('#status'), selection=document.querySelector('#selection');
let visualItems=new Map(), previewSequence=0, atlasPlayer=null;
function clearAtlasPlayer(){atlasPlayer?.dispose();atlasPlayer=null;}
let terrain=[],objectIndex=[],materialCounts=new Map(),upgradeChains=new Map(),macroIndex=indexMacros([],[]);
let city=null, view={x:0,y:0,zoom:1}, selected=null, drag=null, objects=[], requestId=0, width=0,height=0;
let dpr=1, frame=0, snapshotController=null, previewController=null;
const geometry=new Map(), spritePlans=new Map(), sprites=new Map();
let spriteEnabled=false,animateSprites=false,spriteEpoch=0,spriteActive=0,spritePixels=0;
let animationTimer=0, animationStart=0, demandDirty=true, visibleAnimations=[];
let renderDirty=true,renderCache=null;
const spriteLimit=48,spritePixelLimit=8_000_000;
function resetSprites(){
    ++spriteEpoch;demandDirty=true;visibleAnimations=[];renderDirty=true;renderCache=null;
    for(const entry of sprites.values()){entry.controller?.abort();entry.bitmap?.close();}
    sprites.clear();spritePixels=0;
}
async function loadMapSprite(path){
    if(!spriteEnabled||sprites.has(path)||spriteActive>=3||sprites.size>=spriteLimit)return;
    const epoch=spriteEpoch,controller=new AbortController(),entry={controller};sprites.set(path,entry);++spriteActive;
    const timer=setTimeout(()=>controller.abort(),10000);
    let bitmap;
    try{
        const url=new URL(path,new URL('.',new URL(canvas.dataset.snapshotUrl,location.href)));
        if(!localPng(path)||url.origin!==location.origin)throw Error('Ruta no local');
        const response=await fetch(url,{credentials:'same-origin',cache:'no-store',redirect:'error',signal:controller.signal});
        entry.generated=response.headers.get('X-CityVille-Asset')==='generated-local';
        if(!response.ok||!mapPng(response.headers.get('content-type'),response.headers.get('X-CityVille-Asset'),originalPngResponse))throw Error('PNG no disponible');
        const limit=4*1024*1024;
        if(Number(response.headers.get('content-length'))>limit||!response.body)throw Error('PNG demasiado grande');
        const reader=response.body.getReader(),chunks=[];let size=0;
        try{for(;;){const {done,value}=await reader.read();if(done)break;size+=value.byteLength;if(size>limit){await reader.cancel();throw Error('PNG demasiado grande');}chunks.push(value);}}
        finally{reader.releaseLock();}
        const blob=new Blob(chunks,{type:'image/png'});
        const dimensions=pngDimensions(new Uint8Array(await blob.slice(0,33).arrayBuffer()));
        if(!dimensions||dimensions.width*dimensions.height>2_000_000)throw Error('Dimensiones no admitidas');
        bitmap=await createImageBitmap(blob);
        if(controller.signal.aborted||epoch!==spriteEpoch||!spriteEnabled||sprites.get(path)!==entry)return;
        if(bitmap.width!==dimensions.width||bitmap.height!==dimensions.height||spritePixels+bitmap.width*bitmap.height>spritePixelLimit)throw Error('Presupuesto de imágenes agotado');
        spritePixels+=bitmap.width*bitmap.height;entry.bitmap=bitmap;bitmap=null;demandDirty=true;
    }catch{ /* keep the schematic fallback; do not retry every frame */ }
    finally{clearTimeout(timer);bitmap?.close();entry.controller=null;--spriteActive;if(spriteEnabled)scheduleDraw();}
}
function refreshSpriteDemand(){
    const candidates=[];
    for(const o of objects){
        const plan=spritePlans.get(o.id);if(!plan)continue;
        const p=point(o.x,o.y,o.z);
        const bounds=geometry.get(o.id)?.map(q=>({x:view.x+q.x*view.zoom,y:view.y+q.y*view.zoom}))??[p];
        const footprint=pointBounds(bounds);
        const bitmap=sprites.get(plan.path)?.bitmap;
        const source=mapSpriteFrame(plan,bitmap,0);
        const rect=source?staticMapRect(bounds,source.width,source.height,view.zoom):null;
        if(!overlapsViewport(footprint,width,height,Math.max(64,256*view.zoom))&&!overlapsViewport(rect,width,height))continue;
        const distance=Math.hypot(p.x-width/2,p.y-height/2);
        candidates.push({path:plan.path,distance});
        if(plan.overlay)candidates.push({path:plan.overlay,distance:distance+1});
    }
    const wanted=selectSpriteDemand(candidates,spriteLimit), keep=new Set(wanted);
    for(const [path,entry] of sprites){
        if(keep.has(path))continue;
        entry.controller?.abort();
        if(entry.bitmap){spritePixels-=entry.bitmap.width*entry.bitmap.height;entry.bitmap.close();}
        sprites.delete(path);
    }
    for(const path of wanted)if(!sprites.has(path))void loadMapSprite(path);
}
function scheduleDraw(refresh=true){if(refresh){demandDirty=true;renderDirty=true;}if(!frame)frame=requestAnimationFrame(()=>{frame=0;draw();});}
function syncAnimationClock(){
    const active=spriteEnabled&&animateSprites&&!document.hidden&&visibleAnimations.length>0;
    if(active===Boolean(animationTimer))return;
    if(animationTimer){clearInterval(animationTimer);animationTimer=0;}
    if(active){animationStart=performance.now();animationTimer=setInterval(()=>{if(visibleAnimationChanged(visibleAnimations,Math.max(0,performance.now()-animationStart)))scheduleDraw(false);},1000/24);}
}
function rebuildSpritePlans(){
    resetSprites();spritePlans.clear();
    for(const o of objects){const item=visualItems.get(o.effectiveItemName??o.itemName);const plan=districtSprite(o)??staticMapSprite(o,item)??(animateSprites?animatedMapSprite(o,item):null)??parkMapSprite(o);if(plan)spritePlans.set(o.id,plan);}
}
const moneyFormatter=new Intl.NumberFormat('es-CO');
const money=n=>moneyFormatter.format(n);
function center(full=false){
    if(!city||width<=0||height<=0)return;
    view=fitCity(full?cityBounds(city):focusBounds(city),width,height);scheduleDraw();
}
function point(x,y,z=0){const p=project(x,y,z);return {x:view.x+p.x*view.zoom,y:view.y+p.y*view.zoom};}
function polygon(points,fill,stroke){ctx.beginPath();points.forEach((p,i)=>i?ctx.lineTo(p.x,p.y):ctx.moveTo(p.x,p.y));ctx.closePath();ctx.fillStyle=fill;ctx.fill();if(stroke){ctx.strokeStyle=stroke;ctx.stroke();}}
function diamond(p,fill,stroke){const w=TILE_WIDTH*view.zoom/2,h=TILE_HEIGHT*view.zoom/2;polygon([{x:p.x,y:p.y-h},{x:p.x+w,y:p.y},{x:p.x,y:p.y+h},{x:p.x-w,y:p.y}],fill,stroke);}
function draw(){
    const started=performance.now();let replacements=0;
    visibleAnimations=[];
    ctx.setTransform(dpr,0,0,dpr,0,0);ctx.clearRect(0,0,width,height);
    if(!city)return;
    if(spriteEnabled&&demandDirty){demandDirty=false;refreshSpriteDemand();}
    const elapsed=Math.max(0,performance.now()-animationStart);
    if(renderDirty||!renderCache){
        renderCache=buildRenderCache(objects,geometry,terrain,view,width,height,spriteEnabled?spritePlans:new Map(),sprites);
        if(spriteEnabled)renderCache.entries=drawOrder(renderCache.entries);
        renderDirty=false;
    }
    for(const corners of renderCache.terrainPolygons)polygon(corners,'#90bb69','#66954d');
    const frameSources=new Map(),sampledAnimations=new Set();
    for(const entry of renderCache.entries){
        const {object:o,p,corners,fill,plan,bitmap,rect}=entry;
        const source=cachedRenderSource(entry,elapsed,frameSources);
        if(rect&&source){
            if(entry.animated){
                const key=animationSampleKey(plan,bitmap);
                if(key!==null&&!sampledAnimations.has(key)){sampledAnimations.add(key);visibleAnimations.push({plan,bitmap,source});}
            }
            ctx.drawImage(bitmap,source.x,source.y,source.width,source.height,rect.x,rect.y,rect.width,rect.height);
            if(sprites.get(plan.path)?.generated)replacements++;
            const overlay=sprites.get(plan.overlay);
            if(overlay?.bitmap){
                const h=overlay.bitmap.height*view.zoom,w=overlay.bitmap.width*view.zoom;
                ctx.drawImage(overlay.bitmap,rect.x+(rect.width-w)/2,rect.y+rect.height-h,w,h);
                if(overlay.generated)replacements++;
            }
            if(plan.stage){
                ctx.save();ctx.fillStyle='#233847';ctx.font='bold 12px sans-serif';
                ctx.fillText('N'+plan.stage,rect.x,rect.y+12);ctx.restore();
                if(typeof o.signText==='string'){
                    const letters=Array.from(o.signText).slice(0,[0,1,3,5,7,10][plan.stage]);
                    ctx.save();ctx.font='bold '+Math.max(1,26*view.zoom)+'px sans-serif';
                    ctx.fillStyle='#fffdf0';ctx.strokeStyle='#59554e';ctx.lineWidth=2*view.zoom;
                    letters.forEach((c,i)=>{
                        const t=(i+1)/11, x=rect.x+rect.width*t;
                        const y=rect.y+rect.height*(0.16+0.74*(o.direction===0?t:1-t));
                        ctx.strokeText(c,x,y);ctx.fillText(c,x,y);
                    });ctx.restore();
                }
            }
            if(plan?.approximate){ctx.save();ctx.font='11px sans-serif';ctx.fillStyle='#fff';ctx.strokeStyle='#263238';ctx.lineWidth=3;ctx.strokeText('Ref. N1 SE',rect.x,rect.y+12);ctx.fillText('Ref. N1 SE',rect.x,rect.y+12);ctx.restore();}
            if(o.id===selected){if(corners){ctx.beginPath();corners.forEach((q,i)=>i?ctx.lineTo(q.x,q.y):ctx.moveTo(q.x,q.y));ctx.closePath();ctx.strokeStyle='#fff';ctx.stroke();}else diamond(p,'rgba(255,255,255,.15)','#fff');}
            continue;
        }
        if(corners)polygon(corners,fill,o.id===selected?'#fff':'#435e45');
        else diamond(p,fill,o.id===selected?'#fff':'#435e45');
        if(!entry.road){
            ctx.fillStyle='#fff';ctx.beginPath();ctx.arc(p.x,p.y-2,Math.max(2,4*view.zoom),0,Math.PI*2);ctx.fill();
        }
    }
    syncAnimationClock();
    const sample=metrics(started,performance.now()-started,spritePixels);
    document.querySelector('#render-metrics').textContent='Carga '+loadMs+' ms · Dibujo '+sample.drawMs+
        ' ms · FPS activos '+(sample.fps??'—')+' · Pico de imágenes '+sample.peakMiB+' MiB · Capas recreadas '+replacements;
}
function resize(){const r=canvas.getBoundingClientRect(),oldWidth=width,oldHeight=height,budget=canvasBudget(r.width,r.height,window.devicePixelRatio||1);if(!budget)return;
    if(width===r.width&&height===r.height&&dpr===budget.scale&&canvas.width===budget.width&&canvas.height===budget.height)return;
    width=r.width;height=r.height;dpr=budget.scale;canvas.width=budget.width;canvas.height=budget.height;
    if(city){if(oldWidth<=0||oldHeight<=0)center();else view=resizeView(view,oldWidth,oldHeight,width,height);}scheduleDraw();}
new ResizeObserver(resize).observe(canvas);
function refreshObjectNavigator(){
    const query=document.querySelector('#object-query'),category=document.querySelector('#object-category');
    const results=document.querySelector('#object-results'),focus=document.querySelector('#object-focus');
    const previous=results.value;
    const found=searchObjectIndex(objectIndex,query.value,category.value);
    results.replaceChildren();
    for(const o of found.items){
        const option=document.createElement('option');option.value=String(o.id);
        option.textContent='#'+o.id+' · '+(o.targetBuildingName??o.itemName)+' · '+o.state;results.append(option);
    }
    if(found.items.some(o=>String(o.id)===previous))results.value=previous;
    results.disabled=focus.disabled=found.items.length===0;
    document.querySelector('#object-search-status').textContent=found.total+' coincidencias'+(found.total>found.items.length?' · Mostrando las primeras '+found.items.length+'; filtra para ver otras':'');
}
function chooseObject(obj){
    selected=obj?.id??null;
    selection.textContent=obj?obj.itemName+' · '+obj.state+' · ('+obj.x+', '+obj.y+', '+obj.z+') · Dirección '+obj.direction:'Sin objeto seleccionado';
    inspectVisuals(obj);
}
async function load(){
    const loadStarted=performance.now();
    const id=++requestId;snapshotController?.abort();const controller=new AbortController();snapshotController=controller;
    const timeout=setTimeout(()=>controller.abort(),30000);status.textContent='Cargando ciudad…';
    try {
        const url=new URL(canvas.dataset.snapshotUrl,location.href);
        if(url.origin!==location.origin||!['http:','https:'].includes(url.protocol)||url.username||url.password)throw new Error('Ruta de ciudad no local');
        const r=await fetch(url,{credentials:'same-origin',cache:'no-store',redirect:'error',signal:controller.signal,headers:{Accept:'application/json'}});
        if(!r.ok||!r.headers.get('content-type')?.includes('application/json'))throw new Error('Sesión o datos no disponibles');
        const next=validateSnapshot(await r.json());if(id!==requestId)return;
        const firstLoad=city===null;
        const nextObjects=depthOrder(next.objects), nextVisuals=indexVisualItems(next.visualItems);
        const retained=restoreSelection(nextObjects,selected);
        city=next;objects=nextObjects;selected=retained?.id??null;geometry.clear();for(const o of objects)geometry.set(o.id,footprintCorners(o));
        terrain=terrainPlan(next.rects);macroIndex=indexMacros(next.savedMacros??[],objects);objectIndex=buildObjectSearchIndex(objects);materialCounts=indexMaterialCounts(next.materialCounts);
        upgradeChains=new Map((Array.isArray(next.upgradeChains)?next.upgradeChains:[]).filter(c=>c&&typeof c.root==='string'&&Array.isArray(c.steps)).map(c=>[c.root,c]));
        renderQuestDiagnostics(next.questDiagnostics);
        renderGovernorCampaign(next.governorCampaign);
        const d=summarizeCityDiagnostics(objects);
        document.querySelector('#city-diagnostics').textContent='Obras: '+d.construction+' · En puerta: '+d.atGate+' · Inconsistentes: '+d.invalidConstruction+
            ' · Infraestructura: '+d.infrastructure+' · Inconsistente: '+d.invalidInfrastructure+' · Activación registrada: '+d.recordedActive+
            ' · Inactividad registrada: '+d.recordedInactive+' · Sin registro: '+d.recordedUnknown+' · Suma de modificadores guardados válidos: '+d.recordedEnergy+
            ' · Objetos excluidos por ID ambiguo: '+d.ambiguousObjects;
        visualItems=nextVisuals;
        rebuildSpritePlans();
        inspectVisuals(retained);refreshObjectNavigator();
        document.querySelector('#city-name').textContent=city.cityName||'Mi ciudad';
        document.querySelector('#resources').textContent='Nivel '+city.level+'  ·  Monedas '+money(city.gold)+'  ·  CV Cash '+money(city.cash)+'  ·  Energía '+money(city.energy)+'  ·  Productos '+money(city.goods)+'  ·  Población '+money(city.population)+' / '+money(city.populationCap);
        selection.textContent=retained?retained.itemName+' · '+retained.state+' · ('+retained.x+', '+retained.y+', '+retained.z+') · Dirección '+retained.direction:'Selecciona un objeto para consultar su estado.';
        loadMs=Math.round(performance.now()-loadStarted);
        status.textContent=objects.length+' objetos guardados · Solo lectura';
        if(firstLoad)center();else scheduleDraw();
    } catch(e){if(id===requestId)status.textContent='Error: '+(e.name==='AbortError'?'Tiempo de espera agotado al cargar la ciudad':e.message);}
    finally{clearTimeout(timeout);if(snapshotController===controller)snapshotController=null;}
}
function attachAtlasPlayer(bitmap,grid,output,layer){
    const first=frameRect(grid,0), fit=previewFit(first.width,first.height);
    const thumb=document.createElement('canvas');thumb.width=fit.width;thumb.height=fit.height;thumb.className='sprite-preview';
    const context=thumb.getContext('2d');
    const controls=document.createElement('div');
    const play=document.createElement('button');play.type='button';play.textContent='Reproducir';play.disabled=grid.count===1;
    const seek=document.createElement('input');seek.type='range';seek.min='0';seek.max=String(grid.count-1);seek.step='1';seek.value='0';seek.setAttribute('aria-label','Fotograma del atlas');
    const fps=document.createElement('select');fps.setAttribute('aria-label','Velocidad de diagnóstico del atlas');
    const declared=declaredAtlasFps(layer.fps);
    for(const rate of [...new Set([6,12,24,...(declared===null?[]:[declared])])].sort((a,b)=>a-b)){
        const option=document.createElement('option');option.value=String(rate);option.textContent=rate+' FPS'+(rate===declared?' (XML)':'');fps.append(option);
    }
    fps.value=String(declared??12);
    const counter=document.createElement('span');counter.textContent='1 / '+grid.count;
    controls.append(play,seek,counter,fps);output.append(controls,thumb);
    let current=0, frameHandle=0, start=0, startedAt=0, disposed=false, playing=false;
    function render(index){
        if(disposed)return;
        const cell=frameRect(grid,index);if(!cell)return;
        context.clearRect(0,0,fit.width,fit.height);
        context.drawImage(bitmap,cell.x,cell.y,cell.width,cell.height,0,0,fit.width,fit.height);
        current=index;seek.value=String(index);counter.textContent=(index+1)+' / '+grid.count;
    }
    function pause(){
        playing=false;if(frameHandle)cancelAnimationFrame(frameHandle);frameHandle=0;play.textContent='Reproducir';
    }
    function tick(now){
        frameHandle=0;
        if(!playing||disposed)return;
        if(!output.isConnected||document.hidden||output.closest('details')?.open===false){pause();return;}
        const next=atlasPlaybackFrame(start,Math.max(0,now-startedAt),Number(fps.value),grid.count);
        if(next===null){pause();return;}
        if(next!==current)render(next);
        frameHandle=requestAnimationFrame(tick);
    }
    function resume(){
        if(disposed||grid.count<=1||document.hidden)return;
        pause();start=current;startedAt=performance.now();playing=true;play.textContent='Pausar';frameHandle=requestAnimationFrame(tick);
    }
    play.onclick=()=>playing?pause():resume();
    seek.oninput=()=>{pause();render(Number(seek.value));};
    fps.onchange=()=>{if(playing)resume();};
    render(0);
    return {pause,dispose(){if(disposed)return;pause();disposed=true;bitmap.close();play.disabled=true;seek.disabled=true;fps.disabled=true;}};
}
async function previewLayer(path,layer,output){
    if(!localPng(path))return;
    clearAtlasPlayer();
    const id=++previewSequence;previewController?.abort();const controller=new AbortController();previewController=controller;
    const timeout=setTimeout(()=>controller.abort(),15000);output.replaceChildren();output.textContent='Cargando recurso…';
    let bitmap;
    try {
        const base=new URL(canvas.dataset.snapshotUrl,location.href);
        const url=new URL(path,new URL('.',base));
        if(url.origin!==location.origin)throw new Error('Ruta no local');
        const response=await fetch(url,{credentials:'same-origin',cache:'no-store',redirect:'error',signal:controller.signal});
        const provenance=response.headers.get('X-CityVille-Asset');
        if(!response.ok||!originalPngResponse(response.headers.get('content-type'),provenance))throw new Error('PNG original no disponible'+(provenance?': '+provenance:''));
        const maxBytes=16*1024*1024;
        if(Number(response.headers.get('content-length'))>maxBytes||!response.body)throw new Error('Recurso demasiado grande');
        const reader=response.body.getReader(),chunks=[];let size=0;
        try{for(;;){const {done,value}=await reader.read();if(done)break;size+=value.byteLength;if(size>maxBytes){await reader.cancel();throw Error('Recurso demasiado grande');}chunks.push(value);}}
        finally{reader.releaseLock();}
        const blob=new Blob(chunks,{type:'image/png'});
        const dimensions=pngDimensions(new Uint8Array(await blob.slice(0,33).arrayBuffer()));
        if(!dimensions)throw new Error('Cabecera PNG inválida o dimensiones excesivas');
        bitmap=await createImageBitmap(blob);
        if(bitmap.width!==dimensions.width||bitmap.height!==dimensions.height)throw new Error('Dimensiones inconsistentes');
        if(id!==previewSequence||!output.isConnected)return;
        const fit=previewFit(bitmap.width,bitmap.height);
        if(!fit)throw new Error('Dimensiones inválidas');
        const surface=document.createElement('canvas');surface.width=fit.width;surface.height=fit.height;surface.className='sprite-preview';
        surface.getContext('2d').drawImage(bitmap,0,0,fit.width,fit.height);
        const note=document.createElement('p');note.textContent=bitmap.width+' × '+bitmap.height+' px · '+(provenance||'Sin cabecera de sustitución');
        output.replaceChildren(note,surface);
        if(layer.className==='AnimatedBitmap'){
            const grid=atlasGrid(bitmap.width,bitmap.height,layer);
            const meta=document.createElement('p');
            meta.textContent=grid?'Atlas compatible: '+grid.count+' fotogramas declarados; orden y velocidad provisionales.':'Atlas incompatible con las dimensiones declaradas.';
            output.append(meta);
            if(grid&&grid.count<=4096){
                atlasPlayer=attachAtlasPlayer(bitmap,grid,output,layer);bitmap=null;
            }else if(grid){meta.textContent+=' Supera el límite de reproducción de 4096 fotogramas.';}
        }
    }catch(e){if(id===previewSequence&&output.isConnected)output.textContent='No disponible: '+(e.name==='AbortError'?'Tiempo de espera agotado':e.message);}
    finally{clearTimeout(timeout);if(previewController===controller)previewController=null;bitmap?.close();}
}
async function previewComposition(plan,output){
    clearAtlasPlayer();
    const id=++previewSequence;previewController?.abort();const controller=new AbortController();previewController=controller;
    const timeout=setTimeout(()=>controller.abort(),20000);
    const images=[];let pixels=0,bytes=0;
    output.replaceChildren();output.textContent='Cargando capas originales…';
    try{
        for(const layer of plan){
            const url=new URL(layer.path,new URL('.',new URL(canvas.dataset.snapshotUrl,location.href)));
            if(url.origin!==location.origin||!localPng(layer.path))throw Error('Ruta no local');
            const response=await fetch(url,{credentials:'same-origin',cache:'no-store',redirect:'error',signal:controller.signal});
            if(!response.ok||!originalPngResponse(response.headers.get('content-type'),response.headers.get('X-CityVille-Asset'))||!response.body)throw Error('Capa original no disponible: '+layer.path);
            const reader=response.body.getReader(),chunks=[];let size=0;
            try{for(;;){const {done,value}=await reader.read();if(done)break;size+=value.byteLength;bytes+=value.byteLength;if(size>4*1024*1024||bytes>16*1024*1024){await reader.cancel();throw Error('Presupuesto de archivos superado');}chunks.push(value);}}
            finally{reader.releaseLock();}
            const blob=new Blob(chunks,{type:'image/png'}),d=pngDimensions(new Uint8Array(await blob.slice(0,33).arrayBuffer()));
            if(!d||d.width*d.height>2_000_000||pixels+d.width*d.height>8_000_000)throw Error('Presupuesto de imágenes superado');
            const bitmap=await createImageBitmap(blob);
            images.push(bitmap);pixels+=d.width*d.height;
            if(bitmap.width!==d.width||bitmap.height!==d.height)throw Error('Dimensiones inconsistentes');
            if(id!==previewSequence||controller.signal.aborted||!output.isConnected)return;
        }
        const first=compositionFrame(plan,images,0);
        if(!first)throw Error('Geometría de capas incompatible');
        const fit=previewFit(first.width,first.height,360),surface=document.createElement('canvas');
        surface.width=fit.width;surface.height=fit.height;surface.className='sprite-preview';
        const context=surface.getContext('2d'),scale=Math.min(fit.width/first.width,fit.height/first.height);
        const note=document.createElement('p');note.textContent='Composición diagnóstica · '+first.width+' × '+first.height+' px · orden XML y offsets; anclaje Flash no reproducido.';
        const play=document.createElement('button');play.type='button';play.textContent='Reproducir';play.disabled=!plan.some(l=>l.atlas);
        output.replaceChildren(note,play,surface);
        let running=false,disposed=false,handle=0,start=0,elapsed=0,last=-Infinity;
        function paint(ms){
            const next=compositionFrame(plan,images,ms);if(!next)return;
            context.clearRect(0,0,fit.width,fit.height);
            next.layers.forEach((l,i)=>context.drawImage(images[i],l.cell.x,l.cell.y,l.cell.width,l.cell.height,l.x*scale,l.y*scale,l.cell.width*scale,l.cell.height*scale));
        }
        function pause(){running=false;if(handle)cancelAnimationFrame(handle);handle=0;play.textContent='Reproducir';}
        function tick(now){handle=0;if(!running||disposed)return;if(document.hidden||!output.isConnected||output.closest('details')?.open===false){pause();return;}
            elapsed=Math.max(0,now-start);if(now-last>=1000/24){paint(elapsed);last=now;}handle=requestAnimationFrame(tick);}
        play.onclick=()=>{if(running){pause();return;}if(disposed||document.hidden)return;running=true;start=performance.now()-elapsed;last=-Infinity;play.textContent='Pausar';handle=requestAnimationFrame(tick);};
        paint(0);
        atlasPlayer={pause,dispose(){if(disposed)return;disposed=true;pause();images.forEach(b=>b.close());play.disabled=true;}};
    }catch(e){if(id===previewSequence&&output.isConnected)output.textContent='Composición no disponible: '+e.message;}
    finally{clearTimeout(timeout);if(previewController===controller)previewController=null;if(id!==previewSequence||!atlasPlayer)images.forEach(b=>b.close());}
}

function renderGovernorCampaign(campaign){
    const panel=document.querySelector('#governor-campaign');panel.replaceChildren();
    if(!campaign){panel.textContent='Definición no disponible.';return;}
    const rewardText=rows=>(rows??[]).map(r=>r.type+': '+r.value).join(' · ');
    const reward=document.createElement('p');reward.textContent='Recompensa de campaña: '+rewardText(campaign.rewards);panel.append(reward);
    for(const act of campaign.acts??[]){
        const section=document.createElement('section'),title=document.createElement('h3');
        title.textContent=act.name+' · '+rewardText(act.rewards);section.append(title);
        for(const group of act.groups??[]){
            const details=document.createElement('details'),summary=document.createElement('summary'),list=document.createElement('ol');
            summary.textContent=group.name+' · '+group.completed+'/'+(group.quests??[]).length+' · '+group.status;details.append(summary);
            if(group.firstUnresolved){const note=document.createElement('p');note.textContent='Primer registro no completado: '+group.firstUnresolved+(group.completedAfterGap?' · Completadas después: '+group.completedAfterGap:'')+' (no implica elegibilidad)';details.append(note);}
            for(const quest of group.quests??[]){
                const li=document.createElement('li'), notes=[];
                if(quest.linkMismatch)notes.push('Enlace ausente/incorrecto hacia '+quest.expectedNext);
                if(quest.parentMismatch)notes.push('Predecesor declarado '+(quest.parent??'?')+'; orden del grupo '+quest.expectedPrevious);
                if(quest.expectedNext)notes.push('Siguiente '+quest.expectedNext+': '+(quest.nextStatus??'?'));
                if(quest.missingLinks?.length)notes.push('Secuelas sin definición: '+quest.missingLinks.join(', '));
                if(quest.ambiguousLinks?.length)notes.push('Secuelas ambiguas: '+quest.ambiguousLinks.join(', '));
                if(quest.duplicateLinks)notes.push('Secuelas repetidas');
                if(quest.selfLink)notes.push('Referencia a sí misma');
                if(quest.repeatedAcrossGroups)notes.push('Repetida en grupos');
                li.textContent=quest.name+' · '+quest.status+(notes.length?' · '+notes.join(' · '):'');
                list.append(li);
            }
            details.append(list);section.append(details);
        }
        panel.append(section);
    }
}
function renderQuestDiagnostics(records){
    const panel=document.querySelector('#quest-diagnostics');panel.replaceChildren();
    const categories={power:'Energía','special-buildings':'Edificios especiales','campaign-theater':'Campaña y teatro'};
    const rows=(Array.isArray(records)?records:[]).slice(0,256);
    if(!rows.length){panel.textContent='No hay coincidencias de diagnóstico.';return;}
    for(const quest of rows){
        const details=document.createElement('details'),heading=document.createElement('summary');
        heading.textContent=(categories[quest.category]??'Misión')+' · '+quest.name+' · '+quest.status;details.append(heading);
        const info=document.createElement('p');info.textContent='Inicio: '+(quest.spawnsFrom??'?')+' · Visible: '+(quest.visible??'?')+
            ' · Validación: '+(quest.validate??'?')+' · Nivel: '+(quest.requiredLevel??'?')+' · Población: '+(quest.requiredPopulation??'?')+' · Filas: '+quest.rowCount;
        details.append(info);
        if(quest.parentStatus||quest.counterLengthMismatch){const warning=document.createElement('p');warning.textContent='Estado registrado del predecesor: '+(quest.parentStatus??'?')+(quest.counterLengthMismatch?' · Longitud de contadores no coincide con XML':'');details.append(warning);}
        const list=document.createElement('ul');
        for(const task of quest.tasks??[]){const li=document.createElement('li');li.textContent=task.action+' · '+(task.type??'?')+' · '+(task.progress??'?')+' / '+task.total+' · Comprado: '+(task.purchased??'?')+(task.streak!=null?' · Racha/efecto XML: '+task.streak:'')+(task.invalidCounters?' · Contador o total inválido':'');list.append(li);}
        details.append(list);
        const note=document.createElement('p');note.textContent='Secuelas: '+(quest.sequels??[]).join(', ')+' · Ausentes: '+(quest.missingSequels??[]).join(', ')+' · Ambiguas: '+(quest.ambiguousSequels??[]).join(', ')+' · Experimentos: '+(quest.experiments??[]).join(', ');details.append(note);panel.append(details);
    }
}
function appendDeclaredRequirements(target,item,label){
    const requirements=declaredRequirements(item,materialCounts);
    if(!requirements)return;
    const details=document.createElement('details'),title=document.createElement('summary');
    title.textContent=label+' · Requisitos XML e inventario guardado (no confirma elegibilidad)';
    details.append(title);
    if(requirements.upgrade){
        const p=document.createElement('p');p.textContent='Evolución declarada: '+requirements.upgrade;details.append(p);
    }
    for(const gate of requirements.gates){
        const heading=document.createElement('p');heading.textContent=gate.title;details.append(heading);
        const list=document.createElement('ul');
        for(const key of gate.keys){const li=document.createElement('li');li.textContent=key;list.append(li);}
        details.append(list);
    }
    target.append(details);
}
function inspectVisuals(object){
    ++previewSequence;previewController?.abort();clearAtlasPlayer();
    const panel=document.querySelector('#visual-inspector'), target=document.querySelector('#visual-groups');
    target.replaceChildren();panel.hidden=!object;if(!object)return;
    const infrastructure=infrastructureStatus(object);
    if(infrastructure){
        const info=document.createElement('p');
        info.textContent=infrastructure.valid?'Infraestructura · Racha guardada: '+infrastructure.streakLength+
            ' · Modificador de energía guardado: '+infrastructure.energyModifier+
            ' · Estado registrado: '+({active:'activado',inactive:'inactivo',unknown:'sin registro'})[infrastructure.recordedState]+
            ' (no calcula vencimientos)':'Infraestructura · Datos de racha o energía inconsistentes';
        target.append(info);
    }
    const progress=constructionProgress(object);
    if(progress){
        const info=document.createElement('p');
        info.textContent='Obra: '+progress.target+(progress.valid
            ?' · '+progress.completed+' / '+progress.required+' trabajos'+(progress.atGate?' · Etapas terminadas; requisitos finales por comprobar':'')
            :' · Contadores ausentes o inconsistentes');
        target.append(info);
        if(progress.valid){
            const bar=document.createElement('progress');bar.max=progress.required;bar.value=progress.completed;
            bar.setAttribute('aria-label','Trabajos de construcción guardados');target.append(bar);
        }
    }
    const item=visualItems.get(object.effectiveItemName??object.itemName)??visualItems.get(object.itemName);
    const harvest=harvestClock(object,city?.serverTimeMs);
    if(harvest){
        const p=document.createElement('p');
        const labels={'recorded-grown':'maduro guardado','estimated-ready':'listo estimado',growing:'en crecimiento',unknown:'sin reloj válido','future-timestamp':'fecha futura',invalid:'regla inválida'};
        const seconds=ms=>Number.isFinite(ms)?(ms/1000).toFixed(3)+' s':'?';
        p.textContent='Cosecha al consultar: '+(labels[harvest.status]??'?')+
            (harvest.durationMs==null?'':' · Ciclo '+seconds(harvest.durationMs))+
            (harvest.remainingMs==null?'':' · Restante '+seconds(harvest.remainingMs))+
            ' · Energía declarada '+(harvest.energyCost??'?')+' · Monedas base '+(harvest.baseCoinYield??'?')+' · No incluye modificadores ni autoriza cobro.';
        target.append(p);
    }
    if(parkMapSprite(object)?.approximate){
        const p=document.createElement('p');
        p.textContent='Oficina del parque: referencia visual provisional del nivel 1 SE disponible en el ZIP. No representa el nivel u orientación exactos ni reproduce la bandera shader.';
        target.append(p);
    }
    const timing=powerClock(object,item?.powerRule,city?.serverTime);
    if(timing){
        const detail=document.createElement('p');
        const labels={active:'activo',inactive:'inactivo',unrecorded:'sin suministro registrado',unknown:'estado desconocido',invalid:'regla inválida',ambiguous:'regla ambigua','future-timestamp':'fecha guardada posterior a la consulta'};
        const duration=seconds=>Number.isSafeInteger(seconds)?Math.floor(seconds/3600)+' h '+Math.floor(seconds%3600/60)+' min '+seconds%60+' s':'?';
        detail.textContent='Reloj estimado en la consulta: '+(labels[timing.status]??'?')+
            (timing.remaining==null?'':' · '+(timing.status==='active'?'Hasta inactividad: ':'Hasta siguiente intervalo: ')+duration(timing.remaining))+
            (timing.periods==null?'':' · Intervalos de inactividad vencidos desde el registro: '+timing.periods);
        target.append(detail);
        if(timing.active!=null){
            const rule=document.createElement('p');
            rule.textContent='XML · Activo '+duration(timing.active)+' · Inactivo '+duration(timing.inactive)+' · Racha máxima '+(timing.cap??'?')+
                ' · Suministro '+(timing.quantity??'?')+' '+(timing.consumableType??'?')+' · No calcula saldo, recompensa ni autorización.';
            target.append(rule);
        }
    }

    if(object.targetBuildingName)
        appendDeclaredRequirements(target,visualItems.get(object.targetBuildingName),'Edificio final: '+object.targetBuildingName);
    if(item?.name!==object.targetBuildingName)
        appendDeclaredRequirements(target,item,'Objeto actual: '+object.itemName);
    const chain=upgradeChains.get(object.targetBuildingName??object.itemName);
    if(chain){
        const details=document.createElement('details'),title=document.createElement('summary'),list=document.createElement('ol');
        title.textContent='Cadena de evolución XML desde este objeto ('+chain.steps.length+' pasos declarados)';details.append(title);
        for(const step of chain.steps.slice(0,32)){const li=document.createElement('li');li.textContent=step.from+' → '+step.target+(step.price==null?'':' · cashcost='+step.price);list.append(li);}
        details.append(list);const note=document.createElement('p');note.textContent=({end:'Fin de referencias directas',cycle:'Referencia circular',missing:'Destino ausente',limit:'Límite de 32 pasos'})[chain.status]??'Estado desconocido';note.textContent+=' · No confirma nivel absoluto ni elegibilidad.';details.append(note);target.append(details);
    }
    const membership=object.parentMacroObjectId?inspectMacro(macroIndex,object.parentMacroObjectId,null):null;
    const savedMacro=membership?.record??null;
    if(membership&&membership.status!=='observed'){
        const warning=document.createElement('p');warning.textContent='Vínculo de conjunto: '+(membership.status==='ambiguous-parent'?'padre ambiguo':'padre no visible en registros');target.append(warning);
    }
    const macroItem=savedMacro?visualItems.get(savedMacro.parentItemName):item;
    if(macroItem?.macroLayout){
        const layout=macroItem.macroLayout,details=document.createElement('details'),title=document.createElement('summary');
        title.textContent='Conjunto de edificios: '+macroItem.name;details.append(title);
        const info=document.createElement('p');
        info.textContent='Rectángulo: '+layout.name+' · '+(layout.width??'?')+' × '+(layout.height??'?')+' · Requisito: '+(layout.gate??'?')+' · '+layout.status+
          (savedMacro?' · Componentes visibles guardados: '+savedMacro.childIds.length:' · Objeto padre, estado de desbloqueo por comprobar');
        details.append(info);
        if(savedMacro){
            const check=inspectMacro(macroIndex,savedMacro.name,layout);
            const report=document.createElement('p');
            const issues=[['IDs repetidos',check.duplicateIds],['IDs inválidos',check.invalidIds],['IDs ausentes',check.missingIds],['IDs ambiguos',check.ambiguousIds],['Padre diferente',check.wrongParentIds],['No enumerados',check.unlistedIds]];
            report.textContent='Componentes vinculados únicos: '+check.children.length+' · '+issues.filter(([,ids])=>ids.length).map(([label,ids])=>label+': '+ids.join(', ')).join(' · ');
            details.append(report);
            if(check.comparable){const note=document.createElement('p');const fmt=items=>items.map(x=>x.item+' × '+x.count).join(', ')||'ninguno';note.textContent='Diferencias de nombres exactos XML: faltan '+fmt(check.missingItems)+'; adicionales '+fmt(check.extraItems)+'. Pueden ser evoluciones o componentes no visibles; no confirma corrupción.';details.append(note);}
        }
        const list=document.createElement('ul');
        for(const child of layout.children??[]){const li=document.createElement('li');li.textContent=(child.itemName??'?')+' · ('+(child.x??'?')+', '+(child.y??'?')+') · '+(child.id??'?');list.append(li);}
        details.append(list);
        if(localPng(macroItem.compositePreview)){
            const button=document.createElement('button'),output=document.createElement('div');
            button.type='button';button.textContent='Ver composición original superviviente (no es estado de construcción)';
            button.onclick=()=>previewLayer(macroItem.compositePreview,{},output);details.append(button,output);
        }
        target.append(details);
    }
    if(!item){const p=document.createElement('p');p.textContent='No hay metadatos directos para este objeto.';target.append(p);return;}
    const summary=document.createElement('p');
    summary.textContent='Objeto visual: '+(object.effectiveItemName??object.itemName)+' · Estado: '+object.state+(object.contractName?' · Contrato: '+object.contractName:'')+(object.targetBuildingName?' · Construcción: '+object.targetBuildingName+' · Etapa '+(object.constructionStage??'?'):'')+' · Huella orientada: '+(object.footprintWidth??'?')+' × '+(object.footprintHeight??'?')+' · Huella XML: '+(item.sizeX??'?')+' × '+(item.sizeY??'?')+(item.extends?' · Hereda de '+item.extends:'');
    target.append(summary);
    for(const group of item.groups){
        const details=document.createElement('details'), title=document.createElement('summary');
        title.textContent=(group.name??'Sin estado')+' / '+(group.direction??'Sin orientación')+' · '+(group.width??'?')+' × '+(group.height??'?')+' · '+group.layers.length+' capas'+(group.phase?' · Fase '+group.phase:'')+(group.hotspots?.length?' · '+group.hotspots.length+' puntos interactivos declarados':'');
        details.append(title);
        const composite=compositionPlan(group);
        if(composite){const button=document.createElement('button'),output=document.createElement('div');button.type='button';button.textContent='Componer capas originales';button.onclick=()=>previewComposition(composite,output);details.append(button,output);}
        const list=document.createElement('ul');
        for(const layer of group.layers){
            const li=document.createElement('li');
            li.textContent=(layer.className??'Estática')+' · Offset '+(layer.offsetX??'?')+', '+(layer.offsetY??'?')+' · Anclaje '+(layer.hotX??'?')+', '+(layer.hotY??'?')+(layer.numFrames?' · '+layer.numFrames+' fotogramas':'')+(layer.fps?' · '+layer.fps+' FPS XML':'')+' · '+(layer.assets.join(', ')||'Sin PNG local');
            for(const path of layer.assets.filter(localPng)){
                const button=document.createElement('button');button.type='button';button.textContent='Ver PNG';
                button.setAttribute('aria-label','Ver '+path);
                const output=document.createElement('div');output.className='sprite-output';
                button.onclick=()=>previewLayer(path,layer,output);
                li.append(button,output);
            }
            list.append(li);
        }
        details.append(list);target.append(details);
    }
}
const pos=e=>{const r=canvas.getBoundingClientRect();return {x:e.clientX-r.left,y:e.clientY-r.top};};
canvas.addEventListener('pointerdown',e=>{if(drag||e.button!==0)return;const p=pos(e);drag={id:e.pointerId,start:p,view:{...view},moved:false};canvas.setPointerCapture(e.pointerId);});
canvas.addEventListener('pointermove',e=>{
    if(!drag||drag.id!==e.pointerId)return;
    const result=dragResult(drag,pos(e));drag.moved=result.moved;
    if(result.moved){view=result.view;scheduleDraw();}
});
canvas.addEventListener('pointerup',e=>{
    if(!drag||drag.id!==e.pointerId)return;
    const p=pos(e),result=dragResult(drag,p);drag=null;
    if(result.moved)view=result.view;
    else{
        const obj=pickObject(objects,view,p.x,p.y);
        chooseObject(obj);
    }
    scheduleDraw();
});
function cancelDrag(e){if(drag?.id===e.pointerId)drag=null;}
canvas.addEventListener('pointercancel',cancelDrag);
canvas.addEventListener('lostpointercapture',cancelDrag);
canvas.addEventListener('wheel',e=>{e.preventDefault();const p=pos(e);view=zoomAt(view,e.deltaY<0?1.1:1/1.1,p.x,p.y);scheduleDraw();},{passive:false});
canvas.addEventListener('keydown',e=>{const shifts={ArrowLeft:[24,0],ArrowRight:[-24,0],ArrowUp:[0,24],ArrowDown:[0,-24]};if(shifts[e.key]){e.preventDefault();view.x+=shifts[e.key][0];view.y+=shifts[e.key][1];scheduleDraw();}});
document.querySelector('#plus').onclick=()=>{view=zoomAt(view,1.2,width/2,height/2);scheduleDraw();};
document.querySelector('#minus').onclick=()=>{view=zoomAt(view,1/1.2,width/2,height/2);scheduleDraw();};
document.querySelector('#reset').onclick=()=>center();
document.querySelector('#fit-world').onclick=()=>center(true);
document.querySelector('#reload').onclick=load;
document.querySelector('#object-query').oninput=refreshObjectNavigator;
document.querySelector('#object-category').onchange=refreshObjectNavigator;
document.querySelector('#object-focus').onclick=()=>{
    const id=Number(document.querySelector('#object-results').value),obj=restoreSelection(objects,id);
    if(!obj)return;
    chooseObject(obj);view=focusObject(obj,width,height);scheduleDraw();canvas.focus();
};
document.querySelector('#static-sprites').onchange=e=>{
    spriteEnabled=e.target.checked;resetSprites();syncAnimationClock();scheduleDraw();
};
document.querySelector('#animated-sprites').onchange=e=>{animateSprites=e.target.checked;rebuildSpritePlans();syncAnimationClock();scheduleDraw();};
document.addEventListener('visibilitychange',()=>{if(document.hidden)atlasPlayer?.pause();syncAnimationClock();});
window.addEventListener('pagehide',()=>{spriteEnabled=false;syncAnimationClock();resetSprites();++requestId;snapshotController?.abort();++previewSequence;previewController?.abort();clearAtlasPlayer();drag=null;});
window.addEventListener('pageshow',e=>{if(!e.persisted)return;spriteEnabled=document.querySelector('#static-sprites').checked;animateSprites=document.querySelector('#animated-sprites').checked;rebuildSpritePlans();syncAnimationClock();if(!city)void load();else scheduleDraw();});
resize();load();
