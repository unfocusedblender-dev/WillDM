const server=require('http').createServer((q,r)=>{
 switch(q.url){
 case '/html':r.setHeader('Content-Type','text/html');return r.end('<html>Sign in</html>')
 case '/fake':return r.end('<!DOCTYPE html><title>Leaving Kreo</title>')
 case '/shortcut':return r.end('[InternetShortcut]\nURL=https://example.org')
 case '/redirect':r.writeHead(302,{Location:'/final.zip'});return r.end()
 case '/filename':r.setHeader('Content-Disposition',"attachment; filename*=UTF-8''real%20file.zip")
 }
 r.end('PK-sample')
}).listen(18987,'127.0.0.1',()=>require('child_process').spawn('work/guard-test.exe',[],{stdio:'inherit',windowsHide:true}).on('exit',code=>{process.exitCode=code;server.close()}))
