package com.dowetechnologies.stepsrecorder;
import android.app.*;
import android.os.*;
import android.content.*;
import android.graphics.*;
import android.net.Uri;
import android.provider.Settings;
import android.view.*;
import android.widget.*;
import org.json.*;
import java.io.*;
import java.util.*;
import java.util.zip.*;
import java.nio.charset.StandardCharsets;

public class MainActivity extends Activity {
  LinearLayout content; File selected,exportFile; String exportKind; int red=0xffc31d30;
  @Override public void onCreate(Bundle b){super.onCreate(b);getWindow().setStatusBarColor(0xff121419);getWindow().setNavigationBarColor(0xff121419);getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);home();}
  @Override public void onResume(){super.onResume();if(selected==null)home();}
  @Override public void onBackPressed(){selected=null;home();}
  int dp(int x){return (int)(x*getResources().getDisplayMetrics().density);}
  void layout(){ScrollView scroll=new ScrollView(this);scroll.setFillViewport(true);content=new LinearLayout(this);content.setOrientation(LinearLayout.VERTICAL);content.setPadding(dp(20),dp(20),dp(20),dp(30));content.setBackgroundColor(0xff171a20);scroll.addView(content);setContentView(scroll);}
  TextView text(String s,int size){TextView t=new TextView(this);t.setText(s);t.setTextColor(0xffeeeeee);t.setTextSize(size);t.setPadding(0,dp(6),0,dp(6));return t;}
  void label(String s,int size){content.addView(text(s,size));}
  Button btn(String s,Runnable r){Button b=new Button(this);b.setText(s);b.setAllCaps(false);b.setOnClickListener(v->r.run());content.addView(b,new LinearLayout.LayoutParams(-1,-2));return b;}
  EditText input(String hint,String value){EditText e=new EditText(this);e.setHint(hint);e.setText(value);e.setTextColor(-1);e.setHintTextColor(0xffaeb4be);e.setInputType(android.text.InputType.TYPE_CLASS_TEXT|android.text.InputType.TYPE_TEXT_FLAG_MULTI_LINE);return e;}
  void err(Exception e){Toast.makeText(this,"Error: "+e.getMessage(),Toast.LENGTH_LONG).show();}
  void home(){selected=null;layout();label("Dowe Steps Recorder",28);label("Create illustrated instructions from your Android screen.",15);
    RecorderService r=RecorderService.instance;
    if(r!=null&&RecorderService.active!=null){label(RecorderService.paused?"â— Recording paused":"â— Recording in progress",18);btn(RecorderService.paused?"Resume":"Pause",()->{r.toggle();home();});btn("Stop and review",()->{File d=RecorderService.active;r.stopSession();session(d);});}
    else{Button start=btn("Start new recording",this::newSession);start.setBackgroundTintList(android.content.res.ColorStateList.valueOf(red));}
    if(r==null)btn("Enable recording accessibility permission",()->startActivity(new Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS)));
    btn("Privacy settings",this::privacy);
    label("Saved recordings",21);File[] list=Store.root(this).listFiles(File::isDirectory);if(list==null||list.length==0){label("No recordings yet.",15);return;}Arrays.sort(list,Comparator.comparing(File::getName).reversed());
    for(File d:list)try{JSONObject o=Store.read(d);btn(o.optString("title")+"  â€¢  "+o.getJSONArray("steps").length()+" steps",()->session(d));}catch(Exception ignored){}
  }
  void newSession(){
    if(RecorderService.instance==null){new AlertDialog.Builder(this).setTitle("Enable recording").setMessage("Android requires accessibility permission to capture screenshots during a recording. Dowe records only while you start a session. It does not collect keyboard input.").setPositiveButton("Open settings",(d,w)->startActivity(new Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS))).setNegativeButton("Cancel",null).show();return;}
    if(Build.VERSION.SDK_INT>=33&&checkSelfPermission(android.Manifest.permission.POST_NOTIFICATIONS)!=android.content.pm.PackageManager.PERMISSION_GRANTED){requestPermissions(new String[]{android.Manifest.permission.POST_NOTIFICATIONS},12);return;}
    LinearLayout box=new LinearLayout(this);box.setOrientation(LinearLayout.VERTICAL);box.setPadding(dp(20),0,dp(20),0);
    EditText title=input("Recording title","");EditText note=input("Quick instruction or description","");box.addView(title);box.addView(note);
    new AlertDialog.Builder(this).setTitle("Start screen recording").setView(box).setMessage("Screenshots may contain personal information. Pause on sensitive screens; review every image before sharing.").setNegativeButton("Cancel",null).setPositiveButton("Start",(a,b)->{try{
      String t=title.getText().toString().trim();if(t.isEmpty())t="Recording "+java.text.DateFormat.getDateTimeInstance().format(new Date());
      File d=Store.create(this,t,note.getText().toString());RecorderService r=RecorderService.instance;if(r==null||!r.startSession(d)){Toast.makeText(this,"Enable recording notifications first",Toast.LENGTH_LONG).show();return;}home();moveTaskToBack(true);
    }catch(Exception e){err(e);}}).show();
  }
  void privacy(){layout();label("Privacy settings",26);label("One private value per line. Matching screenshot text is covered locally. OCR may miss details.",15);
    android.content.SharedPreferences p=getSharedPreferences("privacy",0);String[] keys={"names","phones","emails","addresses","other"};String[] names={"Names","Phone numbers","Email addresses","Street addresses","Other private text"};EditText[] edits=new EditText[keys.length];
    for(int i=0;i<keys.length;i++){label(names[i],16);edits[i]=input("One value per line",p.getString(keys[i],""));edits[i].setMinLines(2);content.addView(edits[i]);}btn("Save settings",()->{android.content.SharedPreferences.Editor ed=p.edit();for(int i=0;i<keys.length;i++)ed.putString(keys[i],edits[i].getText().toString());ed.apply();home();});btn("Cancel",this::home);
  }
  void session(File d){if(d==null){home();return;}if(RecorderService.active!=null){Toast.makeText(this,"Stop recording before editing",Toast.LENGTH_SHORT).show();return;}selected=d;layout();
    try{JSONObject o=Store.read(d);JSONArray a=o.getJSONArray("steps");label(o.optString("title"),26);label(o.optString("note"),15);btn("Edit title and description",()->editMeta(d,o));label(a.length()+" steps â€” review every screenshot before export",16);
      for(int i=0;i<a.length();i++){JSONObject s=a.getJSONObject(i);int index=i;btn((i+1)+". "+s.optString("action")+" â€” "+s.optString("app")+(s.optBoolean("reviewed")?"  âœ“":"  â€¢ Review"),()->step(d,index));}
      btn("Export HTML",()->export(d,"html"));btn("Export Markdown + images (ZIP)",()->export(d,"zip"));btn("Print / Save PDF",()->print(d));btn("Back to recordings",this::home);
    }catch(Exception e){err(e);home();}
  }
  void editMeta(File d,JSONObject o){LinearLayout box=new LinearLayout(this);box.setOrientation(LinearLayout.VERTICAL);EditText title=input("Title",o.optString("title")),note=input("Description",o.optString("note"));box.addView(title);box.addView(note);new AlertDialog.Builder(this).setTitle("Edit recording").setView(box).setNegativeButton("Cancel",null).setPositiveButton("Save",(x,y)->{try{o.put("title",title.getText());o.put("note",note.getText());Store.save(d,o);session(d);}catch(Exception e){err(e);}}).show();}
  void step(File d,int index){layout();try{JSONObject o=Store.read(d);JSONArray a=o.getJSONArray("steps");JSONObject s=a.getJSONObject(index);label("Step "+(index+1),26);label(s.optString("action")+" â€” "+s.optString("app"),16);String name=s.optString("image");
    if(name.isEmpty())label("Screenshot unavailable or protected.",15);
    else{if(!s.optBoolean("scan"))label("Automatic redaction unavailable; inspect carefully.",15);else label("Automatic redaction attempted. Review manually.",15);ImageView img=new ImageView(this);img.setAdjustViewBounds(true);img.setImageBitmap(BitmapFactory.decodeFile(new File(d,name).getPath()));content.addView(img,new LinearLayout.LayoutParams(-1,-2));btn("Cover private information",()->redact(d,index,name));}
    EditText action=input("Step title",s.optString("action")),type=input("Optional typing instruction",s.optString("type")),note=input("Step comment",s.optString("note"));content.addView(action);content.addView(type);content.addView(note);
    btn("Save and mark reviewed",()->{try{if(Store.sensitive(this,action.getText().toString()+" "+type.getText()+" "+note.getText())){new AlertDialog.Builder(this).setTitle("Potential private text").setMessage("Remove private text or replace it with a placeholder before saving.").setPositiveButton("OK",null).show();return;}s.put("action",action.getText().toString());s.put("type",type.getText().toString());s.put("note",note.getText().toString());s.put("reviewed",true);Store.save(d,o);session(d);}catch(Exception e){err(e);}});
    if(index>0)btn("Move step up",()->{try{JSONObject previous=a.getJSONObject(index-1);a.put(index-1,s);a.put(index,previous);Store.save(d,o);session(d);}catch(Exception e){err(e);}});
    if(index<a.length()-1)btn("Move step down",()->{try{JSONObject next=a.getJSONObject(index+1);a.put(index+1,s);a.put(index,next);Store.save(d,o);session(d);}catch(Exception e){err(e);}});
    btn("Delete step",()->new AlertDialog.Builder(this).setTitle("Delete this step?").setNegativeButton("Cancel",null).setPositiveButton("Delete",(x,y)->{try{a.remove(index);Store.save(d,o);if(!name.isEmpty())new File(d,name).delete();session(d);}catch(Exception e){err(e);}}).show());btn("Back",()->session(d));
  }catch(Exception e){err(e);}}
  void redact(File d,int index,String name){try{Bitmap b=BitmapFactory.decodeFile(new File(d,name).getPath()).copy(Bitmap.Config.ARGB_8888,true);layout();label("Cover private information",24);label("Drag boxes over sensitive areas. Changes are permanent after Apply.",15);RedactView rv=new RedactView(b);content.addView(rv,new LinearLayout.LayoutParams(-1,dp(470)));btn("Undo box",()->{if(!rv.boxes.isEmpty()){rv.boxes.remove(rv.boxes.size()-1);rv.invalidate();}});btn("Apply permanently",()->{try{Canvas c=new Canvas(b);Paint p=new Paint();p.setColor(Color.BLACK);for(RectF r:rv.boxes)c.drawRect(r,p);File target=new File(d,name);File tmp=File.createTempFile("redact-",".jpg",d);Store.writeImage(tmp,b);java.nio.file.Files.move(tmp.toPath(),target.toPath(),java.nio.file.StandardCopyOption.REPLACE_EXISTING);step(d,index);}catch(Exception e){err(e);}});btn("Cancel",()->step(d,index));}catch(Exception e){err(e);}}
  class RedactView extends View {Bitmap b;ArrayList<RectF> boxes=new ArrayList<>();RectF current;float scale,ox,oy,sx,sy;Paint p=new Paint();RedactView(Bitmap bitmap){super(MainActivity.this);b=bitmap;}
    protected void onDraw(Canvas c){super.onDraw(c);scale=Math.min((float)getWidth()/b.getWidth(),(float)getHeight()/b.getHeight());ox=(getWidth()-b.getWidth()*scale)/2;oy=(getHeight()-b.getHeight()*scale)/2;c.save();c.translate(ox,oy);c.scale(scale,scale);c.drawBitmap(b,0,0,null);p.setColor(Color.BLACK);for(RectF r:boxes)c.drawRect(r,p);if(current!=null)c.drawRect(current,p);c.restore();}
    @Override public boolean performClick(){super.performClick();return true;} public boolean onTouchEvent(MotionEvent e){if(scale<=0)return false;float x=Math.max(0,Math.min(b.getWidth(),(e.getX()-ox)/scale)),y=Math.max(0,Math.min(b.getHeight(),(e.getY()-oy)/scale));if(e.getAction()==MotionEvent.ACTION_DOWN){getParent().requestDisallowInterceptTouchEvent(true);sx=x;sy=y;current=new RectF(x,y,x,y);}else if(e.getAction()==MotionEvent.ACTION_MOVE){current=new RectF(Math.min(x,sx),Math.min(y,sy),Math.max(x,sx),Math.max(y,sy));}else if(e.getAction()==MotionEvent.ACTION_UP){if(current!=null&&current.width()>1&&current.height()>1)boxes.add(current);current=null;performClick();getParent().requestDisallowInterceptTouchEvent(false);}else if(e.getAction()==MotionEvent.ACTION_CANCEL){current=null;getParent().requestDisallowInterceptTouchEvent(false);}invalidate();return true;}
  }
  boolean ready(File d)throws Exception{JSONObject o=Store.read(d);if(Store.sensitive(this,o.optString("title")+" "+o.optString("note"))){Toast.makeText(this,"Review private text in title or description.",Toast.LENGTH_LONG).show();return false;}JSONArray a=o.getJSONArray("steps");for(int i=0;i<a.length();i++)if(!a.getJSONObject(i).optBoolean("reviewed")){Toast.makeText(this,"Review all steps before exporting.",Toast.LENGTH_LONG).show();return false;}return true;}
  void export(File d,String kind){try{if(!ready(d))return;exportFile=d;exportKind=kind;Intent i=new Intent(Intent.ACTION_CREATE_DOCUMENT).setType(kind.equals("html")?"text/html":"application/zip").addCategory(Intent.CATEGORY_OPENABLE).putExtra(Intent.EXTRA_TITLE,"Steps."+kind);startActivityForResult(i,77);}catch(Exception e){err(e);}}
  @Override protected void onActivityResult(int request,int result,Intent data){super.onActivityResult(request,result,data);if(request!=77||result!=RESULT_OK||data==null||exportFile==null)return;try(OutputStream out=getContentResolver().openOutputStream(data.getData())){if("html".equals(exportKind))out.write(Store.html(exportFile).getBytes(StandardCharsets.UTF_8));else writeZip(exportFile,out);Toast.makeText(this,"Export saved",Toast.LENGTH_SHORT).show();}catch(Exception e){err(e);}}
  void writeZip(File d,OutputStream out)throws Exception{JSONObject o=Store.read(d);JSONArray a=o.getJSONArray("steps");StringBuilder md=new StringBuilder("# Instructions for "+o.optString("title")+"\n\n"+o.optString("note")+"\n\n");try(ZipOutputStream z=new ZipOutputStream(out)){for(int i=0;i<a.length();i++){JSONObject s=a.getJSONObject(i);md.append("## ").append(i+1).append(". ").append(s.optString("action")).append(" â€” ").append(s.optString("app")).append("\n\n");if(!s.optString("type").isEmpty())md.append("Type: ").append(s.optString("type")).append("\n\n");md.append(s.optString("note")).append("\n\n");String n=s.optString("image");if(!n.isEmpty()){z.putNextEntry(new ZipEntry(n));java.nio.file.Files.copy(new File(d,n).toPath(),z);z.closeEntry();md.append("![Screenshot](").append(n).append(")\n\n");}}z.putNextEntry(new ZipEntry("Steps.md"));z.write(md.toString().getBytes(StandardCharsets.UTF_8));z.closeEntry();z.putNextEntry(new ZipEntry("Steps.html"));z.write(Store.html(d).getBytes(StandardCharsets.UTF_8));z.closeEntry();}}
  void print(File d){try{if(!ready(d))return;android.webkit.WebView w=new android.webkit.WebView(this);w.setWebViewClient(new android.webkit.WebViewClient(){public void onPageFinished(android.webkit.WebView view,String url){((android.print.PrintManager)getSystemService(PRINT_SERVICE)).print("Steps",view.createPrintDocumentAdapter("Steps"),new android.print.PrintAttributes.Builder().build());}});w.loadDataWithBaseURL(null,Store.html(d),"text/html","UTF-8",null);}catch(Exception e){err(e);}}
}
