import {project,visibleTerrainPolygon} from './iso-core.mjs';
import {pointBounds,overlapsViewport,staticMapRect,mapSpriteFrame} from './sprite-preview.mjs';

// Cache viewport-dependent work, never mutate saved objects. Rebuilt on
// camera, snapshot, canvas or decoded sprite changes; animation ticks reuse it.
export function buildRenderCache(objects,geometry,terrain,view,width,height,plans,bitmaps){
    const entries=[], terrainPolygons=[];
    if(![view?.x,view?.y,view?.zoom,width,height].every(Number.isFinite)||view.zoom<=0||width<=0||height<=0)
        return {entries,terrainPolygons};
    const screen=p=>({x:view.x+p.x*view.zoom,y:view.y+p.y*view.zoom});
    for(const rect of terrain){
        const corners=visibleTerrainPolygon(rect,view,width,height);
        if(corners)terrainPolygons.push(corners);
    }
    const frames=new Map();
    for(const object of objects){
        const p=screen(project(object.x,object.y,object.z));
        const corners=geometry.get(object.id)?.map(screen);
        const bounds=corners??[p],footprint=pointBounds(bounds);
        const plan=plans.get(object.id),bitmap=plan?bitmaps.get(plan.path)?.bitmap:null;
        let source=null;
        if(plan&&bitmap){
            const key=JSON.stringify([plan.path,plan.atlas?.frameWidth,plan.atlas?.frameHeight,plan.atlas?.numFrames]);
            if(!frames.has(key))frames.set(key,mapSpriteFrame(plan,bitmap,0));
            source=frames.get(key);
        }
        const rect=source?staticMapRect(bounds,source.width,source.height,view.zoom):null;
        if(rect){rect.x+=(plan.dx??0)*view.zoom;rect.y+=(plan.dy??0)*view.zoom;}
        if(!overlapsViewport(footprint,width,height,64)&&!overlapsViewport(rect,width,height))continue;
        const kind=String(object.className).toLowerCase();
        const road=kind==='road'||kind==='sidewalk';
        const fill=road?'#9ba5a9':kind==='residence'?'#eccb85':kind==='business'?'#75a8d1':kind==='decoration'?'#4c915f':'#b8a0c9';
        entries.push({object,p,corners,plan,bitmap,source,rect,road,fill,animated:Boolean(rect&&plan?.atlas&&overlapsViewport(rect,width,height))});
    }
    return {entries,terrainPolygons};
}
export function cachedRenderSource(entry,elapsed,frames){
    if(!entry.rect||!entry.source)return null;
    if(!entry.plan?.atlas)return entry.source;
    const plan=entry.plan;
    const key=JSON.stringify([plan.path,plan.atlas.frameWidth,plan.atlas.frameHeight,plan.atlas.numFrames,plan.fps??6]);
    if(!frames.has(key))frames.set(key,mapSpriteFrame(plan,entry.bitmap,elapsed));
    return frames.get(key);
}
