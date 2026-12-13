using System;
using System.Threading.Tasks;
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
    readonly CheckedListBox choices=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true};
    List<Suggestion> hits=new List<Suggestion>();
    public bool ScanFinished {get;private set;}
    readonly Image source;
    readonly TextBox caption;
    bool actual, dragging;
    Point anchor;
    Rectangle draft;
    public string Caption { get { return caption.Text; } }

    public Redactor(Form owner, Image image, string label, Task<List<Suggestion>> scan) {
        source=image;
        Text="Redact screenshot";
        Icon=owner.Icon;
        Font=owner.Font;
        BackColor=owner.BackColor;
        ForeColor=owner.ForeColor;
        WindowState=FormWindowState.Maximized;
        MinimumSize=new Size(640,400);
        Padding=new Padding(12);
        var row=new FlowLayoutPanel { Dock=DockStyle.Bottom,AutoSize=true };
        var zoom=MakeButton("Actual size");
        undo=MakeButton("Undo");
        apply=MakeButton("Apply permanently");
        var cancel=MakeButton("Cancel");
        cancel.DialogResult=DialogResult.Cancel;
        CancelButton=cancel;
        row.Controls.AddRange(new Control[]{zoom,undo,apply,cancel});
        caption=new TextBox { Dock=DockStyle.Top,Text=label,BackColor=BackColor,ForeColor=ForeColor };
        Controls.Add(viewport);
        var sidebar=new Panel{Dock=DockStyle.Right,Width=206,Padding=new Padding(8,8,0,4)};
        var info=new Label{Dock=DockStyle.Top,Height=92,Text="Scanning on this device..."};
        var all=MakeButton("Select all");
        var none=MakeButton("Clear selection");
        var skip=MakeButton("Keep original");
        all.Dock=none.Dock=skip.Dock=DockStyle.Bottom;
        choices.BackColor=BackColor;choices.ForeColor=ForeColor;
        sidebar.Controls.Add(choices);sidebar.Controls.Add(info);
        sidebar.Controls.Add(all);sidebar.Controls.Add(none);sidebar.Controls.Add(skip);
        Controls.Add(sidebar);
        Controls.Add(caption);
        all.Click+=delegate{for(int i=0;i<hits.Count;i++)choices.SetItemChecked(i,true);};
        none.Click+=delegate{for(int i=0;i<hits.Count;i++)choices.SetItemChecked(i,false);};
        skip.Click+=delegate{DialogResult=DialogResult.Ignore;};
        choices.ItemCheck+=delegate{if(IsHandleCreated)BeginInvoke((Action)delegate{RefreshTools(label);});};
        choices.SelectedIndexChanged+=delegate{canvas.Invalidate();};
        Shown+=async delegate{
            try{
                var found=await scan;
                if(IsDisposed)return;
                hits=found;
                foreach(var hit in hits)choices.Items.Add(hit,false);
                info.Text=hits.Count+" suggestions. Check boxes to cover them. Review for missed text.";
                ScanFinished=true;
                canvas.Invalidate();
            }catch(Exception){if(!IsDisposed)info.Text="Scan unavailable. Draw boxes manually and review before exporting.";}
        };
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
            for(int i=0;i<hits.Count;i++){
                var b=hits[i].Bounds;
                var r=Map(b.Location,new Point(b.Right,b.Bottom),source.Size,canvas.Size);
                if(choices.GetItemChecked(i))PaintBox(e.Graphics,b);
                else e.Graphics.DrawRectangle(choices.SelectedIndex==i?Pens.Cyan:Pens.Orange,r);
                var pos=new Point(r.X,Math.Max(0,r.Y-Font.Height-2));
                e.Graphics.FillRectangle(Brushes.Orange,pos.X,pos.Y,38,Font.Height+2);
                e.Graphics.DrawString((i+1).ToString(),Font,Brushes.Black,pos);
            }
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
        apply.Enabled=choices.CheckedItems.Count>0 || undo.Enabled || Caption!=original;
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
    internal static void TestSelection(Form owner){
        using(var sample=new Bitmap(100,60)){
            using(var g=Graphics.FromImage(sample))g.Clear(Color.White);
            var found=new List<Suggestion>{
                new Suggestion{Bounds=new Rectangle(0,0,20,20),Kind="Phone"},
                new Suggestion{Bounds=new Rectangle(60,30,20,20),Kind="Personal"}
            };
            using(var editor=new Redactor(owner,sample,"Test",Task.FromResult(found))){
                editor.hits=found;
                foreach(var hit in found)editor.choices.Items.Add(hit);
                if(editor.Render()!=null)throw new Exception("Unexpected automatic mask");
                editor.choices.SetItemChecked(1,true);
                using(var bytes=new MemoryStream(editor.Render()))
                using(var result=new Bitmap(bytes)){
                    if(result.GetPixel(5,5).ToArgb()!=Color.White.ToArgb() || result.GetPixel(65,35).ToArgb()!=Color.Black.ToArgb())
                        throw new Exception("Wrong suggestion applied");
                }
            }
        }
    }
    public byte[] Render(){
        var selected=new List<Rectangle>(boxes);
        foreach(int i in choices.CheckedIndices)selected.Add(hits[i].Bounds);
        return selected.Count==0?null:Flatten(source,selected);
    }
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
