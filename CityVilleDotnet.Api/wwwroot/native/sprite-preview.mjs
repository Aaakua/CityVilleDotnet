// Diagnostic preview only: row-major atlas layout is provisional, not a legacy animation contract.
export function localPng(path){
    return typeof path==='string' && path.startsWith('assets/') && /\.png$/i.test(path) &&
        path.split('/').every(p=>p.length>0&&p!=='.'&&p!=='..'&&!/[\\:%?#\x00-\x1f\x7f]/.test(p));
}
// Original XML uses whole decimal strings such as 206.0 and fractional FPS.
function atlasInteger(v){return typeof v==='string'&&/^[1-9]\d*(?:\.0+)?$/.test(v)&&Number.isSafeInteger(Number(v))?Number(v):NaN;}
export function declaredAtlasFps(v){
    if(typeof v!=='string'||!/^(?:\d+)(?:\.\d+)?$/.test(v))return null;
    const n=Number(v);return Number.isFinite(n)&&n>=0.5&&n<=60?n:null;
}
export function atlasGrid(width,height,layer){
    const values=[layer.frameWidth,layer.frameHeight,layer.numFrames].map(atlasInteger);
    const [fw,fh,count]=values;
    if(![width,height,fw,fh,count].every(v=>Number.isSafeInteger(v)&&v>0)||
        width%fw!==0||height%fh!==0||count>(width/fw)*(height/fh))return null;
    return {fw,fh,count,columns:width/fw};
}
export function frameRect(grid,index){
    if(!grid||!Number.isSafeInteger(index)||index<0||index>=grid.count)return null;
    return {x:(index%grid.columns)*grid.fw,y:Math.floor(index/grid.columns)*grid.fh,width:grid.fw,height:grid.fh};
}
export function previewFit(width,height,limit=240){
    if(![width,height,limit].every(v=>Number.isFinite(v)&&v>0))return null;
    const scale=Math.min(1,limit/Math.max(width,height));
    return {width:Math.max(1,Math.round(width*scale)),height:Math.max(1,Math.round(height*scale))};
}

// PNG signature + IHDR size preflight before browser allocation. Not a full PNG decoder.
export function pngDimensions(bytes){
    if(bytes.length<33||![137,80,78,71,13,10,26,10].every((v,i)=>bytes[i]===v))return null;
    const d=new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength);
    if(d.getUint32(8)!==13||d.getUint32(12)!==0x49484452)return null;
    const width=d.getUint32(16),height=d.getUint32(20);
    return width>0&&height>0&&width<=8192&&height<=8192&&width*height<=16777216?{width,height}:null;
}


// Static diagnostic overlay only. Numeric direction is authoritative when
// present; SW/SE is a provisional mapping of the two ordinary rotations.
export function staticMapSprite(object,item){
    if(!object||!item||object.targetBuildingName||object.constructionState!=null||
        !['road','sidewalk','residence','business','decoration'].includes(String(object.className).toLowerCase())||
        !['static','open','closed','openHarvestable','closedHarvestable'].includes(object.state)||
        ![0,1].includes(object.direction)||!Array.isArray(item.groups))return null;
    const groups=item.groups.filter(g=>g.name==='static'&&!g.phase);
    const label=object.direction===0?'SW':'SE';
    const exact=groups.filter(g=>g.direction===String(object.direction)||g.direction===label);
    const candidates=exact.length?exact:groups.filter(g=>g.direction==null||g.direction===''||g.direction==='ALL');
    if(candidates.length!==1)return null;
    const group=candidates[0];
    if(!Array.isArray(group.layers)||group.layers.length!==1)return null;
    const l=group.layers[0];
    if(l.className||l.numFrames!=null||l.frameWidth!=null||l.frameHeight!=null||
        !Array.isArray(l.assets)||l.assets.length!==1||!localPng(l.assets[0]))return null;
    const path=l.assets[0];
    // Explicitly exclude portraits and atlas-like file names.
    if(/(?:\/missions\/|\/feed_virals\/|\/toaster\/|icon|_\d+x\d+\.png$)/i.test(path))return null;
    return {path};
}

// The supplied original archive retains only the level-one SE building art.
// Never alias that file to a higher level or invent a flag shader. This
// opt-in overlay is explicitly marked as a lower-stage visual reference.
export function parkMapSprite(object){
    if(!object||String(object.className).toLowerCase()!=='municipal'||object.targetBuildingName||
       object.constructionState!=null||object.contractName||![0,1].includes(object.direction)||
       !['static','planted','grown'].includes(object.state)||
       !/^mun_national_park_hq_[1-4]$/.test(object.itemName))return null;
    return {path:'assets/municipals/mun_national_park_hq/mun_national_park_hq_lv1_SE.png',
        approximate:object.itemName!=='mun_national_park_hq_1'||object.direction!==1};
}

// Approximate bottom-center placement above the projected footprint. This is
// not the original Flash anchor transform. No image is stretched to its tile.
export function staticMapRect(points,width,height,zoom){
    if(!Array.isArray(points)||!points.length||!points.every(p=>Number.isFinite(p.x)&&Number.isFinite(p.y))||
        ![width,height,zoom].every(n=>Number.isFinite(n)&&n>0))return null;
    const minX=Math.min(...points.map(p=>p.x)),maxX=Math.max(...points.map(p=>p.x));
    const bottom=Math.max(...points.map(p=>p.y));
    return {x:(minX+maxX-width*zoom)/2,y:bottom-height*zoom,width:width*zoom,height:height*zoom};
}
export function originalPngResponse(contentType,provenance){
    return typeof contentType==='string'&&contentType.split(';')[0].trim().toLowerCase()==='image/png'&&
        (provenance==null||provenance==='case-recovered'||provenance==='audited-archive-alias');
}


// Diagnostic playback uses bounded declared or manual FPS; row-major order and
// the original Flash clock and timeline remain provisional.
export function atlasPlaybackFrame(start,elapsedMs,fps,count){
    if(!Number.isSafeInteger(count)||count<1||count>4096||
        !Number.isSafeInteger(start)||start<0||start>=count||
        !Number.isFinite(elapsedMs)||elapsedMs<0||
        !Number.isFinite(fps)||fps<0.5||fps>60)return null;
    const period=count*1000/fps;
    const step=Math.floor((elapsedMs%period)*fps/1000+1e-9);
    return (start+step)%count;
}


// Use the actual rendered rectangle for tall sprites; a footprint outside the
// viewport does not imply that the visible building is outside it.
export function overlapsViewport(rect,width,height,margin=0){
    if(!rect||![rect.x,rect.y,rect.width,rect.height,width,height,margin].every(Number.isFinite)||
       rect.width<0||rect.height<0||width<=0||height<=0||margin<0)return false;
    return rect.x+rect.width>=-margin&&rect.y+rect.height>=-margin&&
        rect.x<=width+margin&&rect.y<=height+margin;
}
export function pointBounds(points){
    if(!Array.isArray(points)||!points.length||!points.every(p=>Number.isFinite(p.x)&&Number.isFinite(p.y)))return null;
    let minX=Infinity,minY=Infinity,maxX=-Infinity,maxY=-Infinity;
    for(const p of points){minX=Math.min(minX,p.x);minY=Math.min(minY,p.y);maxX=Math.max(maxX,p.x);maxY=Math.max(maxY,p.y);}
    return {x:minX,y:minY,width:maxX-minX,height:maxY-minY};
}


// Prioritize visible sprite paths by distance to the viewport center. A path
// shared by multiple buildings occupies only one cache slot.
export function selectSpriteDemand(candidates,limit){
    if(!Number.isSafeInteger(limit)||limit<1)return [];
    const nearest=new Map();
    for(const candidate of candidates){
        if(!localPng(candidate.path)||!Number.isFinite(candidate.distance)||candidate.distance<0)continue;
        const previous=nearest.get(candidate.path);
        if(previous===undefined||candidate.distance<previous)nearest.set(candidate.path,candidate.distance);
    }
    return [...nearest].sort((a,b)=>a[1]-b[1]||(a[0]<b[0]?-1:a[0]>b[0]?1:0)).slice(0,limit).map(x=>x[0]);
}


// Opt-in map atlas playback: only single-layer static groups with an explicit
// frame grid. Do not infer SWF layers, construction states or original clocks.
export function animatedMapSprite(object,item){
    if(!object||!item||object.targetBuildingName||object.constructionState!=null||
        !['decoration','rainbowdecoration','municipal','powerstation','partnerbuild'].includes(String(object.className).toLowerCase())||
        object.state!=='static'||![0,1].includes(object.direction)||!Array.isArray(item.groups))return null;
    const groups=item.groups.filter(g=>g.name==='static'&&!g.phase), label=object.direction===0?'SW':'SE';
    const exact=groups.filter(g=>g.direction===String(object.direction)||g.direction===label);
    const matches=exact.length?exact:groups.filter(g=>g.direction==null||g.direction===''||g.direction==='ALL');
    if(matches.length!==1||matches[0].layers?.length!==1)return null;
    const layer=matches[0].layers[0];
    if(!layer||layer.type&&!['base','building','static'].includes(layer.type)||
       layer.assetRoles?.some(a=>a.name&&a.name!=='base'))return null;
    // Special buildings can use a single original atlas only if no unsupported
    // hotspot transform or nonzero layer offset is required.
    const ordinary=['decoration','rainbowdecoration'].includes(String(object.className).toLowerCase());
    if(!ordinary&&[layer.hotX,layer.hotY,layer.offsetX,layer.offsetY].some(v=>v!=null&&!/^[+-]?0(?:\.0+)?$/.test(v)))return null;
    if(layer.className!=='AnimatedBitmap'||layer.assets?.length!==1||!localPng(layer.assets[0])||
       /(?:\/missions\/|\/feed_virals\/|\/toaster\/|icon)/i.test(layer.assets[0]))return null;
    const fields=[layer.frameWidth,layer.frameHeight,layer.numFrames];
    if(!fields.every(v=>Number.isSafeInteger(atlasInteger(v))))return null;
    if(Number(layer.frameWidth)>2048||Number(layer.frameHeight)>2048||Number(layer.numFrames)>256)return null;
    const fps=declaredAtlasFps(layer.fps);
    return {path:layer.assets[0],atlas:{frameWidth:layer.frameWidth,frameHeight:layer.frameHeight,numFrames:layer.numFrames},...(fps===null?{}:{fps})};
}
export function mapSpriteFrame(plan,bitmap,elapsedMs){
    if(!plan||!bitmap)return null;
    if(!plan.atlas)return {x:0,y:0,width:bitmap.width,height:bitmap.height};
    const grid=atlasGrid(bitmap.width,bitmap.height,plan.atlas);
    if(!grid)return null;
    const index=atlasPlaybackFrame(0,elapsedMs,plan.fps??6,grid.count);
    return frameRect(grid,index);
}


 // Redraw only when a visible atlas changes its source cell. The previous
 // cell is captured by draw(), not by the sampling timer.
// Identical atlas clocks and cells require one sampling entry, not one per building.
export function animationSampleKey(plan,bitmap){
    if(!plan?.atlas||!bitmap)return null;
    return JSON.stringify([plan.path,bitmap.width,bitmap.height,plan.atlas.frameWidth,plan.atlas.frameHeight,plan.atlas.numFrames,plan.fps??6]);
}
export function visibleAnimationChanged(entries,elapsed){
    const sampled=new Set();
    for(const entry of entries){
        const key=animationSampleKey(entry.plan,entry.bitmap);
        if(key===null||sampled.has(key))continue;
        sampled.add(key);
        const next=mapSpriteFrame(entry.plan,entry.bitmap,elapsed);
        if(next&&entry.source&&(next.x!==entry.source.x||next.y!==entry.source.y))return true;
    }
    return false;
}


 // Bound backing-store memory independently of CSS viewport dimensions.
export function canvasBudget(width,height,ratio){
    if(![width,height,ratio].every(v=>Number.isFinite(v)&&v>0))return null;
    const scale=Math.min(ratio,2,8192/width,8192/height,Math.sqrt(8_000_000/width/height));
    if(!Number.isFinite(scale)||scale<=0)return null;
    const w=Math.max(1,Math.floor(width*scale)),h=Math.max(1,Math.floor(height*scale));
    if(w>8192||h>8192||w*h>8_000_000)return null;
    return {scale,width:w,height:h};
}
