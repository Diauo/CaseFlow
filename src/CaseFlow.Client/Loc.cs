using System;
using System.Linq;
namespace CaseFlow;
// Minimal bilingual text switch. Chinese is the default so pure-function tests keep their expectations.
internal static class Loc
{
 internal static bool Chinese=true;
 internal static string T(string zh,string en)=>Chinese?zh:en;
 internal static string Bi(string zh,string en)=>zh+" | "+en;
 internal static bool IsCjk(string text)=>text.Any(c=>c>='\u4e00'&&c<='\u9fff');
 // Shared/ is frozen and Chinese-only; translate its known user-visible messages at the client edge.
 static readonly System.Collections.Generic.Dictionary<string,string> known=new System.Collections.Generic.Dictionary<string,string>
 {
  {"正在检测配置存储…","Detecting configuration storage…"},
  {"本地配置","Local configuration"},
  {"服务端配置（尚未确认可写入）","Server configuration (write access not yet confirmed)"},
  {"本地配置 · 已保存","Local configuration · saved"},
  {"服务端配置 · 已保存","Server configuration · saved"},
  {"箱子标识对应的物品类型不一致，原规则已保留。","The case identity does not match the item type; the original rule was kept."},
  {"配置保存版本冲突","Configuration save version conflict"},
  {"当前玩家档案标识缺失或无效","The current player profile id is missing or invalid"},
  {"CaseFlow 请求超时，未改变配置存储模式","CaseFlow request timed out; the storage mode was not changed"},
  {"CaseFlow 服务端接口版本不兼容","The CaseFlow server API version is incompatible"},
  {"服务端配置读取失败","Failed to read the server configuration"},
  {"服务端未返回配置文档","The server returned no configuration document"},
  {"尚未确定配置存储模式，当前编辑已保留在内存中","The storage mode is not determined yet; current edits are kept in memory"},
  {"服务端拒绝保存，当前编辑已保留","The server rejected the save; current edits were kept"},
  {"保存结果缺少确认版本号","The save result is missing a confirmed revision"},
  {"保存确认的版本号与预期不一致","The confirmed revision does not match the expected one"},
  {"尚未确定配置存储模式，无法写入编辑恢复记录","The storage mode is not determined yet; cannot write the edit recovery record"},
 };
 internal static string Known(string text)=>!Chinese&&known.TryGetValue(text,out var en)?en:text;
}