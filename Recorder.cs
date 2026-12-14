using System.Threading.Tasks;
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text;
using System.Net;
using System.Diagnostics;
using System.IO.Compression;

class Recorder : Form {
    delegate IntPtr MouseProc(int code,IntPtr msg,IntPtr data);
    [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetWindowsHookEx(int type,MouseProc callback,IntPtr module,uint thread);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr msg,IntPtr data);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint id);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr window,StringBuilder title,int length);
    class Step {
        public string Label,Note="",Typed="";
        public bool Enter;
        public byte[] Photo;
        public string Mime="image/jpeg";
        public Task<List<Suggestion>> Scan;
        public bool Reviewed;
        public string Warning {
            get {
                if(Reviewed)return "";
                if(Scan==null || !Scan.IsCompleted)return "[Pending] ";
                if(Scan.IsFaulted)return "[Check manually] ";
                return Scan.Result.Count>0?"[Review] ":"";
            }
        }
        public override string ToString(){ return Warning+Label; }
    }
    class StepList : ListBox {
        public void RefreshStep(int index){RefreshItem(index);}
    }
    readonly List<Step> steps=new List<Step>();
    readonly StepList list=new StepList{Dock=DockStyle.Left,Width=295,HorizontalScrollbar=true,IntegralHeight=false};
    readonly Button redact=new Button{Text="Redact screenshot",Dock=DockStyle.Top,FlatStyle=FlatStyle.Flat,Height=36};
    readonly PictureBox preview=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom};
    readonly Panel instructions=new Panel{Dock=DockStyle.Bottom,Height=42,Padding=new Padding(0,7,0,4),Enabled=false};
    readonly TextBox typed=new TextBox{Dock=DockStyle.Fill,AccessibleName="Text to type for selected step"};
    readonly CheckBox enter=new CheckBox{Dock=DockStyle.Right,Text="Then press Enter",Width=158,Padding=new Padding(8,0,0,0)};
    readonly Button clearTyping=new Button{Dock=DockStyle.Right,Text="Clear",Width=74,FlatStyle=FlatStyle.Flat};
    bool loadingStep;
    readonly TextBox note=new TextBox{Dock=DockStyle.Bottom,Multiline=true,Height=61,ScrollBars=ScrollBars.Vertical};
    readonly Label status=new Label{AutoSize=true,Margin=new Padding(8,13,4,4)};
    readonly FlowLayoutPanel bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=58,Padding=new Padding(0,5,0,0)};
    readonly Button settings,start,pause,stop,save,remove,theme,update;
    readonly MouseProc callback;
    readonly int pid=Process.GetCurrentProcess().Id;
    IntPtr hook;
    bool active,dirty,dark=true;
    int generation;
    long size;
    public bool Busy {get{return active || dirty;}}
    Button Add(string title,Action action){
        var b=new Button{Text=title,FlatStyle=FlatStyle.Flat,AutoSize=true,Height=36,Padding=new Padding(7,2,7,2),Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;
        b.Click+=delegate{ action(); };
        bar.Controls.Add(b);
        return b;
    }
    public Recorder(){
        Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        callback=Mouse;
        Text="Steps Recorder   |   Dowe Technologies";
        Font=new Font("Segoe UI",10);
        ClientSize=new Size(1030,604);
        MinimumSize=new Size(960,460);
        StartPosition=FormStartPosition.CenterScreen;
        Padding=new Padding(16);
        var head=new Panel{Dock=DockStyle.Top,Height=63};
        head.Controls.Add(new PictureBox{Dock=DockStyle.Left,Width=184,SizeMode=PictureBoxSizeMode.Zoom,Image=Image.FromStream(typeof(Recorder).Assembly.GetManifestResourceStream("logo.png"))});
        head.Controls.Add(new Label{Text="Steps Recorder",Font=new Font("Segoe UI Semibold",19),AutoSize=true,Location=new Point(204,12)});
        head.Controls.Add(new Label{Text="Captures the clicked display and window title.\r\nPause before opening private information.",Dock=DockStyle.Right,Width=370,TextAlign=ContentAlignment.MiddleRight});
        start=Add("Record",Start);
        pause=Add("Pause",Toggle);
        stop=Add("Stop",Stop);
        remove=Add("Remove",Delete);
        save=Add("Save report",Save);
        theme=Add("Light mode",delegate{dark=!dark;Colors();try{Directory.CreateDirectory(Distribution.Root);File.WriteAllText(Path.Combine(Distribution.Root,"theme"),dark?"dark":"light");}catch(IOException){}});
        update=Add("Updates",delegate{Distribution.Check(this,true);});
        PrivacySettings.LoadValues();
        settings=Add("Settings",delegate{
            using(var dialog=new PrivacySettings(this)){
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                foreach(var step in steps){step.Scan=null;step.Reviewed=false;}
                for(int i=0;i<steps.Count;i++)list.RefreshStep(i);
                ScanSteps();
                State();
            }
        });
        bar.Controls.Add(status);
        bar.AutoSize=true;
        bar.AutoSizeMode=AutoSizeMode.GrowAndShrink;
        var body=new Panel{Dock=DockStyle.Fill,Padding=new Padding(12,0,0,0)};
        body.Controls.Add(preview);
        body.Controls.Add(redact);
        redact.Click+=delegate{EditStep();};
        body.Controls.Add(new Label{Text="Comment on selected step",Dock=DockStyle.Bottom,Height=34,TextAlign=ContentAlignment.MiddleLeft});
        body.Controls.Add(note);
        instructions.Controls.Add(typed);
        instructions.Controls.Add(new Label{Text="Type:",Width=54,Dock=DockStyle.Left,TextAlign=ContentAlignment.MiddleLeft});
        instructions.Controls.Add(enter);
        instructions.Controls.Add(clearTyping);
        body.Controls.Add(instructions);
        typed.TextChanged+=delegate{UpdateTyping();};
        enter.CheckedChanged+=delegate{UpdateTyping();};
        typed.KeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;enter.Checked=true;}
        };
        clearTyping.Click+=delegate{ClearTyping();};
        Controls.Add(body); Controls.Add(list); Controls.Add(bar); Controls.Add(head);
        list.SelectedIndexChanged+=delegate{
            var s=list.SelectedItem as Step;
            var old=preview.Image;
            preview.Image=null;
            if(old!=null) old.Dispose();
            if(s!=null) using(var ms=new MemoryStream(s.Photo)) using(var img=Image.FromStream(ms)) preview.Image=new Bitmap(img);
            loadingStep=true;
            instructions.Enabled=s!=null;
            typed.Text=s==null?"":s.Typed;
            typed.ClearUndo();
            enter.Checked=s!=null && s.Enter;
            loadingStep=false;
            note.Enabled=s!=null;
            note.Text=s==null?"":s.Note;
            remove.Enabled=s!=null;
            State();
        };
        note.TextChanged+=delegate{
            var s=list.SelectedItem as Step;
            if(s!=null && s.Note!=note.Text){s.Note=note.Text;dirty=true;State();}
        };
        string pref=Path.Combine(Distribution.Root,"theme");
        dark=!File.Exists(pref)||File.ReadAllText(pref)!="light";
        note.Enabled=false;
        Colors();State();
        Shown+=delegate{Distribution.Check(this,false);};
        FormClosing+=delegate(object sender,FormClosingEventArgs e){
            if(!Discard()){e.Cancel=true;return;}
            closing=true;
            Stop();
        };
    }
    void UpdateTyping(){
        var step=list.SelectedItem as Step;
        if(loadingStep || step==null)return;
        step.Typed=typed.Text;
        step.Enter=enter.Checked;
        dirty=true;
        State();
    }
    void ClearTyping(){
        typed.Clear();
        typed.ClearUndo();
        enter.Checked=false;
    }
    void Colors(){
        BackColor=dark?Color.FromArgb(21,24,30):Color.WhiteSmoke;
        ForeColor=dark?Color.WhiteSmoke:Color.FromArgb(24,29,39);
        typed.BackColor=list.BackColor=note.BackColor=preview.BackColor=dark?Color.FromArgb(33,38,47):Color.White;
        typed.ForeColor=list.ForeColor=note.ForeColor=ForeColor;
        foreach(Control c in bar.Controls) if(c is Button)c.BackColor=dark?Color.FromArgb(50,57,70):Color.Gainsboro;
        start.BackColor=Color.FromArgb(188,34,52);start.ForeColor=Color.White;
        theme.Text=dark?"Light mode":"Dark mode";
    }
    void State(){
        settings.Enabled=!active;
        start.Enabled=!active;
        pause.Enabled=stop.Enabled=active;
        pause.Text=hook==IntPtr.Zero && active?"Resume":"Pause";
        save.Enabled=!active && steps.Count>0;
        remove.Enabled=list.SelectedIndex>=0;
        redact.Enabled=remove.Enabled && hook==IntPtr.Zero;
        var selected=list.SelectedItem as Step;
        redact.Text="Redact screenshot";
        if(selected!=null && !active && !selected.Reviewed){
            if(selected.Scan==null || !selected.Scan.IsCompleted)redact.Text+="  |  Scanning locally...";
            else if(selected.Scan.IsFaulted)redact.Text+="  |  Scan unavailable - check manually";
            else redact.Text+="  |  "+selected.Scan.Result.Count+" suggestions";
        }
        update.Enabled=!Busy;
        string mode=!active?"Ready":hook==IntPtr.Zero?"Paused":"Recording";
        status.Text=mode+"  /  "+steps.Count+(dirty?" *":"");
        Text=mode+" - Dowe Steps Recorder v"+Distribution.Current;
    }
    bool Discard(){return !dirty || MessageBox.Show(this,"Discard unsaved steps and comments?","Steps Recorder",MessageBoxButtons.YesNo)==DialogResult.Yes;}
    void Start(){
        if(!Discard())return;
        active=true;Toggle();
        if(!active)return;
        description="";list.Items.Clear();steps.Clear();size=0;dirty=false;State();
    }
    void Toggle(){
        generation++;
        if(hook!=IntPtr.Zero){UnhookWindowsHookEx(hook);hook=IntPtr.Zero;}
        else {
            hook=SetWindowsHookEx(14,callback,GetModuleHandle(null),0);
            if(hook==IntPtr.Zero){active=false;MessageBox.Show("Windows could not start click capture.");}
        }
        State();
    }
    void Stop(){
        if(hook!=IntPtr.Zero)Toggle();
        active=false;
        State();
        if(Visible && !closing)ScanSteps();
    }
    bool closing,scanning;
    Task<List<Suggestion>> BeginScan(Step step){
        if(step.Scan==null){
            byte[] bytes=step.Photo;
            step.Scan=Task.Run(()=>Privacy.Scan(bytes));
        }
        return step.Scan;
    }
    async void ScanSteps(){
        if(scanning)return;
        scanning=true;
        try{
            while(!active && !closing && !IsDisposed){
                var step=steps.Find(s=>!s.Reviewed && s.Scan==null);
                if(step==null)break;
                try{await BeginScan(step);}catch(Exception){ /* Flag for manual review. */ }
                if(closing || IsDisposed)return;
                int i=steps.IndexOf(step);
                if(i>=0)list.RefreshStep(i);
                State();
            }
        }finally{scanning=false;}
    }
    IntPtr Mouse(int code,IntPtr msg,IntPtr data){
        int m=msg.ToInt32();
        if(code>=0 && (m==513||m==516||m==519)){
            Point p=new Point(Marshal.ReadInt32(data),Marshal.ReadInt32(data,4));
            IntPtr w=WindowFromPoint(p);
            uint id;GetWindowThreadProcessId(w,out id);
            if(id!=pid){
                int token=generation;
                DateTime when=DateTime.Now;
                BeginInvoke((Action)delegate{if(token==generation && active)RecordClick(p,w,m,when);});
            }
        }
        return CallNextHookEx(hook,code,msg,data);
    }
    void RecordClick(Point p,IntPtr w,int m,DateTime when){
        try {
            var title=new StringBuilder(260);
            GetWindowText(GetAncestor(w,2),title,260);
            string action=m==513?"Left click":m==516?"Right click":"Middle click";
            var s=new Step{Label=when.ToString("HH:mm:ss")+"   "+action+"   "+title+" ("+p.X+", "+p.Y+")"};
            Rectangle r=Screen.FromPoint(p).Bounds;
            using(var bmp=new Bitmap(r.Width,r.Height)){
                using(var g=Graphics.FromImage(bmp)){
                    if(w!=IntPtr.Zero) g.CopyFromScreen(r.Location,Point.Empty,r.Size);
                    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    foreach(var c in new[]{Color.White,Color.Crimson})
                        using(var pen=new Pen(c,c==Color.White?8:4))g.DrawEllipse(pen,p.X-r.X-19,p.Y-r.Y-19,38,38);
                }
                using(var ms=new MemoryStream()){bmp.Save(ms,ImageFormat.Jpeg);s.Photo=ms.ToArray();}
            }
            steps.Add(s);size+=s.Photo.Length;dirty=true;
            list.SelectedIndex=list.Items.Add(s);State();
            if(size>=100*1024*1024){Stop();MessageBox.Show("Recording stopped at 100 MB. Save your report before starting again.");}
        } catch(Exception e){Stop();MessageBox.Show(e.Message,"Capture stopped");}
    }
    void EditStep(){
        var step=list.SelectedItem as Step;
        if(step==null || hook!=IntPtr.Zero)return;
        try {
            using(var editor=new Redactor(this,preview.Image,step.Label,BeginScan(step))){
                var choice=editor.ShowDialog(this);
                if(choice==DialogResult.Ignore){
                    step.Reviewed=true;
                    list.RefreshStep(list.SelectedIndex);
                    State();
                    return;
                }
                if(choice!=DialogResult.OK)return;
                byte[] result=editor.Render();
                if(result!=null){
                    size+=result.Length-step.Photo.Length;
                    step.Photo=result;
                    step.Mime="image/png";
                }
                step.Label=editor.Caption;
                step.Reviewed=editor.ScanFinished;
                if(result!=null)step.Scan=null;
                dirty=true;
                int index=list.SelectedIndex;
                list.SelectedIndex=-1;
                list.Items[index]=step;
                list.SelectedIndex=index;
                State();
            }
        } catch(Exception e){MessageBox.Show(this,e.Message,"Screenshot edit failed");}
    }
    void Delete(){
        int i=list.SelectedIndex;if(i<0)return;
        size-=steps[i].Photo.Length;steps.RemoveAt(i);list.Items.RemoveAt(i);
        list.SelectedIndex=Math.Min(i,steps.Count-1);dirty=steps.Count>0;State();
    }
    void Report(Stream stream,string fileName){
        string title="Instructions for '"+WebUtility.HtmlEncode(Path.GetFileNameWithoutExtension(fileName))+"'";
        using(var writer=new StreamWriter(stream,Encoding.UTF8)){
            writer.Write("<!doctype html><meta charset=utf-8><title>"+title+"</title><style>body{max-width:1100px;margin:4% auto;background:#171a20;color:white;font:16px Segoe UI,sans-serif}img{max-width:100%}section{break-inside:avoid;border-top:3px solid crimson;margin:2em 0}p{white-space:pre-wrap} @media print{body{background:white;color:black}}</style>");
            using(var logo=typeof(Recorder).Assembly.GetManifestResourceStream("logo.png"))using(var bytes=new MemoryStream()){
                logo.CopyTo(bytes);writer.Write("<img width=185 src='data:image/png;base64,"+Convert.ToBase64String(bytes.ToArray())+"'>");
            }
            writer.Write("<h1>"+title+"</h1>");
            if(description.Length>0)writer.Write("<p style='overflow-wrap:anywhere'>"+WebUtility.HtmlEncode(description)+"</p>");
            writer.Write("Exported "+DateTime.Now.ToString("yyyy-MM-dd HH:mm")+" &middot; "+steps.Count+" steps");
            int n=0;
            foreach(var s in steps){
                writer.Write("<section><h3>"+(++n)+". "+WebUtility.HtmlEncode(s.Label)+"</h3>");
                if(s.Typed.Length>0){
                    writer.Write("<p style='overflow-wrap:anywhere'>Type: "+WebUtility.HtmlEncode(s.Typed)+(s.Enter?" then press Enter":"")+"</p>");
                }else if(s.Enter)writer.Write("<p>Press Enter</p>");
                if(s.Note.Length>0)writer.Write("<p>"+WebUtility.HtmlEncode(s.Note)+"</p>");
                writer.Write("<img src='data:"+s.Mime+";base64,"+Convert.ToBase64String(s.Photo)+"'></section>");
            }
        }
    }
    string description="";
    bool AskDescription(string fileName){
        using(var dialog=new Form{
            Text="Instructions for '"+Path.GetFileNameWithoutExtension(fileName)+"'",
            Font=Font,BackColor=BackColor,ForeColor=ForeColor,Icon=Icon,
            StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,
            MinimizeBox=false,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,
            ClientSize=new Size(520,232),Padding=new Padding(16)}){
            var input=new TextBox{Dock=DockStyle.Fill,Multiline=true,AcceptsReturn=true,
                ScrollBars=ScrollBars.Vertical,BackColor=note.BackColor,ForeColor=note.ForeColor,Text=description};
            var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=54,
                FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(0,10,0,0)};
            var ok=new Button{Text="Save report",DialogResult=DialogResult.OK,FlatStyle=FlatStyle.Flat,
                BackColor=Color.FromArgb(188,34,52),ForeColor=Color.White,Size=new Size(130,36)};
            var cancel=new Button{Text="Cancel",DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat,Size=new Size(100,36)};
            actions.Controls.AddRange(new Control[]{ok,cancel});
            dialog.Controls.Add(input);
            dialog.Controls.Add(new Label{Text="Quick instruction or description (optional)",Dock=DockStyle.Top,Height=32});
            dialog.Controls.Add(actions);
            dialog.CancelButton=cancel;
            dialog.ActiveControl=input;
            if(dialog.ShowDialog(this)!=DialogResult.OK)return false;
            description=input.Text.Trim();
            return true;
        }
    }
    void Save(){
        using(var d=new SaveFileDialog{Filter="HTML report|*.html|ZIP archive|*.zip",FileName="Steps-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")}){
            if(d.ShowDialog(this)!=DialogResult.OK || !AskDescription(d.FileName))return;
            int review=steps.FindIndex(s=>s.Warning.Length>0);
            int text=steps.FindIndex(s=>Privacy.Sensitive(s.Label)||Privacy.Sensitive(s.Note)||Privacy.Sensitive(s.Typed));
            if(PrivacySettings.Unavailable || review>=0 || text>=0 || Privacy.Sensitive(description)){
                string warning=(PrivacySettings.Unavailable?"Personal list unavailable.\n":"")+(review>=0?"Some screenshots have suggestions, incomplete scans or unavailable scans.\n":"")+
                    (text>=0 || Privacy.Sensitive(description)?"Report text may contain sensitive information.\n":"");
                if(MessageBox.Show(this,warning+"Export as shown without further review?","Privacy review",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){
                    if(review>=0 || text>=0)list.SelectedIndex=review>=0?review:text;
                    return;
                }
            }
            try{
                using(var file=File.Create(d.FileName)){
                    if(d.FilterIndex==2)using(var zip=new ZipArchive(file,ZipArchiveMode.Create))Report(zip.CreateEntry("Steps.html").Open(),d.FileName);
                    else Report(file,d.FileName);
                }
                dirty=false;State();
            }catch(Exception e){MessageBox.Show(e.Message,"Save failed");}
        }
    }
    static void VerifyRedaction(string html,string original){
        if(!html.Contains("</h3><p style='overflow-wrap:anywhere'>Type: example.org?a=1&amp;b=2 then press Enter</p><p>&lt;test&gt;</p><img") || html.Contains("private-placeholder"))throw new Exception("Typing instruction mismatch");
        const string expected="Instructions for 'Setup &amp; Login.v2'";
        if(!html.Contains("<title>"+expected+"</title>") || !html.Contains("<h1>"+expected+"</h1>") || html.Contains(@"C:\Private"))throw new Exception("Report title mismatch");
        int intro=html.IndexOf("First &lt;step&gt; &amp; next");
        if(intro<html.IndexOf("</h1>") || intro>html.IndexOf("<section>"))throw new Exception("Report description missing or misplaced");
        const string marker="data:image/png;base64,";
        int start=html.LastIndexOf(marker,StringComparison.Ordinal)+marker.Length;
        if(start<marker.Length || html.Contains(original) || !html.Contains("&lt;test&gt;"))throw new Exception("Unsafe report");
        var bytes=Convert.FromBase64String(html.Substring(start,html.IndexOf("'",start)-start));
        using(var stream=new MemoryStream(bytes))
        using(var bmp=new Bitmap(stream)){
            for(int y=0;y<60;y++)for(int x=0;x<100;x++){
                bool covered=(x>=20 && x<60 && y>=10 && y<40) || (x>=90 && y>=50);
                if(bmp.GetPixel(x,y).ToArgb()!=(covered?Color.Black:Color.White).ToArgb())throw new Exception("Mask mismatch");
            }
        }
    }
    public static void Test(){
        using(var f=new Recorder()){
            PrivacySettings.Values=new string[0];
            if(!Privacy.Sensitive("user@example.com") || !Privacy.Sensitive("719-555-0123") ||
               !Privacy.Sensitive("123-45-6789") || !Privacy.Sensitive("4111 1111 1111 1111") ||
               !Privacy.Sensitive("Password: sample") || Privacy.Sensitive("Open settings"))throw new Exception("Privacy patterns");
            f.CreateControl();
            Redactor.TestSelection(f);
            PrivacySettings.Test();
            var saved=PrivacySettings.Values;
            try{
                PrivacySettings.Values=new[]{"Alex Example","555-1234"};
                if(!Privacy.Sensitive("alex example") || !Privacy.Sensitive("555 1234"))throw new Exception("Personal patterns");
            }finally{PrivacySettings.Values=saved;}
            f.Start();
            if(f.hook==IntPtr.Zero)throw new Exception();
            f.Toggle();
            f.Stop();
            f.RecordClick(Screen.PrimaryScreen.Bounds.Location,IntPtr.Zero,513,DateTime.Now);
            f.note.Text="<test>";
            f.typed.Text="private-placeholder";
            f.enter.Checked=true;
            f.ClearTyping();
            if(f.steps[0].Typed!="" || f.steps[0].Enter || f.typed.CanUndo)throw new Exception("Clear failed");
            f.typed.Text="example.org?a=1&b=2";
            f.enter.Checked=true;
            f.list.SelectedIndex=-1;
            f.list.SelectedIndex=0;
            if(!f.enter.Checked || f.typed.Text!="example.org?a=1&b=2")throw new Exception("Selection failed");
            string original=Convert.ToBase64String(f.steps[0].Photo);
            using(var sample=new Bitmap(100,60)){
                using(var graphics=Graphics.FromImage(sample))graphics.Clear(Color.White);
                var view=new Size(50,30);
                var first=Redactor.Map(new Point(30,20),new Point(10,5),view,sample.Size);
                var second=Redactor.Map(new Point(45,25),new Point(75,45),view,sample.Size);
                f.steps[0].Photo=Redactor.Flatten(sample,new[]{first,second});
                f.steps[0].Mime="image/png";
            }
            f.description="First <step> & next";
            var ms=new MemoryStream();f.Report(ms,@"C:\Private\Setup & Login.v2.html");
            VerifyRedaction(Encoding.UTF8.GetString(ms.ToArray()),original);
            if(!Encoding.UTF8.GetString(ms.ToArray()).Contains("&lt;test&gt;"))throw new Exception();
            var archive=new MemoryStream();
            using(var zip=new ZipArchive(archive,ZipArchiveMode.Create,true))f.Report(zip.CreateEntry("Steps.html").Open(),@"C:\Private\Setup & Login.v2.zip");
            archive.Position=0;
            using(var zip=new ZipArchive(archive,ZipArchiveMode.Read))using(var reader=new StreamReader(zip.GetEntry("Steps.html").Open()))VerifyRedaction(reader.ReadToEnd(),original);
            f.Delete();
            if(f.steps.Count!=0)throw new Exception();
        }
    }
}

