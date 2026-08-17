using System;
using System.IO;
using System.Net;
using System.Text;

namespace UOPilotNew {
    // Resultado da ativação/verificação de licença. SessionId é preenchido
    // apenas pelos fluxos de conta (register/login); nunca contém senha.
    // SubscriptionName/SubscriptionLevel são lidos de info.subscriptions da
    // resposta do KeyAuth (primeira assinatura) e permitem distinguir conta
    // FREE de conta paga (MENSAL) sem chamadas adicionais.
    public struct LicencaResult {
        public bool Success;
        public string Message;
        public DateTime? ExpiryUtc;
        public bool NetworkFault;
        public bool NotConfigured;
        public string SessionId;
        public string SubscriptionName;
        public int SubscriptionLevel;
    }

    public interface ILicenseServer {
        LicencaResult Activate(string key, string hwid);
        LicencaResult Register(string email, string password, string licenseKey, string hwid);
        LicencaResult Login(string email, string password, string hwid);
        // Opcional: revalida uma sessão de conta salva (type=check).
        LicencaResult RefreshSession(string sessionId, string hwid);
        // Recuperação de senha (type=forgot). hwid não é usado pelo endpoint,
        // mas a assinatura fica consistente com as demais chamadas.
        LicencaResult ForgotPassword(string email, string hwid);
        // Lê uma Global Variable do KeyAuth (type=var). Usado como canal de
        // mensagens do desenvolvedor: o valor da variável é exibido como aviso
        // no app. Requer init (sessionid) e o varid cadastrado no painel.
        LicencaResult FetchGlobalVariable(string varId);
        // Upgrade de conta (type=upgrade): dá ao usuário JÁ LOGADO a subscrição
        // premium equivalente à chave. Requer a sessão e o username (e-mail) da
        // conta logada. Nunca substitui a sessão de conta.
        LicencaResult UpgradeAccount(string sessionId, string username, string key, string hwid);
    }

    // Cliente mínimo da API KeyAuth (keyauth.win/api/1.3/) em C#5/.NET4, sem
    // dependências externas: HttpWebRequest + parse JSON manual e tolerante.
    public sealed class KeyAuthClient : ILicenseServer {
        const string Endpoint = "https://keyauth.win/api/1.3/";
        const int TimeoutMs = 5000;
        static readonly DateTime UnixEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public LicencaResult Activate(string key, string hwid) {
            try {
                SetTls12();
                if (MissingConfig) return NotConfigured("Licença não configurada");
                string sessionId = DoInit();
                if (sessionId.Length == 0) return NetworkFailure();
                string licenseBody = BuildLicenseBody(sessionId, key, hwid);
                string response = Post(Endpoint, licenseBody);
                return ParseResponse(response);
            } catch (WebException) {
                return NetworkFailure();
            } catch (Exception) {
                return NetworkFailure();
            }
        }

        // Cria uma conta na KeyAuth: o e-mail vira username, a senha vira pass e
        // o cadastro exige uma chave de licença válida. NUNCA logamos a senha:
        // ela entra apenas no corpo urlencoded da requisição e não aparece em
        // mensagens, resultados ou exceções.
        public LicencaResult Register(string email, string password, string licenseKey, string hwid) {
            try {
                SetTls12();
                if (MissingConfig) return NotConfigured("Licença não configurada");
                string sessionId = DoInit();
                if (sessionId.Length == 0) return NetworkFailure();
                string body = BuildRegisterBody(sessionId, email, password, licenseKey, hwid);
                string response = Post(Endpoint, body);
                return ParseAuthResponse(response, false);
            } catch (WebException) {
                return NetworkFailure();
            } catch (Exception) {
                return NetworkFailure();
            }
        }

        // Login por e-mail/senha. Mesmo cuidado: a senha só vai no corpo da
        // requisição, nunca em mensagens ou logs.
        public LicencaResult Login(string email, string password, string hwid) {
            try {
                SetTls12();
                if (MissingConfig) return NotConfigured("Licença não configurada");
                string sessionId = DoInit();
                if (sessionId.Length == 0) return NetworkFailure();
                string body = BuildLoginBody(sessionId, email, password, hwid);
                string response = Post(Endpoint, body);
                return ParseAuthResponse(response, true);
            } catch (WebException) {
                return NetworkFailure();
            } catch (Exception) {
                return NetworkFailure();
            }
        }

