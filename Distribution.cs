using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Net.Http;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Reflection;
using System.Runtime.InteropServices;

[assembly:AssemblyCompany("Dowe Technologies LLC")]
[assembly:AssemblyProduct("Dowe Steps Recorder")]
static class Distribution {
    public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Dowe Technologies","Steps Recorder");
    internal static readonly Version Current = Assembly.GetExecutingAssembly().GetName().Version;
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread] static int Main(string[] args) {
        try {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            if(Array.IndexOf(args,"--test")>=0) { Recorder.Test(); return 0; }
            bool staging=Array.IndexOf(args,"--test-install")>=0;
            if(staging || Path.GetFileName(Application.ExecutablePath).StartsWith("StepsRecorderSetup",StringComparison.OrdinalIgnoreCase)) {
                string dir=Path.Combine(staging ? Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")) : Root,Current.ToString());
                Directory.CreateDirectory(dir);
                string app=Path.Combine(dir,"StepsRecorder.exe");
                if(!File.Exists(app) || Hash(File.ReadAllBytes(app))!=Hash(File.ReadAllBytes(Application.ExecutablePath)))
                    File.Copy(Application.ExecutablePath,app,true);
                dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                foreach(var folder in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.DesktopDirectory}) {
                    dynamic link=shell.CreateShortcut(Path.Combine(staging ? dir : Environment.GetFolderPath(folder),"Dowe Steps Recorder.lnk"));
                    link.TargetPath=app;
                    link.WorkingDirectory=dir;
                    link.Save();
                }
                if(staging) {
                    string shortcut=Path.Combine(dir,"Dowe Steps Recorder.lnk");
                    if(!File.Exists((string)shell.CreateShortcut(shortcut).TargetPath) || Hash(File.ReadAllBytes((string)shell.CreateShortcut(shortcut).TargetPath))!=Hash(File.ReadAllBytes(app)) || !File.Exists(app))throw new Exception("shortcut failed");
                    File.Delete(shortcut);
                    File.Delete(app);
                    Directory.Delete(dir);
                    Directory.Delete(Path.GetDirectoryName(dir));
                } else Process.Start(app);
            } else Application.Run(new Recorder());
            return 0;
        } catch(Exception e) {
            if(args.Length>0)File.WriteAllText(Path.Combine(Application.StartupPath,"error.log"),e.ToString());
            if(args.Length==0) MessageBox.Show(e.Message,"Steps Recorder");
            return 1;
        }
    }
    static string Hash(byte[] bytes) {
        using(var h=SHA256.Create()) return "sha256:"+BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
    }
    static HttpClient UpdateClient() {
        // Legacy .NET Framework defaults here only enable SSL 3 and TLS 1.0.
        System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
        var client=new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("DoweStepsRecorder/"+Current);
        client.Timeout=TimeSpan.FromSeconds(60);
        client.MaxResponseContentBufferSize=32000000;
        return client;
    }
    public static async void Check(Recorder owner,bool manual) {
        const string repo="mrjohndowe/stepsRecorder";
        try {
            using(var client=UpdateClient()) {
                var response=await client.GetAsync("https://api.github.com/repos/"+repo+"/releases/latest");
                if(response.StatusCode==System.Net.HttpStatusCode.NotFound){
                    if(manual && !owner.IsDisposed) MessageBox.Show(owner,"No published releases yet.");
                    return;
                }
                response.EnsureSuccessStatusCode();
                string json=await response.Content.ReadAsStringAsync();
                dynamic release=new JavaScriptSerializer().DeserializeObject(json);
                Version next=new Version(((string)release["tag_name"]).TrimStart('v'));
                if(owner.IsDisposed || owner.Busy) return;
                if(next<=Current) {
                    if(manual) MessageBox.Show(owner,"You're up to date.");
                    return;
                }
                foreach(dynamic item in release["assets"]) {
                    if(item["name"]!="StepsRecorderSetup.exe") continue;
                    string url=item["browser_download_url"];
                    if(!url.StartsWith("https://github.com/"+repo+"/releases/download/",StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
                    byte[] data=await client.GetByteArrayAsync(url);
                    if(Hash(data)!=item["digest"]) throw new InvalidDataException("Update checksum failed.");
                    if(owner.IsDisposed || owner.Busy) return;
                    if(MessageBox.Show(owner,"Install version "+next+" and restart?","Update ready",MessageBoxButtons.YesNo)!=DialogResult.Yes) return;
                    string folder=Path.Combine(Root,Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(folder);
                    string file=Path.Combine(folder,"StepsRecorderSetup.exe");
                    File.WriteAllBytes(file,data);
                    if(new Version(FileVersionInfo.GetVersionInfo(file).FileVersion)!=next)
                        throw new InvalidDataException("Installer version does not match release.");
                    Process.Start(file);
                    owner.Close();
                    return;
                }
                throw new InvalidDataException("Release has no installer.");
            }
        } catch(Exception e) { if(manual && !owner.IsDisposed) MessageBox.Show(owner,e.GetBaseException().Message+"\r\n\r\nManual download: https://github.com/"+repo+"/releases/latest","Update unavailable"); }
    }
}
