using System;
using System.IO;
using System.Net;
using System.Text;

namespace UOPilotNew {
    // Resultado da ativação/verificação de licença.
    public struct LicencaResult {
        public bool Success;
        public string Message;
        public DateTime? ExpiryUtc;
        public bool NetworkFault;
        public bool NotConfigured;
    }

    public interface ILicenseServer {
        LicencaResult Activate(string key, string hwid);
    }

    // Cliente mínimo da API KeyAuth (keyauth.win/api/1.3/) em C#5/.NET4, sem
    // dependências externas: HttpWebRequest + parse JSON manual e tolerante.
    public sealed class KeyAuthClient : ILicenseServer {
        const string Endpoint = "https://keyauth.win/api/1.3/";
        const int TimeoutMs = 5000;
        static readonly DateTime UnixEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public LicencaResult Activate(string key, string hwid) {
            try {
                try {
                    // TLS 1.2 (SecurityProtocolType.Tls12 = 3072) quando a plataforma suportar.
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                } catch {
                    // Plataforma antiga: segue com o protocolo padrão.
                }
                if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                    return NotConfigured("Licença não configurada");
                }
                string initBody = "type=init&ver=" + UrlEncode(LicenseConfig.AppVersion) +
                                  "&name=" + UrlEncode(LicenseConfig.AppName) +
                                  "&ownerid=" + UrlEncode(LicenseConfig.OwnerId);
                Post(Endpoint, initBody);
                string licenseBody = "type=license&key=" + UrlEncode(key) +
                                     "&hwid=" + UrlEncode(hwid) +
                                     "&sessionid=&name=" + UrlEncode(LicenseConfig.AppName) +
                                     "&ownerid=" + UrlEncode(LicenseConfig.OwnerId);
                string response = Post(Endpoint, licenseBody);
                return ParseResponse(response);
            } catch (WebException) {
                return NetworkFailure();
            } catch (Exception) {
                return NetworkFailure();
            }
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
            return result;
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
        // primeiro "expiry": do corpo. Valor é unix seconds (long) convertido
        // para DateTime UTC (DateTimeOffset.FromUnixTimeSeconds não existe no
        // .NET 4, então soma manual sobre o epoch).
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

        static bool TryReadLong(string body, int start, int end, string marker, out long value) {
            value = 0;
            int i = body.IndexOf(marker, start, end - start, StringComparison.Ordinal);
            if (i < 0) return false;
            i += marker.Length;
            while (i < end && (body[i] == ' ' || body[i] == '\t')) i++;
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
    }
}
