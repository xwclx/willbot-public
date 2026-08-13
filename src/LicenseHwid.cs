using System;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace UOPilotNew {
    // HWID do equipamento: SHA256(MachineGuid) em hex lowercase. É o mesmo
    // valor usado na ativação e na verificação (consistência obrigatória).
    public static class LicenseHwid {
        // Lê HKLM\SOFTWARE\Microsoft\Cryptography\MachineGuid via Registry e
        // retorna o SHA256 em hex lowercase. Se o registro estiver indisponível,
        // usa Environment.MachineName como fallback determinístico.
        public static string Compute() {
            try {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography")) {
                    if (key != null) {
                        object value = key.GetValue("MachineGuid");
                        if (value != null) {
                            string guid = value.ToString();
                            if (!string.IsNullOrEmpty(guid)) return Sha256Hex(guid);
                        }
                    }
                }
            } catch {
                // Registro indisponível: cai para o fallback abaixo.
            }
            return Sha256Hex(Environment.MachineName ?? "UNKNOWN");
        }

        static string Sha256Hex(string input) {
            using (SHA256 sha = SHA256.Create()) {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }
    }

    public interface IHwidProvider {
        string GetHwid();
    }

    public sealed class DefaultHwidProvider : IHwidProvider {
        public string GetHwid() {
            return LicenseHwid.Compute();
        }
    }
}
