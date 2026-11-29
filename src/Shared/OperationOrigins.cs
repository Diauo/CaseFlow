using System.Runtime.CompilerServices;
namespace CaseFlow;
public sealed class OperationOrigins
{
 private readonly ConditionalWeakTable<object, object> ui = new ConditionalWeakTable<object, object>();
 private readonly ConditionalWeakTable<object, object> automatic = new ConditionalWeakTable<object, object>();
 public void MarkPlayer(object operation) { if (operation!=null) ui.GetValue(operation,_=>new object()); }
 public void MarkAutomatic(object operation) { if(operation!=null) automatic.GetValue(operation,_=>new object()); }
 public void Propagate(object from,object to) { if (from!=null && to!=null && IsPlayer(from)) MarkPlayer(to); }
 public bool IsAutomatic(object operation) => operation!=null && automatic.TryGetValue(operation,out _);
 public bool IsPlayer(object operation) => operation!=null && ui.TryGetValue(operation,out _) && !IsAutomatic(operation);
}
