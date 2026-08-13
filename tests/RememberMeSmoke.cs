using System;
using System.IO;
using System.Text;
using UOPilotNew;

// Smoke do "Lembrar e-mail e senha" (RememberMe):
//  - roundtrip Save/Load com valores conhecidos;
//  - Clear remove o arquivo (e Load passa a false);
//  - arquivo ausente -> Load false;
//  - arquivo corrompido / base64 inválido / cifra ilegível -> Load false;
//  - a senha NUNCA aparece em texto puro no arquivo (e o e-mail fica base64).
class RememberMeSmoke {
    static void Need(bool ok, string message) { if (!ok) throw new Exception(message); }
    static int Main(string[] args) {
        string path = args.Length > 0 && args[0].Length > 0
            ? args[0]
            : Path.Combine(Path.GetTempPath(), "uopilotnew-remember-smoke-" + Guid.NewGuid().ToString("N") + ".dat");
        string dir = Path.GetDirectoryName(path);
        try {
            RememberMe rm = new RememberMe(path);
            string email, password;

            // 1) Ausente -> Load false, out zerado.
            Need(!rm.Load(out email, out password), "arquivo ausente deveria Load=false");
            Need(email.Length == 0 && password.Length == 0, "Load ausente deveria zerar os out");

            // 2) Roundtrip com valores conhecidos.
            const string secret = "minha-senha-secreta-42";
            Need(rm.Save("usuario@example.com", secret), "Save deveria retornar true");
            Need(File.Exists(path), "Save não criou o arquivo");
            Need(rm.Load(out email, out password), "Load roundtrip deveria retornar true");
            Need(email == "usuario@example.com", "e-mail roundtrip divergiu: '" + email + "'");
            Need(password == secret, "senha roundtrip divergiu");

            // 3) Senha NUNCA em texto puro; e-mail em base64 (não texto puro).
            string raw = File.ReadAllText(path);
            Need(raw.IndexOf(secret, StringComparison.OrdinalIgnoreCase) < 0, "senha apareceu em texto puro no arquivo");
            Need(raw.IndexOf("usuario@example.com", StringComparison.Ordinal) < 0, "e-mail deveria estar em base64, nao texto puro");
            Need(raw.IndexOf("minha-senha", StringComparison.OrdinalIgnoreCase) < 0, "fragmento da senha apareceu em texto puro");

            // 4) Clear remove o arquivo e o Load passa a false.
            rm.Clear();
            Need(!File.Exists(path), "Clear nao removeu o arquivo");
            Need(!rm.Load(out email, out password), "apos Clear Load deveria ser false");

            // 5) Corrompido -> Load false.
            Directory.CreateDirectory(dir);
            File.WriteAllText(path, "linha-corrompida\nsem-segunda-linha\n");
            Need(!rm.Load(out email, out password), "arquivo corrompido deveria Load=false");
            Need(email.Length == 0 && password.Length == 0, "corrompido deveria zerar os out");

            // 6) Base64 inválido na linha da senha -> Load false.
            File.WriteAllText(path, "YWJj\n!!!base64-invalida!!!\n");
            Need(!rm.Load(out email, out password), "base64 invalido deveria Load=false");

            // 7) Base64 válido porém sem cifra DPAPI legível -> Load false.
            string fakeCipher = Convert.ToBase64String(Encoding.UTF8.GetBytes("fakepass"));
            File.WriteAllText(path, "YWJj\n" + fakeCipher + "\n");
            Need(!rm.Load(out email, out password), "cifra invalida deveria Load=false");

            Console.WriteLine("REMEMBER ME SMOKE OK: roundtrip, Clear, ausente/corrompido/base64-invalido/cifra -> Load false, senha sem texto puro.");
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine("REMEMBER ME SMOKE FAIL: " + ex.Message);
            return 1;
        } finally {
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
        }
    }
}
