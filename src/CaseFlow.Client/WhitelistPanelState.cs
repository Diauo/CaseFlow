using System.Collections.Generic;
using System.Linq;
namespace CaseFlow;
// Ephemeral UI state only; never stores a document or touches inventory/persistence.
internal sealed class WhitelistPanelState
{
 internal bool Expanded {get;private set;}=true;
 internal void ToggleExpanded()=>Expanded=!Expanded;
 long serial;
 string[]? pending;
 internal long BeginClear(IEnumerable<string> seeds)
 {
  pending=seeds.ToArray();return ++serial;
 }
 internal void CancelClear(long token){if(token==serial)CancelPendingClear();}
 internal void CancelPendingClear(){pending=null;++serial;}
 internal bool TryConfirmClear(long token,IEnumerable<string> current)
 {
  if(token!=serial||pending==null)return false;
  bool same=pending.Length>0&&pending.SequenceEqual(current);pending=null;return same;
 }
}
