using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace UOPilotNew {
    // Janela modal de ativação do Willbot Premium.
    //
    // Tema escuro consistente com o MainForm (fundo 53,51,44, texto 242,235,216,
    // botões ClassicButton). A ativação roda em ThreadPool e o resultado volta
    // via BeginInvoke para nunca travar a UI. O construtor não faz rede: apenas
    // lê LicenseConfig para exibir o aviso de "não configurada" quando aplicável.
    public sealed class ActivationForm : Form {
        readonly LicenseGate gate;
        readonly TextBox keyBox;
        readonly Button activateButton;
        readonly Button cancelButton;
        readonly Label statusLabel;
        volatile bool busy;

        public ActivationForm() : this(new LicenseGate()) { }

        public ActivationForm(LicenseGate gate) {
            this.gate = gate ?? new LicenseGate();

            Text = "Ativar Willbot Premium";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(53, 51, 44);
            ForeColor = Color.FromArgb(242, 235, 216);
            Font = new Font(FontFamily.GenericSansSerif, 9f);
            ClientSize = new Size(400, 216);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(16, 12, 16, 14);
            root.ColumnCount = 1;
            root.RowCount = 6;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Label title = new Label();
            title.Text = "Ativar Willbot Premium";
            title.Font = new Font(FontFamily.GenericSansSerif, 12f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(255, 221, 105);
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleLeft;
            root.Controls.Add(title, 0, 0);

            Label prompt = new Label();
            prompt.Text = "Cole sua chave de assinatura";
            prompt.Dock = DockStyle.Fill;
            prompt.TextAlign = ContentAlignment.MiddleLeft;
            prompt.ForeColor = Color.FromArgb(201, 192, 170);
            root.Controls.Add(prompt, 0, 1);

            keyBox = new TextBox();
            keyBox.Dock = DockStyle.Fill;
            keyBox.BackColor = Color.FromArgb(242, 235, 216);
            keyBox.ForeColor = Color.FromArgb(23, 23, 19);
            keyBox.BorderStyle = BorderStyle.FixedSingle;
            keyBox.Margin = new Padding(0, 2, 0, 2);
            root.Controls.Add(keyBox, 0, 2);

            statusLabel = new Label();
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.AutoEllipsis = true;
            statusLabel.ForeColor = Color.FromArgb(224, 168, 57);
            statusLabel.Text = "Aguardando chave...";
            root.Controls.Add(statusLabel, 0, 3);

            TableLayoutPanel buttons = new TableLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.ColumnCount = 2;
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            activateButton = new ClassicButton();
            activateButton.Text = "Ativar";
            activateButton.Dock = DockStyle.Fill;
            activateButton.Margin = new Padding(0, 4, 6, 0);
            activateButton.Click += ActivateClick;
            buttons.Controls.Add(activateButton, 0, 0);
            cancelButton = new ClassicButton();
            cancelButton.Text = "Cancelar";
            cancelButton.Dock = DockStyle.Fill;
            cancelButton.Margin = new Padding(6, 4, 0, 0);
            cancelButton.Click += delegate { DialogResult = DialogResult.Cancel; };
            buttons.Controls.Add(cancelButton, 1, 0);
            root.Controls.Add(buttons, 0, 4);

            Controls.Add(root);
            AcceptButton = activateButton;
            CancelButton = cancelButton;

            if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                statusLabel.ForeColor = Color.FromArgb(255, 138, 132);
                statusLabel.Text = "Ativação não configurada — entre em contato com o suporte";
            }
        }

        void ActivateClick(object sender, EventArgs e) {
            if (busy) return;
            if (string.IsNullOrEmpty(LicenseConfig.OwnerId) || string.IsNullOrEmpty(LicenseConfig.AppName)) {
                SetStatus("Ativação não configurada — entre em contato com o suporte", Color.FromArgb(255, 138, 132));
                return;
            }
            string key = keyBox.Text == null ? "" : keyBox.Text.Trim();
            if (key.Length == 0) {
                SetStatus("Informe a chave de assinatura", Color.FromArgb(255, 138, 132));
                return;
            }
            // Substituição: ativar uma chave nova sobrescreve a licença atual no
            // cache (inclusive uma conta Free ainda válida). Avisa antes — a
            // ativação antiga fica preservada no servidor, mas não localmente.
            if (gate.IsAuthenticated && MessageBox.Show(this,
                "Já existe uma licença ativa neste computador.\n\nAtivar uma nova chave SUBSTITUI a licença atual.\n" +
                "A licença anterior continua válida no servidor, mas sairá do cache local.\n\nDeseja continuar?",
                "Substituir licença", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) {
                return;
            }
            busy = true;
            activateButton.Enabled = false;
            cancelButton.Enabled = false;
            statusLabel.Text = "Verificando chave...";
            statusLabel.ForeColor = Color.FromArgb(224, 168, 57);
            string capturedKey = key;
            ThreadPool.QueueUserWorkItem(delegate {
                string message;
                bool ok;
                try {
                    ok = gate.TryActivate(capturedKey, out message);
                } catch (Exception ex) {
                    ok = false;
                    message = "Falha na ativação: " + ex.Message;
                }
                try {
                    BeginInvoke(new Action(delegate {
                        busy = false;
                        activateButton.Enabled = true;
                        cancelButton.Enabled = true;
                        statusLabel.Text = message;
                        statusLabel.ForeColor = ok ? Color.FromArgb(143, 209, 127) : Color.FromArgb(255, 138, 132);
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

        void SetStatus(string text, Color color) {
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
        }
    }
}
