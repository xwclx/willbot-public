using System;

namespace UOPilotNew {
    // Credenciais/parâmetros da integração KeyAuth.
    //
    // Em runtime estes valores devem ser preenchidos a partir de
    // assets\keyauth.config.txt (formato "chave=valor", uma por linha:
    // ownerid, appname, appversion, freekey). build.ps1 pode sobrescrever estes
    // campos antes da compilação sem tocar em outros arquivos; os testes
    // também injetam valores para simular configuração presente/ausente.
    //
    // ENQUANTO ESTIVEREM VAZIOS o cliente fica em NotConfigured e o
    // executável permanece 100% Free (General/Debug/Hotkeys/STOP ALL).
    //
    // FreeKey é a chave gratuita embutida usada pelo cadastro de conta
    // ("Criar conta"): o cliente só digita e-mail+senha. Quando vazia, o
    // cadastro de conta gratuita fica bloqueado com "Chave gratuita não
    // configurada".
    //
    // FreeKeys é o PACOTE de chaves gratuitas (pool): todas as chaves FREE
    // embutidas separadas por ';' (ex.: "K1;K2;K3"). O cadastro de conta
    // (TryRegisterFree) tenta CADA chave em sequência até uma funcionar,
    // pulando chaves já usadas — assim N clientes conseguem criar conta com o
    // mesmo executável. Quando vazio, o cadastro gratuito fica bloqueado com
    // "Chave gratuita não configurada".
    //
    // Esta classe é partial: build.ps1 gera src\LicenseConfig.g.cs (ignorado
    // pelo git) com um construtor estático que sobrescreve OwnerId/AppName/
    // AppVersion/FreeKey/FreeKeys/MessageVarId a partir de assets\keyauth.config.txt.
    // Quando o arquivo não existe, o .g.cs não é gerado e os valores abaixo
    // (vazios) permanecem.
    public static partial class LicenseConfig {
        public static string OwnerId = "";
        public static string AppName = "";
        public static string AppVersion = "";
        public static string FreeKey = "";
        public static string FreeKeys = "";
        // ID da Global Variable do KeyAuth usada como canal de mensagens do
        // desenvolvedor (painel -> app -> Global Variables). Vazio desativa o
        // item "Mensagens": o app não tenta buscar nada.
        public static string MessageVarId = "";

        // KeyAuth DESATIVADO (decisão do usuário 2026-08-19: sem venda por
        // enquanto). Quando false:
        //   - MainForm não cria KeyAuthPlanProvider (licenseProvider = null);
        //   - login obrigatório é pulado (RequireLoginIfNeeded retorna cedo);
        //   - a edição fica Premium (todos os módulos liberados, exceto Trainer
        //     que permanece desativado por decisão própria);
        //   - a faixa de ativação/expiração some da UI.
        // O código KeyAuth continua no projeto; reativar é trocar para true e
        // rebuildar (os arquivos de credencial assets\keyauth.config.txt e o
        // LicenseConfig.g.cs gerado continuam valendo).
        public static bool KeyAuthEnabled = false;
    }
}
