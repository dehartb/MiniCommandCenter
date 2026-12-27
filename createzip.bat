@echo off
setlocal

REM Get the directory containing this BAT file
set "SOURCE=%~dp0"
set "SOURCE=%SOURCE:~0,-1%"

REM ZIP file will be created alongside the source folder
for %%I in ("%SOURCE%") do (
    set "FOLDERNAME=%%~nxI"
    set "PARENT=%%~dpI"
)

set "ZIPFILE=%PARENT%%FOLDERNAME%.zip"

echo.
echo Source: %SOURCE%
echo Output: %ZIPFILE%
echo.

REM Remove existing ZIP
if exist "%ZIPFILE%" del "%ZIPFILE%"

REM Create ZIP excluding bin and obj recursively
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
 "$source = $env:SOURCE; $zip = $env:ZIPFILE; " ^
 "Add-Type -AssemblyName System.IO.Compression.FileSystem; " ^
 "$archive = [System.IO.Compression.ZipFile]::Open($zip, 'Create'); " ^
 "try { " ^
 "  Get-ChildItem -LiteralPath $source -Recurse -File | " ^
 "  Where-Object { $_.FullName.Substring($source.Length) -notmatch '[\\/](bin|obj)[\\/]' } | " ^
 "  ForEach-Object { " ^
 "    $relative = $_.FullName.Substring($source.Length).TrimStart('\'); " ^
 "    $entry = $relative.Replace('\','/'); " ^
 "    [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $entry) | Out-Null; " ^
 "  }; " ^
 "} finally { $archive.Dispose() }"

if errorlevel 1 (
    echo ERROR: Failed to create ZIP.
    exit /b 1
)

echo.
echo ZIP created successfully!
echo %ZIPFILE%
pause