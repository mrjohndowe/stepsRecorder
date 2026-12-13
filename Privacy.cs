using System;
using System.Drawing;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

sealed class Suggestion {
    public Rectangle Bounds;
    public string Kind;
    public override string ToString(){return Kind;}
}

static class Privacy {
    static readonly Regex Pattern=new Regex(
        @"(?<Email>[\w.+-]+\s*@\s*[\w.-]+(?:\s*\.\s*[\w-]+)+)"+
        @"|(?<SSN>\b\d{3}\s*-\s*\d{2}\s*-\s*\d{4}\b)"+
        @"|(?<Card>\b(?:\d[ -]?){12,18}\d\b)"+
        @"|(?<Phone>(?:\+?1[ .-]*)?\(?\d{3}\)?[ .-]*\d{3}[ .-]*\d{4}\b)"+
        @"|(?<Secret>\b(?:password|passcode|pin|api[ _-]?key|token|verification code|account number|ssn)\s*[:=]?\s+\S+|\b(?:password|token|api_key)=\S+|[\u2022\u25CF*]{4,})",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(250));

    static IEnumerable<Tuple<int,int,string>> Matches(string text,string[] entries){
        foreach(Match match in Pattern.Matches(text)){
            foreach(string name in Pattern.GetGroupNames())
                if(name!="0" && match.Groups[name].Success)yield return Tuple.Create(match.Index,match.Length,name);
        }
        foreach(var value in entries){
            bool number=Regex.IsMatch(value,@"^[\d\s()+.-]+$") && Regex.Replace(value,@"\D","").Length>=7;
            var key=new StringBuilder();
            foreach(char c in value){
                if(number?!char.IsDigit(c):char.IsWhiteSpace(c))continue;
                if(key.Length>0)key.Append(number?@"[\s()+.-]*":@"\s*");
                key.Append(Regex.Escape(c.ToString()));
            }
            if(key.Length==0)continue;
            var custom=new Regex(key.ToString(),RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(200));
            foreach(Match m in custom.Matches(text))yield return Tuple.Create(m.Index,m.Length,"Personal");
        }
    }
    internal static bool Sensitive(string text){
        try{foreach(var hit in Matches(text??"",PrivacySettings.Values))return true;}
        catch(RegexMatchTimeoutException){return true;}
        return false;
    }
    internal static async Task<List<Suggestion>> Scan(byte[] data){
        var entries=PrivacySettings.Values;
        var engine=OcrEngine.TryCreateFromUserProfileLanguages();
        if(engine==null)throw new InvalidOperationException("No OCR language available.");
        var hits=new List<Suggestion>();
        using(var input=new InMemoryRandomAccessStream()){
            using(var writer=new DataWriter(input)){
                writer.WriteBytes(data);
                await writer.StoreAsync().AsTask();
                writer.DetachStream();
            }
            input.Seek(0);
            var decoder=await BitmapDecoder.CreateAsync(input).AsTask();
            using(var bitmap=await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore).AsTask()){
                var result=await engine.RecognizeAsync(bitmap).AsTask();
                foreach(var line in result.Lines){
                    var text=new StringBuilder();
                    var starts=new List<int>();
                    foreach(var word in line.Words){
                        if(text.Length>0)text.Append(' ');
                        starts.Add(text.Length);
                        text.Append(word.Text);
                    }
                    foreach(var match in Matches(text.ToString(),entries)){
                        Rectangle area=Rectangle.Empty;
                        for(int i=0;i<starts.Count;i++){
                            var word=line.Words[i];
                            if(starts[i]>=match.Item1+match.Item2 || starts[i]+word.Text.Length<=match.Item1)continue;
                            var b=word.BoundingRect;
                            var r=Rectangle.FromLTRB((int)b.X,(int)b.Y,(int)Math.Ceiling(b.Right),(int)Math.Ceiling(b.Bottom));
                            area=area.IsEmpty?r:Rectangle.Union(area,r);
                        }
                        if(area.IsEmpty)continue;
                        area.Inflate(6,5);
                        area.Intersect(new Rectangle(0,0,bitmap.PixelWidth,bitmap.PixelHeight));
                        if(!hits.Exists(h=>h.Bounds==area))hits.Add(new Suggestion{Bounds=area,Kind=(hits.Count+1)+". "+match.Item3});
                    }
                }
            }
        }
        return hits;
    }
}
