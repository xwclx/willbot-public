using System;

namespace UOPilotNew {
    // Credenciais/parâmetros da integração KeyAuth.
    //
    // Em runtime estes valores devem ser preenchidos a partir de
    // assets\keyauth.config.txt (formato "chave=valor", uma por linha:
    // ownerid, appname, appversion). build.ps1 pode sobrescrever estes
    // campos antes da compilação sem tocar em outros arquivos; os testes
    // também injetam valores para simular configuração presente/ausente.
    //
    // ENQUANTO ESTIVEREM VAZIOS o cliente fica em NotConfigured e o
    // executável permanece 100% Free (General/Debug/Hotkeys/STOP ALL).
    public static class LicenseConfig {
        public static string OwnerId = "";
        public static string AppName = "";
        public static string AppVersion = "";
    }
}
