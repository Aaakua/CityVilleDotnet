import {test} from "node:test";
import assert from "node:assert/strict";
import {readFileSync} from "node:fs";
import vm from "node:vm";
const base = new URL("../../CityVilleDotnet.Api/", import.meta.url);
const script = readFileSync(new URL("wwwroot/js/portal-theme.js",base),"utf8");
const key="cityville.portal.theme";
function browser({stored,blocked=false,count=1}={}) {
    let value=stored;
    const events={},docEvents={};
    const inputs=Array.from({length:count},()=>({checked:false,addEventListener(name,fn){this[name]=fn;}}));
    const labels=inputs.map(input=>({hidden:true,querySelector:()=>input}));
    const document={documentElement:{dataset:{}},readyState:"loading",
        querySelectorAll:s=>s==="[data-cv-theme-toggle]"?inputs:labels,
        addEventListener:(name,fn)=>{docEvents[name]=fn;}};
    const window={get localStorage(){
        if(blocked)throw Error("blocked");
        return {getItem:k=>{assert.equal(k,key);return value;},setItem:(k,v)=>{assert.equal(k,key);value=v;}};
    },addEventListener:(name,fn)=>{events[name]=fn;}};
    vm.runInNewContext(script,{document,window});
    return {root:document.documentElement.dataset,inputs,labels,init:()=>docEvents.DOMContentLoaded(),
        stored:()=>value,storage:e=>events.storage(e),toggle:(i,checked)=>{inputs[i].checked=checked;inputs[i].change();}};
}
test("light is default and invalid values are ignored",()=>{
    for(const stored of [undefined,"invalid"]){const b=browser({stored});assert.equal(b.root.cvTheme,"light");b.init();assert.equal(b.inputs[0].checked,false);assert.equal(b.labels[0].hidden,false);}
});
test("saved theme applies before DOM ready",()=>{
    const b=browser({stored:"dark"});assert.equal(b.root.cvTheme,"dark");b.init();assert.equal(b.inputs[0].checked,true);
});
test("switch updates preference and all controls; reload preserves it",()=>{
    const b=browser({count:2});b.init();b.toggle(0,true);assert.equal(b.stored(),"dark");assert.equal(b.inputs[1].checked,true);
    const reload=browser({stored:b.stored()});reload.init();assert.equal(reload.root.cvTheme,"dark");
    b.toggle(1,false);assert.equal(b.root.cvTheme,"light");assert.equal(b.stored(),"light");assert.equal(b.inputs[0].checked,false);
});
test("storage blocked does not prevent toggling",()=>{
    const b=browser({blocked:true});b.init();b.toggle(0,true);assert.equal(b.root.cvTheme,"dark");b.toggle(0,false);assert.equal(b.root.cvTheme,"light");
});
test("cross-tab theme changes sync and unrelated keys are ignored",()=>{
    const b=browser();b.init();b.storage({key,newValue:"dark"});assert.equal(b.inputs[0].checked,true);b.storage({key:"other",newValue:"light"});assert.equal(b.root.cvTheme,"dark");b.storage({key:null,newValue:null});assert.equal(b.root.cvTheme,"light");
});
test("four layouts use shared switch; catalog scripts remain local",()=>{
    for(const file of ["_GameLayout","_CatalogLayout","_Layout","_AdminLayout"]){
        const html=readFileSync(new URL("Pages/Shared/"+file+".cshtml",base),"utf8");
        assert.match(html,/<partial name="_ThemeSwitch"\s*\/>/);
        assert.match(html,/src="~\/js\/portal-theme\.js"/);
        assert.match(html,/href="~\/css\/portal-theme\.css"/);
        if(file==="_CatalogLayout"){assert.match(html,/script-src 'self'/);assert.doesNotMatch(html,/(?:href|src)="https?:\/\//);}
    }
    const markup=readFileSync(new URL("Pages/Shared/_ThemeSwitch.cshtml",base),"utf8");
    assert.match(markup,/type="checkbox" role="switch"/);
    assert.match(markup,/aria-label="Modo oscuro"/);
});
