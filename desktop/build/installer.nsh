; Desinstalar tira o programa da inicialização do Windows. Numa atualização, a escolha é mantida.
!macro customUnInstall
  ${ifNot} ${isUpdated}
    DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "ERP PDV"
    DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run" "ERP PDV"
  ${endIf}
!macroend
