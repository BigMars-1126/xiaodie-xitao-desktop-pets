// Read local Harness event envelopes. No outgoing connection or log files.
const fs=require('node:fs'),z=require('node:zlib'),p=require('node:path'),os=require('node:os');
const root=p.join(process.env.DSH_HOME||p.join(os.homedir(),'.dsh'),'sessions')
const tracks=new Map(), pending=new Map(), pattern=/(?:^|[\\/])session(?:\.v\d+)?\.jsonl(?:\.zstd)?$/i
let watcher,last='',fault=0,exists=false,started=Date.now()
function advance(s,j){
  const t=j.type,d=j.data||{},at=+j.time
  if(!Number.isFinite(at)||!t)return
  if(t==='turn/start'){s.active=true;s.start=at;s.end=null;s.tool=null;s.pulse=0;s.jobs.clear();s.state='think'}
  if(t==='job/registered')s.jobs.add(d.jobId)
  if(t==='job/settled')s.jobs.delete(d.jobId)
  if(!s.active)return
  if(t==='turn/end'){
    const kind=d.reason?.kind||d.reason||''
    s.active=false;s.state=/error|fail/.test(kind)?'error':/abort|interrupt|cancel|stop/.test(kind)?'stop':'done';s.end=at;s.tool=null
  }else if(/^(permission|approval|user-input)\/(ask|request|pending)$/.test(t))s.state='ask'
  else if(t==='llm/retry')s.state='retry'
  else if(t==='assistant/message'){s.state='write';s.pulse=at+1050;s.fx='write'}
  else if(t==='tool/call'){
    s.tool=at
    s.fx=s.state=/^(glob|read|grep|list|web|search|fetch|browse|find)/i.test(d.name)?'read':/ask_user|request_user|question/i.test(d.name)?'ask':'work'
    s.pulse=at+2000
  }else if(t==='tool/result'){s.tool=null;s.state='think'}
  else if(t==='user/message'||t==='step/start'||t==='llm/retry-started')s.state='think'
  s.at=at
}
function report(){
  const now=Date.now(),all=[...tracks.values()]
  const live=all.filter(s=>s.active && now-s.at<1800000).sort((a,b)=>b.at-a.at)
  const recent=all.filter(s=>s.end && now-s.end<(s.state==='error'?22000:8500)).sort((a,b)=>b.at-a.at)[0]
  let s=live.find(a=>a.state==='ask')||live[0]||recent
  let state=s?s.state:'idle'
  if(s&&s.active){
    if(s.pulse>now&&s.state==='think')state=s.fx
    if(s.jobs.size && state==='think')state='work'
    if(s.tool && state!=='ask' && now-s.tool>60000)state='waiting'
    if(now-s.at>210000)state='waiting'
  }
  if(!exists)state='absent'
  else if(fault&&now-fault>3000)state='fault'
  const line=[state,live.length,s?.start||0,s?.end||0].join(' ')
  if(line!==last){last=line;process.stdout.write(line+'\n')}
}
function update(file){
  let st
  try{st=fs.statSync(file)}catch{tracks.delete(file);return}
  const old=tracks.get(file)
  if(Date.now()-st.mtimeMs>1800000){tracks.delete(file);return}
  if(!st.size||old && old.size===st.size&&old.mtime===st.mtimeMs)return
  let fd
  try{
    fd=fs.openSync(file,'r')
    const inc=old&&old.size<st.size&&st.birthtimeMs===old.birth, zip=file.endsWith('.zstd')
    let start=inc?old.size:Math.max(0,st.size-8*1024*1024)
    let buf=Buffer.alloc(st.size-start)
    if(fs.readSync(fd,buf,0,buf.length,start)!==buf.length)throw Error()
    if(zip){
      if(!inc&&start){let n=buf.indexOf(Buffer.from('28b52ffd','hex'));if(n<0)throw Error();buf=buf.subarray(n)}
      buf=z.zstdDecompressSync(buf,{maxOutputLength:128*1024*1024})
    }
    const s=inc?{...old,jobs:new Set(old.jobs)}:{jobs:new Set()}
    for(const line of buf.toString('utf8').split('\n')){
      if(!line.trim())continue
      const j=JSON.parse(line)
      if(!s.start && start && !inc && /^step\/|^tool\/|^assistant\/|^turn\/end/.test(j.type)){s.start=j.time;s.active=true;s.state='think'}
      advance(s,j)
    }
    s.size=st.size;s.mtime=st.mtimeMs;s.birth=st.birthtimeMs
    tracks.set(file,s);fault=0
  }catch{
    if(!fault)fault=Date.now()
    if(old)old.size=0
    schedule(file,1600)
  }finally{if(fd!==undefined)fs.closeSync(fd)}
}
function schedule(file,delay){
  if(pending.has(file))return
  pending.set(file,setTimeout(()=>{pending.delete(file);update(file);report()},delay))
}
function scan(){
  try{
    exists=fs.existsSync(root)
    if(!exists){if(watcher)watcher.close();watcher=null;tracks.clear();report();return}
    const seen=new Set()
    function visit(dir){
      for(const d of fs.readdirSync(dir,{withFileTypes:true})){
        if(d.isSymbolicLink())continue
        const f=p.join(dir,d.name)
        if(d.isDirectory()){if(!/^(media|attachments|artifacts|blobs|files|cache)$/.test(d.name))visit(f)}
        else if(pattern.test(d.name)){seen.add(f);update(f)}
      }
    }
    visit(root)
    for(const f of tracks.keys())if(!seen.has(f))tracks.delete(f)
    if(!watcher){
      watcher=fs.watch(root,{recursive:true},(_,name)=>{
        if(name&&pattern.test(name)){const f=p.resolve(root,name);if(f.startsWith(root+p.sep))schedule(f,65)}
      })
      watcher.on('error',()=>{watcher.close();watcher=null})
    }
  }catch{if(!fault)fault=Date.now()}
  report()
}
scan();setInterval(scan,10000);setInterval(report,275)
process.stdin.resume();process.stdin.on('end',()=>process.exit(0))
process.stdout.on('error',()=>process.exit(0))