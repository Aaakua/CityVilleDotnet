// Read-only comparison of declared and visible saved macro children.
// No reconstruction of original origin, rotation, eligibility or missing buildings.
export function indexMacros(records,objects){
 const groups=new Map(),byId=new Map(),byParent=new Map();
 for(const o of objects??[]){
   if(!o||!Number.isSafeInteger(o.id))continue;
   if(!byId.has(o.id))byId.set(o.id,[]);
   byId.get(o.id).push(o);
   if(typeof o.parentMacroObjectId==='string'&&o.parentMacroObjectId){
     if(!byParent.has(o.parentMacroObjectId))byParent.set(o.parentMacroObjectId,[]);
     byParent.get(o.parentMacroObjectId).push(o);
   }
 }
 for(const r of records??[]){
   if(!r||typeof r.name!=='string'||!r.name)continue;
   if(!groups.has(r.name))groups.set(r.name,[]);
   groups.get(r.name).push(r);
 }
 return {groups,byId,byParent};
}
export function inspectMacro(index,name,layout){
 const records=index.groups.get(name)??[];
 if(records.length!==1)return {status:records.length?'ambiguous-parent':'missing-parent'};
 const record=records[0],ids=Array.isArray(record.childIds)?record.childIds:[];
 const seen=new Set(),duplicateIds=[],invalidIds=[],missingIds=[],ambiguousIds=[],wrongParentIds=[],children=[];
 for(const id of ids){
   if(!Number.isSafeInteger(id)){invalidIds.push(id);continue;}
   if(seen.has(id)){duplicateIds.push(id);continue;}
   seen.add(id);
   const rows=index.byId.get(id)??[];
   if(!rows.length){missingIds.push(id);continue;}
   if(rows.length!==1){ambiguousIds.push(id);continue;}
   const child=rows[0];
   if(child.parentMacroObjectId!==name){wrongParentIds.push(id);continue;}
   children.push(child);
 }
 const unlistedIds=(index.byParent.get(name)??[]).filter(o=>!seen.has(o.id)).map(o=>o.id);
 const expected=new Map(),actual=new Map(),invalidDeclared=[];
 for(const child of layout?.children??[]){
   if(typeof child?.itemName!=='string'||!child.itemName){invalidDeclared.push(child?.id??null);continue;}
   expected.set(child.itemName,(expected.get(child.itemName)??0)+1);
 }
 for(const child of children){
   // A construction site may retain the exact declared target. Upgrades are
   // not inferred from suffixes or guessed inheritance.
   const key=child.targetBuildingName??child.itemName;
   if(typeof key==='string'&&key)actual.set(key,(actual.get(key)??0)+1);
 }
 const comparable=layout?.status==='declared'&&expected.size>0&&!invalidDeclared.length;
 const missingItems=[],extraItems=[];
 if(comparable){
   for(const [item,count] of expected){const delta=count-(actual.get(item)??0);if(delta>0)missingItems.push({item,count:delta});}
   for(const [item,count] of actual){const delta=count-(expected.get(item)??0);if(delta>0)extraItems.push({item,count:delta});}
 }
 return {status:'observed',record,children,duplicateIds,invalidIds,missingIds,ambiguousIds,wrongParentIds,unlistedIds,comparable,missingItems,extraItems,invalidDeclared};
}
