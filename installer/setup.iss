[Setup]
AppName=OmniWeigh
AppVersion=0.0.2
AppPublisher=GRANIX
DefaultDirName={autopf}\OmniWeigh
DefaultGroupName=OmniWeigh
OutputDir=.\Output
OutputBaseFilename=OmniWeighSetup
LicenseFile=license.txt
Compression=lzma
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64
DisableWelcomePage=no
DisableDirPage=no

[Files]
Source: "..\OmniWeigh.Desktop\bin\Release\net10.0-windows\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "tos.txt"; DestDir: "{tmp}"; Flags: dontcopy

[Run]
Filename: "{app}\OmniWeigh.exe"; Description: "Launch OmniWeigh"; Flags: nowait postinstall skipifsilent

[Code]
var
  TosPage: TWizardPage;
  TosRichEdit: TRichEditViewer;
  TosCheckBox: TNewCheckBox;
  
  LicenseKeyPage: TWizardPage;
  LicenseKeyEdit: TEdit;
  
  CompanyPage: TWizardPage;
  CompanyNameEdit: TEdit;
  EmailEdit: TEdit;
  PhoneEdit: TEdit;
  Address1Edit: TEdit;
  Address2Edit: TEdit;
  SloganEdit: TEdit;
  
  ValidKeys: TArrayOfString;

