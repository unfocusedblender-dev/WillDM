package app.willdm;

import android.os.Bundle;
import android.webkit.*;
import android.view.WindowManager;
import java.io.File;
import java.nio.file.Files;

public final class PrivateBrowserActivity extends BrowserActivity {
    private static String session;
    @Override public void onCreate(Bundle state){
        if(session==null){
            session="private_"+java.util.UUID.randomUUID().toString();
            WebView.setDataDirectorySuffix(session);
            new Thread(()->{
                for(File root:new File[]{getDataDir(),getCacheDir()}){
                    File[] old=root.listFiles();
                    if(old!=null)for(File f:old)if(f.getName().matches("(app_)?webview_private_[a-f0-9-]{36}")&&!f.getName().endsWith(session))remove(f);
                }
            },"Private profile cleanup").start();
        }
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
        CookieManager.getInstance().setAcceptCookie(false);
        super.onCreate(state);
    }
    static void remove(File file){
        if(Files.isSymbolicLink(file.toPath()))return;
        File[] children=file.listFiles();
        if(children!=null)for(File child:children)remove(child);
        file.delete();
    }
    @Override protected void onDestroy(){
        if(isFinishing()){
            for(WebView tab:tabs){tab.stopLoading();tab.clearHistory();tab.clearCache(true);}
            WebStorage.getInstance().deleteAllData();
            CookieManager.getInstance().removeAllCookies(null);
        }
        super.onDestroy();
        if(isFinishing())android.os.Process.killProcess(android.os.Process.myPid());
    }
}
