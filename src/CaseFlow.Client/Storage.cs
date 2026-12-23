using SPTushonka.Common.Http;
namespace CaseFlow;
// Production adapter only. The same FlowStorage implementation is exercised with
// controlled transports in regression tests and real HTTP in isolated SPT tests.
internal sealed class Storage : FlowStorage
{
 internal Storage():base(BepInEx.Paths.ConfigPath,RequestHandler.Host,RequestHandler.SessionId,
  path=>RequestHandler.GetJsonAsync(path),(path,json)=>RequestHandler.PostJsonAsync(path,json)) { }
}
