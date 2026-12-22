(() => {
 let host, player, current='', timer, button, hint, close, pinned=false, prefetched='', playbackSince=0
 const hide=()=>{if(!pinned&&host)host.style.opacity='0.25'}
 const reveal=()=>{if(!host)return;host.style.opacity='1';clearTimeout(timer);timer=setTimeout(hide,4500)}
 function mount(p){
  host=document.createElement('div')
  host.id='willdm-player-panel'
  host.style.cssText='position:absolute;top:14px;right:16px;z-index:2147483000;transition:opacity .2s;pointer-events:auto;max-width:95%;'
  const root=host.attachShadow({mode:'closed'})
  root.innerHTML=`<style>
   :host{color-scheme:light}section{background:#10253e;border:1px solid #ffffff66;box-shadow:0 3px 12px #0005;border-radius:8px;overflow:hidden;color:white;font:13px "Segoe UI",Arial,sans-serif}
   div{display:flex;align-items:stretch}button{font:600 13px "Segoe UI",Arial,sans-serif;border:0;cursor:pointer;color:white;background:transparent;padding:9px 10px}
   button:first-child{display:flex;align-items:center;gap:7px;background:#0763cc}button:hover{background:#23496f}button:first-child:hover{background:#0055af}
   button:focus-visible{outline:2px solid white;outline-offset:-3px}button:disabled{opacity:.8}small{display:block;padding:8px 10px;font:12px "Segoe UI",Arial,sans-serif;max-width:196px}small:empty{display:none}
   svg{width:17px;height:17px}.compact span,.compact button+button,.compact small{display:none}
   </style><section><div><button title="Choose video quality in WillDM"><svg viewBox="0 0 20 20" fill="none" stroke="currentColor" stroke-linecap="round" stroke-width="2"><path d="M10 2v11m-5-5 5 5 5-5M3 14v3h14v-3"/></svg><span>Download this video</span></button><button title="Collapse WillDM" aria-label="Collapse WillDM">×</button></div><small role="status"></small></section>`
  const panel=root.querySelector('section')
  ;[button,close]=root.querySelectorAll('button')
  hint=root.querySelector('small')
  for(const event of ['mousedown','pointerdown','click','dblclick','keydown','keyup'])host.addEventListener(event,e=>e.stopPropagation())
  host.onmouseenter=()=>{pinned=true;reveal()}
  host.onmouseleave=()=>{pinned=false;reveal()}
  close.onclick=()=>panel.classList.add('compact')
  button.onclick=async e=>{
   if(!e.isTrusted)return
   if(panel.classList.contains('compact')){panel.classList.remove('compact');return}
   const b=button,h=hint
   b.disabled=true;h.textContent='Opening WillDM…'
   try{
    const ok=await chrome.runtime.sendMessage({video:true,url:location.href})
    h.textContent=ok?'Choose a quality in WillDM':'WillDM did not open. Check the desktop app.'
   }catch{h.textContent='Refresh this page to reconnect WillDM.'}
   finally{b.disabled=false;setTimeout(()=>{h.textContent=''},5500)}
  }
  p.append(host);reveal()
 }
 function render(){
  const p=location.pathname==='/watch'&&document.querySelector('#movie_player, .html5-video-player')
  const id=new URL(location.href).searchParams.get('v')
  if(!p||!id||p!==player||id!==current||!host?.isConnected){
   if(player)player.removeEventListener('pointermove',reveal)
   host?.remove();host=null;player=null;pinned=false
   if(!p||!id)return
   player=p;current=id;prefetched='';playbackSince=0;mount(p);player.addEventListener('pointermove',reveal,{passive:true})
  }
  host.style.display=p.classList.contains('ad-showing')?'none':'block'
  const video=p.querySelector('video')
  if(document.visibilityState==='visible'&&video&&!video.paused&&!p.classList.contains('ad-showing')){
   if(!playbackSince)playbackSince=Date.now()
   if(prefetched!==id&&Date.now()-playbackSince>=3000){
    prefetched=id
    chrome.runtime.sendMessage({prefetchVideo:true}).catch(()=>{})
   }
  }else playbackSince=0
 }
 document.addEventListener('yt-navigate-finish',render)
 setInterval(render,1100);render()
})()

