using System.Collections.Generic;
namespace CaseFlow;
public sealed class FlowDocument
{
 public int schemaVersion { get; set; } = 1;
 public long revision { get; set; }
 public Dictionary<string, CaseRule> containers { get; set; } = new Dictionary<string, CaseRule>();
}
public sealed class CaseRule
{
 public string templateId { get; set; } = "";
 public bool enabled { get; set; } = true;
 public Whitelist whitelist { get; set; } = new Whitelist();
}
public sealed class Whitelist
{
 public bool enabled { get; set; } = true;
 public bool generalization { get; set; } = true;
 public List<string> templateIds { get; set; } = new List<string>();
}
