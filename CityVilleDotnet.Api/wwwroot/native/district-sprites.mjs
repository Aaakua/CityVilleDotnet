// Local replacements are allowed only for the map. Original-art inspectors stay strict.
export function mapPng(type,origin,original){
    return original(type,origin)||(origin==='generated-local'&&type?.split(';')[0].trim().toLowerCase()==='image/png');
}
const hillside='assets/keys/key_land_hillside/key_hillside_';
const theater='assets/broadway/bro_broadway01/bro_broadway01_';
const hillParts=new Map([
    ['macro_keys_land_hillside',['notdone',0,0]],['deco_keys_hillside_bg',['base',0,0]],
    ['res_key_hillside_house',['house1',-30,-7]],['res_key_hillside_house_two',['house2',6,5]],
    ['res_key_hillside_house_three',['house3',39,-26]],['res_key_hillside_house_four',['house4',50,-55]],
    ['res_key_hillside_house_five',['house5',-12,-99]]
]);
const starterAssets=new Map([
    ['wilderness_02','wilderness/tree02'],
    ['res_ritahouse','residences/res_countryhome/res_countryhome_{dir}'],
    ['train_tracks_ne','road/train/ttrack_NE'],
    ['storage_barn','storage/storage_barn/storage_barn_{dir}'],
    ['train_platform','train/trainplatform/trainplatform_{dir}'],
    ['deco_roadsign4','decorations/deco_roadsign04/signs_oceansign_{dir}'],
    ['deco_roadsign2','decorations/deco_roadsign02/deco_roadsign02_{dir}'],
    ['biz_lotsite_4x4','businesses/bus_franchise/franchiselot']
]);
const stages=new Map([['broadway_dogs',1],['broadway_tigerprince',2],['broadway_fantasm',3]]);
export function districtSprite(o){
    if(!o||![0,1].includes(o.direction)||o.contractName)return null;
    const name=o.itemName, angle=o.direction===0?'SW':'SE';
    if(typeof name!=='string')return null;
    const building=name.startsWith('construction_broadway_');
    if(!building&&(o.targetBuildingName||o.constructionState!=null))return null;
    // Single static day layers verified in the base (non-seasonal) settings.
    if(!building){
        const standard=starterAssets.get(name);
        if(standard)return {path:'assets/'+standard.replace('{dir}',angle)+'.png'};
    }
    if(hillParts.has(name)){
        const [part,dx,dy]=hillParts.get(name);
        return {path:hillside+part+'_SW.png',dx,dy,ground:part==='base'};
    }
    const mall=/^mall_solar(?:_level([23]))?$/.exec(name);
    if(mall)return {path:'assets/malls/mall_solar/bus_solar_mall'+(mall[1]?'_stage_'+mall[1]:'')+'_'+angle+'.png'};
    const sign=/^citySign_2x12(?:_lvl([2-5]))?$/.exec(name);
    if(sign){
        const stage=Number(sign[1]??1);
        return {path:'assets/citysign/hollywood_sign_2x12_'+angle+'.png',stage,
            overlay:stage<5?'assets/citysign/HWsign_scaffoldingx12_'+angle+'.png':null};
    }
    if(name==='macro_broadway')return {path:theater+'base_'+angle+'.png',ground:true};
    const part=stages.get(name.replace(/^construction_/,''));
    if(part&&(!building||o.direction===0))
        return {path:theater+'building'+part+(building?'_lv1_SW.png':'_lv3_'+angle+'.png')};
    return null;
}
export function drawOrder(entries){
    // Keep the original depth order within each pass. All footprints remain pickable.
    const under=[],above=[];
    for(const e of entries)(e.plan?.ground||e.road?under:above).push(e);
    return under.concat(above);
}
export function mapMetrics(){
    let last=0,mean=0,peak=0,active=0;
    return (now,ms,pixels)=>{
        const delta=now-last;
        if(last&&delta>0&&delta<250){mean=active?0.8*mean+0.2*delta:delta;active++;}
        else active=0;
        last=now;peak=Math.max(peak,pixels);
        return {fps:active>=2?Math.round(1000/mean):null,drawMs:ms.toFixed(1),
            peakMiB:(peak*4/1048576).toFixed(1)};
    };
}
