using System;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace CaseFlow;
// Main-thread owned. A timeout never cancels an inventory transaction.
public sealed class BatchGate
{
 public bool Active { get; private set; }
 public bool Interrupted { get; private set; }
 public Task? Pending { get; private set; }
 readonly HashSet<object> foreign=new HashSet<object>();
 public int ForeignPendingCount=>foreign.Count;
 public void ForeignSubmitted(object operation){foreign.Add(operation);Interrupt();}
 public void ForeignCompleted(object operation){foreign.Remove(operation);}
 public bool TryBegin()
 {
  ReapLate();
  if(Active||Pending!=null||foreign.Count>0)return false;
  Active=true;Interrupted=false;return true;
 }
 public void Track(Task task)
 {
  if(!Active||Pending!=null)throw new InvalidOperationException("Inventory transaction already in flight");
  Pending=task;
  _=task.ContinueWith(t=>{var observed=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);
 }
 public void Interrupt(){if(Active)Interrupted=true;}
 public void End(){Active=false;}
 public void Complete(Task task)
 {
  if(!ReferenceEquals(Pending,task)||!task.IsCompleted)throw new InvalidOperationException("Inventory confirmation not terminal");
  var observed=task.Exception;Pending=null;
 }
 public bool ReapLate()
 {
  if(Active||Pending==null||!Pending.IsCompleted)return false;
  Complete(Pending);return true;
 }
}
