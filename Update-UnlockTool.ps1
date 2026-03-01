# Update-UnlockTool.ps1

$apiUrl = "https://file.unlocktool.net/api/api.php"
$desktopPath = [Environment]::GetFolderPath("Desktop")

Write-Host "Fetching latest version information from API..." -ForegroundColor Cyan
try {
    $response = Invoke-RestMethod -Uri $apiUrl -Method Get -Headers @{ "User-Agent" = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)" }
} catch {
    Write-Host "Failed to reach the UnlockTool API. Check your internet connection." -ForegroundColor Red
    Exit
}

$mediaFireEntry = $response | Where-Object { $_.slug -eq "link-mediafire" }
if (-not $mediaFireEntry) {
    Write-Host "MediaFire link not found in the current API response." -ForegroundColor Red
    Exit
}

$mfUrl = $mediaFireEntry.url
Write-Host "Found MediaFire Page: $mfUrl" -ForegroundColor Green

Write-Host "Bypassing MediaFire landing page to find direct link..." -ForegroundColor Cyan
$mfPage = Invoke-WebRequest -Uri $mfUrl -UseBasicParsing

# Regex to find MediaFire's specific download server link
$regex = '(https?://download[a-zA-Z0-9-]*\.mediafire\.com/[^"''\s]+)'
if ($mfPage.Content -match $regex) {
    $directLink = $Matches[1]
    Write-Host "Direct download link acquired!" -ForegroundColor Green
    
    $fileName = [System.IO.Path]::GetFileName((New-Object System.Uri($directLink)).LocalPath)
    if ([string]::IsNullOrWhiteSpace($fileName)) { $fileName = "UnlockTool-Latest.zip" }
    
    $zipPath = Join-Path $desktopPath $fileName

    # 1. Cleanup Older EXE versions and stray ZIPs on Desktop
    Write-Host "Cleaning up older versions..." -ForegroundColor Yellow
    Get-ChildItem -Path $desktopPath -Filter "UnlockTool*.exe" | Remove-Item -Force -ErrorAction SilentlyContinue
    Get-ChildItem -Path $desktopPath -Filter "UnlockTool*.zip" | Remove-Item -Force -ErrorAction SilentlyContinue

    # 2. Download File
    Write-Host "Downloading $fileName to Desktop (This may take a moment)..." -ForegroundColor Cyan
    
    $webClient = New-Object System.Net.WebClient
    $webClient.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)")
    
    $startAction = {
        param($s, $e)
        $totalMB = [Math]::Round($e.TotalBytesToReceive / 1MB, 2)
        $currentMB = [Math]::Round($e.BytesReceived / 1MB, 2)
        $percent = $e.ProgressPercentage
        Write-Host "PROGRESS: $currentMB/$totalMB ($percent%)"
    }

    Register-ObjectEvent -InputObject $webClient -EventName DownloadProgressChanged -Action $startAction | Out-Null
    
    $task = $webClient.DownloadFileTaskAsync($directLink, $zipPath)
    while (-not $task.IsCompleted) { Start-Sleep -Milliseconds 100 }
    if ($task.IsFaulted) { throw $task.Exception }

    # 3. Extract to a Temporary Folder
    Write-Host "Extracting files to find the .exe..." -ForegroundColor Cyan
    $tempExtract = Join-Path $env:TEMP "UnlockToolTempExtract"
    if (Test-Path $tempExtract) { Remove-Item -Path $tempExtract -Recurse -Force }
    Expand-Archive -Path $zipPath -DestinationPath $tempExtract -Force

    # 4. Find the EXE and move it to the Desktop
    $exeFile = Get-ChildItem -Path $tempExtract -Filter "*.exe" -Recurse | Select-Object -First 1
    
    if ($exeFile) {
        $destExe = Join-Path $desktopPath $exeFile.Name
        Move-Item -Path $exeFile.FullName -Destination $destExe -Force
        Write-Host "`nUpdate Complete! The new version is ready at:" -ForegroundColor Green
        Write-Host $destExe -ForegroundColor White
    } else {
        Write-Host "Could not find an .exe file inside the downloaded zip." -ForegroundColor Red
    }

    # 5. Total Cleanup: Remove the ZIP and the temporary extraction folder
    Write-Host "Cleaning up leftover files..." -ForegroundColor Yellow
    Remove-Item -Path $zipPath -Force -ErrorAction SilentlyContinue
    Remove-Item -Path $tempExtract -Recurse -Force -ErrorAction SilentlyContinue

} else {
    Write-Host "Failed to extract the direct download link." -ForegroundColor Red
    Write-Host "MediaFire might have added a Captcha or changed their page layout." -ForegroundColor Yellow
}

Write-Host "`nPress any key to exit..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")