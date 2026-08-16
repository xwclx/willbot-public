using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace UOPilotNew {
    // Persistência local do "Lembrar e-mail e senha" (runtime\remember.dat).
    //
    // Segurança: a senha NUNCA é gravada em texto puro. O arquivo tem duas
    // linhas: linha 1 = e-mail em base64; linha 2 = senha CIFRADA com DPAPI
    // (ProtectedData.Protect, DataProtectionScope.CurrentUser) e depois em
    // base64. O DPAPI amarra o texto claro ao usuário do Windows logado, então
    // o arquivo só é legível na mesma conta/sessão.
    //
    // Falha de plataforma (ProtectedData indisponível) NÃO salva e retorna
    // false silenciosamente; Load retorna false para arquivo ausente,
    // corrompido, base64 inválido ou cifra que o Unprotect não decifra.
    // Em nenhum ponto a senha é logada ou ecoada em mensagens/exceções.
    public sealed class RememberMe {
        public static string DefaultPath() {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrEmpty(appData)) appData = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(appData, "UOPilotNew", "runtime", "remember.dat");
        }

        readonly string path;

        public RememberMe() : this(DefaultPath()) { }

        // Caminho explícito (usado pelos testes para isolar do runtime real).
        public RememberMe(string path) {
            this.path = string.IsNullOrEmpty(path) ? DefaultPath() : path;
        }

        // Migra o arquivo legado (ao lado do exe) para o novo local, uma única
        // vez — preserva o "lembrar e-mail/senha" de clientes já ativos.
        public void MigrateLegacyFile() {
            try {
                if (!File.Exists(path)) {
                    string legacy = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "runtime", "remember.dat");
                    if (File.Exists(legacy)) {
                        string dir = Path.GetDirectoryName(path);
                        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                        File.Copy(legacy, path, false);
                    }
                }
            } catch {
                // Best-effort: falha não derruba o app.
            }
        }

        // Salva e-mail (base64) e senha cifrada por DPAPI. Retorna false (sem
        // gravar) se a plataforma não suportar ProtectedData ou em qualquer
        // falha de IO — persistência é best-effort e nunca derruba o app.
        public bool Save(string email, string password) {
            try {
                if (email == null) email = "";
                if (password == null) password = "";
                if (email.Length == 0 || password.Length == 0) return false;

                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

                string emailB64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(email));
                byte[] protectedBytes = ProtectedData.Protect(
                    Encoding.UTF8.GetBytes(password),
                    null,
                    DataProtectionScope.CurrentUser);
                string passwordB64 = Convert.ToBase64String(protectedBytes);

                string temp = path + ".tmp";
                File.WriteAllText(temp, emailB64 + Environment.NewLine + passwordB64 + Environment.NewLine);
                if (File.Exists(path)) {
                    File.Replace(temp, path, null);
                } else {
                    File.Move(temp, path);
                }
                return true;
            } catch {
                // DPAPI/IO indisponível: não salvar silenciosamente.
                return false;
            }
        }

        // Carrega o par salvo. Retorna false (com email/password vazios) para
        // arquivo ausente, corrompido ou que o Unprotect não consegue decifrar.
        public bool Load(out string email, out string password) {
            email = "";
            password = "";
            try {
                if (!File.Exists(path)) return false;
                string[] lines = File.ReadAllLines(path);
                if (lines == null || lines.Length < 2) return false;
                string emailB64 = lines[0] == null ? "" : lines[0].Trim();
                string passwordB64 = lines[1] == null ? "" : lines[1].Trim();
                if (emailB64.Length == 0 || passwordB64.Length == 0) return false;

                email = Encoding.UTF8.GetString(Convert.FromBase64String(emailB64));
                byte[] protectedBytes = Convert.FromBase64String(passwordB64);
                byte[] plainBytes = ProtectedData.Unprotect(
                    protectedBytes,
                    null,
                    DataProtectionScope.CurrentUser);
                password = Encoding.UTF8.GetString(plainBytes);
                return email.Length > 0 && password.Length > 0;
            } catch {
                email = "";
                password = "";
                return false;
            }
        }

        // Remove o arquivo (e o temporário). Best-effort: apagar não pode
        // derrubar o app.
        public void Clear() {
            try {
                if (File.Exists(path)) File.Delete(path);
                string temp = path + ".tmp";
                if (File.Exists(temp)) File.Delete(temp);
            } catch {
                // Falha ao apagar é ignorada.
            }
        }
    }
}
