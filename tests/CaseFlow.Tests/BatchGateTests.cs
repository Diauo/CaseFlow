using CaseFlow;
internal static class BatchGateTests
{
 static void Check(bool value,string name){if(!value)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);}
 public static void Run()
 {
  var gate=new BatchGate();Check(gate.TryBegin(),"idle batch can start");
  var pending=new TaskCompletionSource<bool>();gate.Track(pending.Task);
  gate.Interrupt();gate.End();
  Check(!gate.Active&&gate.Interrupted,"timeout/stop releases batch ownership without locking native UI");
  Check(!gate.TryBegin()&&ReferenceEquals(gate.Pending,pending.Task),"unresolved native result prevents automatic resubmission");
  Check(!gate.ReapLate(),"late cleanup never guesses completion");
  pending.SetResult(true);Check(gate.ReapLate()&&!gate.Active,"late completion clears automatic gate without resuming old batch");
  Check(gate.TryBegin()&&!gate.Interrupted,"only a new explicit run starts after confirmed terminal result");
  bool overlap=false;var p2=new TaskCompletionSource<bool>();gate.Track(p2.Task);try{gate.Track(Task.CompletedTask);}catch(InvalidOperationException){overlap=true;}
  Check(overlap,"second native transaction cannot overlap first automatic transaction");
  p2.SetException(new IOException("controlled failure"));gate.Complete(p2.Task);gate.End();
  Check(gate.Pending==null,"faulted native task is observed and released");
  var manual=new object();gate.ForeignSubmitted(manual);
  Check(!gate.TryBegin(),"player transaction already in flight prevents starting an automatic batch");
  gate.ForeignCompleted(manual);Check(gate.TryBegin(),"player terminal callback releases start gate");
  gate.ForeignSubmitted(manual);Check(gate.Interrupted,"player submission interrupts instead of being rejected");
  gate.ForeignCompleted(manual);gate.End();
 }
}
