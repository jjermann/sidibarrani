@echo off
rem check.sh for the consoles of Windows: .\check, .\check app e2e. A plain "bash" would be that of WSL there.
setlocal
for /f "delims=" %%g in ('where git 2^>nul') do if exist "%%~dpg..\bin\bash.exe" set "GIT_BASH=%%~dpg..\bin\bash.exe"
if not defined GIT_BASH echo Git Bash not found: install Git for Windows. 1>&2 & exit /b 1
"%GIT_BASH%" "%~dp0check.sh" %*
exit /b %ERRORLEVEL%
