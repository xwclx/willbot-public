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
        Button loginButton;
        Button registerButton;
        Button cancelButton;
        CheckBox rememberCheckBox;
        Label forgotLink;
        bool forgotLinkEnabled;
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

            // Se o usuário marcou "Lembrar e-mail e senha" num login anterior,
            // restaura o par e deixa o checkbox marcado. Falha (arquivo ausente,
            // corrompido, DPAPI indisponível) é silenciosa e apenas não preenche.
            LoadRememberedCredentials();

            // "Criar conta" usa o PACOTE de chaves gratuitas (LicenseConfig.
            // FreeKeys): o campo de chave foi removido — o cliente só digita
            // e-mail+senha e o programa tenta cada chave até uma funcionar.
            // O aviso visual fica na própria aba (BuildRegisterTab).
            if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                SetStatus("Ativação não configurada — entre em contato com o suporte", Color.FromArgb(255, 138, 132));
            } else if (string.IsNullOrEmpty(LicenseConfig.FreeKeys)) {
                SetStatus("Chave gratuita não configurada — entre em contato com o suporte", Color.FromArgb(255, 138, 132));
            }
        }

        void BuildLoginTab(TabPage page) {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.ColumnCount = 1;
            panel.RowCount = 6;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            panel.Controls.Add(FieldLabel("E-mail/usuário"), 0, 0);
            loginEmailBox = FieldBox();
            panel.Controls.Add(loginEmailBox, 0, 1);
            panel.Controls.Add(FieldLabel("Senha"), 0, 2);
            loginPasswordBox = FieldBox();
            loginPasswordBox.UseSystemPasswordChar = true;
            panel.Controls.Add(loginPasswordBox, 0, 3);
            // "Lembrar e-mail e senha": guarda o par com DPAPI em
            // runtime\remember.dat. Marcado salva no login, desmarcado apaga.
            // A senha nunca é logada nem ecoada em mensagens.
            rememberCheckBox = new CheckBox();
            rememberCheckBox.Text = "Lembrar e-mail e senha";
            rememberCheckBox.Dock = DockStyle.Fill;
            rememberCheckBox.ForeColor = Color.FromArgb(201, 192, 170);
            rememberCheckBox.Margin = new Padding(0, 2, 0, 0);
            rememberCheckBox.TextAlign = ContentAlignment.MiddleLeft;
            panel.Controls.Add(rememberCheckBox, 0, 4);
            // Link "Esqueci minha senha" (aba Entrar): abre um prompt simples
            // pedindo o e-mail e chama o forgot em ThreadPool. Sem configuração
            // o link é desabilitado e vira um aviso discreto.
            forgotLink = new Label();
            forgotLink.Text = "Esqueci minha senha";
            forgotLink.Dock = DockStyle.Fill;
            forgotLink.TextAlign = ContentAlignment.MiddleLeft;
            forgotLink.ForeColor = Color.FromArgb(130, 170, 230);
            forgotLink.Cursor = Cursors.Hand;
            forgotLink.Click += ForgotPasswordClick;
            forgotLinkEnabled = !(string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName));
            if (!forgotLinkEnabled) {
                forgotLink.Text = "Ativação não configurada";
                forgotLink.ForeColor = Color.FromArgb(120, 115, 100);
                forgotLink.Cursor = Cursors.Default;
            }
            forgotLink.Enabled = forgotLinkEnabled;
            panel.Controls.Add(forgotLink, 0, 5);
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
            panel.RowCount = 5;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            panel.Controls.Add(FieldLabel("E-mail/usuário"), 0, 0);
            registerEmailBox = FieldBox();
            panel.Controls.Add(registerEmailBox, 0, 1);
            panel.Controls.Add(FieldLabel("Senha"), 0, 2);
            registerPasswordBox = FieldBox();
            registerPasswordBox.UseSystemPasswordChar = true;
            panel.Controls.Add(registerPasswordBox, 0, 3);
            // A chave gratuita vem do pacote embutido: o cliente não precisa
            // ver/editar a chave (TryRegisterFree tenta o pool em sequência).
            Label freeHint = FieldLabel("A chave gratuita está incluída");
            freeHint.ForeColor = Color.FromArgb(143, 209, 127);
            panel.Controls.Add(freeHint, 0, 4);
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

        // Preenche e-mail/senha salvos por "Lembrar e-mail e senha" e marca o
        // checkbox. Best-effort e silencioso: a senha nunca entra em logs ou
        // mensagens; se o arquivo for corrompido/ilegível, apenas não preenche.
        void LoadRememberedCredentials() {
            if (rememberCheckBox == null || loginEmailBox == null || loginPasswordBox == null) return;
            try {
                RememberMe rememberMe = new RememberMe();
                rememberMe.MigrateLegacyFile();
                string email, password;
                if (rememberMe.Load(out email, out password)) {
                    loginEmailBox.Text = email;
                    loginPasswordBox.Text = password;
                    rememberCheckBox.Checked = true;
                }
            } catch {
                // Nunca quebrar a abertura do login por causa do remember.
            }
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
            if (!ConfirmOverwriteActive()) return;
            RunAuth(false, email, password, "Verificando credenciais...");
        }

        void RegisterClick(object sender, EventArgs e) {
            if (busy) return;
            if (!EnsureConfigured()) return;
            string email = registerEmailBox.Text == null ? "" : registerEmailBox.Text.Trim();
            string password = registerPasswordBox.Text == null ? "" : registerPasswordBox.Text;
            if (email.Length == 0 || password.Length == 0) {
                SetStatus("Informe e-mail e senha", Color.FromArgb(255, 138, 132));
                return;
            }
            if (!ConfirmOverwriteActive()) return;
            RunAuth(true, email, password, "Criando conta...");
        }

        // Login/cadastro gravam um novo cache e substituem a licença atual
        // (inclusive uma chave Premium ainda ativa). Avisa antes para o cliente
        // não perder a ativação anterior por engano — ela segue válida no
        // servidor, mas sai do cache local. No login obrigatório o gate já não
        // está autenticado, então o aviso só aparece quando há licença ativa.
        bool ConfirmOverwriteActive() {
            if (!gate.IsAuthenticated) return true;
            return MessageBox.Show(this,
                "Já existe uma licença ativa neste computador.\n\nEntrar com uma conta SUBSTITUI a licença atual.\n" +
                "A licença anterior continua válida no servidor, mas sairá do cache local.\n\nDeseja continuar?",
                "Substituir licença", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        // Link "Esqueci minha senha" da aba Entrar: pede o e-mail (dialog simples)
        // e chama o gate em ThreadPool, devolvendo o resultado no statusLabel sem
        // travar a UI. O e-mail só entra no corpo da requisição.
        void ForgotPasswordClick(object sender, EventArgs e) {
            if (busy) return;
            if (!EnsureConfigured()) return;
            string email = PromptForEmail("Recuperar senha", "Digite o e-mail da conta cadastrada:");
            if (email == null) return;
            email = email.Trim();
            if (email.Length == 0) {
                SetStatus("Informe o e-mail cadastrado", Color.FromArgb(255, 138, 132));
                return;
            }
            RunForgot(email);
        }

        // Prompt modal simples para capturar o e-mail. Retorna o texto digitado
        // ou null se o usuário cancelar.
        string PromptForEmail(string title, string promptText) {
            using (Form dlg = new Form()) {
                dlg.Text = title;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(340, 122);
                dlg.BackColor = Color.FromArgb(53, 51, 44);
                dlg.ForeColor = Color.FromArgb(242, 235, 216);
                dlg.Font = Font;
                Label prompt = new Label();
                prompt.Text = promptText;
                prompt.SetBounds(12, 12, 316, 24);
                prompt.ForeColor = Color.FromArgb(201, 192, 170);
                TextBox box = new TextBox();
                box.SetBounds(12, 40, 316, 24);
                box.BackColor = Color.FromArgb(242, 235, 216);
                box.ForeColor = Color.FromArgb(23, 23, 19);
                Button send = new ClassicButton();
                send.Text = "Enviar";
                send.SetBounds(12, 80, 96, 28);
                send.DialogResult = DialogResult.OK;
                Button cancel = new ClassicButton();
                cancel.Text = "Cancelar";
                cancel.SetBounds(118, 80, 96, 28);
                cancel.DialogResult = DialogResult.Cancel;
                dlg.Controls.Add(prompt);
                dlg.Controls.Add(box);
                dlg.Controls.Add(send);
                dlg.Controls.Add(cancel);
                dlg.AcceptButton = send;
                dlg.CancelButton = cancel;
                if (dlg.ShowDialog(this) == DialogResult.OK) return box.Text;
                return null;
            }
        }

        // Chamada de rede do forgot em ThreadPool; o resultado volta na UI via
        // BeginInvoke. O e-mail digitado nunca entra em mensagens ou exceções.
        void RunForgot(string email) {
            busy = true;
            SetButtonsEnabled(false);
            SetStatus("Enviando instruções de recuperação...", Color.FromArgb(224, 168, 57));
            string capturedEmail = email;
            ThreadPool.QueueUserWorkItem(delegate {
                string message;
                bool ok;
                try {
                    ok = gate.RequestPasswordReset(capturedEmail, out message);
                } catch (Exception ex) {
                    ok = false;
                    message = "Falha ao recuperar senha: " + ex.Message;
                }
                try {
                    BeginInvoke(new Action(delegate {
                        busy = false;
                        SetButtonsEnabled(true);
                        SetStatus(message, ok ? Color.FromArgb(143, 209, 127) : Color.FromArgb(255, 138, 132));
                    }));
                } catch (ObjectDisposedException) {
                    // Formulário fechado durante a chamada: ignora.
                } catch (InvalidOperationException) {
                    // Handle destruído durante a chamada: ignora.
                }
            });
        }

        // Chamada de rede (login/register) em ThreadPool; o resultado volta na
        // UI via BeginInvoke. A senha nunca entra em mensagens ou exceções.
        // O cadastro de conta usa o PACOTE de chaves gratuitas (TryRegisterFree).
        void RunAuth(bool isRegister, string email, string password, string busyText) {
            busy = true;
            SetButtonsEnabled(false);
            SetStatus(busyText, Color.FromArgb(224, 168, 57));
            bool capturedRegister = isRegister;
            // Captura o estado do checkbox agora (na UI); a persistência do
            // remember roda apenas no login bem-sucedido e fora de logs.
            bool capturedRemember = rememberCheckBox != null && rememberCheckBox.Checked;
            string capturedEmail = email;
            string capturedPassword = password;
            ThreadPool.QueueUserWorkItem(delegate {
                string message;
                bool ok;
                try {
                    ok = capturedRegister
                        ? gate.TryRegisterFree(capturedEmail, capturedPassword, out message)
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
                            // "Lembrar e-mail e senha": marcado salva o par
                            // (senha cifrada com DPAPI); desmarcado apaga.
                            // NUNCA salva em cadastro (Criar conta).
                            if (!capturedRegister) {
                                if (capturedRemember) {
                                    new RememberMe().Save(capturedEmail, capturedPassword);
                                } else {
                                    new RememberMe().Clear();
                                }
                            }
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
            if (forgotLink != null) forgotLink.Enabled = forgotLinkEnabled && enabled;
        }

        void SetStatus(string text, Color color) {
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
        }
    }
}
