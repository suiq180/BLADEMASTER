@echo off
echo =========================================
echo   BLADEMASTER -^> GitHub upload script
echo =========================================
echo.

where git >nul 2>nul
if errorlevel 1 (
    echo [!] Git is not installed on this computer.
    echo     Please install Git first, then run this file again:
    echo     https://git-scm.com/download/win
    echo.
    pause
    exit /b 1
)

cd /d "%~dp0"

if not exist ".git" (
    echo [1/4] Initializing git repository...
    git init
    git branch -M main
) else (
    echo [1/4] Git repository already exists. Skipping.
)

git config user.name >nul 2>nul
if errorlevel 1 (
    git config user.name "suiq180"
)
git config user.email >nul 2>nul
if errorlevel 1 (
    git config user.email "suiq180@naver.com"
)

echo [2/4] Adding files... this may take a while
git add -A

echo [3/4] Committing...
git commit -m "Initial commit"
if errorlevel 1 (
    echo     (Nothing new to commit. Continuing.)
)

git remote get-url origin >nul 2>nul
if errorlevel 1 (
    git remote add origin https://github.com/suiq180/BLADEMASTER.git
)

echo [4/4] Pushing to GitHub...
echo     If a browser sign-in window pops up, log in with your GitHub account.
git push -u origin main
if errorlevel 1 (
    echo     Normal push failed, retrying with force push...
    git push -u origin main --force
)

echo.
if errorlevel 1 (
    echo [!] Something went wrong during upload. Please check the error message above.
) else (
    echo Done! Check your repository here:
    echo https://github.com/suiq180/BLADEMASTER
)
echo.
pause
