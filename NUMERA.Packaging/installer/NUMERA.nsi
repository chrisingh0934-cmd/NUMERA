; NUMERA per-user installer (NSIS 3.x, Unicode).
; Build from the NUMERA.Packaging/installer directory:
;   makensis NUMERA.nsi
; Requires ../../dist/NUMERA.exe and ../../NUMERA.Desktop/Assets/NUMERA.ico.
; The installer runs as the current user (asInvoker) and never requests elevation.

Unicode true
SetCompressor /SOLID lzma

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"

!define PRODUCT_NAME "NUMERA"
!define PRODUCT_VERSION "1.0.1"
!define PRODUCT_PUBLISHER "NUMERA"
!define PRODUCT_EXE "NUMERA.exe"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\NUMERA"
!define ESTIMATED_SIZE_KB "64790"

Name "${PRODUCT_NAME} ${PRODUCT_VERSION}"
Caption "${PRODUCT_NAME} ${PRODUCT_VERSION} Setup"
BrandingText "${PRODUCT_NAME} ${PRODUCT_VERSION}"

OutFile "../../dist/NUMERA-Setup-v${PRODUCT_VERSION}-win-x64.exe"
InstallDir "$LOCALAPPDATA\Programs\NUMERA"
InstallDirRegKey HKCU "${UNINSTALL_KEY}" "InstallLocation"
RequestExecutionLevel user

Icon "../../NUMERA.Desktop/Assets/NUMERA.ico"
UninstallIcon "../../NUMERA.Desktop/Assets/NUMERA.ico"

VIProductVersion "1.0.1.0"
VIAddVersionKey /LANG=1033 "ProductName" "${PRODUCT_NAME}"
VIAddVersionKey /LANG=1033 "ProductVersion" "${PRODUCT_VERSION}"
VIAddVersionKey /LANG=1033 "FileDescription" "NUMERA ${PRODUCT_VERSION} Setup"
VIAddVersionKey /LANG=1033 "FileVersion" "1.0.1.0"
VIAddVersionKey /LANG=1033 "CompanyName" "${PRODUCT_PUBLISHER}"
VIAddVersionKey /LANG=1033 "LegalCopyright" "Copyright (c) 2026 NUMERA"
VIAddVersionKey /LANG=1033 "OriginalFilename" "NUMERA-Setup-v${PRODUCT_VERSION}-win-x64.exe"

; ---------------------------------------------------------------------------
; Modern UI configuration
; ---------------------------------------------------------------------------
!define MUI_ABORTWARNING
!define MUI_ICON "../../NUMERA.Desktop/Assets/NUMERA.ico"
!define MUI_UNICON "../../NUMERA.Desktop/Assets/NUMERA.ico"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP "assets/header.bmp"
!define MUI_WELCOMEFINISHPAGE_BITMAP "assets/welcome.bmp"
!define MUI_COMPONENTSPAGE_SMALLDESC

!define MUI_WELCOMEPAGE_TITLE "Welcome to NUMERA ${PRODUCT_VERSION}"
!define MUI_WELCOMEPAGE_TEXT "NUMERA is a precise, private desktop calculator for Windows 11.$\r$\n$\r$\nThis wizard installs NUMERA for your user account only. Administrator rights are not required, and NUMERA works completely offline.$\r$\n$\r$\nClick Next to continue."

!define MUI_DIRECTORYPAGE_TEXT_TOP "Choose the folder where NUMERA will be installed. The default folder is inside your local application data, so no administrator rights are needed.$\r$\n$\r$\nClick Install to continue."

!define MUI_COMPONENTSPAGE_TEXT_TOP "NUMERA is always installed. You can also choose to create a shortcut on your desktop. A Start Menu shortcut is always created."

