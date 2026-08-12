using System;
using System.Drawing;
using System.Windows.Forms;

namespace UOPilotNew {
    sealed class PointSelectionOverlay : Form {
        Point cursor;
        public Point Selected { get; private set; }
        public PointSelectionOverlay(Rectangle client,string label){
            Text="Selecionar ponto: "+label;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Bounds=client;TopMost=true;ShowInTaskbar=false;KeyPreview=true;DoubleBuffered=true;Cursor=Cursors.Cross;BackColor=Color.Black;Opacity=.35;
        }
        protected override void OnShown(EventArgs e){base.OnShown(e);Activate();Focus();}
        protected override void OnMouseMove(MouseEventArgs e){cursor=e.Location;Invalidate();base.OnMouseMove(e);}
        protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left&&ClientRectangle.Contains(e.Location)){Selected=e.Location;DialogResult=DialogResult.OK;Close();return;}base.OnMouseDown(e);}
        protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Escape||e.KeyCode==Keys.F12){DialogResult=DialogResult.Cancel;Close();return;}base.OnKeyDown(e);}
        protected override void OnPaint(PaintEventArgs e){using(Pen p=new Pen(Color.Lime,2)){e.Graphics.DrawLine(p,cursor.X-16,cursor.Y,cursor.X+16,cursor.Y);e.Graphics.DrawLine(p,cursor.X,cursor.Y-16,cursor.X,cursor.Y+16);}using(Brush b=new SolidBrush(Color.FromArgb(210,Color.Black)))e.Graphics.FillRectangle(b,8,8,280,25);e.Graphics.DrawString("Clique para capturar • Esc cancela",Font,Brushes.White,12,13);base.OnPaint(e);}
    }
}
