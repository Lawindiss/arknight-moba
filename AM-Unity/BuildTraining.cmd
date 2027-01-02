@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul
where.exe node.exe >nul 2>&1
if errorlevel 1 (
    echo Install Node.js 22 on the build PC, then restart this command.
    set "result=1"
    goto done
)
node.exe "%~dp0tools\ash-balance\client.cjs" %*
set "result=%errorlevel%"
:done
if "%~1"=="" pause
exit /b %result%
