// Static SWF metadata timeline evaluator. It does not execute ActionScript,
// draw character geometry, or emulate the Flash runtime.
const identity=()=>({scaleX:1,scaleY:1,rotateSkew0:0,rotateSkew1:0,translateTwips:[0,0],translatePx:[0,0]});
const placeTypes=new Set(['PlaceObject','PlaceObject2','PlaceObject3','PlaceObject4']);
const removeTypes=new Set(['RemoveObject','RemoveObject2']);
const integer=(n,min,max)=>Number.isSafeInteger(n)&&n>=min&&n<=max;
export function frameAtTime(ms,fps,count,loop=true){
    if(!Number.isFinite(ms)||ms<0||!Number.isFinite(fps)||fps<=0||fps>240||!integer(count,1,65535))throw new Error('Invalid clock');
    const frame=Math.floor(ms*fps/1000);
    if(!Number.isSafeInteger(frame))throw new Error('Clock exceeds range');
    return loop?frame%count:Math.min(count-1,frame);
}
function checkedMatrix(m){
    if(!m||!['scaleX','scaleY','rotateSkew0','rotateSkew1'].every(k=>Number.isFinite(m[k]))||
        !Array.isArray(m.translateTwips)||m.translateTwips.length!==2||!m.translateTwips.every(Number.isSafeInteger))
        throw new Error('Invalid matrix');
    const {scaleX,scaleY,rotateSkew0,rotateSkew1,translateTwips}=m;
    return {scaleX,scaleY,rotateSkew0,rotateSkew1,translateTwips:[...translateTwips],translatePx:translateTwips.map(x=>x/20)};
}
function checkedColor(c){
    if(!c||!Array.isArray(c.multiply256)||!Array.isArray(c.add)||
        ![3,4].includes(c.multiply256.length)||c.add.length!==c.multiply256.length||
        ![...c.multiply256,...c.add].every(Number.isSafeInteger))throw new Error('Invalid color transform');
    return {multiply256:[...c.multiply256],add:[...c.add]};
}
// Check the entire imported stream before enabling playback, including future frames.
function validateEvents(t){
    let previous=-1;
    for(const e of t.events){
        if(!e||!integer(e.frame,0,t.observedFrames)||e.frame<previous)
            throw new Error('Invalid or unordered timeline event');
        previous=e.frame;
        if(e.type==='FrameLabel'){
            if(typeof e.label!=='string')throw new Error('Invalid label');
            continue;
        }
        if(!integer(e.depth,1,65535))throw new Error('Invalid depth');
        if(removeTypes.has(e.type)){
            if(e.type==='RemoveObject'&&!integer(e.characterId,1,65535))
                throw new Error('Invalid removal character ID');
            continue;
        }
        if(!placeTypes.has(e.type))throw new Error('Unsupported timeline event');
        if(typeof e.move!=='boolean')throw new Error('Invalid move flag');
        if(e.characterId!==undefined&&!integer(e.characterId,1,65535))
            throw new Error('Invalid character ID');
        if(e.matrix!==undefined)checkedMatrix(e.matrix);
        if(e.colorTransform!==undefined)checkedColor(e.colorTransform);
    }
}
export function validateMetadata(data){
    if(!data||data.schemaVersion!==1||!Number.isFinite(data.fps)||data.fps<=0||data.fps>240||
        !Array.isArray(data.timelines)||data.timelines.length>65536)throw new Error('Unsupported metadata');
    const ids=new Set();
    for(const t of data.timelines){
        if(!t||!integer(t.symbolId,0,65535)||ids.has(t.symbolId)||!integer(t.observedFrames,0,65535)||
            !Array.isArray(t.events)||t.events.length>500000)throw new Error('Invalid timeline');
        ids.add(t.symbolId);
        validateEvents(t);
    }
    return data;
}
// A sampler owns its playback cursor. Forward frames process only new events;
// backward seeks and loops restart the display list. Returned values are detached.
export function createTimelineSampler(t){
    if(!t||!integer(t.observedFrames,1,65535)||!Array.isArray(t.events))throw new Error('Invalid frame');
    validateEvents(t);
    const display=new Map(),labels=[],warnings=[];
    let cursor=0,lastFrame=-1;
    return frame=>{
        if(!integer(frame,0,t.observedFrames-1))throw new Error('Invalid frame');
        if(frame<lastFrame){display.clear();labels.length=0;warnings.length=0;cursor=0;}
        for(;cursor<t.events.length;cursor++){
            const e=t.events[cursor];
            if(e.frame>frame)break;
            if(e.type==='FrameLabel'){
                if(typeof e.label!=='string')throw new Error('Invalid label');
                labels.push({frame:e.frame,label:e.label});continue;
            }
            if(!integer(e.depth,1,65535))throw new Error('Invalid depth');
            const prior=display.get(e.depth);
            if(removeTypes.has(e.type)){
                if(!prior||(e.type==='RemoveObject'&&e.characterId!==prior.characterId)){
                    warnings.push('Unmatched removal at depth '+e.depth);continue;
                }
                display.delete(e.depth);continue;
            }
            if(!placeTypes.has(e.type))throw new Error('Unsupported timeline event');
            if(typeof e.move!=='boolean')throw new Error('Invalid move flag');
            if(e.move&&!prior){warnings.push('Move without existing object at depth '+e.depth);continue;}
            if(!e.move&&!integer(e.characterId,1,65535)&&typeof e.className!=='string'){
                warnings.push('Placement without character at depth '+e.depth);continue;
            }
            if(e.characterId!==undefined&&!integer(e.characterId,1,65535))throw new Error('Invalid character ID');
            if(!e.move&&prior)warnings.push('Placement at occupied depth '+e.depth);
            const next=e.move?{...prior}:{depth:e.depth,matrix:identity()};
            for(const key of ['characterId','className','name','ratio','clipDepth']){
                if(e[key]!==undefined)next[key]=e[key];
            }
            if(e.matrix!==undefined)next.matrix=checkedMatrix(e.matrix);
            if(e.colorTransform!==undefined)next.colorTransform=checkedColor(e.colorTransform);
            if(e.unparsedTailBytes>0)warnings.push('Unparsed placement data at frame '+e.frame+' depth '+e.depth);
            display.set(e.depth,next);
        }
        lastFrame=frame;
        const layers=[...display.values()].sort((a,b)=>a.depth-b.depth).map(layer=>{
            const m=layer.matrix, color=layer.colorTransform;
            return {...layer,matrix:{...m,translateTwips:[...m.translateTwips],translatePx:[...m.translatePx]},
                ...(color?{colorTransform:{multiply256:[...color.multiply256],add:[...color.add]}}:{})};
        });
        return {frame,layers,labels:labels.map(label=>({...label})),warnings:[...warnings]};
    };
}
export function sampleTimeline(t,frame){return createTimelineSampler(t)(frame);}
