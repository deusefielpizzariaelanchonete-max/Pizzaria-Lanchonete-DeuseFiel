param([string]$IconPath = (Join-Path $PSScriptRoot 'icon.ico'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$icon = [System.Drawing.Icon]::new($IconPath, 256, 256)
$source = $icon.ToBitmap()
try {
  foreach ($spec in @(@('icon-192.png',192),@('icon-512.png',512),@('apple-touch-icon.png',180),@('icon-512-maskable.png',512))) {
    $size = [int]$spec[1]
    $bitmap = [System.Drawing.Bitmap]::new($size,$size)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
      $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
      $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
      $margin = 0
      if ($spec[0] -eq 'icon-512-maskable.png') {
        $graphics.Clear([System.Drawing.Color]::FromArgb(255,255,248,237))
        $margin = [int][Math]::Round($size * 0.15)
      } elseif ($spec[0] -eq 'apple-touch-icon.png') {
        $graphics.Clear([System.Drawing.Color]::FromArgb(255,255,248,237))
      } else {
        $graphics.Clear([System.Drawing.Color]::Transparent)
      }
      $graphics.DrawImage($source,$margin,$margin,($size-2*$margin),($size-2*$margin))
      $bitmap.Save((Join-Path $PSScriptRoot $spec[0]),[System.Drawing.Imaging.ImageFormat]::Png)
    } finally {
      $graphics.Dispose()
      $bitmap.Dispose()
    }
  }
} finally {
  $source.Dispose()
  $icon.Dispose()
}
Write-Output 'Ícones PNG atualizados.'

# Atualiza a versão para o aplicativo buscar os novos ícones.
$workerPath = Join-Path $PSScriptRoot 'service-worker.js'
$worker = [System.IO.File]::ReadAllText($workerPath)
$match = [regex]::Match($worker, 'sabor-nordeste-pizzaria-v(\d+)')
if (-not $match.Success) { throw 'Versão do aplicativo não encontrada.' }
$oldVersion = [int]$match.Groups[1].Value
$newVersion = $oldVersion + 1
foreach ($file in @('index.html','service-worker.js')) {
  $path = Join-Path $PSScriptRoot $file
  $content = [System.IO.File]::ReadAllText($path)
  $content = $content.Replace("v=$oldVersion","v=$newVersion").Replace("v$oldVersion","v$newVersion")
  [System.IO.File]::WriteAllText($path,$content,[System.Text.UTF8Encoding]::new($false))
}
Write-Output "Versão atualizada para $newVersion."
