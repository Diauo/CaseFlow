using SPTarkov.Server.Core.Models.Spt.Mod;
using Version=SemanticVersioning.Version;
using Range=SemanticVersioning.Range;
namespace CaseFlow.Server;
public record Metadata:IModMetadata
{
 public string ModGuid{get;init;}="com.caseflow.quickstack";
 public string Name{get;init;}="CaseFlow - Quick Stack to Cases";
 public string Author{get;init;}="RZ-99";
 public List<string>? Contributors{get;init;}
 public Version Version{get;init;}=new("0.1.0");
 public Range SptVersion{get;init;}=new("=4.1.6");
 public List<string>? Incompatibilities{get;init;}
 public Dictionary<string,Range>? ModDependencies{get;init;}
 public string? Url{get;init;}
 public string License{get;init;}="MIT";
 public bool HasPrepatcher{get;init;}=false;
}
