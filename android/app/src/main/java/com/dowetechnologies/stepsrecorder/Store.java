package com.dowetechnologies.stepsrecorder;
import android.content.*;
import android.graphics.*;
import org.json.*;
import java.io.*;
import java.nio.charset.StandardCharsets;
import java.util.*;
import java.util.regex.Pattern;

final class Store {
  static File root(Context c){File d=new File(c.getFilesDir(),"recordings");d.mkdirs();return d;}
  static File create(Context c,String title,String note) throws Exception {
    File d=new File(root(c),System.currentTimeMillis()+"-"+UUID.randomUUID());d.mkdirs();
    JSONObject o=new JSONObject();o.put("title",title);o.put("note",note);o.put("steps",new JSONArray());save(d,o);return d;
  }
  static JSONObject read(File d) throws Exception {return new JSONObject(new String(java.nio.file.Files.readAllBytes(new File(d,"session.json").toPath()),StandardCharsets.UTF_8));}
  static synchronized void save(File d,JSONObject o) throws Exception {
    android.util.AtomicFile f=new android.util.AtomicFile(new File(d,"session.json"));FileOutputStream out=f.startWrite();
    try {out.write(o.toString().getBytes(StandardCharsets.UTF_8));f.finishWrite(out);}catch(Exception e){f.failWrite(out);throw e;}
  }
  static synchronized void add(File d,String action,String app,Bitmap bmp,boolean scanOk) throws Exception {
    JSONObject o=read(d);JSONArray a=o.getJSONArray("steps");String name="";
    if(bmp!=null){name=UUID.randomUUID()+".jpg";writeImage(new File(d,name),bmp);}
    JSONObject s=new JSONObject();s.put("action",action);s.put("app",app);s.put("time",System.currentTimeMillis());s.put("image",name);s.put("type","");s.put("note","");s.put("reviewed",false);s.put("scan",scanOk);a.put(s);save(d,o);
  }
  static void writeImage(File f,Bitmap b)throws Exception {try(FileOutputStream o=new FileOutputStream(f)){if(!b.compress(Bitmap.CompressFormat.JPEG,88,o))throw new IOException("Image save failed");}}
  static boolean sensitive(Context c,String s){
    if(s==null)return false;
    if(Pattern.compile("(?i)[A-Z0-9._%+-]+@[A-Z0-9.-]+\\.[A-Z]{2,}|\\b(?:\\+?1[-. ]?)?(?:\\(\\d{3}\\)|\\d{3})[-. ]?\\d{3}[-. ]?\\d{4}\\b|\\b\\d{3}-\\d{2}-\\d{4}\\b|\\b(?:\\d[ -]?){13,19}\\b|(?i)(password|passcode|api.?key|secret|token)\\s*[:=]").matcher(s).find())return true;
    for(String key:new String[]{"names","phones","emails","addresses","other"})for(String x:c.getSharedPreferences("privacy",0).getString(key,"").split("\\r?\\n"))if(!x.trim().isEmpty()&&s.toLowerCase(Locale.ROOT).contains(x.trim().toLowerCase(Locale.ROOT)))return true;
    return false;
  }
  static String esc(String s){return s.replace("&","&amp;").replace("<","&lt;").replace(">","&gt;").replace("\"","&quot;");}
  static String html(File d)throws Exception {
    JSONObject o=read(d);StringBuilder h=new StringBuilder("<!doctype html><meta charset='utf-8'><meta name='viewport' content='width=device-width'><style>body{font:16px system-ui;max-width:900px;margin:36px auto;padding:16px;color:#20242b}img{max-width:100%;height:auto;max-height:850px}section{border-top:1px solid #ddd;padding:20px 0;break-inside:avoid}h1{color:#a31d30}p{white-space:pre-wrap}@media print{body{margin:0}}</style>");
    h.append("<h1>Instructions for ").append(esc(o.optString("title"))).append("</h1><p>").append(esc(o.optString("note"))).append("</p>");
    JSONArray a=o.getJSONArray("steps");for(int i=0;i<a.length();i++){JSONObject s=a.getJSONObject(i);h.append("<section><h2>").append(i+1).append(". ").append(esc(s.optString("action")+" — "+s.optString("app"))).append("</h2><p>").append(esc(java.text.DateFormat.getDateTimeInstance().format(new Date(s.optLong("time"))))).append("</p>");
      if(!s.optString("type").isEmpty())h.append("<p>Type: ").append(esc(s.optString("type"))).append("</p>");
      h.append("<p>").append(esc(s.optString("note"))).append("</p>");String n=s.optString("image");if(!n.isEmpty())h.append("<img alt='Step screenshot' src='data:image/jpeg;base64,").append(android.util.Base64.encodeToString(java.nio.file.Files.readAllBytes(new File(d,n).toPath()),android.util.Base64.NO_WRAP)).append("'>");h.append("</section>");
    }return h.toString();
  }
}
