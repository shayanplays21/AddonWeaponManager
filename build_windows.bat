@echo off
setlocal
cd /d %~dp0
py -3.11 -m venv .venv
call .venv\Scripts\activate
python -m pip install --upgrade pip
pip install -r requirements.txt
pyinstaller --noconfirm --clean --onefile --windowed --name "GTA Weapon Converter" --add-data "blender;blender" src\app.py
 echo.
echo EXE created at dist\GTA Weapon Converter.exe
pause
