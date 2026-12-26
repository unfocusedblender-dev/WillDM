const b=Buffer.alloc(4194304);for(let i=0;i<b.length;i++)b[i]=i%251;
const server=require('http').createServer((q,r)=>{let m=q.headers.range?.match(/bytes=(\d+)-(\d+)/);console.log(q.url,q.headers.range);
if(m&&q.url!='/plain'){let a=+m[1],z=+m[2];r.writeHead(206,{'Content-Range':'bytes '+a+'-'+z+'/'+b.length,...(q.url==='/untagged'?{}:{ETag:'"abc"'})});r.end(b.subarray(a,z+1))}else r.end(b)}).listen(18974,'127.0.0.1',()=>require('child_process').spawn('work/test.exe',[],{stdio:'inherit',windowsHide:true}).on('exit',code=>{process.exitCode=code;server.close()}))


