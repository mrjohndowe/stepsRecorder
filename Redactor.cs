using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

sealed class Redactor : Form {
    readonly Panel viewport = new Panel { Dock=DockStyle.Fill, AutoScroll=true };
    readonly PictureBox canvas = new PictureBox { Cursor=Cursors.Cross };
    readonly List<Rectangle> boxes = new List<Rectangle>();
    readonly Button undo, apply;
    readonly Image source;
    readonly TextBox caption;
    bool actual, dragging;
    Point anchor;
    Rectangle draft;
    public string Caption { get { return caption.Text; } }

    public Redactor(Form owner, Image image, string label) {
        source=image;
        Text="Redact screenshot";
        Icon=owner.Icon;
        Font=owner.Font;
        BackColor=owner.BackColor;
        ForeColor=owner.ForeColor;
        WindowState=FormWindowState.Maximized;
        MinimumSize=new Size(640,400);
        Padding=new Padding(12);
        var row=new FlowLayoutPanel { Dock=DockStyle.Bottom,Height=48 };
        var zoom=MakeButton("Actual size");
        undo=MakeButton("Undo");
        apply=MakeButton("Apply permanently");
        var cancel=MakeButton("Cancel");
        cancel.DialogResult=DialogResult.Cancel;
        CancelButton=cancel;
        row.Controls.AddRange(new Control[]{zoom,undo,apply,cancel});
        caption=new TextBox { Dock=DockStyle.Top,Text=label,BackColor=BackColor,ForeColor=ForeColor };
        Controls.Add(viewport);
        Controls.Add(caption);
        Controls.Add(new Label { Dock=DockStyle.Top,Height=32,Text="Drag to cover private areas. Check the step title below for sensitive text." });
        Controls.Add(row);
        viewport.Controls.Add(canvas);
        viewport.Resize+=delegate{Fit();};
        Shown+=delegate{Fit();};
        zoom.Click+=delegate{actual=!actual;zoom.Text=actual?"Fit image":"Actual size";Fit();};
        undo.Click+=delegate{boxes.RemoveAt(boxes.Count-1);RefreshTools(label);};
        caption.TextChanged+=delegate{RefreshTools(label);};
        apply.Click+=delegate{DialogResult=DialogResult.OK;};
        canvas.Paint+=delegate(object sender, PaintEventArgs e){
            e.Graphics.DrawImage(source,canvas.ClientRectangle);
            foreach(var box in boxes) PaintBox(e.Graphics,box);
            if(dragging) PaintBox(e.Graphics,draft);
        };
        canvas.MouseDown+=delegate(object sender, MouseEventArgs e){
            if(e.Button!=MouseButtons.Left)return;
            anchor=e.Location;
            dragging=true;
            draft=Rectangle.Empty;
            canvas.Capture=true;
        };
        canvas.MouseMove+=delegate(object sender, MouseEventArgs e){
            if(!dragging)return;
            draft=Map(anchor,e.Location,canvas.ClientSize,source.Size);
            canvas.Invalidate();
        };
        canvas.MouseUp+=delegate(object sender, MouseEventArgs e){
            if(!dragging || e.Button!=MouseButtons.Left)return;
            var box=Map(anchor,e.Location,canvas.ClientSize,source.Size);
            dragging=false;
            canvas.Capture=false;
            if(box.Width>0 && box.Height>0)boxes.Add(box);
            RefreshTools(label);
        };
        canvas.MouseCaptureChanged+=delegate{if(!canvas.Capture){dragging=false;canvas.Invalidate();}};
        RefreshTools(label);
    }
    Button MakeButton(string text){
        return new Button{Text=text,AutoSize=true,Height=36,FlatStyle=FlatStyle.Flat,Padding=new Padding(6,2,6,2)};
    }
    void RefreshTools(string original){
        undo.Enabled=boxes.Count>0;
        apply.Enabled=undo.Enabled || Caption!=original;
        canvas.Invalidate();
    }
    void Fit(){
        viewport.AutoScrollPosition=Point.Empty;
        var area=viewport.ClientSize;
        double ratio=actual?1:Math.Min(1,Math.Min((double)area.Width/source.Width,(double)area.Height/source.Height));
        canvas.Size=new Size(Math.Max(1,(int)(source.Width*ratio)),Math.Max(1,(int)(source.Height*ratio)));
        canvas.Location=new Point(Math.Max(0,(area.Width-canvas.Width)/2),Math.Max(0,(area.Height-canvas.Height)/2));
    }
    internal static Rectangle Map(Point a, Point b, Size view, Size image){
        double x=(double)image.Width/view.Width,y=(double)image.Height/view.Height;
        return Rectangle.FromLTRB((int)(Math.Max(0,Math.Min(a.X,b.X))*x),
            (int)(Math.Max(0,Math.Min(a.Y,b.Y))*y),
            Math.Min(image.Width,(int)Math.Ceiling(Math.Max(a.X,b.X)*x)),
            Math.Min(image.Height,(int)Math.Ceiling(Math.Max(a.Y,b.Y)*y)));
    }
    void PaintBox(Graphics g,Rectangle box){
        if(box.Width<=0 || box.Height<=0)return;
        var r=Map(box.Location,new Point(box.Right,box.Bottom),source.Size,canvas.Size);
        g.FillRectangle(Brushes.Black,r);
        g.DrawRectangle(Pens.OrangeRed,r.X,r.Y,r.Width-1,r.Height-1);
    }
    public byte[] Render(){return boxes.Count==0?null:Flatten(source,boxes);}
    internal static byte[] Flatten(Image image,IEnumerable<Rectangle> masks){
        using(var bmp=new Bitmap(image.Width,image.Height,PixelFormat.Format24bppRgb))
        using(var output=new MemoryStream()){
            using(var g=Graphics.FromImage(bmp)){
                g.DrawImageUnscaled(image,0,0);
                foreach(var box in masks)g.FillRectangle(Brushes.Black,box);
            }
            bmp.Save(output,ImageFormat.Png);
            return output.ToArray();
        }
    }
}
