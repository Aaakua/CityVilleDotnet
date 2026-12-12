// Diagnostic preview only: row-major atlas layout is provisional, not a legacy animation contract.
export function localPng(path){
    return typeof path==='string' && path.startsWith('assets/') && /\.png$/i.test(path) &&
        path.split('/').every(p=>p.length>0&&p!=='.'&&p!=='..'&&!/[\\:%?#\x00-\x1f\x7f]/.test(p));
}
export function atlasGrid(width,height,layer){
    const values=[layer.frameWidth,layer.frameHeight,layer.numFrames].map(v=>typeof v==='string'&&/^[1-9]\d*$/.test(v)?Number(v):NaN);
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
