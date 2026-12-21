package app.willdm;

import android.app.Activity;

import android.app.DownloadManager;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.res.ColorStateList;
import android.database.Cursor;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.os.Bundle;
import android.os.Environment;
import android.os.Handler;
import android.os.Looper;
import android.text.InputType;
import android.text.TextWatcher;
import android.text.Editable;
import android.view.View;
import android.widget.*;
import org.json.JSONArray;
import org.json.JSONObject;
import java.util.ArrayList;
import java.util.Locale;

import static app.willdm.R.drawable.*;
public final class MainActivity extends DesignActivity {
    private final Handler handler = new Handler(Looper.getMainLooper());
    private final ArrayList<Job> jobs = new ArrayList<>();
    private final Runnable ticker = new Runnable() {
        @Override public void run() { refresh(false); if(jobs.stream().anyMatch(j->j.active()))handler.postDelayed(this,1200); }
    };
    private DownloadManager manager;

    private LinearLayout cards;
    private TextView summary;
    private String statusFilter = "All statuses", typeFilter = "All file types", search = "", lastRender;

    private int sortOrder;
    private boolean dialogOpen;
    private static boolean initialized;

    private static class Job {
        final long id;
        final String url, name, path;
        int state, reason;
        boolean webpage;
        MediaHistory.Entry media;
        long done,total,rate,sample,size,created;
        Job(long id, String url, String name, String path) {
            created=System.currentTimeMillis();this.id = id; this.url = url; this.name = name; this.path = path;
        }
        String status() {
            if (media != null && media.phase.equals("paused")) return "Paused";
            if (media != null && media.phase.equals("canceled")) return "Canceled";
            if (webpage) return "Webpage link";
            switch (state) {
                case DownloadManager.STATUS_PENDING: return "Queued";
                case DownloadManager.STATUS_RUNNING: return "Downloading";
                case DownloadManager.STATUS_PAUSED: return "Waiting";
                case DownloadManager.STATUS_SUCCESSFUL: return "Finished";
                case DownloadManager.STATUS_FAILED: return "Failed";
                default: return "Unavailable";
            }
        }
        boolean active() { return state == 1 || state == 2 || state == 4; }
    }

    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        manager = getSystemService(DownloadManager.class);
        prefs = getSharedPreferences("library", MODE_PRIVATE);
        sortOrder = prefs.getInt("sort", 0);
        if (!initialized) {
            initialized = true;
            for (MediaHistory.Entry entry : MediaHistory.list(this)) if (entry.phase.equals("active"))
                MediaHistory.update(this,entry.id,entry.url,entry.title,entry.kind,TorrentEngine.resumable(this,entry.id) ? "paused" : "failed","Transfer was interrupted.","",entry.progress);
            if (videoState().getString("phase", "").equals("active")) videoState().edit()
                    .putString("phase", "failed").putString("message", "The video transfer was interrupted. Start it again from the video link.").apply();
        }
        if(state!=null){page=state.getInt("page");search=state.getString("search","");statusFilter=state.getString("status",statuses[0]);typeFilter=state.getString("type",types[0]);}
        load();
        screen();
        if (state == null) receive(getIntent());
    }

    @Override protected void onNewIntent(Intent intent) {
        super.onNewIntent(intent);
        setIntent(intent);
        receive(intent);
    }

    private boolean resumed;
    private final SharedPreferences.OnSharedPreferenceChangeListener changes=(p,key)->{
        if(resumed&&"phase".equals(key)){handler.removeCallbacks(ticker);handler.post(ticker);}
    };
    void schedule(){handler.removeCallbacks(ticker);if(resumed)handler.postDelayed(ticker,350);}
    @Override protected void onResume(){super.onResume();resumed=true;videoState().registerOnSharedPreferenceChangeListener(changes);schedule();}
    @Override protected void onSaveInstanceState(Bundle out){
        super.onSaveInstanceState(out);out.putInt("page",page);out.putString("search",search);out.putString("status",statusFilter);out.putString("type",typeFilter);
    }
    @Override protected void onPause() { resumed=false;videoState().unregisterOnSharedPreferenceChangeListener(changes);handler.removeCallbacks(ticker); super.onPause(); }

    private void receive(Intent intent) {
        if(DownloadNotice.LIBRARY.equals(intent.getAction())){reset();return;}
        if(Intent.ACTION_VIEW.equals(intent.getAction())&&intent.getData()!=null){
            Uri data=intent.getData();
            if("magnet".equalsIgnoreCase(data.getScheme()))torrentPrompt(data.toString());
            else if("https".equalsIgnoreCase(data.getScheme())&&data.getHost()!=null&&data.getUserInfo()==null)
                add(data.toString(),"");
            else toast("WillDM requires an HTTPS download link.");
            return;
        }
        CharSequence shared = intent.getCharSequenceExtra(Intent.EXTRA_TEXT);
        if("app.willdm.INSPECT_PAGE".equals(intent.getAction())&&shared!=null){
            add(shared.toString(),"","Web");return;
        }
        if (Intent.ACTION_SEND.equals(intent.getAction()) && shared != null) {
            java.util.regex.Matcher matcher=java.util.regex.Pattern.compile("(?:https://|magnet:[?])\\S+").matcher(shared);
            String value=matcher.find()?matcher.group():shared.toString();
            if(value.startsWith("magnet:?"))torrentPrompt(value);else add(value,"");
        }
    }

    private void load() {
        try {
            JSONArray saved = new JSONArray(prefs.getString("jobs", "[]"));
            for (int i = 0; i < saved.length(); i++) {
                JSONObject j = saved.getJSONObject(i);
                Job job=new Job(j.getLong("id"),j.getString("url"),j.getString("name"),j.getString("path"));job.created=j.optLong("created",job.id);jobs.add(job);
            }
        } catch (org.json.JSONException e) { toast("Some download history could not be read."); }
    }

    private void save() {
        JSONArray saved = new JSONArray();
        for (Job j : jobs) {
            if (j.media != null) continue;
            try {
                saved.put(new JSONObject().put("id", j.id).put("url", j.url)
                        .put("name", j.name).put("path", j.path).put("created",j.created));
            } catch (org.json.JSONException e) { throw new IllegalStateException(e); }
        }
        prefs.edit().putString("jobs", saved.toString()).apply();
    }

    private int page;
    private final java.util.Set<Long> selected=new java.util.HashSet<>();
    private final String[] statuses={"All statuses","Active","Queued","Waiting","Paused","Finished","Failed","Canceled","Webpage link"};
    private final String[] types={"All file types","Video","Music","Images","Documents","Archives","Programs","Torrents","Other"};
    private final String[] sorts={"Newest first","Oldest first","Name A–Z","Largest first"};
    private void go(int p){selected.clear();page=p;screen();}
    @Override public void onBackPressed(){if(!selected.isEmpty())go(1);else if(page!=0)go(0);else super.onBackPressed();}
    private void screen(){
        LinearLayout root=stack(),header=row();pad(header,16,6);
        if(page==0){
            ImageView logo=new ImageView(this);logo.setImageResource(willdm);header.addView(logo,dp(32),dp(32)); 
        }
        TextView title=label(page==0?"WillDM":page==2?"Settings":selected.isEmpty()?"Downloads":selected.size()+" selected",22,NAVY,true);
        if(page==0)title.setPadding(dp(10),0,0,0);
        header.addView(title,flex());
        if(!selected.isEmpty()){
            header.addView(icon(ic_more,"Bulk actions",this::bulk));
            header.addView(icon(ic_close,"Clear selection",()->go(1)));
        }else if(page!=2){
            header.addView(icon(ic_search,"Search downloads",this::find));
            header.addView(page==0?icon(ic_bell,"Notifications",this::notifications):icon(ic_filter,"Filters and sort",this::filterMenu));
        }
        root.addView(header);
        ScrollView scroll=new ScrollView(this);LinearLayout body=stack();pad(body,16,4);
        scroll.addView(body);root.addView(scroll,new LinearLayout.LayoutParams(-1,0,1));
        if(page==0){
            LinearLayout stats=row();stats.setBackground(shape(0xff112d40,20));pad(stats,16,18);
            summary=label("",15,Color.WHITE,true);stats.addView(summary,flex());
            TextView free=label(bytes(Environment.getExternalStorageDirectory().getUsableSpace())+" free",13,0xff91e8d7,true);
            stats.addView(free);body.addView(stats);

        }else if(page==1){
            summary=label("",14,MUTED,false);body.addView(summary);
            if(!search.isEmpty()||!statusFilter.equals(statuses[0])||!typeFilter.equals(types[0])){
                body.addView(button("Clear filters  "+search,MINT,TEAL,this::reset));
            }
            space(body,12);
        }else settings(body);
        cards=stack();body.addView(cards);
        LinearLayout nav=row();nav.setBackgroundColor(WHITE);pad(nav,4,6);
        String[] names={"Home","Library","Add","Browser","Settings"};
        int[] icons={ic_home,ic_library,ic_plus,ic_browser,ic_settings};
        for(int i=0;i<5;i++){
            int k=i;boolean active=i==(page==2?4:page);int fg=active?TEAL:MUTED;
            TextView t=button(i==2?"":names[i],i==2?TEAL:active?MINT:0,fg,()->{
                if(k==2)addMenu();else if(k==3)browse();else go(k==4?2:k);
            });
            t.setTextSize(i==2?0:11);pad(t,0,6);t.setContentDescription(names[i]);t.setTooltipText(names[i]);
            t.setCompoundDrawablesWithIntrinsicBounds(null,glyph(icons[i],i==2?WHITE:fg),null,null);
            t.setCompoundDrawablePadding(dp(3));
            LinearLayout.LayoutParams lp=i==2?new LinearLayout.LayoutParams(dp(48),dp(48)):flex();
            if(i==2)lp.setMargins(dp(4),0,dp(4),0);
            nav.addView(t,lp);
        }
        root.addView(nav);mount(root);lastRender=null;refresh(true);appear(body);
    }
    void section(LinearLayout parent,String name,boolean library){
        space(parent,12);LinearLayout line=row();
        line.addView(label(name,17,NAVY,true),flex());line.setMinimumHeight(dp(44));
        if(library)line.addView(button("See all",0,TEAL,this::reset));
        parent.addView(line);
    }
    void browse(){startActivity(new Intent(this,BrowserActivity.class));}
    void sources(LinearLayout parent,Sheet sheet){
        String[] names={"Paste link","Torrent","Browser","YouTube","Instagram","Facebook"};
        int[] ids={ic_link,ic_torrent,ic_browser,video_youtube,video_instagram,video_facebook};
        LinearLayout grid=stack();grid.setBackground(shape(WHITE,18));pad(grid,4,6);
        for(int i=0;i<6;i+=3){
            LinearLayout line=row();
            for(int j=i;j<i+3;j++){
                int k=j;TextView t=button(names[k],0,NAVY,()->{
                    if(sheet!=null)sheet.dismiss();
                    if(k==1)torrentDialog();else if(k==2)browse();else add("","",k==0?"":names[k]);
                });
                t.setTextSize(13);pad(t,2,10);t.setCompoundDrawablesWithIntrinsicBounds(null,glyph(ids[k],k<3?TEAL:0),null,null);
                t.setCompoundDrawablePadding(dp(6));line.addView(t,flex());
            }grid.addView(line);
        }parent.addView(grid);
    }
    void addMenu(){Sheet sh=new Sheet("New download");sources(sh.body,sh);sh.show();}
    void reset(){search="";statusFilter=statuses[0];typeFilter=types[0];go(1);}
    void find(){
        Sheet sh=new Sheet("Search downloads");EditText input=new EditText(this);input.setHint("File name");input.setSingleLine();input.setText(search);
        sh.body.addView(input);Runnable apply=()->{search=input.getText().toString().trim().toLowerCase(Locale.ROOT);sh.dismiss();go(1);};
        input.setOnEditorActionListener((v,a,e)->{apply.run();return true;});space(sh.body,12);
        sh.body.addView(button("Search",TEAL,WHITE,apply));sh.show();input.requestFocus();
        sh.getWindow().setSoftInputMode(android.view.WindowManager.LayoutParams.SOFT_INPUT_STATE_ALWAYS_VISIBLE|android.view.WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);
    }
    void filterMenu(){
        Sheet sh=new Sheet("Filters and sort");
        Spinner a=choices(sh.body,"Status",statuses,java.util.Arrays.asList(statuses).indexOf(statusFilter));
        Spinner b=choices(sh.body,"File type",types,java.util.Arrays.asList(types).indexOf(typeFilter));
        Spinner c=choices(sh.body,"Sort by",sorts,sortOrder);
        sh.body.addView(button("Apply",TEAL,WHITE,()->{
            statusFilter=(String)a.getSelectedItem();typeFilter=(String)b.getSelectedItem();sortOrder=c.getSelectedItemPosition();
            prefs.edit().putInt("sort",sortOrder).apply();sh.dismiss();go(1);
        }));sh.option("Clear filters",this::reset);sh.show();
    }
    private void torrentDialog() {
        Sheet sh=new Sheet("Add torrent");
        sh.action("Paste magnet link",()->{sh.dismiss();torrentPrompt("");});
        space(sh.body,8);
        sh.body.addView(button("Open .torrent file",MINT,TEAL,()->{
            sh.dismiss();Intent file=new Intent(Intent.ACTION_OPEN_DOCUMENT).setType("*/*").addCategory(Intent.CATEGORY_OPENABLE)
                .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION|Intent.FLAG_GRANT_PERSISTABLE_URI_PERMISSION);
            startActivityForResult(file,17);
        }));sh.show();
    }
    void paste(EditText field){
        android.content.ClipData clip=getSystemService(android.content.ClipboardManager.class).getPrimaryClip();
        if(clip!=null&&clip.getItemCount()>0)field.setText(clip.getItemAt(0).getText());
    }
    private void torrentPrompt(String initial){
        Sheet sh=new Sheet("Magnet link");EditText input=new EditText(this);input.setHint("magnet:?xt=urn:btih:…");
        input.setMaxLines(3);input.setText(initial);sh.body.addView(input);
        sh.body.addView(button("Paste from clipboard",MINT,TEAL,()->paste(input)));
        sh.action("Choose files",()->{
            String value=input.getText().toString().trim();
            if(!value.matches("(?i)^magnet:\\?.*xt=urn:btih:([a-f0-9]{40}|[a-z2-7]{32})(&.*)?$")){
                input.setError("Enter a valid BitTorrent v1 magnet link.");return;
            }
            sh.dismiss();startTorrent(value,"Magnet download");
        });sh.show();
    }
    private Sheet loadingSheet(String title,String detail,Runnable cancel){
        Sheet sh=new Sheet(title);sh.body.addView(label(detail,15,MUTED,false));space(sh.body,12);sh.body.addView(loading());
        sh.setOnCancelListener(d->cancel.run());sh.destructive("Cancel",cancel);sh.show();return sh;
    }

    @Override protected void onActivityResult(int request, int result, Intent data) {
        super.onActivityResult(request, result, data);
        if (request != 17 || result != RESULT_OK || data == null || data.getData() == null) return;
        Uri uri = data.getData();
        try { getContentResolver().takePersistableUriPermission(uri, Intent.FLAG_GRANT_READ_URI_PERMISSION); }
        catch (SecurityException ignored) {}
        startTorrent(uri.toString(), "Torrent download");
    }

    private void startTorrent(String source, String title) {
        if(source.startsWith("magnet:")&&!NetworkPolicy.allowed(this)){toast("Connect to a network allowed in Settings.");return;}
        long id=System.currentTimeMillis();
        TorrentEngine engine=new TorrentEngine(this);
        Sheet waiting=loadingSheet("Reading torrent",source.startsWith("magnet:")?"Finding metadata from peers…":"Reading file list…",engine::cancel);
        new Thread(()->{
            try{
                TorrentMeta meta=engine.prepare(source,id);
                runOnUiThread(()->{
                    if(!waiting.isShowing()||isDestroyed()){TorrentEngine.discard(this,id);return;}
                    waiting.dismiss();chooseTorrentFiles(id,source,meta);
                });
            }catch(Exception e){
                TorrentEngine.discard(this,id);
                runOnUiThread(()->{if(waiting.isShowing()){waiting.dismiss();toast(e.getMessage());}});
            }
        },"WillDM torrent metadata").start();
    }

    private void chooseTorrentFiles(long id,String source,TorrentMeta meta) {
        filePicker(id,source,meta,null);
    }
    private void editSelection(Job j){
        long id=j.media.id;
        new Thread(()->{
            try{
                java.io.File dir=TorrentEngine.workspace(this,id);
                TorrentMeta meta=TorrentMeta.read(new java.io.File(dir,"input.torrent"));
                String indexes=new String(java.nio.file.Files.readAllBytes(new java.io.File(dir,"selection.txt").toPath()),java.nio.charset.StandardCharsets.UTF_8);
                boolean[] selected=new boolean[meta.files.size()];
                for(String str:indexes.trim().split(","))selected[Integer.parseInt(str)-1]=true;
                runOnUiThread(()->{if(!isDestroyed()&&!isFinishing())filePicker(id,j.url,meta,selected);});
            }catch(Exception e){runOnUiThread(()->toast("Could not read the saved file list."));}
        },"Torrent files").start();
    }
    private void filePicker(long id,String source,TorrentMeta meta,boolean[] saved){
        boolean editing=saved!=null;
        boolean[] selected=editing?saved:new boolean[meta.files.size()];
        if(!editing)java.util.Arrays.fill(selected,true);
        boolean[] accepted={editing};
        Sheet dialog=new Sheet("Choose files");
        LinearLayout panel=dialog.body,header=row();
        TextView total=label("",14,TEAL,true);header.addView(total,flex());
        TextView all=button("Clear all",MINT,TEAL,()->{});header.addView(all);panel.addView(header);space(panel,8);
        ListView files=new ListView(this);files.setDividerHeight(0);
        files.setOnTouchListener((v,e)->{v.getParent().requestDisallowInterceptTouchEvent(true);return false;});
        panel.addView(files,-1,Math.min(dp(340),Math.min(dp(56*(meta.files.size()+1)),(int)(getResources().getDisplayMetrics().heightPixels*.42))));
        dialog.action(editing?"Save selection":"Download selected",()->{});
        class Tree extends BaseAdapter{
            final java.util.Set<String> folded=new java.util.HashSet<>();
            final ArrayList<Object> rows=new ArrayList<>();
            void rebuild(){
                rows.clear();java.util.Set<String> seen=new java.util.HashSet<>();
                for(TorrentMeta.Item file:meta.files){
                    boolean hidden=false;
                    for(int n=file.path.indexOf('/');n>=0;n=file.path.indexOf('/',n+1)){
                        String path=file.path.substring(0,n+1);
                        if(seen.add(path))rows.add(path);
                        if(folded.contains(path)){hidden=true;break;}
                    }
                    if(!hidden)rows.add(file);
                }
                update();
            }
            void update(){
                long size=0;int count=0;
                for(TorrentMeta.Item file:meta.files)if(selected[file.index-1]){size+=file.length;count++;}
                total.setText(count+" of "+selected.length+" selected   ·   "+bytes(size));
                dialog.submit.setEnabled(count>0);dialog.submit.setAlpha(count==0?.45f:1f);
                all.setText(count==0?"Select all":"Clear all");notifyDataSetChanged();
            }
            public int getCount(){return rows.size();}
            public Object getItem(int i){return rows.get(i);}
            public long getItemId(int i){return i;}
            public View getView(int i,View old,android.view.ViewGroup group){
                Object obj=rows.get(i);LinearLayout r=row();
                if(obj instanceof String){
                    String path=(String)obj;
                    r.addView(icon(folded.contains(path)?ic_next:ic_down,"Toggle "+path,()->{
                        if(!folded.add(path))folded.remove(path);rebuild();
                    }));
                    r.addView(label(path,14,NAVY,true),flex());
                    boolean marked=false;
                    for(TorrentMeta.Item f:meta.files)if(f.path.startsWith(path)&&selected[f.index-1]){marked=true;break;}
                    r.addView(button(marked?"Clear":"Select",0,TEAL,()->{
                        boolean any=false;
                        for(TorrentMeta.Item f:meta.files)if(f.path.startsWith(path))any|=selected[f.index-1];
                        for(TorrentMeta.Item f:meta.files)if(f.path.startsWith(path))selected[f.index-1]=!any;
                        update();
                    }));
                }else{
                    TorrentMeta.Item f=(TorrentMeta.Item)obj;
                    CheckBox box=new CheckBox(MainActivity.this);box.setMinHeight(dp(52));box.setTextColor(NAVY);
                    box.setText(f.path.substring(f.path.lastIndexOf('/')+1));box.setChecked(selected[f.index-1]);
                    box.setOnCheckedChangeListener((v,on)->{selected[f.index-1]=on;update();});
                    box.setButtonTintList(ColorStateList.valueOf(TEAL));r.setOnClickListener(v->box.toggle());r.addView(box,flex());r.addView(label(bytes(f.length),13,MUTED,false));
                }
                return r;
            }
        }
        Tree tree=new Tree();files.setAdapter(tree);tree.rebuild();
        all.setOnClickListener(v->{boolean any=false;for(boolean x:selected)any|=x;java.util.Arrays.fill(selected,!any);tree.update();});
        dialog.setOnDismissListener(d->{if(!accepted[0])TorrentEngine.discard(this,id);});
        dialog.submit.setOnClickListener(v->{
                java.util.List<Integer> indexes=new ArrayList<>();
                for(int i=0;i<selected.length;i++)if(selected[i])indexes.add(i+1);
                if(indexes.isEmpty()){toast("Choose at least one file.");return;}
                try{
                    if(editing){
                        for(MediaHistory.Entry e:MediaHistory.list(this))if(e.id==id&&e.phase.equals("active")){
                            toast("Pause this torrent before changing files.");return;
                        }
                    }
                    TorrentEngine.select(this,id,indexes);
                    accepted[0]=true;dialog.dismiss();
                    if(editing){
                        MediaHistory.update(this,id,source,meta.title,"Torrents","paused","Selection saved. Resume to check saved pieces.","",-1);
                        refresh(true);toast("Selection saved. Tap Resume to continue.");return;
                    }
                    if(videoState().getString("phase","").equals("active")){
                        MediaHistory.update(this,id,source,meta.title,"Torrents","paused","Selected files ready. Tap Resume when the other transfer finishes.","",0);
                        refresh(true);
                    }else resumeTorrent(id,source,meta.title);
                }catch(Exception e){toast(e.getMessage());}
        });dialog.show();
    }

    private void resumeTorrent(long id,String source,String title){
        if(videoState().getString("phase","").equals("active")){toast("Finish or pause the current media transfer first.");return;}
        if(!TorrentEngine.resumable(this,id)){toast("Torrent metadata is unavailable. Add the torrent again.");return;}
        askForAlerts();
        startForegroundService(new Intent(this,VideoService.class).putExtra("torrent",true)
                .putExtra("jobId",id).putExtra("url",source).putExtra("title",title));
        refresh(true);schedule();
    }

    private void refresh(boolean animate) {
        jobs.removeIf(j -> j.media != null);
        long[] ids = new long[jobs.size()];
        for (int i = 0; i < jobs.size(); i++) ids[i] = jobs.get(i).id;
        for (Job j : jobs) { j.state = 0; j.webpage = false; }
        if (ids.length > 0) {
            android.util.LongSparseArray<Job> index = new android.util.LongSparseArray<>();
            for (Job j : jobs) index.put(j.id, j);
            try (Cursor c = manager.query(new DownloadManager.Query().setFilterById(ids))) {
                if (c != null) while (c.moveToNext()) {
                    Job j = index.get(value(c, DownloadManager.COLUMN_ID));
                    if (j == null) continue;
                    j.state = (int)value(c, DownloadManager.COLUMN_STATUS);
                    j.webpage = j.state == DownloadManager.STATUS_SUCCESSFUL
                            && (FileRules.isYouTube(j.url) || FileRules.isPage(c.getString(c.getColumnIndexOrThrow(DownloadManager.COLUMN_MEDIA_TYPE))));
                    j.reason = (int)value(c, DownloadManager.COLUMN_REASON);
                    long now=android.os.SystemClock.elapsedRealtime(), prior=j.done;
                    j.done=value(c,DownloadManager.COLUMN_BYTES_DOWNLOADED_SO_FAR);
                    if(j.sample>0&&now>j.sample)j.rate=(j.done-prior)*1000/(now-j.sample);j.sample=now;
                    j.size=j.total=value(c, DownloadManager.COLUMN_TOTAL_SIZE_BYTES);
                }
            }
        }
        ArrayList<Job> mediaRows = new ArrayList<>();
        for (MediaHistory.Entry entry : MediaHistory.list(this)) {
            Job job = new Job(-entry.id, entry.url, entry.title, entry.file);
            job.media=entry;job.created=entry.id;job.size=entry.size;
            job.state = entry.phase.equals("active") ? DownloadManager.STATUS_RUNNING
                    : entry.phase.equals("finished") ? DownloadManager.STATUS_SUCCESSFUL : DownloadManager.STATUS_FAILED;
            job.total = entry.progress < 0 ? -1 : 100;
            job.done = Math.max(0, entry.progress);
            mediaRows.add(job);
        }
        jobs.addAll(0, mediaRows);jobs.sort((a,b)->Long.compare(b.created,a.created));
        StringBuilder signature = new StringBuilder(statusFilter).append('|').append(typeFilter).append('|').append(search).append('|').append(sortOrder);
        int active = 0, finished = 0;
        ArrayList<Job> visible = new ArrayList<>();
        for (Job j : jobs) {
            if(j.state==2)active++;
            if (j.state == DownloadManager.STATUS_SUCCESSFUL && !j.webpage) finished++;
            boolean matchesStatus = statusFilter.equals("All statuses") || (statusFilter.equals("Active") && j.active())
                    || statusFilter.equals(j.status());
            boolean matchesType = typeFilter.equals("All file types") || typeFilter.equals(j.media != null ? j.media.kind : FileRules.category(j.name));
            boolean matches = matchesStatus && matchesType;
            if (page==0||matches && j.name.toLowerCase(Locale.ROOT).contains(search)) {
                visible.add(j); signature.append('|').append(j.id).append(':').append(j.status())
                        .append(':').append(j.done).append(':').append(j.total).append(j.name).append(j.media==null?"":j.media.message);
            }
        }
        if(page==2)return;
        int queued=0;for(Job j:jobs)if(j.state==1)queued++;
        summary.setText(page==0?active+" active   ·   "+queued+" queued":visible.size()+" downloads"+(statusFilter.equals(statuses[0])?"":"   ·   "+statusFilter)+(typeFilter.equals(types[0])?"":"   ·   "+typeFilter));
        if(signature.toString().equals(lastRender))return;
        lastRender=signature.toString();cards.removeAllViews();
        if(page==0){
            section(cards,"Transfers",false);int count=0;
            for(Job j:jobs)if(j.active()||j.status().equals("Paused")){card(j);count++;}
            if(count==0){TextView empty=label("No transfers in progress",14,MUTED,false);pad(empty,16,16);empty.setBackground(shape(WHITE,14));cards.addView(empty);}
            section(cards,"Recent files",true);count=0;
            for(Job j:jobs)if(j.state==8&&!j.webpage&&count++<3)card(j);
            if(count==0)cards.addView(label("Completed files will appear here.",14,MUTED,false));
        }else{
            if(visible.isEmpty())cards.addView(label(jobs.isEmpty()?"Tap + to start your first download":"No matches. Try clearing filters.",16,MUTED,false));
            if(sortOrder==1)java.util.Collections.reverse(visible);
            if(sortOrder==2)visible.sort(java.util.Comparator.comparing(j->j.name,String.CASE_INSENSITIVE_ORDER));
            if(sortOrder==3)visible.sort(java.util.Comparator.comparingLong((Job j)->j.size).reversed());
            for(Job j:visible)card(j);
        }
        if(animate)appear(cards);
    }
    private long value(Cursor c, String column) { return c.getLong(c.getColumnIndexOrThrow(column)); }

    private String bytes(long size) {
        if (size < 0) return "Unknown size";
        double n = size; int unit = 0;
        while (n >= 1024 && unit < 3) { n /= 1024; unit++; }
        return String.format(Locale.getDefault(), unit == 0 ? "%.0f %s" : "%.1f %s", n,
                new String[]{"B", "KB", "MB", "GB"}[unit]);
    }

    private String kind(Job j){return j.media==null?FileRules.category(j.name):j.media.kind;}
    private TransferReadout readout(Job j){
        TransferReadout r=new TransferReadout();r.state=j.status();
        if(j.total>0)r.percent=(int)Math.min(100,100.0*j.done/j.total);
        if(j.media!=null){
            if(j.active()){
                if(j.media.message.equals(j.name))r.state="Preparing";
                else r.parse(j.media.message);
            }else if(j.size>0)r.amount=bytes(j.size);
        }else{
            if(j.active()){
                r.amount=bytes(j.done)+(j.total>0?" / "+bytes(j.total):"");
                if(j.rate>0){
                    r.speed=bytes(j.rate)+"/s";
                    if(j.total>j.done)r.eta=TransferReadout.duration((j.total-j.done)/j.rate);
                }
            }else if(j.size>0)r.amount=bytes(j.size);
        }
        return r;
    }
    private void progress(LinearLayout parent,TransferReadout r){
        LinearLayout info=row();
        info.addView(label(r.amount.isEmpty()?r.state:r.amount,14,MUTED,false),flex());
        info.addView(label(r.percent<0?"":r.percent+"%",16,TEAL,true));
        parent.addView(info);space(parent,8);
        ProgressBar bar=new ProgressBar(this,null,android.R.attr.progressBarStyleHorizontal);
        bar.setContentDescription("Download progress");
        if(r.percent<0){bar.setIndeterminate(true);bar.setIndeterminateTintList(ColorStateList.valueOf(TEAL));}
        else{
            android.graphics.drawable.LayerDrawable layers=new android.graphics.drawable.LayerDrawable(new android.graphics.drawable.Drawable[]{
                shape(dark?0xff324757:0xffe0e9ee,5),new android.graphics.drawable.ClipDrawable(shape(TEAL,5),android.view.Gravity.LEFT,1)});
            layers.setId(0,android.R.id.background);layers.setId(1,android.R.id.progress);
            bar.setProgressDrawable(layers);bar.setProgress(r.percent);
        }
        parent.addView(bar,-1,dp(8));
        if(!r.speed.isEmpty()||!r.eta.isEmpty()){
            space(parent,14);LinearLayout values=row();
            metric(values,"Download speed",r.speed,TEAL);
            metric(values,"Time left",r.eta,NAVY);parent.addView(values);
        }
    }
    void metric(LinearLayout parent,String key,String value,int color){
        LinearLayout cell=stack();cell.addView(label(key,13,MUTED,false));space(cell,3);
        cell.addView(label(value.isEmpty()?"—":value,16,color,true));parent.addView(cell,flex());
    }
    void field(LinearLayout parent,String key,String value){
        if(value.isEmpty())return;
        LinearLayout line=row();pad(line,0,6);line.addView(label(key,14,MUTED,false),flex());
        TextView val=label(value,14,NAVY,true);val.setGravity(android.view.Gravity.END);line.addView(val,flex());parent.addView(line);
    }
    private void card(Job j){
        boolean chosen=selected.contains(j.id),running=j.active(),paused=j.status().equals("Paused");
        LinearLayout item=stack();pad(item,running?16:12,running?16:10);item.setBackground(shape(chosen?MINT:WHITE,18));
        LinearLayout line=row();
        String type=kind(j);
        int id=chosen?ic_check:type.equals("Video")?ic_play:type.equals("Music")?ic_music:type.equals("Torrents")?ic_torrent:type.equals("Images")?ic_image:ic_file;
        ImageView tile=new ImageView(this);tile.setImageDrawable(glyph(id,TEAL));pad(tile,9,9);tile.setBackground(shape(MINT,12));line.addView(tile,dp(40),dp(40));
        LinearLayout text=stack();pad(text,10,0);text.addView(label(j.name,15,NAVY,true));
        TransferReadout r=readout(j);
        String sub=running?(r.amount.isEmpty()?type:r.state):r.state+"  ·  "+(r.amount.isEmpty()?type:r.amount);
        text.addView(label(sub,13,j.webpage||paused?WARN:r.state.equals("Failed")?ERROR:running?TEAL:MUTED,false));line.addView(text,flex());
        if(j.media!=null&&type.equals("Torrents")&&(running||paused)){
            TextView control=icon(running?ic_pause:ic_play,running?"Pause":"Resume",()->controlTorrent(j));
            control.setBackground(shape(MINT,24));control.setCompoundDrawablesWithIntrinsicBounds(glyph(running?ic_pause:ic_play,TEAL),null,null,null);
            line.addView(control);
        }
        line.addView(icon(ic_more,"Actions for "+j.name,()->actions(j)));item.addView(line);
        if(running||paused){space(item,16);progress(item,r);}
        item.setFocusable(true);item.setOnClickListener(v->{if(selected.isEmpty())details(j);else toggle(j);});
        item.setOnLongClickListener(v->{toggle(j);return true;});
        cards.addView(item);space(cards,10);
    }
    private void controlTorrent(Job j){
        if(j.active())startService(new Intent(this,VideoService.class).setAction(VideoService.PAUSE).putExtra("target",j.media.id));
        else resumeTorrent(j.media.id,j.url,j.name);
    }
    private void toggle(Job j){
        if(!selected.add(j.id))selected.remove(j.id);
        if(page==0){page=1;statusFilter=statuses[0];typeFilter=types[0];search="";}
        screen();
    }
    private Uri file(Job j){
        if(j.webpage||j.state!=8)return null;
        return j.media==null?manager.getUriForDownloadedFile(j.id):j.path.isEmpty()?null:Uri.parse(j.path);
    }
    private void share(ArrayList<Job> group){
        ArrayList<Uri> files=new ArrayList<>();
        for(Job j:group){Uri u=file(j);if(u!=null)files.add(u);}
        if(files.size()!=group.size()){toast("Select only completed single files.");return;}
        Intent send=new Intent(files.size()==1?Intent.ACTION_SEND:Intent.ACTION_SEND_MULTIPLE).setType("*/*").addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
        if(files.size()==1)send.putExtra(Intent.EXTRA_STREAM,files.get(0));else send.putParcelableArrayListExtra(Intent.EXTRA_STREAM,files);
        startActivity(Intent.createChooser(send,"Share files"));
    }
    private void bulk(){
        ArrayList<Job> group=new ArrayList<>();for(Job j:jobs)if(selected.contains(j.id))group.add(j);
        Sheet sh=new Sheet(group.size()+" selected");sh.option("Share files",()->share(group));
        danger(sh,"Remove history",()->confirm("Remove history?","Saved files, active transfers and resumable downloads will stay intact.","Remove history",()->{
                for(Job j:group)if(!j.active()){
                    if(j.media==null)jobs.remove(j);
                    else if(!TorrentEngine.resumable(this,j.media.id))MediaHistory.remove(this,j.media.id);
                }
                save();go(1);
            }));sh.show();
    }
    private void danger(Sheet sh,String title,Runnable action){
        space(sh.body,10);
        sh.body.addView(button(title,dark?0xff492832:0xffffe8e8,ERROR,()->{sh.dismiss();action.run();}));
    }
    private void confirm(String title,String description,String verb,Runnable action){
        Sheet sh=new Sheet(title);sh.body.addView(label(description,15,MUTED,false));space(sh.body,16);
        sh.body.addView(button(verb,0xffb42332,Color.WHITE,()->{sh.dismiss();action.run();}));
        space(sh.body,8);sh.body.addView(button("Go back",SURFACE,NAVY,sh::dismiss));sh.show();
    }
    private void primary(Sheet sh,String title,Runnable action){
        sh.body.addView(button(title,TEAL,WHITE,()->{sh.dismiss();action.run();}));
    }
    private void openSaved(Job j){
        if(j.media==null){open(j);return;}
        try{Uri u=file(j);startActivity(new Intent(Intent.ACTION_VIEW).setDataAndType(u,getContentResolver().getType(u)).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION));}
        catch(Exception e){toast("File is unavailable.");}
    }
    private void details(Job j){showJob(j,false);}
    private void actions(Job j){showJob(j,true);}
    private void showJob(Job j,boolean more){
        boolean torrent=j.media!=null&&kind(j).equals("Torrents");
        final boolean wasActive=j.active();
        Sheet sh=new Sheet(more?"File actions":torrent?"Torrent details":"Download details");
        sh.body.addView(label(j.name,17,NAVY,true));space(sh.body,12);
        LinearLayout data=stack();data.setBackground(shape(SURFACE,16));pad(data,16,14);sh.body.addView(data);space(sh.body,16);
        if(j.active()){
            if(torrent){
                primary(sh,"Pause download",()->controlTorrent(j));
                sh.option("Pause and choose files",()->{
                    controlTorrent(j);
                    handler.postDelayed(new Runnable(){
                        int checks=0;
                        public void run(){
                            if(isDestroyed()||isFinishing())return;
                            for(MediaHistory.Entry e:MediaHistory.list(MainActivity.this))if(e.id==j.media.id&&e.phase.equals("paused")){editSelection(j);return;}
                            if(++checks<40)handler.postDelayed(this,250);else toast("Open Choose files once paused.");
                        }
                    },300);
                });
            }
            else primary(sh,"Run in background",()->moveTaskToBack(true));
            danger(sh,"Cancel download",()->confirm("Cancel download?","Stop this transfer and remove the partial file?","Cancel download",()->{
                if(j.media==null){
                    if(manager.getUriForDownloadedFile(j.id)!=null){toast("Download already finished.");return;}
                    manager.remove(j.id);jobs.remove(j);save();refresh(true);
                }else startService(new Intent(this,VideoService.class).setAction(VideoService.CANCEL).putExtra("target",j.media.id));
            }));
        }else{
            if(file(j)!=null){
                primary(sh,"Open file",()->openSaved(j));space(sh.body,8);
                sh.body.addView(button("Share file",MINT,TEAL,()->{sh.dismiss();share(new ArrayList<>(java.util.Collections.singletonList(j)));}));
                sh.option("Show downloads",()->startActivity(new Intent(DownloadManager.ACTION_VIEW_DOWNLOADS)));
                if(j.media!=null)sh.option("Rename file",()->rename(j));
            }else if(torrent&&TorrentEngine.resumable(this,j.media.id)){
                primary(sh,"Resume download",()->controlTorrent(j));sh.option("Choose files",()->editSelection(j));
            }
            else if(j.state==8&&!j.webpage)primary(sh,"Show downloads",()->startActivity(new Intent(DownloadManager.ACTION_VIEW_DOWNLOADS)));
            else if(!j.url.isEmpty())primary(sh,"Retry",()->{if(torrent)startTorrent(j.url,j.name);else add(j.url,j.media==null?j.name:"");});
        }
        if(more){
            if(j.url.startsWith("https:")||j.url.startsWith("magnet:"))sh.option("Copy source link",()->getSystemService(android.content.ClipboardManager.class).setPrimaryClip(android.content.ClipData.newPlainText("Link",j.url)));
            sh.option("Select files",()->toggle(j));
        }else sh.option("More actions",()->actions(j));
        if(!j.active()){
            boolean partial=torrent&&TorrentEngine.resumable(this,j.media.id);
            danger(sh,partial?"Discard transfer":"Remove from history",()->confirm(partial?"Discard transfer?":"Remove from history?",partial?"This removes saved pieces. You will need to start over.":"The saved file will stay on your phone.",partial?"Discard transfer":"Remove from history",()->{
                if(j.media==null){jobs.remove(j);save();}
                else{if(partial)TorrentEngine.discard(this,j.media.id);MediaHistory.remove(this,j.media.id);}
                refresh(true);
            }));
            if(more&&j.media!=null&&file(j)!=null)danger(sh,"Delete file",()->confirm("Delete file?","This permanently deletes the file and its history entry.","Delete file",()->{
                try{if(getContentResolver().delete(file(j),null,null)==1){MediaHistory.remove(this,j.media.id);refresh(true);}else toast("File unavailable.");}catch(Exception e){toast("Cannot delete file.");}
            }));
        }
        sh.show();
        Runnable render=new Runnable(){
            public void run(){
                if(!sh.isShowing()||isDestroyed())return;
                Job current=null;for(Job candidate:jobs)if(candidate.id==j.id){current=candidate;break;}
                if(current==null){sh.dismiss();return;}
                if(wasActive&&!current.active()){sh.dismiss();showJob(current,more);return;}
                TransferReadout r=readout(current);data.removeAllViews();
                if(current.active()||current.status().equals("Paused")){
                    if(!r.amount.isEmpty()){data.addView(label(r.state,14,TEAL,true));space(data,10);}
                    progress(data,r);
                    if(torrent){
                        space(data,12);field(data,"Upload speed",r.upload);field(data,"Uploaded",r.uploaded);
                        field(data,"Connections",r.connections);field(data,"Seeds",r.seeds);
                    }
                }else{
                    field(data,"Status",r.state);field(data,"Type",kind(current));field(data,"Size",r.amount);
                    if(current.webpage)data.addView(label("This link returned a web page. Try a direct file link.",14,WARN,false));
                    else if(current.media==null){
                        if(current.state==16)field(data,"Android error",String.valueOf(current.reason));
                        data.addView(label("Downloads/"+current.path,14,MUTED,false));
                    }else if(current.state==16)data.addView(label(current.media.message,14,ERROR,false));
                }
                if(current.active())data.postDelayed(this,1200);
            }
        };
        sh.setOnDismissListener(d->data.removeCallbacks(render));render.run();
    }
    void rename(Job j){
        EditText field=new EditText(this);field.setSingleLine();field.setText(j.name);
        Sheet sh=new Sheet("Rename file");sh.body.addView(field);primary(sh,"Save",()->{
            try(Cursor c=getContentResolver().query(file(j),new String[]{"_display_name"},null,null,null)){
                if(c==null||!c.moveToFirst())throw new Exception();
                String old=c.getString(0),name=FileRules.safeName(field.getText().toString());
                String ext=old.contains(".")?old.substring(old.lastIndexOf('.')):"";
                android.content.ContentValues values=new android.content.ContentValues();values.put("_display_name",name.endsWith(ext)?name:name+ext);
                if(getContentResolver().update(file(j),values,null,null)!=1)throw new Exception();
                MediaHistory.update(this,j.media.id,j.url,name,j.media.kind,"finished",name,j.path,100);refresh(true);
            }catch(Exception e){toast("Could not rename file.");}
        });sh.show();
    }
    private void add(String initial, String suggestedName) { add(initial, suggestedName, ""); }

    private void add(String initial, String suggestedName, String platform) {
        if (dialogOpen) {toast("Close the current link before adding another.");return;}
        Sheet dialog=new Sheet(platform.isEmpty()?"Add download":platform+" video");
        LinearLayout form=dialog.body;
        EditText link = new EditText(this); link.setHint(platform.isEmpty() ? "HTTPS file or video link" : platform + " video link"); link.setSingleLine();
        link.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_URI); link.setText(initial);
        EditText name = new EditText(this); name.setHint("File name (optional)"); name.setSingleLine();
        name.setText(suggestedName);
        form.addView(link);form.addView(button("Paste from clipboard",MINT,TEAL,()->paste(link)));
        if(platform.isEmpty()){space(form,8);form.addView(name);}
        dialogOpen=true;dialog.setOnDismissListener(d->dialogOpen=false);
        dialog.action(platform.equals("Web")?"Check available formats":"Download",()->{
            try {
                String input = link.getText().toString().trim();
                if(input.startsWith("magnet:?")){dialog.dismiss();torrentPrompt(input);return;}
                java.net.URI page = java.net.URI.create(input);
                String detected = FileRules.videoPlatform(page);
                if (!platform.isEmpty() && !platform.equals("Web") && !platform.equals(detected))
                    throw new IllegalArgumentException("Paste a " + platform + " video link.");
                if (!detected.isEmpty()||platform.equals("Web")) {
                    if (!"https".equalsIgnoreCase(page.getScheme()) || page.getHost()==null || page.getUserInfo() != null)
                        throw new IllegalArgumentException("Enter an HTTPS video link.");
                    dialog.dismiss();
                    inspectVideo(page.toString());
                    return;
                }
                java.net.URI uri = FileRules.source(input);
                String filename = name.getText().toString().trim();
                validateAndQueue(dialog, link, uri, filename.isEmpty() ? FileRules.fromUrl(uri) : FileRules.safeName(filename));
            } catch (RuntimeException e) { link.setError(e.getMessage()); }
        });
        dialog.show();
    }

    private ProgressBar loading(){ProgressBar bar=new ProgressBar(this,null,android.R.attr.progressBarStyleHorizontal);bar.setIndeterminate(true);return bar;}
    private void inspectVideo(String url) {
        if(!NetworkPolicy.allowed(this)){toast("Connect to a network allowed in Settings.");return;}
        VideoEngine engine = new VideoEngine(this);
        Sheet waiting=loadingSheet("Reading video details","Checking quality and audio tracks…",engine::cancel);
        new Thread(() -> {
            try {
                VideoEngine.Video video = engine.probe(url);
                runOnUiThread(() -> {
                    if (!waiting.isShowing() || isFinishing() || isDestroyed()) return;
                    waiting.dismiss();
                    chooseAudio(url, video);
                });
            } catch (Exception e) { videoError(waiting, e); }
        }, "WillDM video inspection").start();
    }

    private void chooseAudio(String url, VideoEngine.Video video){
        Sheet sheet=new Sheet("Save media");LinearLayout body=sheet.body;
        ImageView art=new ImageView(this);art.setScaleType(ImageView.ScaleType.CENTER_CROP);art.setVisibility(View.GONE);body.addView(art,-1,dp(144));
        if(video.thumbnail.startsWith("https://"))new Thread(()->{
            try{
                java.net.URLConnection c=new java.net.URL(video.thumbnail).openConnection();c.setConnectTimeout(4000);c.setReadTimeout(4000);
                android.graphics.BitmapFactory.Options opts=new android.graphics.BitmapFactory.Options();opts.inSampleSize=2;
                try(java.io.InputStream in=c.getInputStream()){
                    android.graphics.Bitmap b=android.graphics.BitmapFactory.decodeStream(in,null,opts);
                    runOnUiThread(()->{if(sheet.isShowing()&&b!=null){art.setImageBitmap(b);art.setVisibility(View.VISIBLE);}});
                }
            }catch(Exception ignored){}
        }).start();
        space(body,8);body.addView(label(video.title,17,NAVY,true));body.addView(label(video.duration,13,MUTED,false));space(body,12);
        ArrayList<String> labels=new ArrayList<>();labels.add("Select a track");
        int language=prefs.getInt("language",0),pick=0,count=0,originals=0;
        for(VideoEngine.Track track:video.tracks){
            labels.add(track.label);if(track.original)originals++;
            if(language==0&&track.original||language==1&&track.label.startsWith("Hindi")||language==2&&track.label.startsWith("English")){
                pick=labels.size()-1;count++;
            }
        }
        if(originals!=1)body.addView(label("Original audio not confirmed",13,WARN,true));
        Spinner tracks=choices(body,"Audio language",labels.toArray(new String[0]),count==1?pick:video.tracks.size()==1&&language==0?1:0);
        LinearLayout formats=stack();body.addView(formats);
        tracks.setOnItemSelectedListener(new AdapterView.OnItemSelectedListener(){
            public void onNothingSelected(AdapterView<?> a){}
            public void onItemSelected(AdapterView<?> a,View v,int pos,long id){
                formats.removeAllViews();if(pos==0)return;
                VideoEngine.Track track=video.tracks.get(pos-1);
                ArrayList<VideoEngine.Format> list=new ArrayList<>(track.qualities.values());
                for(VideoEngine.Format f:track.variants.values())if(f.label.startsWith("Audio"))list.add(f);
                CheckBox advanced=new CheckBox(MainActivity.this);advanced.setText("Show alternate formats");
                LinearLayout options=stack();formats.addView(options);formats.addView(advanced);
                Runnable fill=()->{
                    options.removeAllViews();ArrayList<VideoEngine.Format> all=new ArrayList<>(list);
                    if(advanced.isChecked())for(VideoEngine.Format f:track.variants.values())if(!all.contains(f))all.add(f);
                    int pref=new int[]{0,1080,720,480,360,240,144}[prefs.getInt("quality",0)];
                    Spinner quality=choices(options,"Quality and format",all.stream().map(f->f.label).toArray(String[]::new),all.indexOf(track.qualities.get(pref)));
                    options.addView(button("Download",TEAL,WHITE,()->{sheet.dismiss();downloadVideo(url,video,all.get(quality.getSelectedItemPosition()));}));
                };
                advanced.setMinimumHeight(dp(48));advanced.setOnCheckedChangeListener((b,c)->fill.run());fill.run();
            }
        });sheet.show();
    }

    private SharedPreferences videoState() {
        return getSharedPreferences(VideoService.STATE, MODE_PRIVATE);
    }

    private void showVideoTransfer(){
        refresh(false);
        for(Job j:jobs)if(j.media!=null&&j.active()){details(j);return;}
        toast("Finish the current transfer first.");
    }

    private void downloadVideo(String url, VideoEngine.Video video, VideoEngine.Format format) {
        if (videoState().getString("phase", "").equals("active")) {
            showVideoTransfer();
            return;
        }
        Intent job = new Intent(this, VideoService.class)
                .putExtra("url", url).putExtra("title", video.title).putExtra("selector", format.selector)
                .putExtra("audio",format.label.startsWith("Audio")).putExtra("container", format.container).putExtra("organize", prefs.getBoolean("organize", true));
        try {
            askForAlerts();
            startForegroundService(job);
            go(0);schedule();
        } catch (RuntimeException e) { toast("Android couldn't start the background transfer."); }
    }

    private void videoError(Sheet waiting, Exception error) {
        runOnUiThread(() -> {
            if (!waiting.isShowing() || isFinishing() || isDestroyed()) return;
            waiting.dismiss();
            message("Video unavailable",error.getMessage()==null?"Could not read this video.":error.getMessage());
        });
    }

    private void validateAndQueue(Sheet dialog, EditText field, java.net.URI source, String filename) {
        TextView confirm=dialog.submit;
        confirm.setEnabled(false);
        confirm.setText("Checking…");
        new Thread(() -> {
            String problem = null;
            try { if(NetworkPolicy.allowed(this))FileRules.checkHeaders(source); }
            catch (IllegalArgumentException e) { problem = e.getMessage(); }
            final String error = problem;
            runOnUiThread(() -> {
                if (!dialog.isShowing() || isFinishing() || isDestroyed()) return;
                confirm.setText("Download");
                confirm.setEnabled(true);
                if (error != null) { field.setError(error); return; }
                try { enqueue(source, filename); dialog.dismiss(); }
                catch (RuntimeException e) { field.setError(e.getMessage()); }
            });
        }, "WillDM link check").start();
    }

    private void enqueue(java.net.URI source, String name) {
        String dir = "WillDM/" + (prefs.getBoolean("organize", true) ? FileRules.category(name) + "/" : "");
        String candidate = name;
        int dot = name.lastIndexOf('.');
        String stem = dot > 0 ? name.substring(0, dot) : name;
        String extension = dot > 0 ? name.substring(dot) : "";
        for (int n = 1; occupied(dir + candidate); n++) candidate = stem + " (" + n + ")" + extension;
        String path = dir + candidate;
        DownloadManager.Request request = new DownloadManager.Request(Uri.parse(source.toString()))
                .setTitle(candidate).setDescription("WillDM")
                .setAllowedOverMetered(!prefs.getBoolean("wifi", false))
                .setAllowedOverRoaming(prefs.getBoolean("roaming", false))
                .setNotificationVisibility(getSystemService(android.app.NotificationManager.class).areNotificationsEnabled()?DownloadManager.Request.VISIBILITY_VISIBLE:DownloadManager.Request.VISIBILITY_VISIBLE_NOTIFY_COMPLETED)
                .setDestinationInExternalPublicDir(Environment.DIRECTORY_DOWNLOADS, path);
        askForAlerts();
        long id = manager.enqueue(request);
        if (id < 0) throw new IllegalStateException("Android could not queue this download.");
        jobs.add(0, new Job(id, source.toString(), candidate, path));
        save();go(0);schedule();
    }

    private boolean occupied(String path) {
        for (Job j : jobs) if (j.path.equalsIgnoreCase(path)) return true;
        return new java.io.File(Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_DOWNLOADS), path).exists();
    }

    private void open(Job j) {
        String mime = manager.getMimeTypeForDownloadedFile(j.id);
        if (FileRules.isPage(mime)) { toast("This link returned a web page or shortcut. Use the direct file link."); return; }
        Uri uri = manager.getUriForDownloadedFile(j.id);
        if (uri == null) { toast("The file is no longer available."); return; }
        try {
            startActivity(new Intent(Intent.ACTION_VIEW).setDataAndType(uri, mime == null ? "*/*" : mime)
                    .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION));
        } catch (android.content.ActivityNotFoundException e) { toast("No app can open this file type."); }
    }

    void pref(LinearLayout body,int id,String title,String sub,Runnable click){
        LinearLayout line=row();pad(line,12,10);line.setMinimumHeight(dp(56));line.setBackground(shape(WHITE,14));
        ImageView icon=new ImageView(this);icon.setImageDrawable(glyph(id,TEAL));line.addView(icon,dp(24),dp(24));
        LinearLayout copy=stack();pad(copy,12,0);copy.addView(label(title,16,NAVY,true));if(!sub.isEmpty())copy.addView(label(sub,13,MUTED,false));line.addView(copy,flex());
        line.setOnClickListener(v->click.run());line.setFocusable(true);body.addView(line);space(body,4);
    }
    void choice(LinearLayout body,int id,String title,String key,String... values){
        int index=prefs.getInt(key,0);
        pref(body,id,title,values[index],()->selectOption(title,values,index,i->{
            prefs.edit().putInt(key,i).apply();if(key.equals("theme"))recreate();else screen();
        }));
    }
    void switchRow(LinearLayout body,String title,String key,boolean def){
        Switch sw=new Switch(this);sw.setText(title);sw.setTextColor(NAVY);sw.setTextSize(15);sw.setBackground(shape(WHITE,14));pad(sw,16,12);sw.setMinHeight(dp(52));
        sw.setChecked(prefs.getBoolean(key,def));sw.setOnCheckedChangeListener((v,on)->prefs.edit().putBoolean(key,on).apply());body.addView(sw);space(body,4);
    }
    void askForAlerts(){
        if(android.os.Build.VERSION.SDK_INT>=33&&!prefs.getBoolean("asked",false)&&checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=0)notifications();
    }
    void notifications(){
        if(android.os.Build.VERSION.SDK_INT>=33&&checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=0&&!prefs.getBoolean("asked",false)){
            prefs.edit().putBoolean("asked",true).apply();requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"},8);
        }else startActivity(new Intent(android.provider.Settings.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(android.provider.Settings.EXTRA_APP_PACKAGE,getPackageName()));
    }
    private void settings(LinearLayout body){
        section(body,"Appearance",false);choice(body,ic_moon,"Theme","theme","System","Light","Dark");
        section(body,"Downloads & storage",false);
        switchRow(body,"Organize files by type","organize",true);
        pref(body,ic_library,"Open downloads","Downloads / WillDM",()->startActivity(new Intent(DownloadManager.ACTION_VIEW_DOWNLOADS)));
        pref(body,ic_bell,"Transfer notifications","Android permissions and alerts",this::notifications);
        section(body,"Network",false);switchRow(body,"Unmetered transfers only","wifi",false);switchRow(body,"Allow roaming","roaming",false);
        section(body,"Video",false);
        choice(body,ic_play,"Preferred resolution","quality","Highest available","1080p","720p","480p","360p","240p","144p");
        choice(body,ic_music,"Preferred language","language","Original when identified","Hindi","English","Ask every time");
        section(body,"Torrents",false);
        choice(body,ic_down,"Download limit","limit","Unlimited","512 KB/s","1 MB/s","5 MB/s");
        choice(body,ic_library,"Save inside Downloads","folder","WillDM/Torrents","WillDM","WillDM/Shared");
        choice(body,ic_torrent,"Seed after completion","seed","Off","5 minutes","15 minutes");
        section(body,"Browser & privacy",false);
        switchRow(body,"Save browsing history","history",false);
        pref(body,ic_lock,"Clear browsing data","History, cookies and cached pages",()->BrowserActivity.clear(this));
        section(body,"About",false);pref(body,ic_info,"WillDM 0.8.6","Android preview  ·  Free to use",()->message("WillDM for Android","Android preview 0.8.6\nOnly download files you have permission to save. Protected streams are unsupported.\n\nBuilt with yt-dlp, FFmpeg, aria2 and Commons Compress."));
    }
}















