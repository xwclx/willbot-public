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
    //
    // Esta classe é partial: build.ps1 gera src\LicenseConfig.g.cs (ignorado
    // pelo git) com um construtor estático que sobrescreve OwnerId/AppName/
    // AppVersion a partir de assets\keyauth.config.txt. Quando o arquivo não
    // existe, o .g.cs não é gerado e os valores abaixo (vazios) permanecem.
    public static partial class LicenseConfig {
        public static string OwnerId = "";
        public static string AppName = "";
        public static string AppVersion = "";
    }
}
