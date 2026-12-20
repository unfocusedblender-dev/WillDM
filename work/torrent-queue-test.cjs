const fs=require('fs'),crypto=require('crypto'),http=require('http'),cp=require('child_process')
function enc(x){
 if(typeof x==='string')x=Buffer.from(x)
 if(Buffer.isBuffer(x))return Buffer.concat([Buffer.from(x.length+':'),x])
 if(typeof x==='number')return Buffer.from('i'+x+'e')
 if(Array.isArray(x))return Buffer.concat([Buffer.from('l'),...x.map(enc),Buffer.from('e')])
 return Buffer.concat([Buffer.from('d'),...Object.keys(x).sort().flatMap(k=>[enc(k),enc(x[k])]),Buffer.from('e')])
}
const a=Buffer.alloc(1048576,65),b=Buffer.alloc(1048576,66)
const hash=x=>crypto.createHash('sha1').update(x).digest()
const pieces=[]
for(const data of [a,b])for(let i=0;i<data.length;i+=16384)pieces.push(hash(data.subarray(i,i+16384)))
const name='WillDM test files'
const server=http.createServer((q,r)=>{
 if(q.url.startsWith('/announce')){return r.end('d8:intervali60e5:peers0:e')}
 let data=decodeURIComponent(q.url).endsWith('/first.txt')?a:b
 let range=q.headers.range?.match(/bytes=(\d+)-(\d*)/),start=range?+range[1]:0,end=range&&range[2]?+range[2]:data.length-1
 r.writeHead(range?206:200,{'Content-Length':end-start+1,'Content-Range':'bytes '+start+'-'+end+'/'+data.length})
 let p=start;let t=setInterval(()=>{if(r.destroyed||p>end){clearInterval(t);r.end();return}let endChunk=Math.min(p+16384,end+1);r.write(data.subarray(p,endChunk));p=endChunk},20)
})
server.listen(0,'127.0.0.1',()=>{
 const base='http://127.0.0.1:'+server.address().port
 const info={name,'piece length':16384,pieces:Buffer.concat(pieces),files:[{length:a.length,path:['first.txt']},{length:b.length,path:['second.txt']}],private:1}
 fs.writeFileSync('work/multi-fixture.torrent',enc({announce:base+'/announce',info,'url-list':base+'/'}))
 const path=fs.mkdtempSync('work/torrent-run-')
 const child=cp.spawn('work/torrent-queue-test.exe',[path],{stdio:'inherit',windowsHide:true})
 child.on('exit',code=>{
  server.close()
  if(code!==0){process.exitCode=code;return}
  const first=fs.readFileSync(path+'/'+name+'/first.txt')
  if(!first.equals(a)||fs.existsSync(path+'/'+name+'/second.txt'))throw Error('Incorrect file selection')
  console.log('Selected first file only; exact bytes verified')
 })
})
