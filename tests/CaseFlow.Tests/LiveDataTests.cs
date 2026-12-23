using System.Text.Json;
using CaseFlow;
internal static class LiveDataTests
{
 static void Check(bool value,string name){if(!value)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);}
 public static void Run(string directory)
 {
  using var itemsDoc=JsonDocument.Parse(File.ReadAllText(Path.Combine(directory,"items.json")));
  using var handbookDoc=JsonDocument.Parse(File.ReadAllText(Path.Combine(directory,"handbook.json")));
  var items=itemsDoc.RootElement;
  var categories=new Dictionary<string,string>(StringComparer.Ordinal);
  foreach(var x in handbookDoc.RootElement.GetProperty("Items").EnumerateArray())
  {
   var id=x.GetProperty("Id").GetString()!;
   var parent=x.TryGetProperty("ParentId",out var p)&&p.ValueKind==JsonValueKind.String?p.GetString()??"":"";
   categories[id]=parent;
  }
  bool Ammo(string id)
  {
   var seen=new HashSet<string>();
   while(!string.IsNullOrEmpty(id)&&seen.Add(id)&&items.TryGetProperty(id,out var item)&&item.ValueKind==JsonValueKind.Object)
   {if(id=="5485a8684bdc2da71d8b4567")return true;id=item.TryGetProperty("_parent",out var p)&&p.ValueKind==JsonValueKind.String?p.GetString()??"":"";}
   return false;
  }
  var index=new Dictionary<string,ItemFacts>(StringComparer.Ordinal);
  foreach(var p in items.EnumerateObject())
  {
   string caliber="";
   if(p.Value.ValueKind==JsonValueKind.Object&&p.Value.TryGetProperty("_props",out var props)&&props.ValueKind==JsonValueKind.Object&&props.TryGetProperty("Caliber",out var c)&&c.ValueKind==JsonValueKind.String)
    caliber=c.GetString()??"";
   index[p.Name]=new ItemFacts{Id=p.Name,IsAmmo=Ammo(p.Name),Caliber=caliber,Category=categories.TryGetValue(p.Name,out var cat)?cat:""};
  }
  int Rank(string candidate,string sample)=>RuleMatcher.Rank(candidate,new[]{sample},true,index);
  const string m855="54527a984bdc2d4e668b4567";
  Check(Rank("54527ac44bdc2d36668b4567",m855)==2,"actual Echo M855 -> M855A1");
  Check(Rank("59e0d99486f7744a32234762",m855)==0,"actual Echo different caliber excluded");
  Check(Rank("5447a9cd4bdc2dbd208b4567",m855)==0&&Rank("5447ac644bdc2d6c208b4567",m855)==0,"actual Echo same-caliber weapon and AmmoBox excluded");
  Check(Rank("5a0c27731526d80618476ac4","5710c24ad2720bc3458b45a3")==2&&Rank("5a2a57cfc4a2826c6e06d44a","5710c24ad2720bc3458b45a3")==2,"actual Handbook F1 includes flash and smoke by product definition");
  Check(Rank("5751a89d24597722aa0e8db0","5d02778e86f774203e7dedbe")==2,"actual Handbook CMS includes trauma ointment by product definition");
  Check(Rank("590c678286f77426c9660122","544fb45d4bdc2dee738b4568")==2,"actual Handbook Salewa includes IFAK");
  var modAmmo=index.Values.Where(x=>x.IsAmmo&&x.Caliber=="Caliber792x57").Select(x=>x.Id).ToArray();
  Check(modAmmo.Length>=2&&Rank(modAmmo[1],modAmmo[0])==2,"actual mod-added caliber generalizes without hardcoded template list");
  var missing=index.Values.First(x=>!x.IsAmmo&&string.IsNullOrEmpty(x.Category));
  Check(Rank(missing.Id,missing.Id)==1&&RuleMatcher.Rank("not-present",new[]{missing.Id},true,index)==0,"actual missing-Handbook template retains exact-only fallback");
  var seeds=new[]{m855};var set=index.Keys.Where(id=>RuleMatcher.Rank(id,seeds,true,index)>0).ToArray();
  Check(set.All(id=>index[id].IsAmmo&&index[id].Caliber==index[m855].Caliber)&&seeds.Length==1,"runtime-expanded set stays Ammo scoped and does not expand persisted seeds");
  Console.WriteLine($"LIVE_DATA templates={index.Count}; handbook={categories.Count}; M855_matches={set.Length}; mod792={modAmmo.Length}");
 }
}