procedure InitValidKeys;
begin
  SetArrayLength(ValidKeys, 100);
  ValidKeys[0] := 'I2WK-9UUV-79KA-ORG0-XEQG'; ValidKeys[1] := 'HZ6A-SSEY-ZH1D-T6AY-X5FG'; ValidKeys[2] := 'DBJJ-WL9A-Z99X-8SJW-LRO2'; ValidKeys[3] := 'REXW-I0MY-0AT3-SNQU-J0Q2'; ValidKeys[4] := 'R7TP-2I13-P4T3-HC8Q-5WMZ';
  ValidKeys[5] := 'I3KI-IG95-WK2E-7CBJ-OP3O'; ValidKeys[6] := '99JY-BD3I-KOG1-H2WP-899F'; ValidKeys[7] := '82EU-1LP4-T1AN-4VZD-M8PT'; ValidKeys[8] := 'SCS4-GA85-MBEJ-A5U0-GZ1Q'; ValidKeys[9] := 'TC65-I2SS-J2ZF-91Q6-HFKX';
  ValidKeys[10] := 'LT2C-PIXD-2EQR-K6MO-7PTN'; ValidKeys[11] := 'LOKD-ZDCT-065B-SOON-L90V'; ValidKeys[12] := 'XG0W-IOHL-UC20-V8ZL-O6RY'; ValidKeys[13] := 'BXGT-0N9I-3CCU-ZKNT-9I7C'; ValidKeys[14] := '8TK7-Q61U-XXYQ-TD72-D9JS';
  ValidKeys[15] := 'ZA4X-SJMX-4T8D-JZKT-APAF'; ValidKeys[16] := '0WC7-HWK7-F9NS-8DST-6NVX'; ValidKeys[17] := 'O1BR-BJSK-E7NT-JSTF-ERME'; ValidKeys[18] := 'PRFR-9A44-R041-BIZL-9O9R'; ValidKeys[19] := 'AMAA-K4PO-CJ89-F2UC-4XWH';
  ValidKeys[20] := 'Q15E-IBDS-SASF-OL80-JZ7N'; ValidKeys[21] := '36WU-76RA-RIXM-1YB3-S3SQ'; ValidKeys[22] := '8GEM-E9T1-CT8B-5GBF-IIL9'; ValidKeys[23] := '03UM-CV7D-BIFP-1W9S-4UEP'; ValidKeys[24] := 'IJ4G-ORJ1-QYQF-OZB7-66OD';
  ValidKeys[25] := 'UJYZ-YMU0-JHGB-2AY5-IARO'; ValidKeys[26] := 'SU2G-Z5ZY-ITLR-PRWN-C24B'; ValidKeys[27] := '576M-CRTE-1FJW-S2V3-K942'; ValidKeys[28] := 'YHF7-EP69-WV8X-3OQZ-0G1H'; ValidKeys[29] := 'RFHQ-0FUZ-3VT3-ZX29-MG1L';
  ValidKeys[30] := '4784-N4QB-HG4X-3R46-BI9E'; ValidKeys[31] := '51HG-E504-UCWS-UN4T-BAEH'; ValidKeys[32] := 'WUIW-TXBQ-KR6H-QWG5-N8AQ'; ValidKeys[33] := '4USZ-QBH7-SK1C-SHQ2-0LNO'; ValidKeys[34] := 'G7WG-Z73I-LN67-NLF7-QQ5F';
  ValidKeys[35] := 'W4RI-FAI0-9QG1-OVEB-W14X'; ValidKeys[36] := '3R35-S8NM-GCOH-G8RL-0AX3'; ValidKeys[37] := 'OX8N-EOVX-4S3X-0NN9-Z064'; ValidKeys[38] := 'EDAU-AUPY-1107-CQ2G-W393'; ValidKeys[39] := '95KZ-P0A0-SPYT-CR29-UIXD';
  ValidKeys[40] := 'ETB5-4GUL-0DSR-EPIC-5UL4'; ValidKeys[41] := 'AR3V-4H9W-WPMD-12JO-KBDC'; ValidKeys[42] := 'FAF5-BQOD-YT29-HENR-09LG'; ValidKeys[43] := 'JJTK-ZPOL-PR5S-OFGY-ESCY'; ValidKeys[44] := '6BQB-Z8RS-TI96-9N2T-H9IQ';
  ValidKeys[45] := 'OUGP-AN8U-E8TU-UBLM-0OCQ'; ValidKeys[46] := 'EQU1-FDXA-UZPI-IB6Y-YNYJ'; ValidKeys[47] := 'UIPR-UBXQ-N4K7-QX97-FRHD'; ValidKeys[48] := 'HVRO-OHSS-M9JY-W4T6-TRRT'; ValidKeys[49] := 'TK7P-TKZ2-CRPA-POZ2-FTT7';
  ValidKeys[50] := '64V5-HV29-1F3H-ZQ0I-61RA'; ValidKeys[51] := 'SHUV-6CTF-BXUS-PSS3-8WUI'; ValidKeys[52] := 'E3B8-QD7P-PXXT-6CTI-BY3R'; ValidKeys[53] := '3HHY-0RE1-DS2T-G76I-GJ69'; ValidKeys[54] := 'RTRF-UZG3-VUNX-6X6G-X3T5';
  ValidKeys[55] := 'QD6L-SPIR-8PUD-YSZ1-66ZN'; ValidKeys[56] := 'J9CN-EY1S-BFG1-IITV-Q5DK'; ValidKeys[57] := 'MDUY-RR38-NVZM-IXN5-W098'; ValidKeys[58] := 'RIJ8-H082-RGT3-XT58-V6W1'; ValidKeys[59] := 'VO64-BAQL-XY33-SCRH-CEAC';
  ValidKeys[60] := '07ZU-7SLF-1V8B-MDXV-LD50'; ValidKeys[61] := 'USJ1-4D9I-4CSS-86ES-J63A'; ValidKeys[62] := 'QWYX-IIA2-GKHW-TAZG-AOHA'; ValidKeys[63] := 'Z0JQ-3182-F44W-EU7S-1NIV'; ValidKeys[64] := 'WXHY-C6QF-5DE0-MX8I-726D';
  ValidKeys[65] := 'F2XH-L77P-8ZSJ-RNCM-IICO'; ValidKeys[66] := 'AER5-H1QU-O3YA-BZZU-BJ32'; ValidKeys[67] := 'FQ34-K2AI-IRFM-76DV-SKQ1'; ValidKeys[68] := '97AM-DQCA-UPTL-UZ2T-D4UF'; ValidKeys[69] := 'VSRE-GJUX-09UN-PABP-0YOW';
  ValidKeys[70] := 'BOMZ-V55N-ZW22-F4WC-MOUV'; ValidKeys[71] := 'Y39W-7R5T-M2H5-9UQQ-DIQQ'; ValidKeys[72] := 'L6XY-6YRM-JVJN-GCQD-M72F'; ValidKeys[73] := '5NN6-WAJS-UGJX-XXT5-R9XA'; ValidKeys[74] := '6HGA-A9ED-4ZLY-PH5Y-AOSL';
  ValidKeys[75] := 'TVFY-FLWY-H93E-VWFK-9ZM5'; ValidKeys[76] := '3TMN-G4KM-UIHS-3GU0-OSGS'; ValidKeys[77] := 'X7U7-WEA4-5DFB-XQBK-VGDA'; ValidKeys[78] := '5M4Z-XPQR-5AE5-7CSJ-90XE'; ValidKeys[79] := 'NCCR-V7XV-2WME-YWQW-S54M';
  ValidKeys[80] := '9SS6-XQX9-50FH-NGGE-6O8H'; ValidKeys[81] := 'ZIMF-SKAC-SG36-T481-7U8M'; ValidKeys[82] := 'DA8D-2CNH-PWV7-WWRT-899G'; ValidKeys[83] := 'HQOF-YC86-FM40-DTY0-67H8'; ValidKeys[84] := '82R9-IFOU-NH70-AYK0-E48E';
  ValidKeys[85] := 'HO07-P1PE-LZAW-M3D3-GJTD'; ValidKeys[86] := 'IT4I-9WDY-4VNI-ILIQ-7OKK'; ValidKeys[87] := 'AENL-9AJP-M0HR-JF0U-1V71'; ValidKeys[88] := '0FR6-5LF5-Y15F-Y18N-VXP5'; ValidKeys[89] := 'E3LZ-UHJU-YUPR-HT14-AL37';
  ValidKeys[90] := 'TKRY-SIYT-Q3KW-JQO9-G7DY'; ValidKeys[91] := 'L2MO-4TTZ-TP0P-QUBK-AK7Z'; ValidKeys[92] := 'G841-9ET9-268L-2D4P-GF70'; ValidKeys[93] := 'K6EB-R5Y2-NVPU-GMID-4VN4'; ValidKeys[94] := '6PUV-LGT3-E1W8-GX10-C9IM';
  ValidKeys[95] := 'SIFW-C6QA-O3JO-A103-BIAH'; ValidKeys[96] := '9K14-4V7N-YTAC-KYM0-OL2E'; ValidKeys[97] := 'XTG1-ZY6H-DOB7-KTQV-2BV6'; ValidKeys[98] := 'JENJ-5M5J-VLQQ-RCWL-HWP7'; ValidKeys[99] := 'MBPQ-SECK-F5VJ-JLU0-D1JM';
