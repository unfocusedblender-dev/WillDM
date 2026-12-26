const bypass=new Map()
function allowBrowser(url){for(const [key,expiry] of bypass)if(expiry<=Date.now())bypass.delete(key);bypass.set(url,Date.now()+30000)}
const web=u=>/^https?:\/\//i.test(u||'')
chrome.runtime.onInstalled.addListener(()=>{
 chrome.storage.local.get({setupOffered:false}).then(async settings=>{
  if(settings.setupOffered)return
  await chrome.tabs.create({url:chrome.runtime.getURL('setup.html')})
  await chrome.storage.local.set({setupOffered:true})
 })
 chrome.contextMenus.create({id:'file',title:'Download with WillDM',contexts:['link','video','audio','image']})
 chrome.contextMenus.create({id:'browser-settings',title:'Browser download settings',contexts:['action']})
 chrome.contextMenus.create({id:'video',title:'Download video from this page',contexts:['page','video','link']})
 chrome.storage.local.get({auto:true}).then(({auto})=>chrome.contextMenus.create({id:'auto',type:'checkbox',checked:auto,title:'Catch browser downloads',contexts:['action']}))
})
async function send(url,video=false){
 if(!web(url))return false
 try{
  const reply=await chrome.runtime.sendNativeMessage('com.willdm.bridge',{url,video})
  if(reply.error)throw Error(reply.error)
  await chrome.action.setBadgeText({text:''})
  return reply.ok===true
 }catch(e){
  await chrome.action.setBadgeText({text:'!'})
  await chrome.action.setTitle({title:'WillDM: '+e.message})
  return false
 }
}
chrome.contextMenus.onClicked.addListener((i,t)=>{
 if(i.menuItemId==='auto')chrome.storage.local.set({auto:i.checked})
 else if(i.menuItemId==='browser-settings')chrome.tabs.create({url:'chrome://settings/downloads'})
 else if(i.menuItemId==='video')send(i.linkUrl||t.url,true)
 else send(i.srcUrl||i.linkUrl)
})
chrome.action.onClicked.addListener(t=>send(t.url,true))
chrome.runtime.onMessage.addListener((m,s,reply)=>{
 if(m.prefetchVideo&&s.tab&&!s.tab.incognito){
  const source=new URL(s.url||s.tab.url||'https://invalid.invalid')
  const id=source.searchParams.get('v')
  if(source.hostname==='www.youtube.com'&&source.pathname==='/watch'&&/^[A-Za-z0-9_-]{11}$/.test(id||'')){
   chrome.storage.local.get({auto:true}).then(({auto})=>auto?chrome.runtime.sendNativeMessage('com.willdm.bridge',{url:'https://www.youtube.com/watch?v='+id,prefetch:true}):{ok:false}).then(r=>reply(r.ok===true),()=>reply(false));return true
  }
  reply(false);return true
 }
 if(m.video&&s.tab){send(m.url||s.url||s.tab.url,true).then(reply);return true}
 if(m.directDownload&&s.tab&&!s.tab.incognito&&web(m.url)){
  chrome.storage.local.get({auto:true}).then(({auto})=>auto?handoff({url:m.url,name:m.name||'',bytes:-1,automatic:true,video:false}):false).then(ok=>{if(!ok)allowBrowser(m.url);reply(ok)},()=>{allowBrowser(m.url);reply(false)});return true
 }
})
function handoff(data){
 return new Promise((resolve,reject)=>{
  const port=chrome.runtime.connectNative('com.willdm.bridge')
  port.onDisconnect.addListener(()=>{const error=chrome.runtime.lastError;resolve(false)})
  port.onMessage.addListener(msg=>{
   if(msg.pending)return
   resolve(msg.ok===true)
   port.disconnect()
  })
  port.postMessage(data)
 })
}
chrome.downloads.onCreated.addListener(async d=>{
 const bypassUntil=bypass.get(d.url);if(bypassUntil){bypass.delete(d.url);if(bypassUntil>Date.now())return}
 if(d.incognito||d.byExtensionId||d.state!=='in_progress'||d.paused||!web(d.finalUrl||d.url)||d.danger&&d.danger!=='safe'||!(await chrome.storage.local.get({auto:true})).auto)return
 if(/\.torrent(?:$|[?#])/i.test(d.filename||d.finalUrl||d.url)||/application\/x-bittorrent/i.test(d.mime||""))return
 if(/^(text\/html|application\/xhtml\+xml|text\/uri-list)/i.test(d.mime||''))return
 try{await chrome.downloads.pause(d.id)}catch{return}
 try{
  const [latest]=await chrome.downloads.search({id:d.id})
  if(!latest||latest.state!=='in_progress')return
  const url=latest.finalUrl||d.finalUrl||latest.url||d.url
  const name=(latest.filename||d.filename||'').split(/[\\/]/).pop()
  const bytes=latest.totalBytes>0?latest.totalBytes:d.totalBytes>0?d.totalBytes:-1
  if(web(url)&&!(/\.(url|website|webloc|lnk|scf)$/i.test(name))&&await handoff({url,name,bytes,automatic:true,video:false})){
   await chrome.downloads.cancel(d.id)
   return
  }
 }catch{}
 await chrome.downloads.resume(d.id).catch(()=>{})
})

chrome.downloads.onChanged.addListener(async change=>{
 if(change.state?.current!=='complete')return
 try{
  const [item]=await chrome.downloads.search({id:change.id})
  if(!item||item.incognito||item.byExtensionId||item.danger&&item.danger!=='safe'||!item.exists||!(/\.torrent$/i.test(item.filename||'')))return
  if(!(await chrome.storage.local.get({auto:true})).auto)return
  await chrome.runtime.sendNativeMessage('com.willdm.bridge',{torrentFile:item.filename})
 }catch{}
})




