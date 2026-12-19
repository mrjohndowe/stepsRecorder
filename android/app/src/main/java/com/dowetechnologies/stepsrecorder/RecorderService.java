package com.dowetechnologies.stepsrecorder;
import android.accessibilityservice.AccessibilityService;
import android.accessibilityservice.AccessibilityService.ScreenshotResult;
import android.app.*;
import android.content.*;
import android.graphics.*;
import android.hardware.HardwareBuffer;
import android.os.*;
import android.view.accessibility.AccessibilityEvent;
import com.google.mlkit.vision.common.InputImage;
import com.google.mlkit.vision.text.*;
import com.google.mlkit.vision.text.latin.TextRecognizerOptions;
import java.io.File;

public class RecorderService extends AccessibilityService {
  static RecorderService instance;
  static File active;
  static boolean paused;
  private boolean busy;
  private long last;
  private int generation;
  private TextRecognizer ocr;
  private final BroadcastReceiver controls=new BroadcastReceiver(){public void onReceive(Context c,Intent i){if("stop".equals(i.getAction()))stopSession();else if("pause".equals(i.getAction()))toggle();}};
  @android.annotation.SuppressLint("UnspecifiedRegisterReceiverFlag") // API 30-32 receiver uses the app signature permission.
  @Override public void onServiceConnected(){
    instance=this;active=null;paused=false;ocr=TextRecognition.getClient(TextRecognizerOptions.DEFAULT_OPTIONS);
    IntentFilter f=new IntentFilter();f.addAction("stop");f.addAction("pause");
    if(Build.VERSION.SDK_INT>=33)registerReceiver(controls,f,Context.RECEIVER_NOT_EXPORTED);else registerReceiver(controls,f,getPackageName()+".CONTROL_RECORDING",null);
    NotificationManager nm=getSystemService(NotificationManager.class);
    nm.createNotificationChannel(new NotificationChannel("recording","Active step recording",NotificationManager.IMPORTANCE_LOW));
  }
  boolean startSession(File file){
    NotificationManager manager=getSystemService(NotificationManager.class); if(!manager.areNotificationsEnabled()||manager.getNotificationChannel("recording").getImportance()==NotificationManager.IMPORTANCE_NONE)return false;
    generation++;active=file;paused=false;last=0;notice();return true;
  }
  void toggle(){if(active!=null){paused=!paused;generation++;notice();}}
  void stopSession(){generation++;active=null;paused=false;getSystemService(NotificationManager.class).cancel(55);}
  void notice(){
    PendingIntent open=PendingIntent.getActivity(this,0,new Intent(this,MainActivity.class).addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP),PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
    PendingIntent pause=PendingIntent.getBroadcast(this,1,new Intent("pause").setPackage(getPackageName()),PendingIntent.FLAG_IMMUTABLE);
    PendingIntent stop=PendingIntent.getBroadcast(this,2,new Intent("stop").setPackage(getPackageName()),PendingIntent.FLAG_IMMUTABLE);
    Notification n=new Notification.Builder(this,"recording").setSmallIcon(R.drawable.ic_recorder).setContentTitle(paused?"Steps Recorder paused":"Steps Recorder recording").setContentText("Tap to review controls").setContentIntent(open).setOngoing(true).addAction(new Notification.Action.Builder(null,paused?"Resume":"Pause",pause).build()).addAction(new Notification.Action.Builder(null,"Stop",stop).build()).build();
    getSystemService(NotificationManager.class).notify(55,n);
  }
  @Override public void onAccessibilityEvent(AccessibilityEvent e){
    File d=active;if(d==null||paused||busy||e.isPassword()||e.getPackageName()==null)return;
    String app=e.getPackageName().toString();if(app.equals(getPackageName())||app.equals("com.android.systemui")||app.contains("inputmethod"))return;
    int type=e.getEventType();String action=type==AccessibilityEvent.TYPE_VIEW_CLICKED?"Tap":type==AccessibilityEvent.TYPE_VIEW_LONG_CLICKED?"Long press":type==AccessibilityEvent.TYPE_VIEW_SCROLLED?"Scroll":null;
    if(action==null||SystemClock.elapsedRealtime()-last<1200)return;
    try{if(Store.read(d).getJSONArray("steps").length()>=100){stopSession();return;}}catch(Exception ex){stopSession();return;}
    last=SystemClock.elapsedRealtime();busy=true;int g=generation;
    try{takeScreenshot(android.view.Display.DEFAULT_DISPLAY,getMainExecutor(),new TakeScreenshotCallback(){
      @Override public void onSuccess(ScreenshotResult result){
        HardwareBuffer buffer=result.getHardwareBuffer();Bitmap copy=null;
        try {Bitmap hardware=Bitmap.wrapHardwareBuffer(buffer,result.getColorSpace());if(hardware!=null){copy=hardware.copy(Bitmap.Config.ARGB_8888,true);hardware.recycle();}}catch(Exception ignored){}finally{buffer.close();}
        if(copy==null){finish(d,g,action,app,null,false);return;}
        if(g!=generation||active!=d||paused){copy.recycle();busy=false;return;}
        Bitmap image=copy;
        ocr.process(InputImage.fromBitmap(image,0)).addOnSuccessListener(text->{
          Canvas canvas=new Canvas(image);Paint p=new Paint();p.setColor(Color.BLACK);
          for(Text.TextBlock block:text.getTextBlocks())for(Text.Line line:block.getLines())if(Store.sensitive(RecorderService.this,line.getText())&&line.getBoundingBox()!=null){Rect r=new Rect(line.getBoundingBox());r.inset(-6,-6);canvas.drawRect(r,p);}
          finish(d,g,action,app,image,true);
        }).addOnFailureListener(ex->finish(d,g,action,app,image,false));
      }
      @Override public void onFailure(int code){finish(d,g,action,app,null,false);}
    });}catch(Exception ignored){finish(d,g,action,app,null,false);}
  }
  private void finish(File d,int g,String action,String app,Bitmap b,boolean scan){
    try{if(g==generation&&active==d&&!paused)Store.add(d,action,app,b,scan);}catch(Exception ignored){stopSession();}finally{if(b!=null)b.recycle();busy=false;}
  }
  @Override public void onInterrupt(){stopSession();}
  @Override public void onDestroy(){stopSession();instance=null;try{unregisterReceiver(controls);}catch(Exception ignored){}if(ocr!=null)ocr.close();super.onDestroy();}
}
