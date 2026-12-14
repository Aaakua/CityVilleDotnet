// Offline comparison of literal paths. A missing filename alone does not prove an in-game failure.
import fs from 'node:fs';
import path from 'node:path';
const [root,audit,out]=process.argv.slice(2);
if(!root||!audit||!out)throw Error('Usage: node audit-local.mjs wwwroot audit-folder results.json');
const lower=s=>s.toLowerCase();
const assets=new Set();
function walk(dir,prefix){
 for(const e of fs.readdirSync(dir,{withFileTypes:true})){
  if(e.isSymbolicLink())continue;
  if(e.isDirectory())walk(path.join(dir,e.name),prefix+e.name+'/');
  else if(e.isFile())assets.add(prefix+e.name);
 }
}
walk(path.join(root,'assets'),'assets/');
const folded=new Set(Array.from(assets,lower));
const manifest=path.join(root,'local-art-v1','manifest.json');
const local=new Set(fs.existsSync(manifest)?JSON.parse(fs.readFileSync(manifest,'utf8').replace(/^\uFEFF/,'')).map(e=>lower(e.path)):[]);
const rows=new Map();
for(const line of fs.readFileSync(path.join(audit,'all_xml_references.csv'),'utf8').split(/\r?\n/).slice(1)){
 const m=/^([^,"]+),([a-z_]+),/.exec(line);
 if(m)rows.set(m[1],m[2]);
}
const report={auditRows:rows.size,filesUnderAssets:assets.size,sources:{},paths:{}};
for(const name of ['gameSettings.xml','gameSettingsClient.xml','questSettings.xml','craft_collections.xml','effectsConfig.xml','creatives.xml','amf_settings.xml']){
 const file=path.join(root,name);
 if(!fs.existsSync(file))continue;
 const text=fs.readFileSync(file,'utf8').replace(/<!--[\s\S]*?-->/g,'');
 const refs=new Set(Array.from(text.matchAll(/=\s*["'](assets\/[^<>"'{}?#]+\.(?:png|gif|swf|jpe?g|mp3|xml|flv))["']/gi),m=>m[1]));
 report.sources[name]=refs.size;
 for(const p of refs){
  const status=assets.has(p)?'exact':folded.has(lower(p))?'case':local.has(lower(p))?'local':'unresolved';
  const entry=report.paths[p]??={audit:rows.get(p)??'outside',status,sources:[]};
  entry.sources.push(name);
 }
}
const count={};
for(const v of Object.values(report.paths))count[v.status]=(count[v.status]??0)+1;
report.count=count;
fs.writeFileSync(out,JSON.stringify(report,null,2));
console.log(report.auditRows,report.sources,count);
