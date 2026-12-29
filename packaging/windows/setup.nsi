Unicode true
SetCompressor /SOLID lzma

!include "MUI2.nsh"
!include "x64.nsh"
!include "FileFunc.nsh"

!define LAUNCHER "MythByte.Launcher.exe"
!define INSTALL_FOLDER "$LOCALAPPDATA\Programs\MythByte"
!define GAME_FOLDER "$LOCALAPPDATA\MythByte"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\MythByte"

Name "MythByte"
OutFile "${OUTPUT}"
InstallDir "${INSTALL_FOLDER}"
RequestExecutionLevel user
ManifestDPIAware true
BrandingText "MythByte ${VERSION}"

VIProductVersion "${FILE_VERSION}"
VIAddVersionKey "ProductName" "MythByte"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "FileDescription" "MythByte Setup"
VIAddVersionKey "CompanyName" "MythByteDevelopment"
VIAddVersionKey "LegalCopyright" "MythByteDevelopment"

!define MUI_COMPONENTSPAGE_NODESC
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TEXT "This installs the MythByte launcher. The launcher downloads the game and keeps it up to date.$\r$\n$\r$\nNo administrator rights are needed."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\${LAUNCHER}"
!define MUI_FINISHPAGE_RUN_TEXT "Start MythByte"
!insertmacro MUI_PAGE_FINISH

!define MUI_UNCONFIRMPAGE_TEXT_TOP "This removes the launcher and the downloaded game. Unsaved maps and stamps of the map editor are kept."
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "English"

!macro RequireClosed PROGRAM
  !define CHECK_ID ${__LINE__}
  check_${CHECK_ID}:
    IfFileExists "${PROGRAM}" 0 closed_${CHECK_ID}
    ClearErrors
    FileOpen $0 "${PROGRAM}" a
    IfErrors 0 opened_${CHECK_ID}
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "MythByte is still running. Close it and choose Retry." /SD IDCANCEL IDRETRY check_${CHECK_ID}
    SetErrorLevel 2
    Quit
  opened_${CHECK_ID}:
    FileClose $0
  closed_${CHECK_ID}:
  !undef CHECK_ID
!macroend

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_OK|MB_ICONSTOP "MythByte needs a 64-bit version of Windows." /SD IDOK
    SetErrorLevel 2
    Quit
  ${EndIf}
  StrCpy $INSTDIR "${INSTALL_FOLDER}"
FunctionEnd

Function un.onInit
  StrCpy $INSTDIR "${INSTALL_FOLDER}"
FunctionEnd

Section "MythByte launcher (needed)"
  SectionIn RO
  !insertmacro RequireClosed "$INSTDIR\${LAUNCHER}"

  RMDir /r "$INSTDIR"
  SetOutPath "$INSTDIR"
  File /r "${FILES}"
  WriteUninstaller "$INSTDIR\Uninstall.exe"

  CreateShortcut "$SMPROGRAMS\MythByte.lnk" "$INSTDIR\${LAUNCHER}"

  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "MythByte"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\${LAUNCHER}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "MythByteDevelopment"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${UNINSTALL_KEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "EstimatedSize" $0
SectionEnd

Section /o "Desktop shortcut"
  CreateShortcut "$DESKTOP\MythByte.lnk" "$INSTDIR\${LAUNCHER}"
SectionEnd

Section "Uninstall"
  !insertmacro RequireClosed "$INSTDIR\${LAUNCHER}"
  !insertmacro RequireClosed "${GAME_FOLDER}\client\MythByte.Client.exe"

  Delete "$SMPROGRAMS\MythByte.lnk"
  Delete "$DESKTOP\MythByte.lnk"
  RMDir /r "$INSTDIR"

  RMDir /r "${GAME_FOLDER}\client"
  RMDir /r "${GAME_FOLDER}\client.new"
  RMDir /r "${GAME_FOLDER}\client.old"
  RMDir /r "${GAME_FOLDER}\downloads"
  Delete "${GAME_FOLDER}\launcher-path.txt"
  Delete "${GAME_FOLDER}\launcher.lock"
  RMDir "${GAME_FOLDER}"

  DeleteRegKey HKCU "${UNINSTALL_KEY}"
SectionEnd