        // Revalida a sessão salva (type=check). Usada para o "relogin" silencioso:
        // se a sessão foi revogada/expirada no servidor, a resposta vem com
        // success=false e o gate derruba para NotActivated.
        public LicencaResult RefreshSession(string sessionId, string hwid) {
            try {
                SetTls12();
                if (MissingConfig) return NotConfigured("Licença não configurada");
                // O init precisa rodar antes de qualquer chamada; o sessionid da
                // resposta NÃO é usado aqui porque type=check valida a sessão de
                // conta salva (parâmetro), não a sessão do init.
                DoInit();
                string body = BuildCheckBody(sessionId, hwid);
                string response = Post(Endpoint, body);
                return ParseAuthResponse(response, true);
            } catch (WebException) {
                return NetworkFailure();
            } catch (Exception) {
                return NetworkFailure();
            }
        }

        // Recuperação de senha (type=forgot): o KeyAuth envia as instruções para
        // o e-mail da conta. Requer init (sessionid) e o painel configurado com
        // e-mail/host de envio. O e-mail digitado só entra no corpo da
        // requisição; nunca em mensagens de erro/exceções. O parâmetro hwid não
        // é usado pelo endpoint, mas mantém a assinatura consistente.
        public LicencaResult ForgotPassword(string email, string hwid) {
            try {
                SetTls12();
                if (MissingConfig) return NotConfigured("Licença não configurada");
                string sessionId = DoInit();
                if (sessionId.Length == 0) return NetworkFailure();
                string body = BuildForgotBody(sessionId, email);
                string response = Post(Endpoint, body);
                return ParseForgotResponse(response);
            } catch (WebException) {
                return NetworkFailure();
            } catch (Exception) {
                return NetworkFailure();
            }
        }

        // Lê uma Global Variable do KeyAuth (type=var). Requer init (sessionid)
        // e o varid da variável criada no painel. Falhas de rede/ausência de
        // config seguem o mesmo padrão fail-closed dos demais endpoints: o
        // resultado vem com Success=false e o chamador decide o que mostrar.
        public LicencaResult FetchGlobalVariable(string varId) {
            try {
                SetTls12();
                if (MissingConfig) return NotConfigured("Licença não configurada");
                if (string.IsNullOrEmpty(varId)) return NetworkFailure();
                string sessionId = DoInit();
                if (sessionId.Length == 0) return NetworkFailure();
                string body = BuildGlobalVariableBody(sessionId, varId);
                string response = Post(Endpoint, body);
                return ParseGlobalVariableResponse(response);
            } catch (WebException) {
                return NetworkFailure();
            } catch (Exception) {
                return NetworkFailure();
            }
        }

        // Upgrade de conta (type=upgrade): atribui a subscrição premium da chave
        // ao usuário já logado. Usa o sessionid da CONTA (não o do init) e o
        // username (e-mail). O endpoint também roda um init por baixo; a sessão
        // de conta continua sendo a do cache. Falhas de rede -> NetworkFailure.
        public LicencaResult UpgradeAccount(string sessionId, string username, string key, string hwid) {
            try {
                SetTls12();
                if (MissingConfig) return NotConfigured("Licença não configurada");
                if (string.IsNullOrEmpty(sessionId) || string.IsNullOrEmpty(username) || string.IsNullOrEmpty(key)) return NetworkFailure();
                string initSession = DoInit();
                if (initSession.Length == 0) return NetworkFailure();
                string body = BuildUpgradeBody(sessionId, username, key, hwid);
                string response = Post(Endpoint, body);
                return ParseAuthResponse(response, false);
            } catch (WebException) {
                return NetworkFailure();
            } catch (Exception) {
                return NetworkFailure();
            }
        }

        // Configuração ausente: OwnerId/AppName vazios.
        static bool MissingConfig {
            get { return string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName); }
        }

