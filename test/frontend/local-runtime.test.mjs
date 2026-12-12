import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const api=new URL('../../CityVilleDotnet.Api/',import.meta.url);
const read=p=>readFileSync(new URL(p,api),'utf8');
test('native document restricts script, styles and connections to same origin',()=>{
 const code=read('Pages/Native.cshtml.cs');
 assert.match(code,/Response.Headers\["Content-Security-Policy"\] = NativeContentSecurityPolicy/);
 for(const d of ["default-src 'self'","script-src 'self'","style-src 'self'","connect-src 'self'","object-src 'none'","base-uri 'none'","form-action 'self'"])assert.ok(code.includes(d));
 assert.doesNotMatch(code,/unsafe-inline|unsafe-eval/);
});
test('native markup is local and snapshot refuses redirects',()=>{
 assert.doesNotMatch(read('Pages/Native.cshtml'),/(?:href|src)="https?:\/\//);
 const code=read('wwwroot/native/native-city.mjs');
 assert.match(code,/url.origin!==location.origin/);
 assert.match(code,/fetch\(url,\{credentials:'same-origin',cache:'no-store',redirect:'error',signal:controller.signal,headers:\{Accept:'application\/json'\}\}\)/);
});
