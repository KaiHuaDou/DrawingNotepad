; 轻白板（LightBoard）安装包脚本
; 需要 Inno Setup 7.0.2 或更高版本编译
;
; 编译命令（AppVersion 默认为 0.0.0，CI 从 csproj 的 Version 提取后传入）：
;   ISCC --define=AppVersion=1.2.3 LightBoard.iss                         框架依赖版，含 .NET 运行时检测
;   ISCC --define=AppVersion=1.2.3 --define=SelfContained LightBoard.iss  自包含版，无运行时检测
;   上述命令均可加 --define=Arm64 构建 Windows Arm64 版本，或加 --define=OpenCv 构建带 OpenCV 的变体
;
; 产物来源（各变体读取各自的发布目录，与发布、构建的先后顺序无关）：
;   框架依赖版 ← LightBoard/bin/publish[-cv]-<架构>
;   自包含版 ← LightBoard/bin/publish[-cv][-runtime]-<架构>
;   架构取 x64 或 arm64，发布命令见 README 的「构建」。
;
; 框架依赖版在运行时缺失时，在 PrepareToInstall 阶段从 aka.ms 下载最新 .NET 11 Desktop Runtime
; 并静默安装，普通模式与静默模式（/SILENT、/VERYSILENT）行为一致。
;
; 安装时可选择为所有用户安装或仅为我安装，静默模式用 /ALLUSERS 或 /CURRENTUSER 指定
; 升级保留已安装的范围；所有用户安装需要管理员权限

#ifndef AppVersion
    #define AppVersion "0.0.0"
#endif
; VersionInfoVersion 只接受点分数字；预发布版本需另传 --define=AppVersionNumeric=1.2.3
#ifndef AppVersionNumeric
    #define AppVersionNumeric AppVersion
#endif

#ifdef SelfContained
    #define RuntimeSuffix "-runtime"
#else
    #define RuntimeSuffix ""
#endif

#ifdef OpenCv
    #define OpenCvSuffix "-cv"
#else
    #define OpenCvSuffix ""
#endif

#ifdef Arm64
    #define ArchSuffix "-arm64"
    #define ArchitecturesValue "arm64"
#else
    #define ArchSuffix "-x64"
    #define ArchitecturesValue "x64compatible"
#endif

; 发布目录保持 publish[-cv][-runtime]-<架构>；安装包产物改为 LightBoard-<架构>-installer[-cv][-runtime]
#define VariantSuffix OpenCvSuffix + RuntimeSuffix + ArchSuffix
#define InstallerSuffix ArchSuffix + "-installer" + OpenCvSuffix + RuntimeSuffix
#define PublishDir "..\LightBoard\bin\publish" + VariantSuffix

#define AppName "LightBoard"
#define AppDisplayName "轻白板"
#define InstallModeFile "install-mode"
#ifndef SelfContained
    #ifdef Arm64
        #define DesktopRuntimeUrl "https://aka.ms/dotnet/11.0/windowsdesktop-runtime-win-arm64.exe"
        #define DesktopRuntimeName "windowsdesktop-runtime-win-arm64.exe"
    #else
        #define DesktopRuntimeUrl "https://aka.ms/dotnet/11.0/windowsdesktop-runtime-win-x64.exe"
        #define DesktopRuntimeName "windowsdesktop-runtime-win-x64.exe"
    #endif
#endif

