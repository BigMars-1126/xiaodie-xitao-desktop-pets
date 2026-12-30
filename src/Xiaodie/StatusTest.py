"""Integration tests for LinkTest.exe. All input here is synthetic metadata."""
from pathlib import Path
import tempfile,subprocess,sqlite3,sys,hashlib
exe=Path(sys.argv[1]).resolve()
n=2_000_000_000
with tempfile.TemporaryDirectory(prefix='gpt-case-',dir=exe.parent) as d:
    root=Path(d)
    def check(key,count=0):
        def signature():
            return {f.name:hashlib.sha256(f.read_bytes()).hexdigest() for f in root.glob('*.sqlite')}
        before=signature()
        subprocess.run([str(exe),str(root),str(n),str(n-4000),key,str(count)],check=True,timeout=5)
        assert before==signature(), 'read modified a fixture database'
    check('absent')
    state=sqlite3.connect(root/'state_5.sqlite')
    hist=sqlite3.connect(root/'thread_history_1.sqlite')
    # Deliberately no title, message or tool argument columns.
    state.execute('create table threads(id text,originator text,model_provider text,thread_source text,archived int,updated_at integer)')
    hist.execute('create table thread_turns(thread_id text,turn_id text,rollout_ordinal integer,status text,started_at integer,completed_at integer)')
    hist.execute('create table thread_items(thread_id text,turn_id text,rollout_ordinal integer,item_type text,created_at_ms integer,started_at_ms integer,completed_at_ms integer)')
    def entry(k,item='reasoning',client='Codex Desktop',provider='openai',source='user',archived=0,age=20,seen=1):
        state.execute("insert into threads values(?,?,?,?,?,?)",(k,client,provider,source,archived,n-seen))
        hist.execute("insert into thread_turns values(?,?,1,'inProgress',?,null)",(k,k,n-age))
        hist.execute("insert into thread_items values(?,?,2,?,?,null,null)",(k,k,item,(n-seen)*1000))
        state.commit()
        hist.commit()
    entry('other',client='unrelated_app')
    entry('agent',source='subagent')
    entry('alt',provider='unrelated_provider')
    entry('archived',archived=1)
    entry('stale',age=3800,seen=2000)
    entry('abandoned',age=500)
    hist.execute("insert into thread_turns values('abandoned','later',3,'completed',?,?)",(n-200,n-150))
    hist.commit()
    check('idle')
    entry('current')
    check('think',1)
    for action,key in [('commandExecution','work'),('fileChange','work'),('webSearch','read'),('agentMessage','write'),('imageGeneration','paint'),('unknown','processing')]:
        hist.execute("update thread_items set item_type=? where thread_id='current'",(action,))
        hist.commit()
        check(key,1)
    entry('newest','imageView',age=4)
    check('read',2)
    hist.execute("update thread_turns set status='completed',completed_at=? where thread_id='newest'",(n-1,))
    hist.commit()
    check('processing',1)
    for event,key in [('completed','done'),('interrupted','stop'),('failed','error')]:
        hist.execute("update thread_turns set status=?,completed_at=? where thread_id='current'",(event,n))
        hist.commit()
        check(key)
    entry("paused",age=600,seen=220)
    check('waiting',1)
    hist.close()
    state.close()
print('Status tests passed. No database content changed.')
