param(
    [string]$Executable = (Join-Path $PSScriptRoot 'dist\Samsung HDTV Control.exe')
)

$ErrorActionPreference = 'Stop'
$exe = Get-Item -LiteralPath $Executable
if ($exe.PSIsContainer -or $exe.Name -ne 'Samsung HDTV Control.exe') {
    throw 'Supply the path to Samsung HDTV Control.exe.'
}

$shell = New-Object -ComObject WScript.Shell
$iconPath = Join-Path $exe.DirectoryName 'Samsung HDTV Control.ico'
if (-not (Test-Path -LiteralPath $iconPath -PathType Leaf)) { $iconPath = $exe.FullName }
$iconLocation = "$iconPath,0"
$locations = @(
    @{ Folder = 'DesktopDirectory'; Arguments = ''; Description = 'Open Samsung HDTV Control' }
    @{ Folder = 'Startup'; Arguments = '--startup'; Description = 'Start Samsung HDTV Control in the tray with TV output off' }
)
foreach ($location in $locations) {
    $folder = [Environment]::GetFolderPath($location.Folder)
    if (-not $folder) { throw "Windows did not provide the $($location.Folder) folder." }
    $path = Join-Path $folder 'Samsung HDTV Control.lnk'
    $shortcut = $shell.CreateShortcut($path)
    if ((Test-Path -LiteralPath $path) -and $shortcut.TargetPath -ne $exe.FullName) {
        throw "A shortcut at $path already points to a different program."
    }
    $shortcut.TargetPath = $exe.FullName
    $shortcut.WorkingDirectory = $exe.DirectoryName
    $shortcut.Arguments = $location.Arguments
    $shortcut.IconLocation = $iconLocation
    $shortcut.Description = $location.Description
    $shortcut.Save()
    $saved = $shell.CreateShortcut($path)
    if ($saved.TargetPath -ne $exe.FullName -or $saved.Arguments -ne $location.Arguments -or
        ($saved.IconLocation -replace ',\s*0$', ',0') -ne $iconLocation) {
        throw "Could not verify the shortcut at $path."
    }
    $path
}
