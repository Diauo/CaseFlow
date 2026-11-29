using CaseFlow;
internal static class StackProofTests
{
 static void Check(bool value,string name){if(!value)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);}
 public static void Run()
 {
  var parent=new object();var grid=new object();
  Check(StackProof.SameOrigin(parent,parent,grid,grid,true),"source proof accepts the exact direct original grid and parent");
  Check(!StackProof.SameOrigin(parent,new object(),grid,grid,true)&&!StackProof.SameOrigin(parent,parent,grid,new object(),true)&&!StackProof.SameOrigin(parent,parent,grid,grid,false),"replacement root/grid or missing direct membership invalidates source proof");
  Check(StackProof.ObservedUnits(60,40,true)==20,"partial body transfer is measured in its original body grid, not in stash");
  Check(StackProof.ObservedUnits(60,0,false)==60,"successful full move or consumed merge source counts original quantity after leaving its origin");
  Check(!StackProof.Eligible(true,false,true,false)&&!StackProof.Eligible(true,false,false,true)&&!StackProof.Eligible(true,true,false,false)&&StackProof.Eligible(true,false,false,false),"unload rejects weapons, nested grid containers and quest items, without rejecting loose items");
  Check(StackProof.Eligible(false,false,true,false),"warehouse quick stack retains its existing weapon eligibility policy");
 }
}