!define MUI_FINISHPAGE_TITLE "NUMERA ${PRODUCT_VERSION} is installed"
!define MUI_FINISHPAGE_TEXT "NUMERA has been installed for your user account.$\r$\n$\r$\nNo administrator rights were required. You can remove NUMERA at any time from Settings > Apps or from the Start Menu shortcut."
!define MUI_FINISHPAGE_RUN "$INSTDIR\${PRODUCT_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "Run NUMERA now"

!define MUI_UNCONFIRMPAGE_TEXT_TOP "Remove NUMERA from this computer"
!define MUI_UNCONFIRMPAGE_TEXT_LOCATION "NUMERA will be removed from your user account. Your saved settings and calculation history can be kept or removed on the next page."

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH

!insertmacro MUI_LANGUAGE "English"

; ---------------------------------------------------------------------------
; Sections
; ---------------------------------------------------------------------------
Section "NUMERA (required)" SEC_MAIN
  SectionIn RO
  SetShellVarContext current
  SetOutPath "$INSTDIR"

  File "../../dist/${PRODUCT_EXE}"
  WriteUninstaller "$INSTDIR\Uninstall.exe"

  ; Start Menu shortcuts (current user)
  CreateDirectory "$SMPROGRAMS\NUMERA"
  CreateShortcut "$SMPROGRAMS\NUMERA\NUMERA.lnk" "$INSTDIR\${PRODUCT_EXE}" "" "$INSTDIR\${PRODUCT_EXE}" 0 SW_SHOWNORMAL "" "NUMERA - Precise, private desktop calculator"
  CreateShortcut "$SMPROGRAMS\NUMERA\Uninstall NUMERA.lnk" "$INSTDIR\Uninstall.exe" "" "$INSTDIR\Uninstall.exe" 0

  ; Per-user uninstall entry (Settings > Apps, Control Panel)
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "${PRODUCT_NAME}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${PRODUCT_VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "${PRODUCT_PUBLISHER}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\${PRODUCT_EXE}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${UNINSTALL_KEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "EstimatedSize" ${ESTIMATED_SIZE_KB}
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
SectionEnd

Section /o "Desktop shortcut" SEC_DESKTOP
  SetShellVarContext current
  CreateShortcut "$DESKTOP\NUMERA.lnk" "$INSTDIR\${PRODUCT_EXE}" "" "$INSTDIR\${PRODUCT_EXE}" 0 SW_SHOWNORMAL "" "NUMERA - Precise, private desktop calculator"
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${SEC_MAIN} "Installs NUMERA and creates Start Menu shortcuts for your user account."
  !insertmacro MUI_DESCRIPTION_TEXT ${SEC_DESKTOP} "Creates a shortcut to NUMERA on your desktop."
!insertmacro MUI_FUNCTION_DESCRIPTION_END

; ---------------------------------------------------------------------------
; Uninstaller
; ---------------------------------------------------------------------------
Section "Uninstall"
  SetShellVarContext current

  Delete "$DESKTOP\NUMERA.lnk"
  Delete "$SMPROGRAMS\NUMERA\NUMERA.lnk"
  Delete "$SMPROGRAMS\NUMERA\Uninstall NUMERA.lnk"
  RMDir "$SMPROGRAMS\NUMERA"

  IfSilent skip_data_prompt
  MessageBox MB_YESNO|MB_ICONQUESTION "Also remove your saved NUMERA settings, calculation history, and memory?$\r$\n$\r$\nChoose No to keep them for a future installation." IDYES remove_data IDNO skip_data_prompt
  remove_data:
    RMDir /r "$LOCALAPPDATA\NUMERA"
  skip_data_prompt:

  Delete "$INSTDIR\${PRODUCT_EXE}"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"

  DeleteRegKey HKCU "${UNINSTALL_KEY}"
SectionEnd

; ---------------------------------------------------------------------------
; Initialization
; ---------------------------------------------------------------------------
Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_OK|MB_ICONSTOP "NUMERA requires 64-bit Windows."
    Abort
  ${EndIf}
  SetShellVarContext current
FunctionEnd

Function un.onInit
  SetShellVarContext current
FunctionEnd
