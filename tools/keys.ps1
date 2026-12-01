# Outil de test : met le jeu au premier plan et simule une touche maintenue.
#   .\keys.ps1 -Vk 0x57 -Hold 1000           (W pendant 1 s)
#   .\keys.ps1 -Focus                        (focus seulement)
#   .\keys.ps1 -Who                          (affiche le processus au premier plan)
param([int]$Vk = 0, [int]$Hold = 80, [switch]$Focus, [switch]$Who, [switch]$NoFocus)
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class K {
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
  [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint c, uint t);
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
}
'@
function Front { $p = 0; [void][K]::GetWindowThreadProcessId([K]::GetForegroundWindow(), [ref]$p); (Get-Process -Id $p -ErrorAction SilentlyContinue).ProcessName }
if ($Who) { Front; return }
$g = Get-Process SonsOfTheForest -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $g) { 'jeu absent'; return }
if (-not $NoFocus -and (Front) -ne 'SonsOfTheForest') {
  if ([K]::IsIconic($g.MainWindowHandle)) { [void][K]::ShowWindow($g.MainWindowHandle, 9) }
  [K]::keybd_event(0x12, 0, 0, [UIntPtr]::Zero); [K]::keybd_event(0x12, 0, 2, [UIntPtr]::Zero)
  [void][K]::SetForegroundWindow($g.MainWindowHandle)
  Start-Sleep -Milliseconds 700
}
if ($Vk -ne 0) {
  $scan = [byte][K]::MapVirtualKey([uint32]$Vk, 0)
  [K]::keybd_event([byte]$Vk, $scan, 0, [UIntPtr]::Zero)
  Start-Sleep -Milliseconds $Hold
  [K]::keybd_event([byte]$Vk, $scan, 2, [UIntPtr]::Zero)
  Start-Sleep -Milliseconds 250
}
"devant: $(Front)"
