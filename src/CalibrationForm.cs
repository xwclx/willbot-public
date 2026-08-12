using System;
using System.Drawing;
using System.Windows.Forms;

namespace UOPilotNew {
    class CalibrationForm : Form {
        PictureBox view; Bitmap image; Rectangle hp=Rectangle.Empty, mp=Rectangle.Empty, drag; Point start; int step; bool editHp, editMp;
        public Bar HP, MP;
        public CalibrationForm(Bitmap source, bool changeHp, bool changeMp) { editHp=changeHp;editMp=changeMp;step=editHp?0:1; image=(Bitmap)source.Clone(); Text="Calibração visual"; Width=Math.Min(1000,image.Width+40); Height=Math.Min(760,image.Height+110); view=new PictureBox(); view.Dock=DockStyle.Fill; view.Image=image; view.SizeMode=PictureBoxSizeMode.Zoom; view.MouseDown+=Down;view.MouseMove+=DragMove;view.MouseUp+=Up; Controls.Add(view); Label l=new Label();l.Dock=DockStyle.Top;l.Height=42;l.Text=editHp&&editMp?"Arraste o retângulo INTERNO da barra HP. Depois selecione MP.":(editHp?"Arraste o retângulo INTERNO da barra HP.":"Arraste o retângulo INTERNO da barra MP.");Controls.Add(l); Button ok=new Button();ok.Text="Salvar calibração";ok.Dock=DockStyle.Bottom;ok.Click+=delegate { if((editHp&&hp.IsEmpty)||(editMp&&mp.IsEmpty)){MessageBox.Show("Selecione a barra solicitada.");return;} if(editHp)HP=Make(hp);if(editMp)MP=Make(mp);DialogResult=DialogResult.OK;};Controls.Add(ok); }
        Point P(Point p) { Rectangle r=view.ClientRectangle; float scale=Math.Min((float)r.Width/image.Width,(float)r.Height/image.Height); int w=(int)(image.Width*scale),h=(int)(image.Height*scale), ox=(r.Width-w)/2,oy=(r.Height-h)/2; return new Point((int)((p.X-ox)/scale),(int)((p.Y-oy)/scale)); }
        void Down(object s,MouseEventArgs e){start=P(e.Location);drag=Rectangle.Empty;}
        void DragMove(object s,MouseEventArgs e){if(e.Button==MouseButtons.Left){Point q=P(e.Location);drag=Rectangle.FromLTRB(Math.Min(start.X,q.X),Math.Min(start.Y,q.Y),Math.Max(start.X,q.X),Math.Max(start.Y,q.Y)); PaintNow();}}
        void Up(object s,MouseEventArgs e){if(drag.Width<8||drag.Height<3)return;if(step==0){hp=drag;step=editMp?1:2;}else{mp=drag;step=2;}drag=Rectangle.Empty;PaintNow();}
        void PaintNow(){Bitmap b=(Bitmap)image.Clone();using(Graphics g=Graphics.FromImage(b)){if(!hp.IsEmpty)g.DrawRectangle(Pens.Lime,hp);if(!mp.IsEmpty)g.DrawRectangle(Pens.Cyan,mp);if(!drag.IsEmpty)g.DrawRectangle(Pens.Yellow,drag);}Image old=view.Image;view.Image=b;if(old!=image)old.Dispose();}
        Bar Make(Rectangle r){Bar b=new Bar();b.Set=true;b.X=(float)r.X/image.Width;b.Y=(float)r.Y/image.Height;b.W=(float)r.Width/image.Width;b.H=(float)r.Height/image.Height;b.Origin="manual";b.GeometryVersion=2;b.GeometryValid=true;b.ValidationWidth=image.Width;b.ValidationHeight=image.Height;b.ValidationNote="retângulo interno manual";b.Confidence=70;return b;}
        protected override void Dispose(bool d){if(d)image.Dispose();base.Dispose(d);}
    }
}
