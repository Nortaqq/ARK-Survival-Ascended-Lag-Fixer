# PowerShell script to create placeholder asset images for WinUI 3
# Run this script to generate all required asset files
# Requires .NET Framework (System.Drawing) - works on Windows PowerShell

$ErrorActionPreference = "Stop"

$assetsPath = "Assets"
if (-not (Test-Path $assetsPath)) {
    New-Item -ItemType Directory -Path $assetsPath | Out-Null
    Write-Host "Created Assets directory" -ForegroundColor Green
}

Write-Host "`nCreating placeholder asset images..." -ForegroundColor Green
Write-Host "This requires System.Drawing (Windows PowerShell only)`n" -ForegroundColor Yellow

try {
    # Load System.Drawing assembly
    Add-Type -AssemblyName System.Drawing
    
    # Function to create a simple colored PNG
    function Create-PlaceholderImage {
        param(
            [string]$Path,
            [int]$Width,
            [int]$Height,
            [string]$Color = "#0078D4"
        )
        
        $bitmap = New-Object System.Drawing.Bitmap($Width, $Height)
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAlias
        
        # Fill background
        $brush = New-Object System.Drawing.SolidBrush([System.Drawing.ColorTranslator]::FromHtml($Color))
        $graphics.FillRectangle($brush, 0, 0, $Width, $Height)
        
        # Add text for larger images
        if ($Width -ge 50 -and $Height -ge 50) {
            $fontSize = [Math]::Min($Width, $Height) / 4
            if ($fontSize -lt 8) { $fontSize = 8 }
            if ($fontSize -gt 48) { $fontSize = 48 }
            
            $font = New-Object System.Drawing.Font("Segoe UI", $fontSize, [System.Drawing.FontStyle]::Bold)
            $textBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
            $text = "ARK"
            $textSize = $graphics.MeasureString($text, $font)
            $x = ($Width - $textSize.Width) / 2
            $y = ($Height - $textSize.Height) / 2
            $graphics.DrawString($text, $font, $textBrush, $x, $y)
            $font.Dispose()
            $textBrush.Dispose()
        }
        
        $bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
        $graphics.Dispose()
        $bitmap.Dispose()
    }

    # Create all required assets
    $assets = @{
        "SplashScreen.scale-200.png" = @(620, 300, "#1E3A8A")
        "LockScreenLogo.scale-200.png" = @(24, 24, "#0078D4")
        "Square150x150Logo.scale-200.png" = @(300, 300, "#0078D4")
        "Square44x44Logo.scale-200.png" = @(88, 88, "#0078D4")
        "Square44x44Logo.targetsize-24_altform-unplated.png" = @(24, 24, "#0078D4")
        "StoreLogo.png" = @(50, 50, "#0078D4")
        "Wide310x150Logo.scale-200.png" = @(620, 300, "#1E3A8A")
    }

    $created = 0
    foreach ($asset in $assets.GetEnumerator()) {
        $path = Join-Path $assetsPath $asset.Key
        $width = $asset.Value[0]
        $height = $asset.Value[1]
        $color = $asset.Value[2]
        
        Create-PlaceholderImage -Path $path -Width $width -Height $height -Color $color
        Write-Host "✓ Created: $($asset.Key) ($width x $height)" -ForegroundColor Cyan
        $created++
    }

    Write-Host "`n✅ Successfully created $created asset images!" -ForegroundColor Green
    Write-Host "You can now build the project." -ForegroundColor Yellow
}
catch {
    Write-Host "`n❌ Error: $_" -ForegroundColor Red
    Write-Host "`nNote: This script requires Windows PowerShell (not PowerShell Core)" -ForegroundColor Yellow
    Write-Host "System.Drawing is not available in PowerShell Core." -ForegroundColor Yellow
    Write-Host "`nAlternative: Create placeholder PNG files manually or use an image editor." -ForegroundColor Yellow
    exit 1
}
