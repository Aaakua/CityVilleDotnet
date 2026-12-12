import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const root=new URL('../../',import.meta.url);
const read=p=>readFileSync(new URL(p,root),'utf8');
const api='CityVilleDotnet.Api/';
test('emulator resolver never selects a CDN',()=>{
 const code=read(api+'Pages/Game.cshtml.cs');
 assert.match(code,/Swf2EsModule => Url.Content\("~\/emulators\/swf2es\/dist\/swf2es.js"\)/);
 assert.match(code,/HasLocalSwf2Es => System.IO.File.Exists/);
 assert.doesNotMatch(code,/unpkg\.com|Request\.Query\["engine"\]/);
});
test('missing local emulator has an explicit visible error and local fallback choice',()=>{
 const page=read(api+'Pages/Game.cshtml');
 assert.match(page,/if \(!@Json.Serialize\(Model.HasLocalSwf2Es\)\) throw/);
 assert.match(page,/id="cvLocalEngineError"/);
 assert.match(page,/href="\?player=ruffle"/);
 assert.match(page,/notice.hidden = false/);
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
