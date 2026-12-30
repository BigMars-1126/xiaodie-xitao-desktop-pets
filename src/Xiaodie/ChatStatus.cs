using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

// Windows SQLite. A connection is read-only, short lived, and holds one statement.
// Neither query selects conversation bodies, titles, tool arguments or account data.
internal sealed class ReadQuery: IDisposable {
 const string Lib="winsqlite3.dll";
 const int ReadOnly=1,PrivateCache=0x40000,Row=100,Done=101;
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_open_v2(byte[] file,out IntPtr db,int flags,IntPtr vfs);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_close_v2(IntPtr db);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_busy_timeout(IntPtr db,int milliseconds);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(IntPtr db,byte[] sql,int length,out IntPtr cmd,IntPtr tail);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr cmd);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_reset(IntPtr cmd);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_bind_text(IntPtr cmd,int i,byte[] val,int n,IntPtr copy);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_bind_int64(IntPtr cmd,int i,long val);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr cmd);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern long sqlite3_column_int64(IntPtr cmd,int i);
 [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_text16(IntPtr cmd,int i);
 IntPtr db,stmt;
 static void Check(int rc){if(rc!=0)throw new IOException("SQLite "+rc);}
 static byte[] Bytes(string s)=>Encoding.UTF8.GetBytes(s+"\0");
 internal ReadQuery(string file,string sql){
  try{
   Check(sqlite3_open_v2(Bytes(file),out db,ReadOnly|PrivateCache,IntPtr.Zero));
   Check(sqlite3_busy_timeout(db,90));
   Check(sqlite3_prepare_v2(db,Bytes(sql),-1,out stmt,IntPtr.Zero));
  }catch{Dispose();throw;}
 }
 internal void After(long time){Check(sqlite3_bind_int64(stmt,1,time));}
 internal void ForThread(string id){
  Check(sqlite3_reset(stmt));
  Check(sqlite3_bind_text(stmt,1,Bytes(id),-1,new IntPtr(-1)));
 }
 internal bool Next(){
  int rc=sqlite3_step(stmt);
  if(rc==Row)return true;
  if(rc!=Done)Check(rc);
  return false;
 }
 internal long Number(int i)=>sqlite3_column_int64(stmt,i);
 internal string Text(int i)=>Marshal.PtrToStringUni(sqlite3_column_text16(stmt,i))??"";
 public void Dispose(){
  if(stmt!=IntPtr.Zero){sqlite3_finalize(stmt);stmt=IntPtr.Zero;}
  if(db!=IntPtr.Zero){sqlite3_close_v2(db);db=IntPtr.Zero;}
 }
}

internal sealed class ChatStatus {
 internal readonly string Key;
 internal readonly int Active;
 internal readonly long Start;
 internal ChatStatus(string key,int active=0,long start=0){Key=key;Active=active;Start=start;}
 // ChatGPT Work on this PC uses "Codex Desktop" for its own top-level threads.
 // Exclude background workers, third party integrations and archived threads.
 const string Threads=@"SELECT id FROM threads
 WHERE originator IN ('Codex Desktop','ChatGPT Desktop') AND model_provider='openai'
 AND thread_source='user' AND archived=0 AND updated_at>=?1";
 // Look at the latest turn *before* checking its status. An interrupted old turn
 // can remain inProgress even after a newer one has completed.
 const string Latest=@"SELECT t.status,t.started_at,t.completed_at,i.item_type,
 MAX(COALESCE(i.created_at_ms,0),COALESCE(i.started_at_ms,0),COALESCE(i.completed_at_ms,0))/1000
 FROM thread_turns AS t
 LEFT JOIN thread_items AS i ON i.thread_id=t.thread_id AND i.turn_id=t.turn_id
  AND i.rollout_ordinal=(SELECT ti.rollout_ordinal FROM thread_items AS ti
   WHERE ti.thread_id=t.thread_id AND ti.turn_id=t.turn_id ORDER BY ti.rollout_ordinal DESC LIMIT 1)
 WHERE t.thread_id=?1 ORDER BY t.rollout_ordinal DESC LIMIT 1";
 static string Phase(string kind,long age){
  if(age>=180)return "waiting";
  if(age>12)return "processing";
  switch(kind){
   case "userMessage":case "reasoning":return "think";
   case "agentMessage":return "write";
   case "webSearch":case "imageView":return "read";
   case "imageGeneration":return "paint";
   case "fileChange":case "commandExecution":case "mcpToolCall":case "subAgentActivity":return "work";
   default:return "processing";
  }
 }
 internal static ChatStatus Read(string root,long now,long launched){
  string state=Path.Combine(root,"state_5.sqlite");
  string history=Path.Combine(root,"thread_history_1.sqlite");
  if(!File.Exists(state)||!File.Exists(history))return new ChatStatus("absent");
  long cutoff=Math.Max(now-1800,launched-5);
  long foremost=0,lastEnd=0;
  string active="processing",end="idle";
  int count=0;
  using(var threads=new ReadQuery(state,Threads))
  using(var turns=new ReadQuery(history,Latest)){
   threads.After(cutoff);
   while(threads.Next()){
    turns.ForThread(threads.Text(0));
    if(!turns.Next())continue;
    string status=turns.Text(0);
    long start=turns.Number(1),done=turns.Number(2),eventTime=Math.Max(start,turns.Number(4));
    if(status=="inProgress"&&done==0&&start>0&&eventTime>=cutoff&&start<=now+5){
     count++;
     // Stick with the newest active request, rather than alternating poses
     // every time two conversations produce interleaved events.
     if(start>foremost){foremost=start;active=Phase(turns.Text(3),now-eventTime);}
    }else if(done>lastEnd&&done>=launched&&done<=now+2&&done>now-5){
     lastEnd=done;
     switch(status){
      case "completed":end="done";break;
      case "failed":case "error":end="error";break;
      case "interrupted":case "cancelled":end="stop";break;
      default:end="idle";break;
     }
    }
   }
  }
  return count==0?new ChatStatus(end):new ChatStatus(active,count,foremost);
 }
}