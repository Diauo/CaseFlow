using System.Collections.Generic;
namespace CaseFlow;
internal readonly struct BadgeRect
{
 internal readonly float X,Y,Width,Height;
 internal float Right=>X+Width;
 internal float Top=>Y+Height;
 internal BadgeRect(float x,float y,float width,float height){X=x;Y=y;Width=width;Height=height;}
 internal bool Overlaps(BadgeRect other)=>X<other.Right&&Right>other.X&&Y<other.Top&&Top>other.Y;
}
internal static class CaseBadgeLayout
{
 internal static bool TryCorner(float width,float height,IReadOnlyList<BadgeRect> blocked,out BadgeRect result)=>TryPlace(width,height,14,true,false,blocked,out result);
 internal static bool TrySample(float width,float height,int columns,int rows,float cellSize,IReadOnlyList<BadgeRect> blocked,out BadgeRect result)
 {
  if(columns<2||rows<2||cellSize<=0||float.IsNaN(cellSize)||float.IsInfinity(cellSize)){result=default;return false;}
  return TryPlace(width,height,cellSize*.8f,false,true,blocked,out result);
 }
 static bool TryPlace(float width,float height,float size,bool top,bool left,IReadOnlyList<BadgeRect> blocked,out BadgeRect result)
 {
  result=default;
  if(float.IsNaN(width)||float.IsNaN(height)||float.IsInfinity(width)||float.IsInfinity(height)||width<size+6||height<size+6)return false;
  for(int row=0;row<3;row++)for(int column=0;column<3;column++)
  {
   var candidate=new BadgeRect(left?3+column*(size+2):width-size-3-column*(size+2),top?height-size-3-row*(size+2):3+row*(size+2),size,size);
   if(candidate.X<0||candidate.Y<0||candidate.Right>width||candidate.Top>height)continue;
   bool free=true;for(int i=0;i<blocked.Count;i++)if(candidate.Overlaps(blocked[i])){free=false;break;}
   if(free){result=candidate;return true;}
  }
  return false;
 }
}
internal readonly struct CaseBadgeState
{
 internal readonly bool Enabled;
 internal readonly string? Seed;
 internal CaseBadgeState(bool enabled,string? seed){Enabled=enabled;Seed=seed;}
}
// Read-only view derivation; a missing rule remains missing.
internal static class CaseBadgeModel
{
 internal static CaseBadgeState Resolve(FlowDocument document,string id,string template,bool ready)
 {
  if(!ready||!document.containers.TryGetValue(id,out var rule)||rule.templateId!=template||!rule.enabled)return default;
  string? seed=rule.whitelist.enabled&&rule.whitelist.templateIds.Count>0?rule.whitelist.templateIds[0]:null;
  return new CaseBadgeState(true,string.IsNullOrEmpty(seed)?null:seed);
 }
}
