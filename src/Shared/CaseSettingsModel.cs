using System;
using System.Collections.Generic;
namespace CaseFlow;
// UI view/edit semantics only. The serialized schema and acknowledged revision stay unchanged.
public static class CaseSettingsModel
{
 static CaseRule Disabled(string template)=>new CaseRule{templateId=template,enabled=false};
 public static CaseRule Preview(FlowDocument document,string id,string template)
 {
  if(!document.containers.TryGetValue(id,out var rule)||rule.templateId!=template)return Disabled(template);
  return new CaseRule{templateId=rule.templateId,enabled=rule.enabled,whitelist=new Whitelist{
   enabled=rule.whitelist.enabled,generalization=rule.whitelist.generalization,
   templateIds=new List<string>(rule.whitelist.templateIds)}};
 }
 public static CaseRule Edit(FlowDocument document,string id,string template)
 {
  if(document.containers.TryGetValue(id,out var rule))
  {
   if(rule.templateId!=template)throw new InvalidOperationException("箱子标识对应的物品类型不一致，原规则已保留。");
   return rule;
  }
  rule=Disabled(template);document.containers.Add(id,rule);return rule;
 }
}
public static class AutoSaveRetry
{
 public static float Delay(int consecutiveFailures)=>consecutiveFailures<=1?2f:consecutiveFailures==2?4f:consecutiveFailures==3?8f:consecutiveFailures==4?16f:30f;
}
