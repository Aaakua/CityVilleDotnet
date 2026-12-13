import {identifyMedia,validMediaSize,mediaErrorText} from './media-probe.mjs';
const input=document.querySelector('#media-file'),video=document.querySelector('#media-preview'),status=document.querySelector('#media-status'),info=document.querySelector('#media-info'),clear=document.querySelector('#media-clear');
let generation=0,url=null,controller=null;
function reset(){
    ++generation;controller?.abort();controller=null;
    video.pause();video.removeAttribute('src');video.load();video.hidden=true;
    if(url){URL.revokeObjectURL(url);url=null;}
    info.textContent='';
}
clear.addEventListener('click',()=>{reset();input.value='';status.textContent='Sin archivo seleccionado.';});
input.addEventListener('change',async()=>{
    reset();
    const file=input.files?.[0],token=generation;
    if(!file){status.textContent='Sin archivo seleccionado.';return;}
    if(!validMediaSize(file.size)){status.textContent='Archivo vacío o mayor de 128 MiB.';return;}
    status.textContent='Leyendo cabecera local…';
    try{
        const kind=identifyMedia(new Uint8Array(await file.slice(0,16).arrayBuffer()));
        if(token!==generation)return;
        info.textContent=file.name+' · '+file.size+' bytes · '+kind.format;
        if(!kind.preview){status.textContent='Cabecera inspeccionada. No se ejecuta SWF ni se reproduce FLV en este inspector.';return;}
        const support=video.canPlayType(kind.mime);
        if(!support){status.textContent='El navegador no anuncia soporte para este contenedor. No confirma el códec.';return;}
        controller=new AbortController();
        const opts={signal:controller.signal};
        video.addEventListener('loadedmetadata',()=>{
            if(token!==generation)return;
            status.textContent='Metadatos leídos · '+video.videoWidth+' × '+video.videoHeight+' · '+(Number.isFinite(video.duration)?video.duration.toFixed(2)+' s':'duración desconocida')+'. Prueba reproducir manualmente.';
        },opts);
        video.addEventListener('playing',()=>{if(token===generation)status.textContent='Reproducción nativa iniciada.';},opts);
        video.addEventListener('error',()=>{if(token===generation)status.textContent=mediaErrorText(video.error?.code);},opts);
        url=URL.createObjectURL(file.slice(0,file.size,kind.mime));
        video.hidden=false;status.textContent='Intentando leer metadatos con el navegador…';video.src=url;video.load();
    }catch{if(token===generation)status.textContent='No se pudo leer el archivo local.';}
});
window.addEventListener('pagehide',reset);
