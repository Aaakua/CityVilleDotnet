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

test('engine failure handles both early and late script errors',()=>{
 const page=read(api+'Pages/Game.cshtml');
 assert.match(page,/function cvShowEngineError\(\)/);
 assert.match(page,/document.readyState === "loading"\) document.addEventListener\("DOMContentLoaded", show, \{once:true\}\)/);
 assert.match(page,/else show\(\)/);
 assert.match(page,/onerror="cvShowEngineError\(\)"/);
 assert.match(page,/catch \(error\) \{[\s\S]*?cvShowEngineError\(\);/);
});
test('mobile engine failure and contingency notices are layered above the game canvas',()=>{
 const page=read(api+'Pages/Game.cshtml');
 assert.match(page,/#cvLocalEngineError:not\(\[hidden\]\) \{ position: relative; z-index: 1060;/);
 assert.match(page,/#cvLocalEngineError:not\(\[hidden\]\) \{ position: fixed;/);
 assert.match(page,/#cvEngineCdnNotice \{ position: relative; z-index: 1047;/);
 assert.match(page,/id="cvEngineCdnNotice"/);
});
