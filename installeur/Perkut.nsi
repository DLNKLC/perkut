; L'installeur de Perkut. Pour l'utilisateur seulement : aucun droit d'administrateur n'est demandé.
; Fabriqué par construire.cmd, ou à la main :  makensis /DVERSION=1.7 Perkut.nsi

Unicode true
!ifndef VERSION
  !define VERSION "1.7"
!endif
!define NOM "Perkut"
!define EDITION "Lite"
!define SORTIE "Perkut-Setup.exe"
!define DESINSTALLER "Software\Microsoft\Windows\CurrentVersion\Uninstall\${NOM}"
!define DEMARRAGE "Software\Microsoft\Windows\CurrentVersion\Run"

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "WinVer.nsh"
!include "FileFunc.nsh"
!include "Sections.nsh"

Name "${NOM} ${EDITION}"
OutFile "..\dist\${SORTIE}"
InstallDir "$LOCALAPPDATA\Programs\${NOM}"
RequestExecutionLevel user
SetCompressor /SOLID lzma
ManifestDPIAware true
ManifestSupportedOS Win10
BrandingText "${NOM} ${EDITION} ${VERSION}"

VIProductVersion "${VERSION}.0.0"
VIFileVersion "${VERSION}.0.0"
VIAddVersionKey /LANG=0 "ProductName" "${NOM} ${EDITION}"
VIAddVersionKey /LANG=0 "FileDescription" "${NOM} ${EDITION} Setup"
VIAddVersionKey /LANG=0 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=0 "ProductVersion" "${VERSION}"
VIAddVersionKey /LANG=0 "LegalCopyright" "2026 ${NOM}"

; ---------------------------------------------------------------- Les pages

!define MUI_ICON "..\ressources\Perkut.ico"
!define MUI_UNICON "..\ressources\Perkut.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "..\ressources\installeur.bmp"
!define MUI_WELCOMEFINISHPAGE_BITMAP_STRETCH AspectFitHeight
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP "..\ressources\entete.bmp"
!define MUI_HEADERIMAGE_UNBITMAP "..\ressources\entete.bmp"
!define MUI_WELCOMEPAGE_TITLE "$(Bienvenue)"
!define MUI_WELCOMEPAGE_TEXT "$(Presentation)"
!define MUI_COMPONENTSPAGE_NODESC
!define MUI_FINISHPAGE_NOAUTOCLOSE
!define MUI_FINISHPAGE_TITLE "$(Fini)"
!define MUI_FINISHPAGE_TEXT "$(Suite)"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${NOM}.exe"
!define MUI_FINISHPAGE_RUN_TEXT "$(Ouvrir)"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!define MUI_UNCONFIRMPAGE_TEXT_TOP "$(Restent)"
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!include "langues.nsh"

; ---------------------------------------------------------------- Fermer l'app

; Elle attend ce signal pour se fermer proprement. Quand il n'existe plus, elle est fermée.
!macro Fermer un
Function ${un}Fermer
  StrCpy $1 0
  ${Do}
    System::Call 'kernel32::OpenEventW(i 0x100002, i 0, w "${NOM} - quitter") p .r0'
    ${If} $0 P= 0
      ${If} $1 > 0
        Sleep 500
      ${EndIf}
      Return
    ${EndIf}
    System::Call 'kernel32::SetEvent(p r0)'
    System::Call 'kernel32::CloseHandle(p r0)'
    Sleep 250
    IntOp $1 $1 + 1
    ${If} $1 = 40
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(Ferme)" /SD IDCANCEL IDRETRY encore
      Abort
      encore:
      StrCpy $1 1
    ${EndIf}
  ${Loop}
FunctionEnd
!macroend
!insertmacro Fermer ""
!insertmacro Fermer "un."

; ---------------------------------------------------------------- Installer

Section "${NOM}" Principal
  SectionIn RO
  Call Fermer
  SetOutPath "$INSTDIR"
  File "..\dist\${NOM}.exe"
  WriteUninstaller "$INSTDIR\Desinstaller.exe"
  CreateShortcut "$SMPROGRAMS\${NOM}.lnk" "$INSTDIR\${NOM}.exe"

  WriteRegStr HKCU "${DESINSTALLER}" "DisplayName" "${NOM} ${EDITION}"
  WriteRegStr HKCU "${DESINSTALLER}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${DESINSTALLER}" "DisplayIcon" "$INSTDIR\${NOM}.exe"
  WriteRegStr HKCU "${DESINSTALLER}" "Publisher" "${NOM}"
  WriteRegStr HKCU "${DESINSTALLER}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${DESINSTALLER}" "UninstallString" '"$INSTDIR\Desinstaller.exe"'
  WriteRegStr HKCU "${DESINSTALLER}" "QuietUninstallString" '"$INSTDIR\Desinstaller.exe" /S'
  WriteRegDWORD HKCU "${DESINSTALLER}" "NoModify" 1
  WriteRegDWORD HKCU "${DESINSTALLER}" "NoRepair" 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKCU "${DESINSTALLER}" "EstimatedSize" $0
SectionEnd

Section "$(AvecWindows)" SecDemarrage
  WriteRegStr HKCU "${DEMARRAGE}" "${NOM}" '"$INSTDIR\${NOM}.exe" /demarrage'
SectionEnd

Section "$(Bureau)" SecRaccourci
  CreateShortcut "$DESKTOP\${NOM}.lnk" "$INSTDIR\${NOM}.exe"
SectionEnd

Function .onInit
  ${IfNot} ${AtLeastWin10}
    MessageBox MB_OK|MB_ICONSTOP "$(TropVieux)" /SD IDOK
    Abort
  ${EndIf}
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_OK|MB_ICONSTOP "$(SansNet)" /SD IDOK
    Abort
  ${EndIf}
  ; Une mise à jour garde l'endroit et les choix de la première fois.
  ReadRegStr $0 HKCU "${DESINSTALLER}" "InstallLocation"
  ${If} $0 != ""
    StrCpy $INSTDIR $0
    ReadRegStr $1 HKCU "${DEMARRAGE}" "${NOM}"
    ${If} $1 == ""
      !insertmacro UnselectSection ${SecDemarrage}
    ${EndIf}
    ${IfNot} ${FileExists} "$DESKTOP\${NOM}.lnk"
      !insertmacro UnselectSection ${SecRaccourci}
    ${EndIf}
  ${ElseIf} ${Silent}
    !insertmacro UnselectSection ${SecRaccourci}
  ${EndIf}
FunctionEnd

; Sans fenêtre, c'est une mise à jour demandée depuis l'app : elle se rouvre.
Function .onInstSuccess
  ${If} ${Silent}
    Exec '"$INSTDIR\${NOM}.exe"'
  ${EndIf}
FunctionEnd

; ---------------------------------------------------------------- Désinstaller

Section "Uninstall"
  Call un.Fermer
  Delete "$INSTDIR\${NOM}.exe"
  Delete "$INSTDIR\Desinstaller.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\${NOM}.lnk"
  Delete "$DESKTOP\${NOM}.lnk"
  DeleteRegValue HKCU "${DEMARRAGE}" "${NOM}"
  DeleteRegKey HKCU "${DESINSTALLER}"
  MessageBox MB_YESNO|MB_ICONQUESTION|MB_DEFBUTTON2 "$(Effacer)" /SD IDNO IDNO garder
    RMDir /r "$APPDATA\${NOM}"
  garder:
SectionEnd
