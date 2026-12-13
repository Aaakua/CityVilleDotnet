import {localPng,atlasGrid,frameRect,atlasPlaybackFrame,declaredAtlasFps} from './sprite-preview.mjs';

// Diagnostic composition in XML order, not a Flash anchor or shader implementation.
function offset(value){
    if(value==null)return 0;
    if(typeof value!=='string'||!/^[-+]?\d+(?:\.\d+)?$/.test(value))return null;
    const n=Number(value);return Number.isFinite(n)&&Math.abs(n)<=4096?n:null;
}
export function compositionPlan(group){
    if(!Array.isArray(group?.layers)||group.layers.length<2||group.layers.length>8)return null;
    const layers=[];
    for(const layer of group.layers){
        if(!layer||!Array.isArray(layer.assets)||layer.assets.length!==1||!localPng(layer.assets[0]))return null;
        if(layer.className&&layer.className!=='AnimatedBitmap')return null;
        if(layer.type&&!['base','building','static'].includes(layer.type))return null;
        if(layer.assetRoles?.some(a=>a.name&&a.name!=='base'))return null;
        // Hot anchors are not yet reproduced. Only zero/default anchors are safe.
        if((layer.hotX!=null&&offset(layer.hotX)!==0)||(layer.hotY!=null&&offset(layer.hotY)!==0))return null;
        const x=offset(layer.offsetX),y=offset(layer.offsetY);
        if(x===null||y===null)return null;
        const atlas=layer.className==='AnimatedBitmap'?layer:null;
        if(!atlas&&(layer.numFrames!=null||layer.frameWidth!=null||layer.frameHeight!=null))return null;
        layers.push({path:layer.assets[0],x,y,atlas,fps:declaredAtlasFps(layer.fps)??6});
    }
    return layers;
}
export function compositionFrame(plan,dimensions,elapsed=0){
    if(!Array.isArray(plan)||plan.length<2||plan.length>8||!Array.isArray(dimensions)||dimensions.length!==plan.length||
       !Number.isFinite(elapsed)||elapsed<0)return null;
    const layers=[];
    let left=Infinity,top=Infinity,right=-Infinity,bottom=-Infinity;
    for(let i=0;i<plan.length;i++){
        const p=plan[i],d=dimensions[i];
        if(!d||![d.width,d.height].every(n=>Number.isSafeInteger(n)&&n>0&&n<=8192)||d.width*d.height>2_000_000)return null;
        let cell={x:0,y:0,width:d.width,height:d.height};
        if(p.atlas){
            const grid=atlasGrid(d.width,d.height,p.atlas);
            if(!grid)return null;
            cell=frameRect(grid,atlasPlaybackFrame(0,elapsed,p.fps,grid.count));
            if(!cell)return null;
        }
        left=Math.min(left,p.x);top=Math.min(top,p.y);right=Math.max(right,p.x+cell.width);bottom=Math.max(bottom,p.y+cell.height);
        layers.push({cell,x:p.x,y:p.y});
    }
    const width=Math.ceil(right-left),height=Math.ceil(bottom-top);
    if(width<=0||height<=0||width>4096||height>4096||width*height>8_000_000)return null;
    return {width,height,layers:layers.map(l=>({...l,x:l.x-left,y:l.y-top}))};
}
