#!/usr/bin/env pwsh
# Builds release packages into ./dist
#
#   macOS:   Windows .exe, Linux .tar.gz / .deb / .pkg.tar.zst, macOS .dmg (x64 and arm64)
#   Windows: Windows .exe only
#
# Usage: pwsh ./build.ps1 [-Target all|windows|linux|macos]
# Needs the .NET 10 SDK. On macOS also zstd (brew install zstd) for the Arch package.

param(
    [ValidateSet('all', 'windows', 'linux', 'macos')]
    [string]$Target = 'all'
)

$ErrorActionPreference = 'Stop'

$Root = $PSScriptRoot
$Project = Join-Path $Root 'AndroidDebloater.csproj'
$Version = ([xml](Get-Content $Project)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$Dist = Join-Path $Root 'dist'
$Work = Join-Path $Dist 'tmp'
$Url = 'https://github.com/chrstph-gg/AndroidDebloater'
$Summary = 'Remove bloatware from Android devices'

function Invoke-Native {
    & $args[0] $args[1..($args.Count - 1)] | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Command failed: $($args -join ' ')" }
}

function Publish-App([string]$Rid, [string[]]$Extra = @()) {
    $out = Join-Path $Work $Rid
    Write-Host "Publishing $Rid" -ForegroundColor Cyan
    Invoke-Native dotnet publish $Project -c Release -r $Rid --self-contained -p:DebugType=None -o $out @Extra
    return $out
}

# Writes a Unix ar archive, used for the .deb container.
function Write-ArArchive([string]$Path, [string[]]$Files) {
    $mtime = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $stream = [IO.File]::Create($Path)
    try {
        $write = { param($text) $bytes = [Text.Encoding]::ASCII.GetBytes($text); $stream.Write($bytes, 0, $bytes.Length) }
        & $write "!<arch>`n"
        foreach ($file in $Files) {
            $data = [IO.File]::ReadAllBytes($file)
            $name = [IO.Path]::GetFileName($file)
            & $write (('{0,-16}{1,-12}{2,-6}{3,-6}{4,-8}{5,-10}' -f $name, $mtime, 0, 0, 100644, $data.Length) + [char]96 + "`n")
            $stream.Write($data, 0, $data.Length)
            if ($data.Length % 2 -eq 1) { & $write "`n" }
        }
    }
    finally {
        $stream.Dispose()
    }
}

function Get-InstalledSize([string]$Dir) {
    (Get-ChildItem $Dir -Recurse -File | Measure-Object Length -Sum).Sum
}

function Build-Windows {
    $out = Publish-App 'win-x64' @(
        '-p:PublishSingleFile=true',
        '-p:IncludeAllContentForSelfExtract=true',
        '-p:EnableCompressionInSingleFile=true'
    )
    Copy-Item (Join-Path $out 'AndroidDebloater.exe') (Join-Path $Dist "AndroidDebloater-$Version-win-x64.exe")
}

function Build-Linux {
    $app = Publish-App 'linux-x64'
    Invoke-Native chmod +x (Join-Path $app 'AndroidDebloater') (Join-Path $app 'Components/adb/linux/adb')
    $tar = @('--uid', '0', '--gid', '0', '--uname', 'root', '--gname', 'root')

    # Plain archive
    $name = "AndroidDebloater-$Version-linux-x64"
    Copy-Item $app (Join-Path $Work $name) -Recurse
    Invoke-Native tar @tar -czf (Join-Path $Dist "$name.tar.gz") -C $Work $name

    # Filesystem tree shared by .deb and Arch
    $tree = Join-Path $Work 'linux-tree'
    New-Item -ItemType Directory -Force "$tree/opt", "$tree/usr/bin", "$tree/usr/share/applications", "$tree/usr/share/icons/hicolor/512x512/apps" | Out-Null
    Copy-Item $app "$tree/opt/androiddebloater" -Recurse
    Invoke-Native ln -s /opt/androiddebloater/AndroidDebloater "$tree/usr/bin/androiddebloater"
    Copy-Item (Join-Path $Root 'icon.png') "$tree/usr/share/icons/hicolor/512x512/apps/androiddebloater.png"
    Set-Content "$tree/usr/share/applications/androiddebloater.desktop" -NoNewline -Value (@(
        '[Desktop Entry]'
        'Type=Application'
        'Name=AndroidDebloater'
        "Comment=$Summary"
        'Exec=/opt/androiddebloater/AndroidDebloater'
        'Icon=androiddebloater'
        'Categories=Utility;'
        'Terminal=false'
    ) -join "`n")
    $size = Get-InstalledSize $tree

    # .deb
    $deb = Join-Path $Work 'deb'
    New-Item -ItemType Directory -Force "$deb/control" | Out-Null
    Set-Content "$deb/control/control" -NoNewline -Value (@(
        'Package: androiddebloater'
        "Version: $Version"
        'Architecture: amd64'
        'Maintainer: chrstph-gg'
        "Installed-Size: $([math]::Ceiling($size / 1024))"
        'Depends: libc6, libgcc-s1, libstdc++6, zlib1g, libx11-6, libice6, libsm6, libfontconfig1'
        'Recommends: android-sdk-platform-tools-common'
        'Section: utils'
        'Priority: optional'
        "Homepage: $Url"
        "Description: $Summary"
        ' Debloat your Android device over ADB with a simple GUI.'
        ''
    ) -join "`n")
    Set-Content "$deb/debian-binary" -NoNewline -Value "2.0`n"
    Invoke-Native tar @tar -czf "$deb/control.tar.gz" -C "$deb/control" .
    Invoke-Native tar @tar -czf "$deb/data.tar.gz" -C $tree .
    Write-ArArchive (Join-Path $Dist "androiddebloater_${Version}_amd64.deb") @("$deb/debian-binary", "$deb/control.tar.gz", "$deb/data.tar.gz")

    # Arch Linux package, laid out the way makepkg does it
    $pkgName = "androiddebloater-$Version-1-x86_64.pkg.tar"
    Set-Content "$tree/.PKGINFO" -NoNewline -Value (@(
        'pkgname = androiddebloater'
        'pkgbase = androiddebloater'
        "pkgver = $Version-1"
        "pkgdesc = $Summary"
        "url = $Url"
        "builddate = $([DateTimeOffset]::UtcNow.ToUnixTimeSeconds())"
        'packager = chrstph-gg'
        "size = $size"
        'arch = x86_64'
        'license = MIT'
        'depend = glibc'
        'depend = gcc-libs'
        'depend = zlib'
        'depend = libx11'
        'depend = libice'
        'depend = libsm'
        'depend = fontconfig'
        'optdepend = android-udev: USB access to the phone without root'
        ''
    ) -join "`n")
    Push-Location $tree
    try {
        Invoke-Native tar @tar -czf .MTREE --format=mtree '--options=!all,use-set,type,uid,gid,mode,time,size,md5,sha256,link' .PKGINFO opt usr
        Invoke-Native tar @tar -cf (Join-Path $Work $pkgName) .MTREE .PKGINFO opt usr
    }
    finally {
        Pop-Location
    }
    Invoke-Native zstd -q -19 -T0 -f (Join-Path $Work $pkgName) -o (Join-Path $Dist "$pkgName.zst")
}

function Build-MacIcon {
    $iconset = Join-Path $Work 'AndroidDebloater.iconset'
    New-Item -ItemType Directory -Force $iconset | Out-Null
    $source = Join-Path $Root 'icon.png'
    foreach ($size in 16, 32, 128, 256) {
        Invoke-Native sips -z $size $size $source --out "$iconset/icon_${size}x${size}.png"
        Invoke-Native sips -z ($size * 2) ($size * 2) $source --out "$iconset/icon_${size}x${size}@2x.png"
    }
    Copy-Item $source "$iconset/icon_512x512.png"
    $icns = Join-Path $Work 'AndroidDebloater.icns'
    Invoke-Native iconutil -c icns $iconset -o $icns
    return $icns
}

function Build-Mac([string]$Arch, [string]$Icns) {
    $app = Publish-App "osx-$Arch"
    $stage = Join-Path $Work "dmg-$Arch"
    $bundle = Join-Path $stage 'AndroidDebloater.app'
    New-Item -ItemType Directory -Force "$bundle/Contents/Resources" | Out-Null
    Copy-Item $app "$bundle/Contents/MacOS" -Recurse
    Copy-Item $Icns "$bundle/Contents/Resources/"
    Set-Content "$bundle/Contents/Info.plist" -Value @"
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>AndroidDebloater</string>
    <key>CFBundleDisplayName</key>
    <string>AndroidDebloater</string>
    <key>CFBundleIdentifier</key>
    <string>io.github.chrstph-gg.androiddebloater</string>
    <key>CFBundleVersion</key>
    <string>$Version</string>
    <key>CFBundleShortVersionString</key>
    <string>$Version</string>
    <key>CFBundleExecutable</key>
    <string>AndroidDebloater</string>
    <key>CFBundleIconFile</key>
    <string>AndroidDebloater</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
"@
    Invoke-Native chmod +x "$bundle/Contents/MacOS/AndroidDebloater" "$bundle/Contents/MacOS/Components/adb/macos/adb"

    # No developer account, so ad-hoc sign. Apple Silicon refuses to run unsigned code at all.
    Invoke-Native codesign --force --deep --sign - $bundle
    Invoke-Native ln -s /Applications (Join-Path $stage 'Applications')
    Invoke-Native hdiutil create -volname AndroidDebloater -srcfolder $stage -ov -format UDZO (Join-Path $Dist "AndroidDebloater-$Version-macos-$Arch.dmg")
}

if (-not $IsMacOS -and $Target -in 'all', 'linux', 'macos') {
    if ($Target -ne 'all') { throw "The $Target packages can only be built on macOS." }
    $Target = 'windows'
}
if ($IsMacOS -and $Target -in 'all', 'linux' -and -not (Get-Command zstd -ErrorAction SilentlyContinue)) {
    throw 'zstd is missing. Install it with: brew install zstd'
}

$env:COPYFILE_DISABLE = '1' # keeps macOS tar from adding ._ files
Remove-Item $Dist -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $Work | Out-Null

if ($Target -in 'all', 'windows') { Build-Windows }
if ($Target -in 'all', 'linux') { Build-Linux }
if ($Target -in 'all', 'macos') {
    $icns = Build-MacIcon
    Build-Mac 'x64' $icns
    Build-Mac 'arm64' $icns
}

Remove-Item $Work -Recurse -Force
Write-Host "`nDone:" -ForegroundColor Green
Get-ChildItem $Dist | ForEach-Object { '  {0,-50} {1,8:N1} MB' -f $_.Name, ($_.Length / 1MB) }
