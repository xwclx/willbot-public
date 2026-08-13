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
    }

    public interface ILicenseStore {
        LicenseCacheData Load();
        void Save(LicenseCacheData data);
    }

    // Cache local com escrita atômica (temp + File.Replace). Arquivo ausente ou
    // corrompido retorna null — nunca é tratado como licença válida.
    public sealed class LicenseCache : ILicenseStore {
        readonly string path;

        public LicenseCache() : this(DefaultPath()) { }
        public LicenseCache(string path) { this.path = path; }

        public static string DefaultPath() {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "runtime", "license.json");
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

        // JSON simples serializado à mão (sem dependências).
        static string Serialize(LicenseCacheData data) {
            return "{\"key\":\"" + JsonEscape(data.Key) +
                   "\",\"hwid\":\"" + JsonEscape(data.Hwid) +
                   "\",\"expiryTicks\":" + data.ExpiryTicks.ToString() +
                   ",\"lastContactTicks\":" + data.LastContactTicks.ToString() + "}";
        }

        static LicenseCacheData Parse(string text) {
            if (string.IsNullOrEmpty(text)) return null;
            LicenseCacheData data = new LicenseCacheData();
            data.Key = GetString(text, "key");
            data.Hwid = GetString(text, "hwid");
            if (string.IsNullOrEmpty(data.Hwid)) return null;
            if (!TryGetLong(text, "expiryTicks", out data.ExpiryTicks)) return null;
            if (!TryGetLong(text, "lastContactTicks", out data.LastContactTicks)) return null;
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
