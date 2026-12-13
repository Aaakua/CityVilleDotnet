import {validateMetadata,createTimelineSampler,frameAtTime} from './swf-timeline.mjs';
const file=document.querySelector('#timeline-file'),symbol=document.querySelector('#timeline-symbol'),
    seek=document.querySelector('#timeline-seek'),play=document.querySelector('#timeline-play'),
    output=document.querySelector('#timeline-output'),note=document.querySelector('#timeline-status');
let metadata=null,timeline=null,sampler=null,tick=0,playing=false,loadToken=0;
function stop(){playing=false;cancelAnimationFrame(tick);play.textContent='Reproducir';}
function render(frame){
    try{
        const s=sampler(frame);seek.value=String(frame);
        const summary=document.createElement('p');summary.textContent='Fotograma '+(frame+1)+' / '+timeline.observedFrames+
            ' · '+metadata.fps+' FPS · '+s.layers.length+' capas';
        const list=document.createElement('ul');
        for(const layer of s.layers.slice(0,250)){
            const m=layer.matrix,li=document.createElement('li');
            li.textContent='Profundidad '+layer.depth+' · símbolo '+(layer.characterId??layer.className??'?')+
                ' · posición '+m.translatePx.join(', ')+' px · escala '+m.scaleX+', '+m.scaleY+
                (layer.clipDepth!==undefined?' · máscara hasta '+layer.clipDepth:'')+
                (layer.colorTransform?' · color '+layer.colorTransform.multiply256.join('/'):'');
            list.append(li);
        }
        const labels=document.createElement('p');labels.textContent=s.labels.slice(-100).map(x=>x.label+' ('+(x.frame+1)+')').join(' · ');
        if(s.labels.length>100)labels.textContent+=' · Últimas 100 de '+s.labels.length+' etiquetas';
        if(s.layers.length>250)summary.textContent+=' · Mostrando 250 capas';
        const warn=document.createElement('p');warn.textContent=s.warnings.length?'Advertencias de interpretación: '+s.warnings.length:'Sin advertencias en esta muestra.';
        output.replaceChildren(summary,list,labels,warn);
    }catch(e){stop();note.textContent=e.message;}
}
function selectTimeline(){
    stop();timeline=metadata.timelines.find(t=>String(t.symbolId)===symbol.value);
    if(!timeline)return;
    sampler=createTimelineSampler(timeline);
    seek.max=String(timeline.observedFrames-1);seek.value='0';seek.disabled=false;play.disabled=false;render(0);
}
file.addEventListener('change',async()=>{
    const token=++loadToken;stop();metadata=null;timeline=null;sampler=null;seek.disabled=true;play.disabled=true;symbol.disabled=true;symbol.replaceChildren();output.replaceChildren();
    try{
        const f=file.files?.[0];if(!f)return;
        if(f.size>16*1024*1024)throw new Error('Máximo 16 MB por JSON');
        const content=await f.text();if(token!==loadToken)return;
        const next=validateMetadata(JSON.parse(content));
        const available=next.timelines.filter(t=>t.observedFrames>0);
        if(!available.length)throw new Error('No hay líneas de tiempo con fotogramas');
        metadata=next;
        for(const t of available){const option=document.createElement('option');option.value=String(t.symbolId);
            option.textContent='Símbolo '+t.symbolId+' · '+t.observedFrames+' fotogramas';symbol.append(option);}
        symbol.disabled=false;note.textContent='Archivo local; no se envía al servidor. Reproducción de metadatos, no de arte.';selectTimeline();
    }catch(e){if(token===loadToken)note.textContent='Error: '+e.message;}
});
symbol.addEventListener('change',selectTimeline);
seek.addEventListener('input',()=>{stop();if(timeline)render(Number(seek.value));});
play.addEventListener('click',()=>{
    if(!timeline)return;
    if(playing){stop();return;}
    playing=true;play.textContent='Pausar';const origin=performance.now()-Number(seek.value)*1000/metadata.fps;
    const advance=now=>{if(!playing)return;const frame=frameAtTime(Math.max(0,now-origin),metadata.fps,timeline.observedFrames);
        if(frame!==Number(seek.value))render(frame);if(playing)tick=requestAnimationFrame(advance);};
    tick=requestAnimationFrame(advance);
});

document.addEventListener('visibilitychange',()=>{if(document.hidden)stop();});
window.addEventListener('pagehide',stop);
