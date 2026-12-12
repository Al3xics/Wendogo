param([int]$ProcId, [string]$TitleLike, [string]$Button)
Add-Type -AssemblyName UIAutomationClient
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class W32 {
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint x, uint y, uint d, UIntPtr e);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
}
"@
[W32]::SetProcessDPIAware() | Out-Null
$A = [System.Windows.Automation.AutomationElement]
$root = $A::RootElement
$clicked = 0
for ($round = 0; $round -lt 6; $round++) {
  $wins = $root.FindAll([System.Windows.Automation.TreeScope]::Children, [System.Windows.Automation.Condition]::TrueCondition)
  $found = $null
  $wt = New-Object System.Windows.Automation.PropertyCondition($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::Window)
  foreach ($w in $wins) {
    if ($w.Current.ProcessId -ne $ProcId) { continue }
    if ($w.Current.Name -like $TitleLike) { $found = $w; break }
    foreach ($s in $w.FindAll([System.Windows.Automation.TreeScope]::Children, $wt)) { if ($s.Current.Name -like $TitleLike) { $found = $s; break } }
    if ($found) { break }
  }
  if (-not $found) { break }
  [W32]::SetForegroundWindow([IntPtr]$found.Current.NativeWindowHandle) | Out-Null
  $cond = New-Object System.Windows.Automation.PropertyCondition($A::NameProperty, $Button)
  $btn = $found.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
  if (-not $btn) { "no button '$Button' in '$($found.Current.Name)'"; break }
  $r = $btn.Current.BoundingRectangle
  [W32]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null
  Start-Sleep -Milliseconds 200
  [W32]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); [W32]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
  $clicked++
  "clicked '$Button' on '$($found.Current.Name)'"
  Start-Sleep -Seconds 2
}
"done: $clicked"
