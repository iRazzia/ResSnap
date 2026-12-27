#!/usr/bin/env bash
# Build dist/ResSnap.exe with the C# 5 compiler that ships with Windows (.NET Framework).
set -e
cd "$(dirname "$0")/.."
CSC="/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
mkdir -p dist
MSYS2_ARG_CONV_EXCL='*' "$CSC" \
  /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 \
  '/out:dist\ResSnap.exe' \
  '/win32icon:assets\ressnap.ico' \
  '/win32manifest:src\app.manifest' \
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll \
  'src\Native.cs' 'src\Lang.cs' 'src\Settings.cs' 'src\Controls.cs' 'src\FlatCombo.cs' 'src\Overlay.cs' 'src\AppDialog.cs' 'src\AppPickerDialog.cs' 'src\HelpDialog.cs' \
  'src\MainForm.cs' 'src\MainForm.Logic.cs' 'src\Program.cs'
ls -la dist/ResSnap.exe
