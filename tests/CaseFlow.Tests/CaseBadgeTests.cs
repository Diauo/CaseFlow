using CaseFlow;
using Newtonsoft.Json;
internal static class CaseBadgeTests
{
 static void Check(bool value,string name){if(!value)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);}
 public static void Run()
 {
  var doc=new FlowDocument{revision=41};var before=JsonConvert.SerializeObject(doc);
  Check(!CaseBadgeModel.Resolve(doc,"a","box",true).Enabled,"unconfigured container has no badge");
  Check(JsonConvert.SerializeObject(doc)==before,"badge lookup never creates a default rule or advances revision");
  var rule=CaseSettingsModel.Edit(doc,"a","box");rule.enabled=true;
  Check(CaseBadgeModel.Resolve(doc,"a","box",true).Enabled&&CaseBadgeModel.Resolve(doc,"a","box",true).Seed==null,"enabled empty whitelist retains the corner badge without a sample icon");
  rule.whitelist.templateIds.AddRange(new[]{"first","second"});
  Check(CaseBadgeModel.Resolve(doc,"a","box",true).Seed=="first","sample thumbnail derives only from the first persisted whitelist seed");
  Check(!CaseBadgeModel.Resolve(doc,"a","other-template",true).Enabled&&!CaseBadgeModel.Resolve(doc,"a","box",false).Enabled,"template conflict and unready authority suppress badges");
  rule.enabled=false;Check(!CaseBadgeModel.Resolve(doc,"a","box",true).Enabled,"disabled case has no enabled badge");
  rule.enabled=true;rule.whitelist.enabled=false;
  Check(CaseBadgeModel.Resolve(doc,"a","box",true).Enabled&&CaseBadgeModel.Resolve(doc,"a","box",true).Seed==null,"disabled whitelist keeps enabled corner but does not imply a seed matching scope");
  Check(!CaseBadgeModel.Resolve(doc,"b","box",true).Enabled&&doc.revision==41,"same-template case and acknowledged revision remain independent");
  Check(CaseBadgeLayout.TryCorner(64,64,Array.Empty<BadgeRect>(),out var corner)&&corner.X>=0&&corner.Y>=0&&corner.Right<=64&&corner.Top<=64,"corner badge placement remains inside a single-cell item");
  Check(!CaseBadgeLayout.TrySample(64,64,1,1,64,Array.Empty<BadgeRect>(),out _)&&!CaseBadgeLayout.TrySample(64,127,1,2,64,Array.Empty<BadgeRect>(),out _)&&!CaseBadgeLayout.TrySample(127,64,2,1,64,Array.Empty<BadgeRect>(),out _),"1x1 and both orientations of 1x2 containers show no sample icon");
  Check(!CaseBadgeLayout.TryCorner(64,64,new[]{new BadgeRect(0,0,64,64)},out _),"fully occupied native information area suppresses badge instead of hiding data");
  var nativeCounter=new BadgeRect(96,0,32,32);
  Check(CaseBadgeLayout.TrySample(127,127,2,2,64,Array.Empty<BadgeRect>(),out var enlarged)&&enlarged.X==3&&enlarged.Y==3&&Math.Abs(enlarged.Width-64*.8f)<.001f,"sample icon uses the bottom-left corner and 80 percent of one native cell");
  CaseBadgeLayout.TryCorner(127,127,Array.Empty<BadgeRect>(),out var largeCorner);
  Check(CaseBadgeLayout.TrySample(127,127,2,2,64,new[]{nativeCounter,largeCorner},out var sample)&&!sample.Overlaps(nativeCounter)&&!sample.Overlaps(largeCorner),"enlarged sample avoids native counter and unchanged upper-right corner badge");
  Check(CaseBadgeLayout.TrySample(127,190,2,3,64,Array.Empty<BadgeRect>(),out _)&&CaseBadgeLayout.TrySample(190,127,3,2,64,Array.Empty<BadgeRect>(),out _)&&!CaseBadgeLayout.TrySample(64,253,1,4,64,Array.Empty<BadgeRect>(),out _),"eligibility requires at least two cells in each direction, not total area");
  Check(!CaseBadgeLayout.TryCorner(float.NaN,64,Array.Empty<BadgeRect>(),out _)&&!CaseBadgeLayout.TryCorner(0,0,Array.Empty<BadgeRect>(),out _),"unready or invalid view geometry cannot produce a visible badge");
 }
}
