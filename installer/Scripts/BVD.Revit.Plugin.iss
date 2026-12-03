
#define MyAppName "BVD Revit Security"
#define MyAppVersion "1.0.0.0"
#define MyAppPublisher "BVD"
#define MyAppGuid "3c655b56-1372-426d-b864-4664dc783174"
#define MyAppCopyright "Copyright © 2026"

[Setup]
AppId={#MyAppGuid}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppCopyright={#MyAppCopyright}

DefaultDirName={autopf}\BVD\RevitSecurity
DefaultGroupName=BVD Revit Security

OutputDir=..\Output
OutputBaseFilename=BVDRevitSecuritySetup_{#MyAppVersion}

PrivilegesRequired=admin
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64

UninstallDisplayIcon={app}\BVD.RevitSecurity.Revit.dll
UninstallDisplayName={#MyAppName} {#MyAppVersion}

Uninstallable=yes
DisableProgramGroupPage=yes

Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "..\Publish\*"; \
DestDir: "{app}"; \
Flags: ignoreversion recursesubdirs createallsubdirs

[Dirs]
Name: "{commonappdata}\Autodesk\Revit\Addins\2024"

[Code]

function XmlEscape(const S: String): String;
begin
  Result := S;
  StringChangeEx(Result, '&', '&amp;', True);
  StringChangeEx(Result, '<', '&lt;', True);
  StringChangeEx(Result, '>', '&gt;', True);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  AddinPath: String;
  DllPath: String;
  XmlContent: String;
begin
  if CurStep = ssPostInstall then
  begin
    AddinPath :=
      ExpandConstant(
        '{commonappdata}\Autodesk\Revit\Addins\2024\BVDRevitSecurity.addin'
      );

    DllPath := ExpandConstant('{app}\BVD.RevitSecurity.Revit.dll');

    XmlContent :=
      '<?xml version="1.0" encoding="utf-8"?>' + #13#10 +
      '<RevitAddIns>' + #13#10 +
      '  <AddIn Type="Application">' + #13#10 +
      '    <Name>BVD Revit Security</Name>' + #13#10 +
      '    <Assembly>' + XmlEscape(DllPath) + '</Assembly>' + #13#10 +
      '    <AddInId>{#MyAppGuid}</AddInId>' + #13#10 +
      '    <FullClassName>BVD.RevitSecurity.Revit.Application.App</FullClassName>' + #13#10 +
      '    <VendorId>BVD</VendorId>' + #13#10 +
      '    <VendorDescription>BVD Revit Security - Tag Audit and Analysis</VendorDescription>' + #13#10 +
      '  </AddIn>' + #13#10 +
      '</RevitAddIns>';

    if not SaveStringToFile(AddinPath, XmlContent, False) then
      RaiseException('Unable to create Revit add-in manifest.');
  end;
end;

[UninstallDelete]
Type: files; Name: "{commonappdata}\Autodesk\Revit\Addins\2024\BVDRevitSecurity.addin"
