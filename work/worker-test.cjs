const assert=require('assert')
let changes,posted,messageListener;let calls=[],listener,reply,disconnect,request
const port={onDisconnect:{addListener(fn){disconnect=fn}},onMessage:{addListener(fn){reply=fn}},postMessage(msg){request=msg},disconnect(){}}
let item={id:31,state:'in_progress',paused:true,filename:'C:\\Downloads\\driver.zip',finalUrl:'https://example.net/real?token=example',totalBytes:1234}
global.chrome={runtime:{onInstalled:{addListener(){}},onMessage:{addListener(fn){messageListener=fn}},connectNative:()=>port,sendNativeMessage:async(host,message)=>{posted=message;return {ok:true}}},downloads:{onCreated:{addListener(fn){listener=fn}},onChanged:{addListener(fn){changes=fn}},search:async()=>[item],pause:async()=>calls.push('pause'),resume:async()=>calls.push('resume'),cancel:async()=>calls.push('cancel')},storage:{local:{get:async()=>({auto:true})}},contextMenus:{onClicked:{addListener(){}}},action:{onClicked:{addListener(){}},setBadgeText(){}}}
require('../outputs/Chrome/worker.js')
;(async()=>{let d={id:31,url:'https://example.com/url',state:'in_progress',danger:'safe'}
for(let scenario of ['ok','failed','disconnect']){
 let p=listener(d);await new Promise(r=>setImmediate(r))
 assert.equal(request.url,item.finalUrl);assert.equal(request.name,'driver.zip');assert.equal(request.bytes,1234)
 reply({pending:true});assert.equal(calls.at(-1),'pause')
 if(scenario==='disconnect')disconnect();else reply({ok:scenario==='ok'})
 await p
}
let preflight=new Promise(resolve=>messageListener({directDownload:true,url:item.finalUrl,name:'driver.zip'},{tab:{incognito:false}},resolve))
await new Promise(r=>setImmediate(r))
assert.equal(request.url,item.finalUrl);assert.equal(request.name,'driver.zip')
reply({ok:false});assert.equal(await preflight,false)
let before=calls.length
await listener({...d,url:item.finalUrl})
assert.equal(calls.length,before)
const prefetched=await new Promise(resolve=>messageListener({prefetchVideo:true},{url:'https://www.youtube.com/watch?v=aqz-KE-bpKQ&t=10',tab:{incognito:false}},resolve))
assert.equal(prefetched,true)
assert.deepEqual(posted,{url:'https://www.youtube.com/watch?v=aqz-KE-bpKQ',prefetch:true})
await listener({...d,mime:'text/html'})
assert.deepEqual(calls,['pause','cancel','pause','resume','pause','resume']);item={...item,state:'complete',exists:true,filename:'C:\\Downloads\\fixture.torrent'};await changes({id:31,state:{current:'complete'}});assert.equal(posted.torrentFile,item.filename);console.log('Browser simulations passed',calls)})()


