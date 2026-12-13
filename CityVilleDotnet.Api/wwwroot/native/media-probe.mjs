// Inspection of a user-selected local file only; no network or SWF execution.
export function identifyMedia(bytes){
    const b=bytes instanceof Uint8Array?bytes:new Uint8Array(bytes);
    const ascii=(start,end)=>String.fromCharCode(...b.subarray(start,end));
    if(b.length>=9&&ascii(0,3)==='FLV')return {format:'FLV',mime:'video/x-flv',preview:false};
    if(b.length>=8&&['FWS','CWS','ZWS'].includes(ascii(0,3)))return {format:'SWF',mime:'application/x-shockwave-flash',preview:false};
    if(b.length>=12&&ascii(4,8)==='ftyp'){
        const brand=ascii(8,12);
        return brand==='qt  '?{format:'QuickTime',mime:'video/quicktime',preview:true}:{format:'ISO BMFF ('+brand.replace(/[^ -~]/g,'?')+')',mime:'video/mp4',preview:true};
    }
    if(b.length>=4&&b[0]===0x1a&&b[1]===0x45&&b[2]===0xdf&&b[3]===0xa3)return {format:'EBML (posible WebM/Matroska)',mime:'video/webm',preview:true};
    if(b.length>=4&&ascii(0,4)==='OggS')return {format:'Ogg',mime:'video/ogg',preview:true};
    return {format:'Desconocido o incompleto',mime:null,preview:false};
}
export const MEDIA_LIMIT=128*1024*1024;
export function validMediaSize(size){return Number.isSafeInteger(size)&&size>0&&size<=MEDIA_LIMIT;}
export function mediaErrorText(code){
    return ({1:'Reproducción cancelada',2:'Error de lectura',3:'Error de decodificación',4:'Formato o códec no admitido'})[code]??'Error multimedia desconocido';
}
