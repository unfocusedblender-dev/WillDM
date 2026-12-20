let cp=require('child_process'),p=cp.spawn('outputs/Bridge.exe',['chrome-extension://bchinmcabcndglghfpbcfppkegpkgipc/'],{windowsHide:true})
let b=Buffer.from(JSON.stringify({url:'file:///test',video:true})),h=Buffer.alloc(4);h.writeUInt32LE(b.length);p.stdin.end(Buffer.concat([h,b]));p.stdout.on('data',x=>console.log(x.toString()))