[Setup]
AppId={{57F024C3-01AE-49FB-935E-F82E13059603}}
AppVersion={#AppVersion}
AppName={#AppDisplayName}
AppVerName={#AppDisplayName} {#AppVersion}
VersionInfoVersion={#AppVersionNumeric}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppDisplayName}
UninstallDisplayIcon={app}\{#AppName}.exe
OutputDir=Output
OutputBaseFilename=LightBoard{#InstallerSuffix}-{#AppVersion}
; modern 外观 + polar 配色；dynamic 使浅色/深色跟随 Windows 系统主题设置
WizardStyle=modern polar dynamic
; 引导程序为 x64（Inno Setup 的 SetupArchitecture 只有 x86、x64），Arm64 版本在 Arm64 Windows 上以 x64 模拟运行
SetupArchitecture=x64
ArchitecturesAllowed={#ArchitecturesValue}
ArchitecturesInstallIn64BitMode={#ArchitecturesValue}
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog
SetupLogging=yes

Compression=lzma2/max
SolidCompression=yes
LZMAUseSeparateProcess=yes
LZMANumBlockThreads=6

[Languages]
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Files]
; 发布目录可能残留应用运行时生成的数据（本地从发布目录直接启动过）：不得打入安装包
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "\portable,\settings.json,\error.log,\lottery.json,\XpsCache\*,\recover\*,\fastsave\*,\annotations\*,\photos\*,\screen\*,\temp\*"

[Dirs]
; 所有用户安装创建共享数据目录，普通用户需要写入设置、缓存和自动备份
Name: "{commonappdata}\LightBoard"; Permissions: users-modify; Check: IsAdminInstallMode

[UninstallDelete]
Type: files; Name: "{app}\{#InstallModeFile}"

[Icons]
Name: "{group}\{#AppDisplayName}"; Filename: "{app}\{#AppName}.exe"
Name: "{autodesktop}\{#AppDisplayName}"; Filename: "{app}\{#AppName}.exe"

[Run]
Filename: "{app}\{#AppName}.exe"; Description: "{cm:LaunchProgram,{#AppDisplayName}}"; Flags: nowait postinstall skipifsilent

[Code]
const
    DataDirectoryName = 'LightBoard';
    InstallModeFile = '{#InstallModeFile}';

var
    DeleteUserDataOnUninstall: Boolean;
    UninstallAllUsers: Boolean;
    UninstallDataDirectory: String;

// 数据文件由卸载程序在卸载阶段按用户选择处理，不写入 [UninstallDelete]：
// 该节的 Check 在安装阶段评估，首次安装时数据尚不存在，条目会被永久跳过。
function HasDataIn(const Directory: String): Boolean;
var
    Root: String;
begin
    Root := AddBackslash(Directory);
    Result :=
        FileExists(Root + 'settings.json') or
        FileExists(Root + 'error.log') or
        FileExists(Root + 'lottery.json') or
        DirExists(Root + 'XpsCache') or
        DirExists(Root + 'recover') or
        DirExists(Root + 'fastsave') or
        DirExists(Root + 'annotations') or
        DirExists(Root + 'photos') or
        DirExists(Root + 'screen') or
        DirExists(Root + 'temp');
end;

// 旧版本没有安装范围标记，缺少时按卸载器当前权限判断
function InstalledInAllUsersMode: Boolean;
var
    Mode: AnsiString;
begin
    if not LoadStringFromFile(AddBackslash(ExpandConstant('{app}')) + InstallModeFile, Mode) then
    begin
        Result := IsAdminInstallMode;
        Exit;
    end;

    if Mode = 'allusers' then
        Result := True
    else if Mode = 'currentuser' then
        Result := False
    else
        Result := IsAdminInstallMode;
end;

function DataDirectoryPath(AllUsers: Boolean): String;
begin
    if AllUsers then
        Result := ExpandConstant('{commonappdata}\' + DataDirectoryName)
    else
        Result := ExpandConstant('{localappdata}\' + DataDirectoryName);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
    Mode: AnsiString;
begin
    if CurStep <> ssPostInstall then
        Exit;

    if IsAdminInstallMode then
        Mode := 'allusers'
    else
        Mode := 'currentuser';
    SaveStringToFile(AddBackslash(ExpandConstant('{app}')) + InstallModeFile, Mode, False);
end;

procedure DeleteDataIn(const Directory: String);
var
    Root: String;
begin
    Root := AddBackslash(Directory);
    DelTree(Root + 'XpsCache', True, True, True);
    DelTree(Root + 'recover', True, True, True);
    DelTree(Root + 'fastsave', True, True, True);
    DelTree(Root + 'annotations', True, True, True);
    DelTree(Root + 'photos', True, True, True);
    DelTree(Root + 'screen', True, True, True);
    DelTree(Root + 'temp', True, True, True);
    DeleteFile(Root + 'settings.json');
    DeleteFile(Root + 'error.log');
    DeleteFile(Root + 'lottery.json');
end;

function InitializeUninstall: Boolean;
var
    Question: String;
begin
    Result := True;
    UninstallAllUsers := InstalledInAllUsersMode;
    UninstallDataDirectory := DataDirectoryPath(UninstallAllUsers);
    DeleteUserDataOnUninstall := HasDataIn(ExpandConstant('{app}')) or HasDataIn(UninstallDataDirectory);
    if not DeleteUserDataOnUninstall then
        Exit;

    // 静默卸载不显示消息框，按默认值保留数据
    if UninstallSilent then
    begin
        DeleteUserDataOnUninstall := False;
        Exit;
    end;

    if UninstallAllUsers then
        Question := '是否删除本程序的数据？包括所有用户的设置、日志、缓存、自动备份、批注与相片。'
    else
        Question := '是否删除本程序的数据？包括当前用户的设置、日志、缓存、自动备份、批注与相片。';
    DeleteUserDataOnUninstall := MsgBox(Question, mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
    if (CurUninstallStep = usPostUninstall) and DeleteUserDataOnUninstall then
    begin
        DeleteDataIn(ExpandConstant('{app}'));
        DeleteDataIn(UninstallDataDirectory);
        RemoveDir(UninstallDataDirectory);
    end;
end;

// 自包含发布已内置运行时，跳过运行时检测与安装
#ifndef SelfContained
const
    DesktopRuntimeUrl = '{#DesktopRuntimeUrl}';
    DesktopRuntimeName = '{#DesktopRuntimeName}';
    DesktopRuntimeMajor = 11;
    ManualDownloadUrl = 'https://dotnet.microsoft.com/download/dotnet/11.0';

var
    RuntimeChecked: Boolean;
    RuntimePresent: Boolean;

// 目录中存在主版本号匹配的子目录（如 11.0.0）即认为已安装。
function DirHasDesktopRuntime(const DotNetRoot: String): Boolean;
var
    FindRec: TFindRec;
    FxDir: String;
begin
    Result := False;
    FxDir := AddBackslash(DotNetRoot) + 'shared\Microsoft.WindowsDesktop.App';
    if not DirExists(FxDir) then
        Exit;
    if FindFirst(AddBackslash(FxDir) + '*', FindRec) then
    try
        repeat
            if (FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY) = 0 then
                Continue;
            if Copy(FindRec.Name, 1, Pos('.', FindRec.Name + '.') - 1) = IntToStr(DesktopRuntimeMajor) then
            begin
                Result := True;
                Break;
            end;
        until not FindNext(FindRec);
    finally
        FindClose(FindRec);
    end;
end;

// Arm64 的运行时装在 {pf}\dotnet；Arm64 上的 x64 运行时装在 {pf}\dotnet\x64。
// 两套可以同时存在，检测时只看目标架构的位置。
function DesktopRuntimeInstalled: Boolean;
var
    EnvRoot: String;
begin
    if not RuntimeChecked then
    begin
#ifdef Arm64
        EnvRoot := ExpandConstant('{%DOTNET_ROOT|}');
        RuntimePresent :=
        DirHasDesktopRuntime(ExpandConstant('{pf}\dotnet')) or
        ((EnvRoot <> '') and DirHasDesktopRuntime(EnvRoot));
#else
        EnvRoot := ExpandConstant('{%DOTNET_ROOT_X64|}');
        if IsArm64 then
            RuntimePresent :=
            DirHasDesktopRuntime(ExpandConstant('{pf}\dotnet\x64')) or
            ((EnvRoot <> '') and DirHasDesktopRuntime(EnvRoot))
        else
            RuntimePresent :=
            DirHasDesktopRuntime(ExpandConstant('{pf}\dotnet')) or
            ((EnvRoot <> '') and DirHasDesktopRuntime(EnvRoot));
#endif
        RuntimeChecked := True;
    end;
    Result := RuntimePresent;
end;

function OnDownloadProgress(const Url, FileName: String; const Progress, ProgressMax: Int64): Boolean;
begin
    if not WizardSilent then
    begin
        if ProgressMax <> 0 then
        WizardForm.StatusLabel.Caption := Format('正在下载 .NET 11 Desktop Runtime……%d/%d MB', [Progress div 1048576, ProgressMax div 1048576])
        else
        WizardForm.StatusLabel.Caption := Format('正在下载 .NET 11 Desktop Runtime……%d MB', [Progress div 1048576]);
        WizardForm.Repaint;
    end;
    Result := True;
end;

function StartDesktopRuntimeInstaller(const InstallerPath: String; var ResultCode: Integer): Boolean;
begin
    if IsAdmin then
        Result := Exec(InstallerPath, '/install /quiet /norestart', '', SW_SHOW, ewWaitUntilTerminated, ResultCode)
    else
        Result := ShellExec('runas', InstallerPath, '/install /quiet /norestart', '', SW_SHOW, ewWaitUntilTerminated, ResultCode);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
    InstallerPath: String;
    ResultCode: Integer;
begin
    Result := '';
    if DesktopRuntimeInstalled then
        Exit;

    InstallerPath := AddBackslash(ExpandConstant('{tmp}')) + DesktopRuntimeName;
    if not WizardSilent then
        WizardForm.StatusLabel.Caption := '正在下载 .NET 11 Desktop Runtime……';

    try
        // aka.ms 是常青链接，运行时每次补丁更新都会改变文件哈希，无法固定 RequiredSHA256；
        // 传输完整性由 TLS 与微软官方域名承担
        DownloadTemporaryFile(DesktopRuntimeUrl, DesktopRuntimeName, '', @OnDownloadProgress);
    except
        Result := '下载 .NET 11 Desktop Runtime 失败：' + GetExceptionMessage + #13#10 + '可从以下地址手动安装后再运行：' + ManualDownloadUrl;
        Exit;
    end;

    if not WizardSilent then
        WizardForm.StatusLabel.Caption := '正在安装 .NET 11 Desktop Runtime……';
    if not StartDesktopRuntimeInstaller(InstallerPath, ResultCode) then
    begin
        if IsAdmin then
            Result := '无法启动 .NET 11 Desktop Runtime 安装程序。可从以下地址手动安装后再运行：' + ManualDownloadUrl
        else
            Result := '无法启动 .NET 11 Desktop Runtime 安装程序。当前用户安装需要管理员授权才能安装运行时；可改用自包含安装包，或从以下地址手动安装后再运行：' + ManualDownloadUrl;
        Exit;
    end;

    // 0 成功；1641/3010 表示安装器报告成功并要求重启
    case ResultCode of
        0: ;
        1641, 3010: NeedsRestart := True;
    else
        begin
            Result := '.NET 11 Desktop Runtime 安装失败（退出码 ' + IntToStr(ResultCode) + '）。'#13#10 + '可从以下地址手动安装后再运行：' + ManualDownloadUrl;
            Exit;
        end;
    end;

    RuntimeChecked := False;
    if not DesktopRuntimeInstalled then
        Result := '.NET 11 Desktop Runtime 安装后仍未检测到，请查看安装日志，或从以下地址手动安装后再运行：' + ManualDownloadUrl;
end;

#endif
