namespace CaseFlow;
internal static class StackUiPolicy
{
 internal static bool ShiftSibling(BadgeRect sort,BadgeRect sibling,float cellSize)=>sibling.Width>0&&sibling.Width<=cellSize*1.25f&&sibling.Right>sort.X&&sibling.X<sort.Right&&sibling.Y+sibling.Height*.5f>sort.Y+sort.Height*.5f;
}
