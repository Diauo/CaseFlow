using CaseFlow;
internal static class StackUiTests
{
 static void Check(bool value,string name){if(!value)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);}
 public static void Run()
 {
  var sort=new BadgeRect(0,0,32,30);
  Check(StackUiPolicy.ShiftSibling(sort,new BadgeRect(0,32,32,30),63),"same-column native lock control is moved out of the new quick-stack slot");
  Check(StackUiPolicy.ShiftSibling(sort,new BadgeRect(0,30,36,300),63),"native filter column moves once as a root instead of fighting its child layout");
  Check(!StackUiPolicy.ShiftSibling(sort,new BadgeRect(90,32,32,30),63)&&!StackUiPolicy.ShiftSibling(sort,new BadgeRect(0,-32,32,30),63)&&!StackUiPolicy.ShiftSibling(sort,new BadgeRect(36,0,300,400),63),"different column, lower control and broad inventory contents are not shifted");
  Check(!QuickStackText.Warn(0,0,true,false)&&!QuickStackText.Warn(0,0,false,true),"ordinary result and intentional stop use information notifications");
  Check(QuickStackText.Warn(1,0,true,false)&&QuickStackText.Warn(0,1,false,false)&&QuickStackText.Warn(0,0,false,false),"failed, unverified and abnormal termination retain warning severity");
 }
}