        // TLS 1.2 (SecurityProtocolType.Tls12 = 3072) quando a plataforma suportar.
        static void SetTls12() {
            try {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            } catch {
                // Plataforma antiga: segue com o protocolo padrão.
            }
        }

        // Init obrigatório da KeyAuth antes de qualquer chamada autenticada. A
        // resposta do init contém o sessionid da sessão do servidor que TODAS
        // as chamadas seguintes precisam enviar no corpo — sem ele o KeyAuth
        // recusa com "session ID not provided, this is required". Devolve o
        // sessionid extraído; string vazia quando o campo não vier. Exceções de
        // rede propagam para o chamador, que converte em NetworkFailure sem
        // tentar a chamada seguinte.
        static string DoInit() {
            string initBody = "type=init&ver=" + UrlEncode(LicenseConfig.AppVersion) +
                              "&name=" + UrlEncode(LicenseConfig.AppName) +
                              "&ownerid=" + UrlEncode(LicenseConfig.OwnerId);
            string response = Post(Endpoint, initBody);
            return ExtractSessionId(response);
        }

        // Extrai o sessionid da resposta JSON do init (reutiliza FindString). O
        // KeyAuth devolve o valor entre aspas ("sessionid":"..."); ausente ou
        // malformado => string vazia (o chamador trata como falha).
        static string ExtractSessionId(string body) {
            return FindString(body, "\"sessionid\":\"");
        }

        // Monta o corpo urlencoded das chamadas autenticadas. O sessionid vem
        // SEMPRE do init (ou, no check, da sessão salva) e nunca é enviado
        // vazio. Separar em métodos estáticos permite testar sem rede que o
        // corpo realmente contém o sessionid não vazio.
        static string BuildLicenseBody(string sessionId, string key, string hwid) {
            return "type=license&key=" + UrlEncode(key) +
                   "&hwid=" + UrlEncode(hwid) +
                   "&sessionid=" + UrlEncode(sessionId) +
                   "&name=" + UrlEncode(LicenseConfig.AppName) +
                   "&ownerid=" + UrlEncode(LicenseConfig.OwnerId);
        }

        static string BuildRegisterBody(string sessionId, string email, string password, string licenseKey, string hwid) {
            return "type=register&username=" + UrlEncode(email) +
                   "&pass=" + UrlEncode(password) +
                   "&key=" + UrlEncode(licenseKey) +
                   "&hwid=" + UrlEncode(hwid) +
                   "&sessionid=" + UrlEncode(sessionId) +
                   "&name=" + UrlEncode(LicenseConfig.AppName) +
                   "&ownerid=" + UrlEncode(LicenseConfig.OwnerId);
        }

        static string BuildLoginBody(string sessionId, string email, string password, string hwid) {
            return "type=login&username=" + UrlEncode(email) +
                   "&pass=" + UrlEncode(password) +
                   "&hwid=" + UrlEncode(hwid) +
                   "&sessionid=" + UrlEncode(sessionId) +
                   "&name=" + UrlEncode(LicenseConfig.AppName) +
                   "&ownerid=" + UrlEncode(LicenseConfig.OwnerId);
        }

        static string BuildCheckBody(string sessionId, string hwid) {
            return "type=check&sessionid=" + UrlEncode(sessionId) +
                   "&hwid=" + UrlEncode(hwid) +
                   "&name=" + UrlEncode(LicenseConfig.AppName) +
                   "&ownerid=" + UrlEncode(LicenseConfig.OwnerId);
        }

        static string BuildForgotBody(string sessionId, string email) {
            return "type=forgot&username=" + UrlEncode(email) +
                   "&email=" + UrlEncode(email) +
                   "&sessionid=" + UrlEncode(sessionId) +
                   "&name=" + UrlEncode(LicenseConfig.AppName) +
                   "&ownerid=" + UrlEncode(LicenseConfig.OwnerId);
        }

        static string BuildGlobalVariableBody(string sessionId, string varId) {
            return "type=var&varid=" + UrlEncode(varId) +
                   "&sessionid=" + UrlEncode(sessionId) +
                   "&name=" + UrlEncode(LicenseConfig.AppName) +
                   "&ownerid=" + UrlEncode(LicenseConfig.OwnerId);
        }

