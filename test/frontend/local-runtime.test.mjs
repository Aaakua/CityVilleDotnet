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
