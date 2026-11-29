using System;
namespace CaseFlow;
internal static class StackProof
{
 internal static bool SameOrigin(object parent,object? liveParent,object grid,object? liveGrid,bool directMember)=>ReferenceEquals(parent,liveParent)&&ReferenceEquals(grid,liveGrid)&&directMember;
 internal static int ObservedUnits(int before,int after,bool present)=>present?Math.Max(0,before-after):before;
 internal static bool Eligible(bool unload,bool quest,bool weapon,bool gridContainer)=>!quest&&!gridContainer&&(!unload||!weapon);
}