        static string BuildUpgradeBody(string sessionId, string username, string key, string hwid) {
            return "type=upgrade&username=" + UrlEncode(username) +
                   "&key=" + UrlEncode(key) +
                   "&sessionid=" + UrlEncode(sessionId) +
                   "&name=" + UrlEncode(LicenseConfig.AppName) +
                   "&ownerid=" + UrlEncode(LicenseConfig.OwnerId);
        }

        static string Post(string url, string formData) {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "POST";
            request.ContentType = "application/x-www-form-urlencoded";
            request.Timeout = TimeoutMs;
            request.ReadWriteTimeout = TimeoutMs;
            byte[] payload = Encoding.UTF8.GetBytes(formData);
            request.ContentLength = payload.Length;
            using (Stream stream = request.GetRequestStream()) {
                stream.Write(payload, 0, payload.Length);
            }
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse()) {
                using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8)) {
                    return reader.ReadToEnd();
                }
            }
        }

        static LicencaResult ParseResponse(string body) {
            if (string.IsNullOrEmpty(body)) return NetworkFailure();
            LicencaResult result = default(LicencaResult);
            result.Success = FindBool(body, "\"success\":");
            result.Message = TranslateMessage(FindString(body, "\"message\":\""));
            result.ExpiryUtc = FindExpiryUtc(body);
            string subName;
            int subLevel;
            FindSubscriptionInfo(body, out subName, out subLevel);
            result.SubscriptionName = subName;
            result.SubscriptionLevel = subLevel;
            return result;
        }

        // Parse de register/login/check: além do success/message/expiry, lê o
        // sessionid que a KeyAuth devolve no corpo para podermos persistir a
        // sessão de conta.
        static LicencaResult ParseAuthResponse(string body, bool isLogin) {
            if (string.IsNullOrEmpty(body)) return NetworkFailure();
            LicencaResult result = default(LicencaResult);
            result.Success = FindBool(body, "\"success\":");
            result.Message = TranslateAuthMessage(FindString(body, "\"message\":\""), isLogin);
            result.ExpiryUtc = FindExpiryUtc(body);
            result.SessionId = FindString(body, "\"sessionid\":\"");
            string subName;
            int subLevel;
            FindSubscriptionInfo(body, out subName, out subLevel);
            result.SubscriptionName = subName;
            result.SubscriptionLevel = subLevel;
            return result;
        }

        // Parse da resposta do endpoint forgot. Sucesso vira uma mensagem única
        // em PT-BR; falha conhecida (e-mail não encontrado) vira "E-mail não
        // encontrado"; falha desconhecida mantém o texto da API precedido do
        // aviso amigável. Nunca ecoa o e-mail digitado.
        static LicencaResult ParseForgotResponse(string body) {
            if (string.IsNullOrEmpty(body)) return NetworkFailure();
            LicencaResult result = default(LicencaResult);
            result.Success = FindBool(body, "\"success\":");
            string raw = FindString(body, "\"message\":\"");
            result.Message = TranslateForgotMessage(raw, result.Success);
            return result;
        }

        // Parse da resposta do endpoint type=var (Global Variable). A KeyAuth
        // devolve {"success":true,"message":"<valor>"} (o valor da variável vem
        // no campo message). Se o corpo não trouxer message, tenta "response":
        // como fallback tolerante. Sucesso apenas quando success=true.
        static LicencaResult ParseGlobalVariableResponse(string body) {
            if (string.IsNullOrEmpty(body)) return NetworkFailure();
            LicencaResult result = default(LicencaResult);
            result.Success = FindBool(body, "\"success\":");
            string value = FindString(body, "\"message\":\"");
            if (value.Length == 0) value = FindString(body, "\"response\":\"");
            result.Message = result.Success ? value : (value.Length == 0 ? "Falha ao buscar mensagem" : value);
            return result;
        }

        static string TranslateForgotMessage(string raw, bool success) {
            if (success) return "Instruções de recuperação enviadas para o e-mail";
            if (string.IsNullOrEmpty(raw)) return "Não foi possível enviar — verifique se o e-mail está cadastrado";
            string lower = raw.ToLowerInvariant();
            if (lower.IndexOf("not found", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("doesn't exist", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("does not exist", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("invalid", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("incorrect", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("unrecognized", StringComparison.Ordinal) >= 0) {
                return "E-mail não encontrado";
            }
            return "Não foi possível enviar — verifique se o e-mail está cadastrado (" + raw + ")";
        }

        // Lê a primeira assinatura de info.subscriptions (nome + nível). Quando
        // o array não existe, tenta o corpo inteiro como fallback tolerante. Se
        // nada for encontrado, name vazio e level 0 (o gate trata como Free,
        // fail-safe).
        static void FindSubscriptionInfo(string body, out string name, out int level) {
            name = "";
            level = 0;
            if (string.IsNullOrEmpty(body)) return;
            int start = 0;
            int end = body.Length;
            int sub = body.IndexOf("\"subscriptions\"", StringComparison.Ordinal);
            if (sub >= 0) {
                int open = body.IndexOf('[', sub);
                int close = body.IndexOf(']', sub);
                if (open >= 0 && close > open) {
                    start = open;
                    end = close;
                }
            }
            string s = FindStringRange(body, start, end, "\"subscription\":");
            if (s.Length == 0) s = FindStringRange(body, start, end, "\"name\":");
            name = s;
            long lvl;
            if (TryReadLong(body, start, end, "\"level\":", out lvl)) {
                level = (int)lvl;
            }
        }

        // Variante de FindString que respeita um intervalo [start,end) e tolera
        // espaços após os dois-pontos. O marker não inclui a aspa de abertura;
        // o valor começa logo após ela.
        static string FindStringRange(string body, int start, int end, string marker) {
            int i = body.IndexOf(marker, start, end - start, StringComparison.Ordinal);
            if (i < 0) return "";
            i += marker.Length;
            while (i < end && (body[i] == ' ' || body[i] == '\t' || body[i] == '\r' || body[i] == '\n')) i++;
            if (i >= end || body[i] != '"') return "";
            i++;
            int q = body.IndexOf('"', i);
            if (q < 0 || q >= end) return "";
            return body.Substring(i, q - i);
        }

        static LicencaResult NetworkFailure() {
            LicencaResult result = default(LicencaResult);
            result.Success = false;
            result.Message = "Falha de rede: tente novamente";
            result.NetworkFault = true;
            return result;
        }

        static LicencaResult NotConfigured(string message) {
            LicencaResult result = default(LicencaResult);
            result.Success = false;
            result.Message = message;
            result.NotConfigured = true;
            return result;
        }

        static string UrlEncode(string value) {
            return value == null ? "" : Uri.EscapeDataString(value);
        }

        static bool FindBool(string body, string marker) {
            int i = body.IndexOf(marker, StringComparison.Ordinal);
            if (i < 0) return false;
            i += marker.Length;
            while (i < body.Length && (body[i] == ' ' || body[i] == '\t' || body[i] == '\r' || body[i] == '\n')) i++;
            if (body.Length - i >= 4 && body.Substring(i, 4) == "true") return true;
            return false;
        }

        static string FindString(string body, string marker) {
            int i = body.IndexOf(marker, StringComparison.Ordinal);
            if (i < 0) return "";
            i += marker.Length;
            int end = body.IndexOf('"', i);
            if (end < 0) return "";
            return body.Substring(i, end - i);
        }

        // Expiração: prefere o expiry dentro de "subscriptions"; senão usa o
        // primeiro "expiry": do corpo. A KeyAuth real devolve o valor como
        // string entre aspas ("expiry":"123") e também pode devolver número
        // puro (expiry:123); ambos são aceitos (Blocker B1). Valor é unix
        // seconds (long) convertido para DateTime UTC
        // (DateTimeOffset.FromUnixTimeSeconds não existe no .NET 4, então soma
        // manual sobre o epoch).
        static DateTime? FindExpiryUtc(string body) {
            long seconds;
            int sub = body.IndexOf("\"subscriptions\"", StringComparison.Ordinal);
            if (sub >= 0) {
                int start = body.IndexOf('{', sub);
                int end = body.IndexOf(']', sub);
                if (start >= 0 && end > start && TryReadLong(body, start, end, "\"expiry\":", out seconds)) {
                    return UnixEpoch.AddSeconds(seconds);
                }
            }
            if (TryReadLong(body, 0, body.Length, "\"expiry\":", out seconds)) {
                return UnixEpoch.AddSeconds(seconds);
            }
            return null;
        }

        // Lê um inteiro após um marker JSON. Aceita TANTO valor númerico puro
        // ("level":2) QUANTO número entre aspas ("expiry":"123") — a API do
        // KeyAuth devolve expiry como string. Espaços e tabulações após os
        // dois-pontos são tolerados; a leitura para no primeiro não-dígito
        // (a aspa de fechamento, quando houver).
        static bool TryReadLong(string body, int start, int end, string marker, out long value) {
            value = 0;
            int i = body.IndexOf(marker, start, end - start, StringComparison.Ordinal);
            if (i < 0) return false;
            i += marker.Length;
            while (i < end && (body[i] == ' ' || body[i] == '\t' || body[i] == '\r' || body[i] == '\n')) i++;
            if (i < end && body[i] == '"') i++; // valor entre aspas: "123"
            long acc = 0;
            bool any = false;
            while (i < end && body[i] >= '0' && body[i] <= '9') {
                acc = acc * 10 + (body[i] - '0');
                any = true;
                i++;
            }
            if (!any) return false;
            value = acc;
            return true;
        }

        // Traduz mensagens comuns do KeyAuth (inglês) para PT-BR amigável.
        static string TranslateMessage(string raw) {
            if (string.IsNullOrEmpty(raw)) return "Falha na ativação";
            string lower = raw.ToLowerInvariant();
            if (lower.IndexOf("invalid", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("not found", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("incorrect", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("unrecognized", StringComparison.Ordinal) >= 0) {
                return "Chave inválida";
            }
            if (lower.IndexOf("already", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("activated", StringComparison.Ordinal) >= 0) {
                return "Chave já ativada em outro computador";
            }
            if (lower.IndexOf("expired", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("expire", StringComparison.Ordinal) >= 0) {
                return "Chave expirada";
            }
            if (lower.IndexOf("hwid", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("another", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("different", StringComparison.Ordinal) >= 0) {
                return "Chave vinculada a outro computador";
            }
            return raw;
        }

        // Traduz mensagens dos fluxos de conta (register/login) para PT-BR
        // amigável. Nunca ecoa o e-mail nem a senha digitados.
        static string TranslateAuthMessage(string raw, bool isLogin) {
            if (string.IsNullOrEmpty(raw)) return isLogin ? "Falha no login" : "Falha no cadastro";
            string lower = raw.ToLowerInvariant();
            // Credenciais inválidas / conta inexistente -> mensagem única (não
            // revela qual campo está errado).
            if (lower.IndexOf("password", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("invalid user", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("user not found", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("doesn't exist", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("does not exist", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("invalid email", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("invalid username", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("email", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("username", StringComparison.Ordinal) >= 0) {
                return "E-mail ou senha incorretos";
            }
            if (lower.IndexOf("invalid session", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("session not found", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("session expired", StringComparison.Ordinal) >= 0) {
                return "Sessão expirada — faça login novamente";
            }
            if (lower.IndexOf("invalid license", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("invalid key", StringComparison.Ordinal) >= 0) {
                return "Chave inválida";
            }
            if (lower.IndexOf("already registered", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("already exist", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("already in use", StringComparison.Ordinal) >= 0) {
                return "Este e-mail já está cadastrado";
            }
            if (lower.IndexOf("disabled", StringComparison.Ordinal) >= 0 ||
                lower.IndexOf("banned", StringComparison.Ordinal) >= 0) {
                return "Conta desativada";
            }
            return TranslateMessage(raw);
        }
    }
}
