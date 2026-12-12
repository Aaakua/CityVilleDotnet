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
export function clampZoom(value) {return Math.max(0.35,Math.min(2.5,value));}
export function zoomAt(view, factor, x,y) {
    const zoom=clampZoom(view.zoom*factor), ratio=zoom/view.zoom;
    return {zoom,x:x-(x-view.x)*ratio,y:y-(y-view.y)*ratio};
}
export function hitDiamond(px,py,x,y,zoom) {
    return Math.abs(px-x)/(TILE_WIDTH*zoom/2)+Math.abs(py-y)/(TILE_HEIGHT*zoom/2)<=1;
}
export function validateSnapshot(value) {
    if (!value || value.version!==1 || !Array.isArray(value.objects)||!Array.isArray(value.rects) ||
        !Number.isFinite(value.sizeX)||!Number.isFinite(value.sizeY) ||
        !value.objects.every(o=>[o.id,o.x,o.y,o.z,o.direction].every(Number.isSafeInteger)&&typeof o.itemName==='string') ||
        !value.rects.every(r=>[r.x,r.y,r.width,r.height].every(Number.isSafeInteger)&&r.width>=0&&r.height>=0))
        throw new Error('Contrato de ciudad incompatible');
    return value;
}
