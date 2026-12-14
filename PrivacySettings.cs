using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

sealed class PrivacySettings : Form {
    static readonly string FileName=Path.Combine(Distribution.Root,"privacy.dat");
    internal static string[] Values=new string[0];
    internal static bool Unavailable;
    static string[] Parse(string input){
        return Array.FindAll(Array.ConvertAll(input.Split('\n'),s=>s.Trim()),s=>s.Length>0);
    }
    static readonly string[] Labels={"Names","Phone numbers","Email addresses","Street addresses","Other private text"};
    static string[] fields=new string[Labels.Length];
    const string Prefix="\0DowePrivacy2\n";
    static string[] Decode(string data){
        if(data.StartsWith(Prefix,StringComparison.Ordinal)){
            var result=new JavaScriptSerializer().Deserialize<string[]>(data.Substring(Prefix.Length));
            if(result==null || result.Length!=Labels.Length)throw new InvalidDataException();
            return result;
        }
        // Preserve uncategorized entries rather than guessing whether a phrase is a name.
        var legacy=new string[Labels.Length];
        legacy[4]=string.Join(Environment.NewLine,Parse(data));
        return legacy;
    }
    static string Encode(string[] groups){
        return Prefix+new JavaScriptSerializer().Serialize(groups);
    }
    static string[] Entries(string[] groups){
        return Parse(string.Join("\n",groups)).Distinct(StringComparer.Ordinal).ToArray();
    }
    internal static void Test(){
        var legacy=Decode("Alex Example\n555-1234");
        if(Entries(legacy).Length!=2 || !legacy[4].Contains("Alex Example"))throw new Exception("Legacy list lost");
        var sample=new[]{"Alex\r\nSam","555-1234","alex@example.com","123 Main St","  private  \r\n\r\nAlex"};
        var restored=Decode(Encode(sample));
        if(!sample.SequenceEqual(restored) || Entries(restored).Length!=6 || !Entries(restored).Contains("private"))
            throw new Exception("Privacy fields did not round trip");
    }
    internal static void LoadValues(){
        try{
            if(File.Exists(FileName)){
                fields=Decode(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(FileName),null,DataProtectionScope.CurrentUser)));
                Values=Entries(fields);
            }
        }catch(Exception){Unavailable=true;}
    }
    public PrivacySettings(Form owner){
        Text="Privacy settings";
        StartPosition=FormStartPosition.CenterParent;
        Font=owner.Font; Icon=owner.Icon; BackColor=owner.BackColor; ForeColor=owner.ForeColor;
        Padding=new Padding(18);
        ClientSize=new Size(680,575);
        MinimumSize=new Size(540,440);
        var grid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=Labels.Length,AutoScroll=true};
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        var inputs=new TextBox[Labels.Length];
        for(int i=0;i<Labels.Length;i++){
            grid.RowStyles.Add(new RowStyle(SizeType.Percent,100f/Labels.Length));
            var label=new Label{Text=Labels[i],AutoSize=true,Margin=new Padding(0,11,14,0)};
            inputs[i]=new TextBox{
                Dock=DockStyle.Fill,Multiline=true,AcceptsReturn=true,WordWrap=false,
                ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.FixedSingle,
                BackColor=BackColor.GetBrightness()<0.5f?Color.FromArgb(38,44,55):Color.White,
                ForeColor=ForeColor,Text=fields[i]??"",AccessibleName=Labels[i],
                Margin=new Padding(0,5,0,5),TabIndex=i
            };
            grid.Controls.Add(label,0,i);
            grid.Controls.Add(inputs[i],1,i);
        }
        var header=new Label{Dock=DockStyle.Top,Height=48,
            Text="Enter one value per line in each box. Leave unused boxes blank."};
        var help=new Label{Dock=DockStyle.Bottom,Height=72,TextAlign=ContentAlignment.MiddleLeft,
            Text="Saved entries are encrypted for this Windows account. Common patterns are also detected automatically. You choose which suggestions to apply."};
        var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=52,FlowDirection=FlowDirection.RightToLeft};
        var save=new Button{Text="Save and rescan",FlatStyle=FlatStyle.Flat,Width=158,Height=38};
        var cancel=new Button{Text="Cancel",FlatStyle=FlatStyle.Flat,Width=95,Height=38,DialogResult=DialogResult.Cancel};
        actions.Controls.AddRange(new Control[]{save,cancel});
        Controls.Add(grid);Controls.Add(header);Controls.Add(help);Controls.Add(actions);
        CancelButton=cancel;
        if(Unavailable){save.Enabled=false;help.Text="The saved list could not be decrypted. Check your Windows account before editing.";}
        save.Click+=delegate{
            try{
                var groups=inputs.Select(input=>string.Join(Environment.NewLine,Parse(input.Text))).ToArray();
                Directory.CreateDirectory(Distribution.Root);
                var data=ProtectedData.Protect(Encoding.UTF8.GetBytes(Encode(groups)),null,DataProtectionScope.CurrentUser);
                var temp=FileName+"."+Guid.NewGuid().ToString("N");
                File.WriteAllBytes(temp,data);
                if(File.Exists(FileName))File.Replace(temp,FileName,null);else File.Move(temp,FileName);
                fields=groups;
                Values=Entries(groups);
                DialogResult=DialogResult.OK;
            }catch(Exception ex){MessageBox.Show(this,ex.Message,"Could not save privacy settings");}
        };
    }
}
