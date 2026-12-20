/* Catch explicitly downloadable links before the browser opens its Save As dialog. */
let captureEnabled=false
chrome.storage.local.get({auto:true}).then(({auto})=>captureEnabled=auto).catch(()=>{})
chrome.storage.onChanged.addListener((changes,area)=>{if(area==='local'&&changes.auto)captureEnabled=changes.auto.newValue!==false})
window.addEventListener('click',async event=>{
 if(!captureEnabled||!event.isTrusted||event.defaultPrevented||event.button!==0||event.altKey||event.ctrlKey||event.metaKey||event.shiftKey)return
 const anchor=event.target instanceof Element?event.target.closest('a[href]'):null
 if(!anchor||anchor.target&&anchor.target!=='_self'||anchor.hasAttribute('ping'))return
 const url=new URL(anchor.href,location.href)
 if(!/^https?:$/.test(url.protocol)||url.username||url.password)return
 const extension=/\.(zip|rar|7z|tar|gz|bz2|xz|exe|msi|msix|appx|msp|apk|iso|dmg)$/i.test(url.pathname)
 if(!anchor.hasAttribute('download')&&!extension)return
 if(/\.torrent$/i.test(url.pathname)||/\.torrent$/i.test(anchor.download))return
 event.preventDefault()
 try{
  const response=await chrome.runtime.sendMessage({directDownload:true,url:url.href,name:anchor.download||''})
  if(response===true)return
 }catch{}
 // Explicitly replay the original link. Scripted clicks are ignored by this listener.
 anchor.click()
})

