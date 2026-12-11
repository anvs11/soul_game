$ErrorActionPreference='Stop'
$root='C:\Users\user\projects\soul_game'
$utf8=New-Object Text.UTF8Encoding($false)
function Edit($relative,$before,$after){$path=Join-Path $root $relative;$s=[IO.File]::ReadAllText($path);if(-not $s.Contains($before)){throw ('Missing anchor '+$relative)};[IO.File]::WriteAllText($path,$s.Replace($before,$after),$utf8)}
Edit 'Game/Assets/_Game/Scripts/AI/SandboxEnemy.cs' 'MonoBehaviour, IDefeatable' 'MonoBehaviour, IEnemyTarget'
Edit 'Game/Assets/_Game/Scripts/Combat/TargetRegistry.cs' 'SandboxEnemy' 'IEnemyTarget'
Edit 'Game/Assets/_Game/Scripts/Combat/TargetRegistry.cs' 'enemy != null && enemy.isActiveAndEnabled && !enemy.IsDead' 'EnemyTargets.Active(enemy)'
Edit 'Game/Assets/_Game/Scripts/Combat/AutoAimSelector.cs' 'SandboxEnemy' 'IEnemyTarget'
Edit 'Game/Assets/_Game/Scripts/Combat/AutoAimSelector.cs' 'current != null && current.isActiveAndEnabled && !current.IsDead' 'EnemyTargets.Active(current)'
Edit 'Game/Assets/_Game/Scripts/Combat/AutoAimSelector.cs' 'candidate == null || !candidate.isActiveAndEnabled || candidate.IsDead' '!EnemyTargets.Active(candidate)'
$copies=@{
 'JumpingEnemyPreview.cs'='Scripts/Sandbox/JumpingEnemyPreview.cs'
 'IEnemyTarget.cs'='Scripts/Combat/IEnemyTarget.cs'
 'JumpingEnemy.cs'='Scripts/AI/JumpingEnemy.cs'
 'JumpingEnemyDefinition.cs'='Scripts/AI/JumpingEnemyDefinition.cs'
 'JumpingEnemyTests.cs'='Tests/PlayMode/JumpingEnemyTests.cs'
 'JumpingEnemyAssets.cs'='Scripts/Editor/JumpingEnemyAssets.cs'
}
foreach($entry in $copies.GetEnumerator()){Copy-Item -LiteralPath (Join-Path $root ('.agent/S203Work/'+$entry.Key)) -Destination (Join-Path $root ('Game/Assets/_Game/'+$entry.Value))}
