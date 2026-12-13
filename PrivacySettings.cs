using System;
using System.IO;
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
    internal static void LoadValues(){
        try{
            if(File.Exists(FileName))Values=Parse(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(FileName),null,DataProtectionScope.CurrentUser)));
        }catch(Exception){Unavailable=true;}
    }
    public PrivacySettings(Form owner){
        Text="Privacy settings";
        StartPosition=FormStartPosition.CenterParent;
        Font=owner.Font; Icon=owner.Icon; BackColor=owner.BackColor; ForeColor=owner.ForeColor;
        Padding=new Padding(18);
        ClientSize=new Size(610,465);
        MinimumSize=new Size(550,440);
        var input=new TextBox{Dock=DockStyle.Fill,Multiline=true,AcceptsReturn=true,ScrollBars=ScrollBars.Vertical,
            BackColor=BackColor,ForeColor=ForeColor,Lines=Values,AccessibleName="Private text, one entry per line"};
        var header=new Label{Dock=DockStyle.Top,Height=116,Text="Personal redaction list\r\n\r\nEnter one name, phone number, email, address or other phrase per line.\r\nExamples:  Alex Example  /  (719) 555-0123  /  alex@example.org\r\nCommon sensitive patterns are checked automatically."};
        var help=new Label{Dock=DockStyle.Bottom,Height=76,TextAlign=ContentAlignment.MiddleLeft,
            Text="Your list is encrypted for this Windows account. Suggestions require your approval. Delete a line to stop matching it. Saving rescans existing screenshots."};
        var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=52,FlowDirection=FlowDirection.RightToLeft};
        var save=new Button{Text="Save and rescan",FlatStyle=FlatStyle.Flat,Width=158,Height=38};
        var cancel=new Button{Text="Cancel",FlatStyle=FlatStyle.Flat,Width=95,Height=38,DialogResult=DialogResult.Cancel};
        actions.Controls.AddRange(new Control[]{save,cancel});
        Controls.Add(input);Controls.Add(header);Controls.Add(help);Controls.Add(actions);
        CancelButton=cancel;
        if(Unavailable){save.Enabled=false;help.Text="The saved list could not be decrypted. Check your Windows account before editing.";}
        save.Click+=delegate{
            try{
                var entries=Parse(input.Text);
                Directory.CreateDirectory(Distribution.Root);
                var data=ProtectedData.Protect(Encoding.UTF8.GetBytes(string.Join("\n",entries)),null,DataProtectionScope.CurrentUser);
                var temp=FileName+"."+Guid.NewGuid().ToString("N");
                File.WriteAllBytes(temp,data);
                if(File.Exists(FileName))File.Replace(temp,FileName,null);else File.Move(temp,FileName);
                Values=entries;
                DialogResult=DialogResult.OK;
            }catch(Exception ex){MessageBox.Show(this,ex.Message,"Could not save privacy settings");}
        };
    }
}
