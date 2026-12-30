const fs=require('node:fs'),z=require('node:zlib'),p=require('node:path'),{spawn}=require('node:child_process'),{once}=require('node:events');
const base=p.join(__dirname,'mock-'+Date.now()),home=p.join(base,'sessions','workspace');
const make=key=>{const d=p.join(home,key);fs.mkdirSync(d,{recursive:true});return p.join(d,'session.v4.jsonl.zstd')};
const a=make('a'),b=make('b');
const log=(file,type,data={})=>fs.appendFileSync(file,z.zstdCompressSync(Buffer.from(JSON.stringify({type,data,time:Date.now()})+'\n')));
const send=(type,data,f=a)=>log(f,type,data);
const child=spawn(process.execPath,[p.join(__dirname,'watch.cjs')],{env:{...process.env,DSH_HOME:base}});
const received=[];
child.stdout.on('data',b=>{for(let line of b.toString().trim().split('\n')){received.push(line);console.log(line)}});child.stderr.pipe(process.stderr);
async function expect(s){
 const until=Date.now()+3700;
 while(!received.some(v=>v.startsWith(s+' '))){if(Date.now()>until)throw Error('Missing '+s);await new Promise(r=>setTimeout(r,35))}
 received.length=0
}
(async()=>{
 try{
  await expect('idle 0');send('turn/start');send('step/start');await expect('think 1');
  send('tool/call',{name:'read'});send('tool/result');send('step/start');await expect('read 1');
  send('tool/call',{name:'pwsh'});await expect('work 1');
  send('turn/start',{},b);await expect('think 2');
  send('turn/end',{reason:{kind:'completed'}},b);await expect('work 1');
  send('tool/result');send('llm/retry');await expect('retry 1');
  send('llm/retry-started');await expect('think 1');
  send('assistant/message');await expect('write 1');
  send('turn/end',{reason:{kind:'completed'}});await expect('done 0');
  send('turn/start');send('tool/call',{name:'ask_user'});await expect('ask 1');
  send('turn/end',{reason:{kind:'cancelled'}});await expect('stop 0');
  const c=make('new-session');send('turn/start',{},c);send('turn/end',{reason:{kind:'error'}},c);await expect('error 0');
  console.log('All state checks passed.')
 }catch(e){console.error(e);process.exitCode=1}finally{child.stdin.end()}
})()