using System;
using System.IO;

namespace UOPilotNew {
    // Dados persistidos da licença (runtime\license.json).
    //
    // A chave é persistida por decisão de gate de revisão (futura renovação/
    // verificação pode relê-la). O fluxo atual NÃO relê a chave em runtime: a
    // ativação é pontual e a avaliação contínua usa apenas hwid/expiry/
    // lastContact. Mantê-la não é um risco de segurança (fail-closed cobre
    // cache inválido), mas fica documentado que é intencional e não lida.
    public sealed class LicenseCacheData {
        public string Key;
        public string Hwid;
        public long ExpiryTicks;
        public long LastContactTicks;
        // "key" ou "account". Arquivos antigos sem o campo são tratados como
        // "key" (retrocompatível). Modo conta não guarda chave de ativação.
        public string AuthMode;
        // Somente exibição (modo conta): não é usado em nenhuma verificação.
        public string Email;
        // Sessão da conta (modo conta): usada para relogin silencioso.
        public string SessionId;
        // Nível/subscrição retornada pelo KeyAuth (info.subscriptions[0]).
        // Campos opcionais: arquivos antigos sem eles são tratados como Free
        // (fail-safe), nunca como Premium.
        public string SubscriptionName;
        public int SubscriptionLevel;
    }

    public interface ILicenseStore {
        LicenseCacheData Load();
        void Save(LicenseCacheData data);
        void Clear();
    }

    // Cache local com escrita atômica (temp + File.Replace). Arquivo ausente ou
    // corrompido retorna null — nunca é tratado como licença válida.
    public sealed class LicenseCache : ILicenseStore {
        readonly string path;

        public LicenseCache() : this(DefaultPath()) { MigrateLegacyCache(); }
        public LicenseCache(string path) { this.path = path; }

        // Cache do usuário em %AppData%\UOPilotNew\runtime\license.json (fora
        // da pasta do programa): uma atualização que substitua a pasta do exe
        // nunca apaga a ativação. Fallback para a pasta do exe quando o AppData
        // estiver indisponível (ex.: serviços/contas restritas).
        public static string DefaultPath() {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrEmpty(appData)) appData = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(appData, "UOPilotNew", "runtime", "license.json");
        }

        // Versões antigas gravavam o cache ao lado do exe
        // (AppDomain.BaseDirectory\runtime\license.json); uma atualização que
        // substituísse a pasta apagava a ativação. Migra o cache legado para o
        // novo local uma única vez, preservando a licença dos clientes.
        static readonly string LegacyCachePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "runtime", "license.json");
        static void MigrateLegacyCache() {
            try {
                string target = DefaultPath();
                if (!File.Exists(LegacyCachePath) || File.Exists(target)) return;
                string dir = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.Copy(LegacyCachePath, target, false);
            } catch {
                // Migração é best-effort: falha não derruba o app; a ativação
                // será pedida de novo apenas se o cache realmente não existir.
            }
        }

        public LicenseCacheData Load() {
            try {
                if (!File.Exists(path)) return null;
                return Parse(File.ReadAllText(path));
            } catch {
                return null;
            }
        }

        public void Save(LicenseCacheData data) {
            if (data == null) return;
            try {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string temp = path + ".tmp";
                File.WriteAllText(temp, Serialize(data));
                if (File.Exists(path)) {
                    File.Replace(temp, path, null);
                } else {
                    File.Move(temp, path);
                }
            } catch {
                // Persistência é best-effort: falha não pode derrubar o app.
            }
        }

        // Remove o cache local (logout). Best-effort: apagar o arquivo não pode
        // derrubar o app.
        public void Clear() {
            try {
                if (File.Exists(path)) File.Delete(path);
                string temp = path + ".tmp";
                if (File.Exists(temp)) File.Delete(temp);
            } catch {
                // Logout continua válido em memória mesmo se o arquivo resistir.
            }
        }

        // JSON simples serializado à mão (sem dependências). Os campos novos são
        // sempre escritos; o parser trata arquivos antigos sem eles como "key".
        static string Serialize(LicenseCacheData data) {
            string mode = string.IsNullOrEmpty(data.AuthMode) ? "key" : data.AuthMode;
            return "{\"key\":\"" + JsonEscape(data.Key) +
                   "\",\"hwid\":\"" + JsonEscape(data.Hwid) +
                   "\",\"expiryTicks\":" + data.ExpiryTicks.ToString() +
                   ",\"lastContactTicks\":" + data.LastContactTicks.ToString() +
                   ",\"authMode\":\"" + JsonEscape(mode) + "\"" +
                   ",\"email\":\"" + JsonEscape(data.Email) + "\"" +
                   ",\"sessionId\":\"" + JsonEscape(data.SessionId) + "\"" +
                   ",\"subscriptionName\":\"" + JsonEscape(data.SubscriptionName) + "\"" +
                   ",\"subscriptionLevel\":" + data.SubscriptionLevel.ToString() + "}";
        }

        static LicenseCacheData Parse(string text) {
            if (string.IsNullOrEmpty(text)) return null;
            LicenseCacheData data = new LicenseCacheData();
            data.Key = GetString(text, "key");
            data.Hwid = GetString(text, "hwid");
            if (string.IsNullOrEmpty(data.Hwid)) return null;
            if (!TryGetLong(text, "expiryTicks", out data.ExpiryTicks)) return null;
            if (!TryGetLong(text, "lastContactTicks", out data.LastContactTicks)) return null;
            // Campos novos são opcionais: arquivo antigo (sem eles) continua
            // válido e é tratado como modo chave.
            data.AuthMode = GetString(text, "authMode");
            if (string.IsNullOrEmpty(data.AuthMode)) data.AuthMode = "key";
            data.Email = GetString(text, "email");
            data.SessionId = GetString(text, "sessionId");
            // Campos opcionais: arquivo antigo sem eles vira Free (fail-safe).
            data.SubscriptionName = GetString(text, "subscriptionName");
            long subLevel;
            data.SubscriptionLevel = 0;
            if (TryGetLong(text, "subscriptionLevel", out subLevel)) {
                data.SubscriptionLevel = (int)subLevel;
            }
            return data;
        }

        static string JsonEscape(string value) {
            if (value == null) return "";
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        static string GetString(string text, string field) {
            string marker = "\"" + field + "\":\"";
            int i = text.IndexOf(marker, StringComparison.Ordinal);
            if (i < 0) return "";
            i += marker.Length;
            int end = text.IndexOf('"', i);
            if (end < 0) return "";
            return text.Substring(i, end - i).Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        static bool TryGetLong(string text, string field, out long value) {
            value = 0;
            string marker = "\"" + field + "\":";
            int i = text.IndexOf(marker, StringComparison.Ordinal);
            if (i < 0) return false;
            i += marker.Length;
            while (i < text.Length && (text[i] == ' ' || text[i] == '\t')) i++;
            long acc = 0;
            bool any = false;
            while (i < text.Length && text[i] >= '0' && text[i] <= '9') {
                acc = acc * 10 + (text[i] - '0');
                any = true;
                i++;
            }
            if (!any) return false;
            value = acc;
            return true;
        }
    }
}
