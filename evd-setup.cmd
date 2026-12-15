@echo off
setlocal
cd /d "%~dp0"
python.exe -B "%~dp0evd-migrate.py" %*
if errorlevel 1 echo Migration incomplete. Check the message above.
pause
