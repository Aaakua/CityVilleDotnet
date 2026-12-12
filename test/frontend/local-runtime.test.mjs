import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const root=new URL('../../',import.meta.url);
const read=p=>readFileSync(new URL(p,root),'utf8');
const api='CityVilleDotnet.Api/';
test('emulator CDN contingency is explicit and pinned; local stays default',()=>{
 const code=read(api+'Pages/Game.cshtml.cs');
 assert.match(code,/UseEngineCdn => Request.Query\["engine"\] == "cdn"/);
 assert.ok(code.includes('https://unpkg.com/swf2es@0.1.51'));
 assert.ok(code.includes('https://unpkg.com/@ruffle-rs/ruffle@0.7.1/ruffle.js'));
 assert.match(code,/Swf2EsModule => UseEngineCdn \? Swf2EsCdn : Url.Content\("~\/emulators\/swf2es\/dist\/swf2es.js"\)/);
 assert.match(code,/RuffleModule => UseEngineCdn \? RuffleCdn : Url.Content\("~\/ruffle\/ruffle.js\?v=3"\)/);
});
test('missing local emulator remains explicit and both CDN alternatives are visible',()=>{
 const page=read(api+'Pages/Game.cshtml');
 assert.match(page,/if \(!@Json.Serialize\(Model.UseEngineCdn\) && !@Json.Serialize\(Model.HasLocalSwf2Es\)\) throw/);
 assert.match(page,/id="cvLocalEngineError"/);
 for(const link of ['?player=swf2es','?player=ruffle','?player=swf2es&amp;engine=cdn','?player=ruffle&amp;engine=cdn'])assert.ok(page.includes('href="'+link+'"'));
 assert.match(page,/notice.hidden = false/);
 assert.match(page,/src="@Model.RuffleModule"/);
 assert.match(page,/if \(Model.UseEngineCdn\)/);
});
test('game layout loads local libraries and uses Bootstrap 5 collapse and dropdown',()=>{
 const layout=read(api+'Pages/Shared/_GameLayout.cshtml');
 assert.doesNotMatch(layout,/(?:href|src)="https?:\/\//);
 for(const p of ['lib/bootstrap/css/bootstrap.min.css','lib/bootstrap/js/bootstrap.bundle.min.js','lib/bootstrap-icons/bootstrap-icons.min.css']){
  assert.ok(layout.includes('~/'+p));assert.ok(read(api+'wwwroot/'+p).length>100);
 }
 assert.match(layout,/data-bs-toggle="collapse"/);assert.match(layout,/data-bs-toggle="dropdown"/);
 assert.doesNotMatch(layout,/data-toggle=|data-target=/);
 assert.match(read(api+'Pages/Shared/_CheatMenu.cshtml'),/data-bs-target="#cheatPanel"/);
});
test('lab mounts local libraries despite the external asset bind',()=>{
 const compose=read('compose.lab.yml');
 for(const p of ['lib/bootstrap','lib/bootstrap-icons','css/site.css'])assert.ok(compose.includes('./'+api+'wwwroot/'+p+':/app/wwwroot/'+p+':ro'));
});
