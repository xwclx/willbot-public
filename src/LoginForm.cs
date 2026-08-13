using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace UOPilotNew {
    // Janela modal de conta Willbot: login por e-mail/senha e criação de conta
    // com chave de assinatura.
    //
    // Tema escuro consistente com o MainForm (fundo 53,51,44, texto 242,235,216,
    // botões ClassicButton). Login/cadastro rodam em ThreadPool e o resultado
    // volta via BeginInvoke para nunca travar a UI. O construtor não faz rede:
    // apenas lê LicenseConfig para exibir o aviso de "não configurada" quando
    // aplicável. Em nenhum fluxo a senha digitada é persistida ou logada.
    public sealed class LoginForm : Form {
        readonly LicenseGate gate;
        TabControl tabs;
        TextBox loginEmailBox;
        TextBox loginPasswordBox;
        TextBox registerEmailBox;
        TextBox registerPasswordBox;
        TextBox registerKeyBox;
        Button loginButton;
        Button registerButton;
        Button cancelButton;
        Label statusLabel;
        volatile bool busy;

        public LoginForm() : this(new LicenseGate(), false) { }

        public LoginForm(LicenseGate gate) : this(gate, false) { }

        public LoginForm(LicenseGate gate, bool registerTab) {
            this.gate = gate ?? new LicenseGate();

            Text = "Conta Willbot";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(53, 51, 44);
            ForeColor = Color.FromArgb(242, 235, 216);
            Font = new Font(FontFamily.GenericSansSerif, 9f);
            ClientSize = new Size(440, 372);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(16, 12, 16, 14);
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

            Label title = new Label();
            title.Text = "Conta Willbot";
            title.Font = new Font(FontFamily.GenericSansSerif, 12f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(255, 221, 105);
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleLeft;
            root.Controls.Add(title, 0, 0);

            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Margin = new Padding(0, 4, 0, 4);
            tabs.BackColor = Color.FromArgb(53, 51, 44);
            tabs.ForeColor = Color.FromArgb(242, 235, 216);

            TabPage loginTab = new TabPage("Entrar");
            loginTab.Padding = new Padding(8, 6, 8, 6);
            loginTab.BackColor = Color.FromArgb(53, 51, 44);
            loginTab.ForeColor = Color.FromArgb(242, 235, 216);
            BuildLoginTab(loginTab);
            tabs.TabPages.Add(loginTab);

            TabPage createTab = new TabPage("Criar conta");
            createTab.Padding = new Padding(8, 6, 8, 6);
            createTab.BackColor = Color.FromArgb(53, 51, 44);
            createTab.ForeColor = Color.FromArgb(242, 235, 216);
            BuildRegisterTab(createTab);
            tabs.TabPages.Add(createTab);

            tabs.SelectedIndexChanged += delegate {
                AcceptButton = tabs.SelectedIndex == 1 ? registerButton : loginButton;
            };
            root.Controls.Add(tabs, 0, 1);

            statusLabel = new Label();
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.AutoEllipsis = true;
            statusLabel.ForeColor = Color.FromArgb(224, 168, 57);
            statusLabel.Text = "Informe seu e-mail e senha";
            root.Controls.Add(statusLabel, 0, 2);

            TableLayoutPanel buttons = new TableLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.ColumnCount = 1;
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            cancelButton = new ClassicButton();
            cancelButton.Text = "Cancelar";
            cancelButton.Dock = DockStyle.Right;
            cancelButton.Width = 110;
            cancelButton.Margin = new Padding(6, 4, 0, 0);
            cancelButton.Click += delegate { DialogResult = DialogResult.Cancel; };
            buttons.Controls.Add(cancelButton, 0, 0);
            root.Controls.Add(buttons, 0, 3);

            Controls.Add(root);
            CancelButton = cancelButton;

            if (registerTab) {
                tabs.SelectedIndex = 1;
            } else {
                tabs.SelectedIndex = 0;
            }
            AcceptButton = tabs.SelectedIndex == 1 ? registerButton : loginButton;

            // "Criar conta" usa a CHAVE GRÁTIS embutida (LicenseConfig.FreeKey),
            // pré-preenchida e somente leitura: o cliente só digita e-mail+senha.
            if (registerKeyBox != null) {
                registerKeyBox.Text = LicenseConfig.FreeKey == null ? "" : LicenseConfig.FreeKey;
                registerKeyBox.ReadOnly = true;
            }

            if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                SetStatus("Ativação não configurada — entre em contato com o suporte", Color.FromArgb(255, 138, 132));
            } else if (string.IsNullOrEmpty(LicenseConfig.FreeKey)) {
                SetStatus("Chave gratuita não configurada — entre em contato com o suporte", Color.FromArgb(255, 138, 132));
            }
        }

        void BuildLoginTab(TabPage page) {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.ColumnCount = 1;
            panel.RowCount = 4;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            panel.Controls.Add(FieldLabel("E-mail/usuário"), 0, 0);
            loginEmailBox = FieldBox();
            panel.Controls.Add(loginEmailBox, 0, 1);
            panel.Controls.Add(FieldLabel("Senha"), 0, 2);
            loginPasswordBox = FieldBox();
            loginPasswordBox.UseSystemPasswordChar = true;
            panel.Controls.Add(loginPasswordBox, 0, 3);
            page.Controls.Add(panel);

            loginButton = new ClassicButton();
            loginButton.Text = "Entrar";
            loginButton.Dock = DockStyle.Bottom;
            loginButton.Height = 34;
            loginButton.Margin = new Padding(0, 8, 0, 2);
            loginButton.Click += LoginClick;
            page.Controls.Add(loginButton);
        }

        void BuildRegisterTab(TabPage page) {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.ColumnCount = 1;
            panel.RowCount = 6;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            panel.Controls.Add(FieldLabel("E-mail/usuário"), 0, 0);
            registerEmailBox = FieldBox();
            panel.Controls.Add(registerEmailBox, 0, 1);
            panel.Controls.Add(FieldLabel("Senha"), 0, 2);
            registerPasswordBox = FieldBox();
            registerPasswordBox.UseSystemPasswordChar = true;
            panel.Controls.Add(registerPasswordBox, 0, 3);
            panel.Controls.Add(FieldLabel("Chave de assinatura"), 0, 4);
            registerKeyBox = FieldBox();
            panel.Controls.Add(registerKeyBox, 0, 5);
            page.Controls.Add(panel);

            registerButton = new ClassicButton();
            registerButton.Text = "Criar conta e ativar";
            registerButton.Dock = DockStyle.Bottom;
            registerButton.Height = 34;
            registerButton.Margin = new Padding(0, 8, 0, 2);
            registerButton.Click += RegisterClick;
            page.Controls.Add(registerButton);
        }

        Label FieldLabel(string text) {
            Label l = new Label();
            l.Text = text;
            l.Dock = DockStyle.Fill;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.ForeColor = Color.FromArgb(201, 192, 170);
            return l;
        }

        TextBox FieldBox() {
            TextBox b = new TextBox();
            b.Dock = DockStyle.Fill;
            b.BackColor = Color.FromArgb(242, 235, 216);
            b.ForeColor = Color.FromArgb(23, 23, 19);
            b.BorderStyle = BorderStyle.FixedSingle;
            b.Margin = new Padding(0, 2, 0, 4);
            return b;
        }

        // Troca para a aba desejada (false = Entrar, true = Criar conta).
        // Usado pelo menu de ativação e pelos testes.
        public void SelectTab(bool register) {
            if (tabs == null) return;
            tabs.SelectedIndex = register ? 1 : 0;
        }

        bool EnsureConfigured() {
            if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                SetStatus("Ativação não configurada — entre em contato com o suporte", Color.FromArgb(255, 138, 132));
                return false;
            }
            return true;
        }

        void LoginClick(object sender, EventArgs e) {
            if (busy) return;
            if (!EnsureConfigured()) return;
            string email = loginEmailBox.Text == null ? "" : loginEmailBox.Text.Trim();
            string password = loginPasswordBox.Text == null ? "" : loginPasswordBox.Text;
            if (email.Length == 0 || password.Length == 0) {
                SetStatus("Informe e-mail e senha", Color.FromArgb(255, 138, 132));
                return;
            }
            RunAuth(false, email, password, "", "Verificando credenciais...");
        }

        void RegisterClick(object sender, EventArgs e) {
            if (busy) return;
            if (!EnsureConfigured()) return;
            string email = registerEmailBox.Text == null ? "" : registerEmailBox.Text.Trim();
            string password = registerPasswordBox.Text == null ? "" : registerPasswordBox.Text;
            string key = registerKeyBox.Text == null ? "" : registerKeyBox.Text.Trim();
            if (email.Length == 0 || password.Length == 0) {
                SetStatus("Informe e-mail, senha e chave de assinatura", Color.FromArgb(255, 138, 132));
                return;
            }
            if (key.Length == 0) {
                SetStatus("Chave gratuita não configurada", Color.FromArgb(255, 138, 132));
                return;
            }
            RunAuth(true, email, password, key, "Criando conta...");
        }

        // Chamada de rede (login/register) em ThreadPool; o resultado volta na
        // UI via BeginInvoke. A senha nunca entra em mensagens ou exceções.
        void RunAuth(bool isRegister, string email, string password, string key, string busyText) {
            busy = true;
            SetButtonsEnabled(false);
            SetStatus(busyText, Color.FromArgb(224, 168, 57));
            bool capturedRegister = isRegister;
            string capturedEmail = email;
            string capturedPassword = password;
            string capturedKey = key;
            ThreadPool.QueueUserWorkItem(delegate {
                string message;
                bool ok;
                try {
                    ok = capturedRegister
                        ? gate.TryRegister(capturedEmail, capturedPassword, capturedKey, out message)
                        : gate.TryLogin(capturedEmail, capturedPassword, out message);
                } catch (Exception ex) {
                    ok = false;
                    message = capturedRegister ? "Falha no cadastro: " + ex.Message : "Falha no login: " + ex.Message;
                }
                try {
                    BeginInvoke(new Action(delegate {
                        busy = false;
                        SetButtonsEnabled(true);
                        SetStatus(message, ok ? Color.FromArgb(143, 209, 127) : Color.FromArgb(255, 138, 132));
                        if (ok) {
                            DialogResult = DialogResult.OK;
                        }
                    }));
                } catch (ObjectDisposedException) {
                    // Formulário fechado durante a chamada: ignora.
                } catch (InvalidOperationException) {
                    // Handle destruído durante a chamada: ignora.
                }
            });
        }

        void SetButtonsEnabled(bool enabled) {
            loginButton.Enabled = enabled;
            registerButton.Enabled = enabled;
            cancelButton.Enabled = enabled;
        }

        void SetStatus(string text, Color color) {
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
        }
    }
}
