using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes;
using SPTushonka.Reflection.Il2Cpp;
using UnityEngine;
namespace CaseFlow;
// IL2CPP interop creates fresh managed wrappers for the same native object and
// types them by static return type. Always compare pointers and cast via TryCast.
internal static class Il2CppCompat
{
 internal static bool Same(IIl2CppObjectBase? a,IIl2CppObjectBase? b)
 {
  bool aNull=a==null||a.Pointer==IntPtr.Zero;
  bool bNull=b==null||b.Pointer==IntPtr.Zero;
  if(aNull||bNull)return aNull==bNull;
  return a!.Pointer==b!.Pointer;
 }
 internal static T? TryCast<T>(IIl2CppObjectBase? obj) where T:class
  =>obj==null||obj.Pointer==IntPtr.Zero?null:obj.TryCast<T>();
 internal static IReadOnlyList<T> Enumerate<T>(Il2CppSystem.Collections.Generic.IEnumerable<T>? source)
  =>source==null?Array.Empty<T>():Il2CppConversions.ToManagedList(source);
}
// Bridges native IL2CPP operation identity (IntPtr) to OperationOrigins managed keys
// with a bounded TTL map so transient hover simulations never leak memory.
internal sealed class OperationKeyMap
{
 readonly Dictionary<IntPtr,(object Token,float Seen)> map=new Dictionary<IntPtr,(object,float)>();
 readonly List<IntPtr> expired=new List<IntPtr>();
 const int MaxEntries=256;
 const float TtlSeconds=120f;
 internal object? KeyFor(IIl2CppObjectBase? op,bool create)
 {
  if(op==null||op.Pointer==IntPtr.Zero)return null;
  var ptr=op.Pointer;float now=Time.unscaledTime;
  if(map.TryGetValue(ptr,out var entry))
  {
   if(now-entry.Seen<=TtlSeconds){map[ptr]=(entry.Token,now);return entry.Token;}
   map.Remove(ptr);
  }
  if(!create)return null;
  if(map.Count>=MaxEntries)Prune(now);
  var token=new object();map[ptr]=(token,now);return token;
 }
 internal void Clear()=>map.Clear();
 void Prune(float now)
 {
  expired.Clear();
  foreach(var kv in map)if(now-kv.Value.Seen>TtlSeconds)expired.Add(kv.Key);
  foreach(var k in expired)map.Remove(k);
  if(map.Count<MaxEntries)return;
  // Evict oldest half when still full (e.g. rapid drag hover).
  var oldest=new List<KeyValuePair<IntPtr,float>>(map.Count);
  foreach(var kv in map)oldest.Add(new KeyValuePair<IntPtr,float>(kv.Key,kv.Value.Seen));
  oldest.Sort((a,b)=>a.Value.CompareTo(b.Value));
  int remove=map.Count/2;
  for(int i=0;i<remove;i++)map.Remove(oldest[i].Key);
 }
}
