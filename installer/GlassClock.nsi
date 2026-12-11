; GlassClock 安装程序（NSIS 3）
; 编译：makensis installer/GlassClock.nsi
; 产物：installer-output/GlassClockSetup-1.1.0.exe

Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"

!define APP_NAME    "GlassClock"
!define APP_VERSION "1.1.0"
!define APP_PUB     "zzh-hui"
!define APP_URL     "https://github.com/zzh-hui/GlassClock"
!define APP_EXE     "GlassClock.exe"
!define REG_UNINST  "Software\Microsoft\Windows\CurrentVersion\Uninstall\GlassClock"
!define BUILD_DIR   "${__FILEDIR__}/../bin/Release"

Name "${APP_NAME} ${APP_VERSION}"
OutFile "${__FILEDIR__}/../installer-output/GlassClockSetup-${APP_VERSION}.exe"
InstallDir "$PROGRAMFILES64\${APP_NAME}"
InstallDirRegKey HKLM "Software\${APP_NAME}" "InstallDir"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
SetCompressorDictSize 32
BrandingText "${APP_NAME} ${APP_VERSION}"

VIProductVersion "1.1.0.0"
VIAddVersionKey "ProductName"     "${APP_NAME}"
VIAddVersionKey "FileDescription" "${APP_NAME} 安装程序"
VIAddVersionKey "FileVersion"     "${APP_VERSION}"
VIAddVersionKey "ProductVersion"  "${APP_VERSION}"
VIAddVersionKey "LegalCopyright"  "${APP_PUB}"

!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "立即运行 ${APP_NAME}"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "SimpChinese"

; 运行前检查 .NET Framework 4.x（只提示，不强制拦截）
Function .onInit
  ; 静默安装（/S）时不弹窗，避免批量部署卡在提示上
  IfSilent onInitDone
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 378389
    MessageBox MB_YESNO|MB_ICONEXCLAMATION \
      "没有检测到 .NET Framework 4.0 或更高版本。$\r$\n$\r$\n${APP_NAME} 需要它才能运行；Windows 10 / 11 通常已经自带。$\r$\n$\r$\n仍要继续安装吗？" \
      IDYES onInitDone
    Abort
  ${EndIf}
onInitDone:
FunctionEnd

Section "${APP_NAME} 主程序" SecMain
  SectionIn RO
  SetOutPath "$INSTDIR"
  File "${BUILD_DIR}/${APP_EXE}"

  WriteUninstaller "$INSTDIR\Uninstall.exe"

  CreateDirectory "$SMPROGRAMS\${APP_NAME}"
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}"
  CreateShortcut "$SMPROGRAMS\${APP_NAME}\卸载 ${APP_NAME}.lnk" "$INSTDIR\Uninstall.exe"

  WriteRegStr HKLM "Software\${APP_NAME}" "InstallDir" "$INSTDIR"
  WriteRegStr HKLM "Software\${APP_NAME}" "Version" "${APP_VERSION}"

  WriteRegStr   HKLM "${REG_UNINST}" "DisplayName"     "${APP_NAME}"
  WriteRegStr   HKLM "${REG_UNINST}" "DisplayVersion"  "${APP_VERSION}"
  WriteRegStr   HKLM "${REG_UNINST}" "Publisher"       "${APP_PUB}"
  WriteRegStr   HKLM "${REG_UNINST}" "DisplayIcon"     "$INSTDIR\${APP_EXE}"
  WriteRegStr   HKLM "${REG_UNINST}" "InstallLocation" "$INSTDIR"
  WriteRegStr   HKLM "${REG_UNINST}" "UninstallString" "$\"$INSTDIR\Uninstall.exe$\""
  WriteRegDWORD HKLM "${REG_UNINST}" "NoModify" 1
  WriteRegDWORD HKLM "${REG_UNINST}" "NoRepair" 1
SectionEnd

Section /o "创建桌面快捷方式" SecDesktop
  CreateShortcut "$DESKTOP\${APP_NAME}.lnk" "$INSTDIR\${APP_EXE}"
SectionEnd

Section "Uninstall"
  Delete "$INSTDIR\${APP_EXE}"
  Delete "$INSTDIR\Uninstall.exe"
  Delete "$DESKTOP\${APP_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\${APP_NAME}.lnk"
  Delete "$SMPROGRAMS\${APP_NAME}\卸载 ${APP_NAME}.lnk"
  RMDir  "$SMPROGRAMS\${APP_NAME}"
  RMDir  "$INSTDIR"

  DeleteRegKey HKLM "${REG_UNINST}"
  DeleteRegKey HKLM "Software\${APP_NAME}"

  IfSilent +3
  MessageBox MB_YESNO|MB_ICONQUESTION \
    "是否同时删除配置文件和设置？$\r$\n（$APPDATA\${APP_NAME}，删掉后下次启动恢复默认）" \
    IDNO +2
  RMDir /r "$APPDATA\${APP_NAME}"
SectionEnd
