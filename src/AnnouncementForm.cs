using System;
using System.Drawing;
using System.Windows.Forms;

namespace UOPilotNew {
    // Janela de MENSAGEM do desenvolvedor (canal KeyAuth Global Variable).
    //
    // NÃO-modal de propósito: abre NA FRENTE (TopMost) e NÃO trava o app. O
    // usuário pode continuar usando o Willbot enquanto a mensagem estiver
    // aberta, e fechar quando quiser. Só uma janela por vez (não empilha).
    public sealed class AnnouncementForm : Form {
        static AnnouncementForm active;

        readonly TextBox body;

        AnnouncementForm(string message) {
            Text = "Mensagem da Willbot";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            BackColor = Color.FromArgb(53, 51, 44);
            ForeColor = Color.FromArgb(242, 235, 216);
            Font = new Font(FontFamily.GenericSansSerif, 9f);
            ClientSize = new Size(420, 260);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(16, 12, 16, 12);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

            Label title = new Label();
            title.Text = "Mensagem da Willbot";
            title.Font = new Font(FontFamily.GenericSansSerif, 11f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(255, 221, 105);
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleLeft;
            root.Controls.Add(title, 0, 0);

            body = new TextBox();
            body.Multiline = true;
            body.ReadOnly = true;
            body.ScrollBars = ScrollBars.Vertical;
            body.WordWrap = true;
            body.BackColor = Color.FromArgb(242, 235, 216);
            body.ForeColor = Color.FromArgb(23, 23, 19);
            body.BorderStyle = BorderStyle.FixedSingle;
            body.Text = message ?? "";
            root.Controls.Add(body, 0, 1);

            ClassicButton close = new ClassicButton();
            close.Text = "Fechar";
            close.Dock = DockStyle.Fill;
            close.Margin = new Padding(0, 6, 0, 0);
            close.Click += delegate { Close(); };
            root.Controls.Add(close, 0, 2);

            Controls.Add(root);
            AcceptButton = close;
            CancelButton = close;
            FormClosed += delegate { if (ReferenceEquals(active, this)) active = null; };
        }

        public static void ShowMessage(Form owner, string message) {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (active != null) {
                // Já existe uma janela aberta: apenas traz para a frente.
                try { active.BringToFront(); } catch { }
                return;
            }
            AnnouncementForm form = new AnnouncementForm(message);
            active = form;
            try {
                if (owner != null && !owner.IsDisposed) {
                    form.Show(owner); // não-modal: NÃO bloqueia o app
                } else {
                    form.Show();
                }
                form.BringToFront();
            } catch (Exception ex) {
                active = null;
                try { form.Dispose(); } catch { }
                // Nunca deixa a mensagem quebrar o app.
                System.Diagnostics.Debug.WriteLine("AnnouncementForm falhou: " + ex.Message);
            }
        }
    }
}