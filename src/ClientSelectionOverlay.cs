using System;
using System.Drawing;
using System.Windows.Forms;

namespace UOPilotNew {
    class ClientSelectionOverlay : Form {
        Point start; bool dragging; readonly int minimumWidth,minimumHeight; readonly string instruction; public Rectangle Selected=Rectangle.Empty;
        public ClientSelectionOverlay(Rectangle clientScreen, string name):this(clientScreen,name,8,3,"Arraste para selecionar; Esc cancela."){}
        public ClientSelectionOverlay(Rectangle clientScreen, string name,int minimumWidth,int minimumHeight,string instruction) {
            this.minimumWidth=minimumWidth;this.minimumHeight=minimumHeight;this.instruction=instruction??"";
            Text="Selecionar "+name; FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual;
            Bounds=clientScreen; TopMost=true; ShowInTaskbar=false; Opacity=0.28; KeyPreview=true; Cursor=Cursors.Cross;
            BackColor=Color.Black; KeyDown+=KeysDown; MouseDown+=Down; MouseMove+=DragMove; MouseUp+=Up;
        }
        void KeysDown(object sender, KeyEventArgs e) { if(e.KeyCode==Keys.Escape||e.KeyCode==Keys.F12) { DialogResult=DialogResult.Cancel; Close(); } }
        void Down(object sender, MouseEventArgs e) { if(e.Button!=MouseButtons.Left)return; start=e.Location;dragging=true;Selected=Rectangle.Empty;Invalidate(); }
        void DragMove(object sender, MouseEventArgs e) { if(!dragging)return;Selected=Make(start,e.Location);Invalidate(); }
        void Up(object sender, MouseEventArgs e) { if(!dragging||e.Button!=MouseButtons.Left)return;dragging=false;Selected=Make(start,e.Location);if(Selected.Width<minimumWidth||Selected.Height<minimumHeight){Selected=Rectangle.Empty;Invalidate();return;}DialogResult=DialogResult.OK;Close(); }
        Rectangle Make(Point a,Point b) { Rectangle r=Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));return Rectangle.Intersect(new Rectangle(0,0,ClientSize.Width,ClientSize.Height),r); }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e);Rectangle text=new Rectangle(8,8,Math.Max(0,ClientSize.Width-16),42);TextRenderer.DrawText(e.Graphics,instruction,Font,text,Color.White,TextFormatFlags.WordBreak|TextFormatFlags.HorizontalCenter);if(!Selected.IsEmpty){using(Pen p=new Pen(Color.Lime,2)){e.Graphics.DrawRectangle(p,Selected);}} }
        protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); Focus(); }
    }
}
