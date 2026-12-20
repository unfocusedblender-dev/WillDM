const fs=require('fs'),crypto=require('crypto'),http=require('http'),cp=require('child_process'),path=require('path'),net=require('net')
const aria=path.join(process.env.LOCALAPPDATA,'WillDM','tools','aria2c.exe')
function enc(x){if(typeof x==='string')x=Buffer.from(x);if(Buffer.isBuffer(x))return Buffer.concat([Buffer.from(x.length+':'),x]);if(typeof x==='number')return Buffer.from('i'+x+'e');if(Array.isArray(x))return Buffer.concat([Buffer.from('l'),...x.map(enc),Buffer.from('e')]);return Buffer.concat([Buffer.from('d'),...Object.keys(x).sort().flatMap(k=>[enc(k),enc(x[k])]),Buffer.from('e')])}
const root=fs.mkdtempSync(path.resolve('work/magnet-test-'));const seedDir=path.join(root,'seed'),metaDir=path.join(root,'meta');fs.mkdirSync(path.join(seedDir,'WillDM metadata example'),{recursive:true});fs.mkdirSync(metaDir)
let b=Buffer.alloc(16384,71),c=Buffer.alloc(16384,72),sha=x=>crypto.createHash('sha1').update(x).digest()
fs.writeFileSync(path.join(seedDir,'WillDM metadata example','one.txt'),b);fs.writeFileSync(path.join(seedDir,'WillDM metadata example','two.txt'),c)
let info={name:'WillDM metadata example','piece length':16384,pieces:Buffer.concat([sha(b),sha(c)]),files:[{length:b.length,path:['one.txt']},{length:c.length,path:['two.txt']}],private:1}
const hash=sha(enc(info)).toString('hex');let seed,probe,deadline
let reservation=net.createServer();reservation.listen(0,'127.0.0.1',()=>{let port=reservation.address().port;reservation.close(()=>{
 const tracker=http.createServer((q,r)=>{let peer=Buffer.from([127,0,0,1,port>>8,port&255]);r.end(enc({interval:3,peers:peer}))})
 tracker.listen(0,'127.0.0.1',()=>{
  let announce='http://127.0.0.1:'+tracker.address().port+'/announce';let file=path.join(root,'metadata.torrent');fs.writeFileSync(file,enc({announce,info}))
  let args=['--no-conf=true','--enable-dht=false','--enable-dht6=false','--bt-enable-lpd=false','--disable-ipv6=true']
  seed=cp.spawn(aria,[...args,'--listen-port='+port,'--seed-time=1','--seed-ratio=0.0','--check-integrity=true','--dir='+seedDir,file],{windowsHide:true,stdio:'ignore'})
  let finish=code=>{clearTimeout(deadline);if(seed&&!seed.killed)seed.kill();if(probe&&!probe.killed)probe.kill();tracker.close();process.exitCode=code}
  setTimeout(()=>{
   probe=cp.spawn(aria,[...args,'--bt-metadata-only=true','--bt-save-metadata=true','--bt-stop-timeout=15','--seed-time=0','--dir='+metaDir,'magnet:?xt=urn:btih:'+hash+'&tr='+encodeURIComponent(announce)],{windowsHide:true,stdio:'pipe'})
   probe.stdout.on('data',()=>{});probe.stderr.on('data',()=>{})
   probe.on('exit',code=>{let files=fs.readdirSync(metaDir).filter(n=>n.endsWith('.torrent'));console.log('Local magnet metadata:',code,files.length);finish(code===0&&files.length===1?0:1)})
   deadline=setTimeout(()=>finish(1),20000)
  },1500)
 })
})})
