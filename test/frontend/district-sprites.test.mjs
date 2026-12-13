import test from 'node:test';
import assert from 'node:assert/strict';
import {districtSprite,drawOrder,mapPng,mapMetrics} from '../../CityVilleDotnet.Api/wwwroot/native/district-sprites.mjs';
import {originalPngResponse} from '../../CityVilleDotnet.Api/wwwroot/native/sprite-preview.mjs';
const plan=(itemName,direction=0)=>districtSprite({itemName,direction});
test('map provenance stays distinct from original-only inspection',()=>{
    assert.equal(originalPngResponse('image/png','generated-local'),false);
    assert.equal(mapPng('image/png','generated-local',originalPngResponse),true);
    assert.equal(mapPng('image/jpeg','generated-local',originalPngResponse),false);
    assert.equal(mapPng('image/png','placeholder',originalPngResponse),false);
});
test('hill background precedes sorted houses, laterals retain offsets',()=>{
    const house={plan:plan('res_key_hillside_house_two')},base={plan:plan('deco_keys_hillside_bg')};
    assert.deepEqual(drawOrder([house,base]),[base,house]);
    assert.equal(house.plan.dx,6);
    assert.equal(plan('deco_key_hillside_anim'),null);
});
test('only known mall stages and orientations are rendered',()=>{
    assert.match(plan('mall_solar_level2',1).path,/stage_2_SE/);
    assert.equal(plan('mall_solar_level4'),null);
    assert.equal(plan('mall_solar',2),null);
    assert.equal(districtSprite({itemName:'mall_solar',direction:0,targetBuildingName:'other'}),null);
});
test('construction and finished Broadway use separate views',()=>{
    assert.match(plan('construction_broadway_fantasm').path,/building3_lv1/);
    assert.match(plan('broadway_dogs').path,/building1_lv3/);
    assert.match(plan('broadway_tigerprince',1).path,/building2_lv3_SE/);
});
test('only unfinished signs show scaffolding',()=>{
    assert.match(plan('citySign_2x12_lvl4',1).overlay,/x12_SE/);
    assert.equal(plan('citySign_2x12_lvl5').overlay,null);
});
test('idle time is excluded from active FPS and peak memory persists',()=>{
    const sample=mapMetrics();
    sample(1,2,1048576);sample(21,1,0);
    assert.equal(sample(41,1,0).fps,50);
    assert.deepEqual(sample(700,1,0),{fps:null,drawMs:'1.0',peakMiB:'4.0'});
});

test('starter city uses its reviewed daytime images and respects construction',()=>{
    assert.equal(plan('wilderness_02').path,'assets/wilderness/tree02.png');
    assert.equal(plan('train_platform',1).path,'assets/train/trainplatform/trainplatform_SE.png');
    assert.equal(plan('res_ritahouse').path,'assets/residences/res_countryhome/res_countryhome_SW.png');
    assert.equal(districtSprite({itemName:'storage_barn',direction:0,constructionState:0}),null);
});
