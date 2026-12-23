using System;
using System.ComponentModel;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP.Configuration;
using EFT;
using EFT.UI;
using Il2CppInterop.Runtime.Attributes;
using TMPro;
using UnityEngine;
namespace CaseFlow;
// Shape read by name (reflection) by BepInEx.ConfigurationManager, the F12 window.
internal sealed class ConfigurationManagerAttributes
{
 public bool? Browsable;
 public string? DispName;
 public string? Category;
 public int? Order;
 public bool? HideDefaultButton;
 public bool? HideSettingName;
 public Action<ConfigEntryBase>? CustomDrawer;
}
public sealed partial class Plugin
{
 const string LangAuto="Auto",LangZh="中文",LangEn="English";
 internal ConfigEntry<string> LanguageSetting=null!;
 internal ConfigEntry<KeyboardShortcut> QuickToggleKey=null!;
 ConfigEntry<float> unloadX=null!,unloadY=null!;
 ConfigEntry<bool> unloadReset=null!;
 Il2CppSystem.Action? localeUnsubscribe;
 // Entry keys stay stable (existing user config keeps working); F12 shows "中文 | English" names and categories.
 [HideFromIl2Cpp] static object[] Tags(string zh,string en,string categoryZh,string categoryEn,int order,bool browsable=true,Action<ConfigEntryBase>? drawer=null)
 {
  var name=Loc.Bi(zh,en);var category=Loc.Bi(categoryZh,categoryEn);
  return new object[]
  {
   new ConfigurationManagerAttributes{DispName=name,Category=category,Order=order,Browsable=browsable,CustomDrawer=drawer,HideDefaultButton=drawer!=null?true:(bool?)null,HideSettingName=drawer!=null?true:(bool?)null},
   new DisplayNameAttribute(name),new CategoryAttribute(category),
  };
 }
 [HideFromIl2Cpp] static string Desc(string zh,string en)=>zh+"\n"+en;
 [HideFromIl2Cpp] void BindConfig()
 {
  LanguageSetting=Config.Bind("General","Language",LangAuto,new ConfigDescription(
   Desc("界面与提示语言。自动：跟随游戏语言（中文→中文，其他语言→英文）。","UI and message language. Auto follows the game language (Chinese, otherwise English)."),
   new AcceptableValueList<string>(LangAuto,LangZh,LangEn),Tags("语言","Language","常规","General",100)));
  StackKey=Config.Bind("Controls","Quick Stack",new KeyboardShortcut(KeyCode.K,KeyCode.LeftControl),new ConfigDescription(
   Desc("仅在人物仓库中快速堆叠，也可点击仓库中的快速堆叠按钮。","Quick Stack only works in the character stash; you can also click the Quick Stack button there."),
   null,Tags("快速堆叠快捷键","Quick Stack Hotkey","操作","Controls",90)));
  QuickToggleKey=Config.Bind("Controls","Quick Toggle Case",new KeyboardShortcut(KeyCode.LeftShift,KeyCode.LeftAlt),new ConfigDescription(
   Desc("按住此组合键并左键点击仓库容器，可快速切换该容器的快速堆叠开关（清空为 None 可禁用）。","Hold this key combo and left-click a stash container to quickly toggle Quick Stack on/off (clear to None to disable)."),
   null,Tags("容器快启快捷键 (+左键)","Quick Toggle Case (+LMB)","操作","Controls",85)));
  unloadX=Config.Bind("UnloadButton","OffsetX",0f,new ConfigDescription(Desc("卸货按钮相对口袋行右缘的水平偏移（按住 Alt 拖动按钮即可调整）。","Horizontal offset of the Unload button from the right edge of the pockets row (Alt+drag the button to change)."),null,Tags("卸货按钮水平偏移","Unload Button Offset X","操作","Controls",70,false)));
  unloadY=Config.Bind("UnloadButton","OffsetY",0f,new ConfigDescription(Desc("卸货按钮相对口袋标题行中心的垂直偏移。","Vertical offset of the Unload button from the center of the pockets title row."),null,Tags("卸货按钮垂直偏移","Unload Button Offset Y","操作","Controls",60,false)));
  unloadReset=Config.Bind("UnloadButton","Reset position",false,new ConfigDescription(Desc("把卸货按钮恢复到口袋行最右侧的默认位置。","Move the Unload button back to its default spot at the right end of the pockets row."),null,Tags("重置卸货按钮位置","Reset Unload Button Position","操作","Controls",80,true,DrawResetUnload)));
  DebugLog=Config.Bind("Diagnostics","Debug logging",false,new ConfigDescription(
   Desc("记录手动物品来源与已确认的操作，仅在排查问题时开启。","Log manual item sources and confirmed operations; enable only when troubleshooting."),
   null,Tags("诊断日志","Debug Logging","诊断","Diagnostics",10)));
  MigrateUnloadOffset();
  LanguageSetting.SettingChanged+=(_,_)=>RefreshLanguage();
  EnsureLocaleListener();
  RefreshLanguage();
 }
 [HideFromIl2Cpp] internal void EnsureLocaleListener()
 {
  if(localeUnsubscribe!=null)return;
  try{localeUnsubscribe=LocalizationManager.Instance?.AddLocaleUpdateListener((Il2CppSystem.Action)RefreshLanguage);}
  catch{}
 }
 [HideFromIl2Cpp] internal void DisposeLocaleListener()
 {
  try{localeUnsubscribe?.Invoke();}catch{}
  localeUnsubscribe=null;
 }
 // One-time import of the offsets that an interim build kept in a separate .ui.cfg file, then remove that file.
 [HideFromIl2Cpp] void MigrateUnloadOffset()
 {
  try
  {
   var legacy=Path.Combine(BepInEx.Paths.ConfigPath,"com.caseflow.quickstack.ui.cfg");
   if(!File.Exists(legacy))return;
   if(unloadX.Value==0f&&unloadY.Value==0f)
   {
    var old=new ConfigFile(legacy,false);
    unloadX.Value=old.Bind("UnloadButton","OffsetX",0f).Value;unloadY.Value=old.Bind("UnloadButton","OffsetY",0f).Value;
   }
   File.Delete(legacy);
  }
  catch(Exception ex){Logger.LogWarning("Legacy unload offset import skipped: "+ex.Message);}
 }
 [HideFromIl2Cpp] static void DrawResetUnload(ConfigEntryBase entry)
 {
  if(GUILayout.Button(Loc.Bi("重置卸货按钮位置","Reset Unload Button Position"),GUILayout.ExpandWidth(true)))Instance?.ResetUnloadPosition();
 }
 [HideFromIl2Cpp] internal void ResetUnloadPosition(){unloadX.Value=0f;unloadY.Value=0f;nextUiRefresh=0f;}
 internal TMP_FontAsset? UiFont=>uiKit?.FontAsset;
 internal Vector2 UnloadOffset=>new Vector2(unloadX.Value,unloadY.Value);
 [HideFromIl2Cpp] internal void SaveUnloadOffset(Vector2 value){unloadX.Value=value.x;unloadY.Value=value.y;}
 // Auto: follow EFT's active locale (ch/zh -> Chinese, anything else -> English); fall back to OS language before init.
 [HideFromIl2Cpp] static bool DetectChinese()
 {
  try
  {
   var culture=LocalizationManager.Instance?.Culture;
   if(!string.IsNullOrEmpty(culture))
    return culture.StartsWith("ch",StringComparison.OrdinalIgnoreCase)||culture.StartsWith("zh",StringComparison.OrdinalIgnoreCase);
  }
  catch{}
  var system=Application.systemLanguage;
  return system==SystemLanguage.Chinese||system==SystemLanguage.ChineseSimplified||system==SystemLanguage.ChineseTraditional;
 }
 [HideFromIl2Cpp] internal bool IsQuickToggleHeld()
 {
  var shortcut=QuickToggleKey.Value;
  if(shortcut.MainKey==KeyCode.None)return false;
  bool wantsCtrl=IsCtrl(shortcut.MainKey);
  foreach(var mod in shortcut.Modifiers)if(IsCtrl(mod))wantsCtrl=true;
  if(!wantsCtrl&&(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl)))return false;
  if(shortcut.MainKey==KeyCode.Mouse0)
  {
   bool anyMod=false;
   foreach(var mod in shortcut.Modifiers){anyMod=true;if(!KeyHeld(mod))return false;}
   return anyMod;
  }
  if(!KeyHeld(shortcut.MainKey))return false;
  foreach(var mod in shortcut.Modifiers)if(!KeyHeld(mod))return false;
  return true;
 }
 [HideFromIl2Cpp] static bool IsCtrl(KeyCode key)=>key==KeyCode.LeftControl||key==KeyCode.RightControl;
 [HideFromIl2Cpp] static bool KeyHeld(KeyCode key)=>key switch
 {
  KeyCode.LeftAlt or KeyCode.RightAlt=>Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt),
  KeyCode.LeftShift or KeyCode.RightShift=>Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift),
  KeyCode.LeftControl or KeyCode.RightControl=>Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl),
  _=>Input.GetKey(key),
 };
 [HideFromIl2Cpp] internal void RefreshLanguage()
 {
  EnsureLocaleListener();
  var setting=LanguageSetting.Value;
  bool chinese=setting==LangZh||setting!=LangEn&&DetectChinese();
  if(Loc.Chinese==chinese)return;
  Loc.Chinese=chinese;uiRevision++;DisposeNativeUi();uiAttempted=false;nextUiRefresh=0f;
 }
}