end;

function CleanLicenseKey(Key: String): String;
begin
  Result := Trim(Key);
  StringChangeEx(Result, ' ', '', True);
  Result := Uppercase(Result);
end;

function IsKeyValid(Key: String): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 0 to GetArrayLength(ValidKeys) - 1 do
  begin
    if ValidKeys[I] = Key then
    begin
      Result := True;
      Break;
    end;
  end;
end;

function EscapeJson(Str: String): String;
begin
  StringChangeEx(Str, '\', '\\', True);
  StringChangeEx(Str, '"', '\"', True);
  StringChangeEx(Str, #13#10, '\n', True);
  StringChangeEx(Str, #13, '\n', True);
  StringChangeEx(Str, #10, '\n', True);
  Result := Str;
end;

procedure InitializeWizard;
var
  TosLines: TArrayOfString;
  TosText: String;
  I: Integer;
  CompanyTop: Integer;
begin
  InitValidKeys();

  // --- Page 2: Terms of Service ---
  TosPage := CreateCustomPage(wpLicense, 'Terms of Service', 'Please read and agree to the Terms of Service before continuing.');
  
  TosRichEdit := TRichEditViewer.Create(TosPage);
  TosRichEdit.Parent := TosPage.Surface;
  TosRichEdit.Left := 0;
  TosRichEdit.Top := 0;
  TosRichEdit.Width := TosPage.SurfaceWidth;
  TosRichEdit.Height := TosPage.SurfaceHeight - ScaleY(30);
  TosRichEdit.ScrollBars := ssVertical;
  TosRichEdit.ReadOnly := True;
  
  ExtractTemporaryFile('tos.txt');
  if LoadStringsFromFile(ExpandConstant('{tmp}\tos.txt'), TosLines) then
  begin
    TosText := '';
    for I := 0 to GetArrayLength(TosLines) - 1 do
      TosText := TosText + TosLines[I] + #13#10;
    TosRichEdit.Text := TosText;
  end;
  
  TosCheckBox := TNewCheckBox.Create(TosPage);
  TosCheckBox.Parent := TosPage.Surface;
  TosCheckBox.Top := TosPage.SurfaceHeight - ScaleY(20);
  TosCheckBox.Left := 0;
  TosCheckBox.Width := TosPage.SurfaceWidth;
  TosCheckBox.Caption := 'I have read and agree to the Terms of Service';
  
  // --- Page 3: License Key Verification ---
  LicenseKeyPage := CreateCustomPage(TosPage.ID, 'License Key Verification', 'Please enter your product activation key.');
  
  with TNewStaticText.Create(LicenseKeyPage) do
  begin
    Parent := LicenseKeyPage.Surface;
    Caption := 'Activation Key:';
    Left := 0;
    Top := ScaleY(10);
  end;
  
  LicenseKeyEdit := TEdit.Create(LicenseKeyPage);
  LicenseKeyEdit.Parent := LicenseKeyPage.Surface;
  LicenseKeyEdit.Left := 0;
  LicenseKeyEdit.Top := ScaleY(30);
  LicenseKeyEdit.Width := ScaleX(300);
  
  // --- Page 4: Company Credentials ---
  CompanyPage := CreateCustomPage(LicenseKeyPage.ID, 'Company Credentials', 'Please enter your company information.');
  
  CompanyTop := ScaleY(10);
  
  // Company Name
  with TNewStaticText.Create(CompanyPage) do begin Parent := CompanyPage.Surface; Caption := 'Company Name (*):'; Left := 0; Top := CompanyTop; end;
  CompanyNameEdit := TEdit.Create(CompanyPage); CompanyNameEdit.Parent := CompanyPage.Surface; CompanyNameEdit.Left := ScaleX(130); CompanyNameEdit.Top := CompanyTop; CompanyNameEdit.Width := ScaleX(250);
  CompanyTop := CompanyTop + ScaleY(30);
  
  // Email
  with TNewStaticText.Create(CompanyPage) do begin Parent := CompanyPage.Surface; Caption := 'Email (*):'; Left := 0; Top := CompanyTop; end;
  EmailEdit := TEdit.Create(CompanyPage); EmailEdit.Parent := CompanyPage.Surface; EmailEdit.Left := ScaleX(130); EmailEdit.Top := CompanyTop; EmailEdit.Width := ScaleX(250);
  CompanyTop := CompanyTop + ScaleY(30);
  
  // Phone
  with TNewStaticText.Create(CompanyPage) do begin Parent := CompanyPage.Surface; Caption := 'Phone (*):'; Left := 0; Top := CompanyTop; end;
  PhoneEdit := TEdit.Create(CompanyPage); PhoneEdit.Parent := CompanyPage.Surface; PhoneEdit.Left := ScaleX(130); PhoneEdit.Top := CompanyTop; PhoneEdit.Width := ScaleX(250);
  CompanyTop := CompanyTop + ScaleY(30);
  
  // Address Line 1
  with TNewStaticText.Create(CompanyPage) do begin Parent := CompanyPage.Surface; Caption := 'Address Line 1 (*):'; Left := 0; Top := CompanyTop; end;
  Address1Edit := TEdit.Create(CompanyPage); Address1Edit.Parent := CompanyPage.Surface; Address1Edit.Left := ScaleX(130); Address1Edit.Top := CompanyTop; Address1Edit.Width := ScaleX(250);
  CompanyTop := CompanyTop + ScaleY(30);
  
  // Address Line 2
  with TNewStaticText.Create(CompanyPage) do begin Parent := CompanyPage.Surface; Caption := 'Address Line 2:'; Left := 0; Top := CompanyTop; end;
  Address2Edit := TEdit.Create(CompanyPage); Address2Edit.Parent := CompanyPage.Surface; Address2Edit.Left := ScaleX(130); Address2Edit.Top := CompanyTop; Address2Edit.Width := ScaleX(250);
  CompanyTop := CompanyTop + ScaleY(30);
  
  // Slogan
  with TNewStaticText.Create(CompanyPage) do begin Parent := CompanyPage.Surface; Caption := 'Slogan:'; Left := 0; Top := CompanyTop; end;
  SloganEdit := TEdit.Create(CompanyPage); SloganEdit.Parent := CompanyPage.Surface; SloganEdit.Left := ScaleX(130); SloganEdit.Top := CompanyTop; SloganEdit.Width := ScaleX(250);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  CleanKey: String;
begin
  Result := True;
  
  if CurPageID = TosPage.ID then
  begin
    if not TosCheckBox.Checked then
    begin
      MsgBox('You must agree to the Terms of Service to continue.', mbError, MB_OK);
      Result := False;
    end;
  end
  else if CurPageID = LicenseKeyPage.ID then
  begin
    if Trim(LicenseKeyEdit.Text) = '' then
    begin
      MsgBox('Veuillez saisir une clé d''activation.', mbError, MB_OK);
      Result := False;
    end
    else
    begin
      CleanKey := CleanLicenseKey(LicenseKeyEdit.Text);
      if not IsKeyValid(CleanKey) then
      begin
        MsgBox('Clé d''activation invalide. Veuillez vérifier votre clé Omniweigh.', mbError, MB_OK);
        Result := False;
      end;
    end;
  end
  else if CurPageID = CompanyPage.ID then
  begin
    if (Trim(CompanyNameEdit.Text) = '') or 
       (Trim(EmailEdit.Text) = '') or 
       (Trim(PhoneEdit.Text) = '') or 
       (Trim(Address1Edit.Text) = '') then
    begin
      MsgBox('Please fill in all required fields (Company Name, Email, Phone, Address Line 1).', mbError, MB_OK);
      Result := False;
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  JsonContent: String;
  CleanKey: String;
begin
  if CurStep = ssPostInstall then
  begin
    CleanKey := CleanLicenseKey(LicenseKeyEdit.Text);
    
    JsonContent := '{' + #13#10 +
                   '  "license_key": "' + EscapeJson(CleanKey) + '",' + #13#10 +
                   '  "activated_at": "' + EscapeJson(GetDateTimeString('yyyy-mm-dd hh:nn:ss', '-', ':')) + '",' + #13#10 +
                   '  "status": "valid"' + #13#10 +
                   '}';
                   
    ForceDirectories(ExpandConstant('{commonappdata}\Omniweigh'));
    SaveStringToFile(ExpandConstant('{commonappdata}\Omniweigh\license.json'), JsonContent, False);
  end;
end;
