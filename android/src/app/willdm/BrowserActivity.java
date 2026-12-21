package app.willdm;
import android.app.*;
import android.content.*;
import android.net.Uri;
import android.os.Bundle;
import android.view.*;
import android.webkit.*;
import android.widget.*;
import org.json.JSONArray;
import java.util.ArrayList;
import static app.willdm.R.drawable.*;

public class BrowserActivity extends DesignActivity {
    WebView web;
    EditText address;
    FrameLayout frame;
    TextView download;
    ProgressBar progress;
    final ArrayList<WebView> tabs=new ArrayList<>();
    String resource;
    boolean incognito;
    volatile boolean blockAds;
    private final java.util.Map<WebView,String> attachments=new java.util.WeakHashMap<>();
    private int pageSerial;
    private boolean visible;
    private final Runnable scan=new Runnable(){
        public void run(){
            if(!visible||web==null)return;
            WebView tab=web;int serial=pageSerial;String page=tab.getUrl();
            if(safe(page)){
                if(blockAds)PageFilter.apply(tab,page,true);
                if(!attachments.containsKey(tab)){
                    if(BrowserRules.videoPage(page))offer(page);
                    else tab.evaluateJavascript(MediaFinder.SCAN,result->{
                        if(!visible||web!=tab||pageSerial!=serial||attachments.containsKey(tab))return;
                        java.util.List<String> items=MediaFinder.read(result);
                        offer(items.isEmpty()?null:items.get(0));
                    });
                }
            }
            frame.postDelayed(this,1400);
        }
    };
    @Override protected void onResume(){super.onResume();visible=true;frame.removeCallbacks(scan);frame.post(scan);}
    @Override protected void onPause(){visible=false;frame.removeCallbacks(scan);super.onPause();}
    void saveResource(){
        WebView tab=web;String page=tab.getUrl();int serial=pageSerial;
        if(!safe(page)){toast("Open an HTTPS page first.");return;}
        tab.evaluateJavascript(MediaFinder.SCAN,result->{
            if(isFinishing()||isDestroyed()||tab!=web||serial!=pageSerial)return;
            java.util.LinkedHashSet<String> items=new java.util.LinkedHashSet<>();
            if(safe(attachments.get(tab)))items.add(attachments.get(tab));
            if(!BrowserRules.youtube(Uri.parse(page).getHost()))items.addAll(MediaFinder.read(result));
            Sheet sh=new Sheet("Downloads");
            String title=tab.getTitle();TextView heading=label(title==null?Uri.parse(page).getHost():title,16,NAVY,true);
            heading.setMaxLines(3);sh.body.addView(heading);
            if(incognito){space(sh.body,6);sh.body.addView(label("Saved files and download history remain after closing private tabs.",14,WARN,false));}
            boolean known=BrowserRules.videoPage(page);
            if(!known&&items.isEmpty()){
                space(sh.body,10);sh.body.addView(label("No direct media found. Play the video and try again, or check this page for supported formats.",14,MUTED,false));
            }
            if(known||items.isEmpty())sh.action(known?"Choose video quality":"Check page for video",()->{sh.dismiss();inspectPage(page);});
            if(!items.isEmpty()){
                space(sh.body,14);sh.body.addView(label("Detected files  ·  "+items.size(),14,MUTED,true));
                for(String item:items){
                    Uri u=Uri.parse(item);String name=u.getLastPathSegment();
                    if(name==null||name.isEmpty())name="Media file";
                    if(name.length()>75)name=name.substring(0,40)+"…"+name.substring(name.length()-20);
                    space(sh.body,8);
                    sh.body.addView(button(name+"\n"+u.getHost(),MINT,TEAL,()->{sh.dismiss();handoff(item);}));
                }
                if(!known)sh.option("Check page for video",()->{sh.dismiss();inspectPage(page);});
            }
            sh.show();
        });
    }
    void inspectPage(String page){
        startActivity(new Intent(this,MainActivity.class).setAction("app.willdm.INSPECT_PAGE")
            .putExtra(Intent.EXTRA_TEXT,page).addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP|Intent.FLAG_ACTIVITY_SINGLE_TOP));
    }
    public void onCreate(Bundle state){
        super.onCreate(state);
        DomainFilter.prepare(this);
        incognito=this instanceof PrivateBrowserActivity;
        blockAds=incognito?getIntent().getBooleanExtra("block",true):prefs.getBoolean("ads",true);
        LinearLayout root=stack(),top=row();pad(top,4,6);
        top.addView(icon(ic_close,"Close browser",this::finish));
        address=new EditText(this);address.setTextSize(15);address.setHint("Search or enter URL");address.setSingleLine();
        address.setSelectAllOnFocus(true);address.setBackground(shape(WHITE,18));pad(address,12,8);address.setMinHeight(dp(48));
        address.setInputType(17);address.setImeOptions(2);address.setOnEditorActionListener((v,k,e)->{navigate();return true;});
        top.addView(address,flex());top.addView(icon(ic_next,"Go",this::navigate));root.addView(top);
        if(incognito){
            TextView badge=label("Incognito  ·  History and cookies off",13,TEAL,true);pad(badge,16,6);root.addView(badge);
        }
        progress=new ProgressBar(this,null,android.R.attr.progressBarStyleHorizontal);root.addView(progress,-1,dp(4));
        FrameLayout surface=new FrameLayout(this);frame=new FrameLayout(this);surface.addView(frame);
        root.addView(surface,new LinearLayout.LayoutParams(-1,0,1));
        download=icon(ic_down,"Download detected media",this::saveResource);
        download.setCompoundDrawablesWithIntrinsicBounds(glyph(ic_down,WHITE),null,null,null);
        download.setBackground(shape(TEAL,24));download.setElevation(dp(6));download.setVisibility(View.GONE);
        FrameLayout.LayoutParams corner=new FrameLayout.LayoutParams(dp(48),dp(48),Gravity.END|Gravity.BOTTOM);
        corner.setMargins(dp(16),dp(16),dp(16),dp(16));surface.addView(download,corner);
        LinearLayout bar=row();bar.setBackgroundColor(WHITE);
        bar.addView(icon(ic_back,"Back",this::onBackPressed),flex());
        bar.addView(icon(ic_next,"Forward",()->web.goForward()),flex());
        bar.addView(icon(ic_refresh,"Reload",()->web.reload()),flex());
        bar.addView(icon(ic_down,"Downloads",this::saveResource),flex());
        bar.addView(icon(ic_tabs,"Tabs",this::tabList),flex());
        bar.addView(icon(ic_more,"Browser options",this::options),flex());root.addView(bar);
        mount(root);newTab();
    }
    void newTab(){
        if(tabs.size()>=6){toast("Close a tab first.");return;}
        WebView w=new WebView(this);tabs.add(w);
        WebSettings s=w.getSettings();s.setJavaScriptEnabled(true);s.setDomStorageEnabled(!incognito);
        if(incognito){s.setCacheMode(WebSettings.LOAD_NO_CACHE);w.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO_EXCLUDE_DESCENDANTS);}
        s.setJavaScriptCanOpenWindowsAutomatically(false);
        s.setAllowFileAccess(false);s.setAllowContentAccess(false);s.setMixedContentMode(WebSettings.MIXED_CONTENT_NEVER_ALLOW);
        w.setWebChromeClient(new WebChromeClient(){
            public void onProgressChanged(WebView v,int p){if(v==web){progress.setProgress(p);progress.setVisibility(p<100?View.VISIBLE:View.INVISIBLE);}}
        });
        w.setWebViewClient(new WebViewClient(){
            @Override public WebResourceResponse shouldInterceptRequest(WebView v,WebResourceRequest request){
                if(blockAds&&!request.isForMainFrame()&&(BrowserRules.adRequest(request.getUrl())||EasyRules.blocks(request.getUrl(),false)))
                    return new WebResourceResponse("text/plain","UTF-8",new java.io.ByteArrayInputStream(new byte[0]));
                return null;
            }
            public boolean shouldOverrideUrlLoading(WebView v,WebResourceRequest r){
                if(blockAds&&(BrowserRules.adRequest(r.getUrl())||EasyRules.blocks(r.getUrl(),true)))return true;
                if("magnet".equalsIgnoreCase(r.getUrl().getScheme())&&r.hasGesture()&&v==web)handoff(r.getUrl().toString());
                return !"https".equalsIgnoreCase(r.getUrl().getScheme());
            }
            public void onPageStarted(WebView v,String url,android.graphics.Bitmap icon){EasyRules.reset(v);attachments.remove(v);if(v==web){pageSerial++;offer(safe(url)&&BrowserRules.videoPage(url)?url:null);}}
            @Override public void onPageCommitVisible(WebView v,String url){EasyRules.reset(v);filter(v,url);}
            private void filter(WebView v,String url){
                if(safe(url))PageFilter.apply(v,url,blockAds);
            }
            public void onPageFinished(WebView v,String url){
                if(!safe(url))return;
                filter(v,url);
                if(!incognito&&prefs.getBoolean("history",false))remember("visits",url);
                if(v==web)sync();
            }
            public void doUpdateVisitedHistory(WebView v,String url,boolean reload){filter(v,url);if(v==web)sync();}
        });
        w.setDownloadListener((url,a,d,m,n)->{if(web==w){if(safe(url)){attachments.put(w,url);offer(url);}else toast("This resource needs a direct HTTPS link.");}});
        show(w);w.loadUrl("https://www.google.com/");
    }
    boolean safe(String url){return url!=null&&url.startsWith("https://")&&Uri.parse(url).getHost()!=null&&Uri.parse(url).getUserInfo()==null;}
    void sync(){
        String url=web.getUrl();if(!address.hasFocus())address.setText(url);
        pageSerial++;
        offer(attachments.containsKey(web)?attachments.get(web):safe(url)&&BrowserRules.videoPage(url)?url:null);
    }
    void offer(String url){if(java.util.Objects.equals(resource,url))return;resource=url;download.setVisibility(url==null?View.GONE:View.VISIBLE);}
    void show(WebView w){
        if(web!=null)web.onPause();frame.removeAllViews();web=w;web.onResume();frame.addView(web);web.requestFocus();sync();
    }
    void tabList(){
        Sheet sh=new Sheet("Tabs");sh.option("New tab",this::newTab);
        for(WebView w:tabs){
            LinearLayout r=row();TextView t=button(w.getTitle()==null?"New tab":w.getTitle(),w==web?MINT:WHITE,NAVY,()->{sh.dismiss();show(w);});
            r.addView(t,flex());r.addView(icon(ic_close,"Close tab",()->{
                sh.dismiss();tabs.remove(w);if(w==web){frame.removeAllViews();web=null;if(tabs.isEmpty())finish();else show(tabs.get(0));}w.destroy();
            }));sh.body.addView(r);
        }sh.show();
    }
    void remember(String key,String url){
        JSONArray data=read(key),next=new JSONArray();next.put(url);
        for(int i=0;i<data.length()&&next.length()<80;i++)if(!data.optString(i).equals(url))next.put(data.optString(i));
        prefs.edit().putString(key,next.toString()).apply();
    }
    JSONArray read(String key){try{return new JSONArray(prefs.getString(key,"[]"));}catch(Exception e){return new JSONArray();}}
    void saved(String key){
        Sheet sh=new Sheet(key.equals("visits")?"History":"Bookmarks");JSONArray items=read(key);
        if(items.length()==0)sh.body.addView(label(key.equals("visits")&&!prefs.getBoolean("history",false)?"History is off in Settings.":"Nothing saved yet",15,MUTED,false));
        for(int i=0;i<items.length();i++){
            String url=items.optString(i);int index=i;
            LinearLayout r=row();r.addView(button(url,WHITE,NAVY,()->{sh.dismiss();web.loadUrl(url);}),flex());
            r.addView(icon(ic_close,"Remove",()->{items.remove(index);prefs.edit().putString(key,items.toString()).apply();sh.dismiss();saved(key);}));sh.body.addView(r);
        }sh.show();
    }
    private void pickBanner(){
        WebView tab=web;
        if(tab==null||!safe(tab.getUrl())){toast("Open a web page first.");return;}
        FrameLayout shield=new FrameLayout(this);
        shield.setBackgroundColor(0x1416ac99);
        TextView stop=button("Tap an ad to hide it   ·   Cancel",TEAL,WHITE,()->frame.removeView(shield));
        FrameLayout.LayoutParams layout=new FrameLayout.LayoutParams(-2,-2,Gravity.CENTER_HORIZONTAL|Gravity.BOTTOM);
        layout.bottomMargin=dp(16);shield.addView(stop,layout);
        shield.setClickable(true);
        shield.setOnTouchListener((v,event)->{
            if(event.getActionMasked()==MotionEvent.ACTION_UP){
                float x=event.getX()/Math.max(1,tab.getWidth()),y=event.getY()/Math.max(1,tab.getHeight());
                frame.removeView(shield);
                if(tab==web)tab.evaluateJavascript(PageFilter.pick(x,y),answer->{
                    if(tab!=web||isFinishing())return;
                    toast("true".equals(answer)?"Hidden on this page. Use Undo in the browser menu to restore.":"Tap a smaller banner outside the player.");
                });
            }
            return true;
        });
        frame.addView(shield,new FrameLayout.LayoutParams(-1,-1));
        shield.setFocusableInTouchMode(true);shield.requestFocus();
    }
    void options(){
        Sheet sh=new Sheet("Browser");String url=web.getUrl();
        sh.option("Downloads",this::saveResource);
        if(incognito)sh.option("Close incognito",this::finish);
        else sh.option("New incognito window",()->startActivity(new Intent(this,PrivateBrowserActivity.class).putExtra("block",blockAds)));
        Switch ads=new Switch(this);ads.setText("Block ads");ads.setTextColor(NAVY);ads.setTextSize(15);ads.setChecked(blockAds);
        pad(ads,14,8);ads.setMinHeight(dp(48));sh.body.addView(ads);
        TextView hint=label("Filters ad requests and hides banners. Some video ads may still play.",13,MUTED,false);
        pad(hint,14,4);sh.body.addView(hint);
        ads.setOnCheckedChangeListener((b,on)->{
            blockAds=on;if(!incognito)prefs.edit().putBoolean("ads",on).apply();
            for(WebView tab:tabs)if(safe(tab.getUrl()))PageFilter.apply(tab,tab.getUrl(),on);
            sh.dismiss();web.reload();toast(on?"Ad blocking on":"Ad blocking off");
        });
        if(safe(url)&&blockAds){
            LinearLayout tools=row();
            tools.addView(button("Hide an ad",MINT,TEAL,()->{sh.dismiss();pickBanner();}),flex());
            tools.addView(button("Undo",0,NAVY,()->{
                sh.dismiss();web.evaluateJavascript(PageFilter.UNDO,r->toast("true".equals(r)?"Restored hidden items":"Nothing to restore"));
            }),flex());sh.body.addView(tools);
        }
        if(safe(url)){
            if(!incognito)sh.option("Bookmark page",()->{remember("marks",url);toast("Bookmark saved");});
            sh.option("Share page",()->startActivity(Intent.createChooser(new Intent(Intent.ACTION_SEND).setType("text/plain").putExtra(Intent.EXTRA_TEXT,url),"Share page")));
            sh.option("Open externally",()->{try{startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse(url)));}catch(Exception e){toast("No browser found.");}});
            sh.option("Send link to WillDM",()->handoff(url));
        }
        if(!incognito){
            sh.option("Filter information",()->message("Ad filtering","HaGeZi Multi LIGHT · "+DomainFilter.count()+" domains\nEasyList · "+EasyRules.count()+" rules · easylist.to\nGPL-3.0 · github.com/hagezi/dns-blocklists\nList snapshot 2026.1221.1502.29. Filtering runs on this device."));
            sh.option("Bookmarks",()->saved("marks"));sh.option("History",()->saved("visits"));sh.destructive("Clear browsing data",()->clear(this));
        }else sh.body.addView(label("Closing this window ends the private session. Downloads and shared links can remain outside the browser.",14,MUTED,false));
        sh.show();
    }
    static void clear(DesignActivity a){
        Sheet sh=a.new Sheet("Clear browsing data?");
        sh.body.addView(a.label("Remove history, site data and cookies. Open tabs will close. Bookmarks stay saved.",15,a.MUTED,false));
        sh.destructive("Clear data",()->{
            WebView v=new WebView(a);v.clearCache(true);v.destroy();WebStorage.getInstance().deleteAllData();CookieManager.getInstance().removeAllCookies(null);
            a.prefs.edit().remove("visits").apply();if(a instanceof BrowserActivity)a.finish();
        });sh.show();
    }
    void navigate(){
        String text=address.getText().toString().trim();if(text.isEmpty())return;
        if(text.startsWith("magnet:?")){handoff(text);return;}
        if(!text.contains("://"))text=text.contains(" ")||!text.contains(".")?"https://www.google.com/search?q="+Uri.encode(text):"https://"+text;
        if(!safe(text)){toast("Use an HTTPS address.");return;}
        web.requestFocus();web.loadUrl(text);getSystemService(android.view.inputmethod.InputMethodManager.class).hideSoftInputFromWindow(address.getWindowToken(),0);
    }
    void handoff(String url){
        if(url!=null)startActivity(new Intent(this,MainActivity.class).setAction(Intent.ACTION_SEND).putExtra(Intent.EXTRA_TEXT,url).addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP|Intent.FLAG_ACTIVITY_SINGLE_TOP));
    }
    public void onBackPressed(){if(web!=null&&web.canGoBack())web.goBack();else finish();}
    protected void onDestroy(){frame.removeAllViews();for(WebView w:tabs)w.destroy();super.onDestroy();}
}
