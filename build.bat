@echo off
echo Building VaultKeeper...

REM Clean previous builds
if exist "bin" rmdir /s /q "bin"
if exist "obj" rmdir /s /q "obj"

REM Create logs directory
if not exist "logs" mkdir "logs"

REM Build the application
dotnet build --configuration Release

if %ERRORLEVEL% neq 0 (
    echo Build failed!
    pause
    exit /b 1
)

echo Build completed successfully!

REM Optional: Create a single-file executable
echo Creating single-file executable...
dotnet publish --configuration Release --runtime win-x64 --self-contained true --output "publish" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

if %ERRORLEVEL% neq 0 (
    echo Publish failed!
    pause
    exit /b 1
)

echo Single-file executable created in 'publish' folder!
echo.
echo To run VaultKeeper:
echo 1. Navigate to the 'publish' folder
echo 2. Run VaultKeeper.exe
echo.
pause