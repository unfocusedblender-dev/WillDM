package app.willdm;

import android.app.*;
import android.content.*;
import android.net.Uri;
import android.os.IBinder;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

public final class VideoService extends Service {
    static final String PAUSE = "app.willdm.PAUSE_TORRENT";
    static final String CANCEL = "app.willdm.CANCEL_VIDEO";
    static final String STATE = "video-transfer";
    private static final String CHANNEL = "video-transfers";
    private static final int NOTICE = 41;
    private final ExecutorService worker = Executors.newSingleThreadExecutor();
    private final android.os.Handler main = new android.os.Handler(android.os.Looper.getMainLooper());
    private VideoEngine engine;
    private TorrentEngine torrent;
    private String kind;
    private long jobId,lastUpdate;
    private boolean interrupted,waiting,closed;
    private int retries;
    private Intent retry;
    private final Runnable resumeNetwork=()->{
        if(!waiting||closed)return;
        waiting=false;
        if(!NetworkPolicy.allowed(this)){stopWaiting("No suitable network. Retry when connected.");return;}
        Intent saved=retry;engine=null;torrent=null;
        onStartCommand(saved,0,0);
    };
    private final android.net.ConnectivityManager.NetworkCallback monitor=new android.net.ConnectivityManager.NetworkCallback(){
        @Override public void onLost(android.net.Network n){main.post(VideoService.this::networkChanged);}
        @Override public void onCapabilitiesChanged(android.net.Network n,android.net.NetworkCapabilities caps){main.post(VideoService.this::networkChanged);}
    };
    @Override public void onCreate(){
        super.onCreate();getSystemService(android.net.ConnectivityManager.class).registerDefaultNetworkCallback(monitor);
    }
    private void networkChanged(){
        if(closed||jobUrl==null)return;
        if(NetworkPolicy.allowed(this)){
            if(waiting){main.removeCallbacks(resumeNetwork);main.postDelayed(resumeNetwork,800);}
        }else if(!waiting){
            interrupted=true;
            if(torrent!=null)torrent.pause();
            if(engine!=null)engine.cancel();
        }
    }
    private void stopWaiting(String msg){
        waiting=false;main.removeCallbacks(resumeNetwork);
        if(cancelRequested&&torrent!=null)TorrentEngine.discard(this,jobId);
        state(cancelRequested?"canceled":torrent!=null?"paused":"failed",msg,null);
        stopForeground(STOP_FOREGROUND_REMOVE);stopSelf();
    }
    private String jobUrl, jobTitle;
    private volatile int percent = -1;
    private volatile boolean cancelRequested, pauseRequested;

    @Override public IBinder onBind(Intent intent) { return null; }

    private Notification notification(String title, String message, boolean active) {
        PendingIntent open = PendingIntent.getActivity(this, 0, new Intent(this, MainActivity.class).setAction(DownloadNotice.LIBRARY),
                PendingIntent.FLAG_IMMUTABLE | PendingIntent.FLAG_UPDATE_CURRENT);
        Notification.Builder n = new Notification.Builder(this, CHANNEL)
                .setSmallIcon(android.R.drawable.stat_sys_download)
                .setCategory(Notification.CATEGORY_PROGRESS)
                .setContentTitle(active&&percent>=0?title+" · "+percent+"%":title).setContentText(message)
                .setStyle(new Notification.BigTextStyle().bigText(message)).setContentIntent(open)
                .setOnlyAlertOnce(true).setOngoing(active).setAutoCancel(!active);
        if (active) n.setProgress(100, Math.max(0, percent), percent < 0).addAction(new Notification.Action.Builder(null, "Cancel",
                PendingIntent.getService(this, 1, new Intent(this, VideoService.class).setAction(CANCEL),
                        PendingIntent.FLAG_IMMUTABLE)).build());
        if (active && "Torrents".equals(kind)) n.addAction(new Notification.Action.Builder(null, "Pause",
                PendingIntent.getService(this, 2, new Intent(this, VideoService.class).setAction(PAUSE), PendingIntent.FLAG_IMMUTABLE)).build());
        if(!active&&pauseRequested&&TorrentEngine.resumable(this,jobId)){
            Intent resume=new Intent(this,VideoService.class).putExtra("torrent",true).putExtra("jobId",jobId).putExtra("url",jobUrl).putExtra("title",jobTitle);
            n.addAction(new Notification.Action.Builder(null,"Resume",PendingIntent.getForegroundService(this,(int)jobId,resume,PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT)).build());
        }
        return n.build();
    }

    private void state(String phase, String message, Uri file) {
        MediaHistory.update(this, jobId, jobUrl, jobTitle, kind, phase, message, file == null ? "" : file.toString(), percent);
        getSharedPreferences(STATE, MODE_PRIVATE).edit().putString("phase", phase)
                .putString("message", message).putString("file", file == null ? "" : file.toString()).apply();
    }

    @Override public int onStartCommand(Intent intent, int flags, int startId) {
        if (intent == null) { stopSelf(); return START_NOT_STICKY; }
        if(intent.hasExtra("target")&&intent.getLongExtra("target",-1)!=jobId){
            if(engine==null&&torrent==null)stopSelf();
            return START_NOT_STICKY;
        }
        if (PAUSE.equals(intent.getAction())) {
            if(waiting){stopWaiting("Paused");return START_NOT_STICKY;}
            if(torrent!=null){pauseRequested=true;torrent.pause();}
            return START_NOT_STICKY;
        }
        if (CANCEL.equals(intent.getAction())) {
            cancelRequested = true;
            if(waiting){stopWaiting("Canceled");return START_NOT_STICKY;}
            if (engine != null) engine.cancel();
            else if (torrent != null) torrent.cancel();
            else stopSelf();
            return START_NOT_STICKY;
        }
        if (engine != null || torrent != null) return START_NOT_STICKY;
        String url = intent.getStringExtra("url"), title = intent.getStringExtra("title");
        String selector = intent.getStringExtra("selector"), container = intent.getStringExtra("container");
        jobId = intent.getLongExtra("jobId", System.currentTimeMillis()); interrupted=false;retry=new Intent(intent).putExtra("jobId",jobId);jobUrl = url; jobTitle = title;
        boolean isTorrent = intent.getBooleanExtra("torrent", false); kind = isTorrent ? "Torrents" : intent.getBooleanExtra("audio",false)?"Music":"Video";
        cancelRequested = false; pauseRequested = false; percent = -1;
        NotificationManager notifications = getSystemService(NotificationManager.class);
        notifications.createNotificationChannel(new NotificationChannel(CHANNEL, "Media and torrents", NotificationManager.IMPORTANCE_LOW));
        notifications.cancel((int)(jobId%1000000000)+100);
        startForeground(NOTICE, notification("Downloading " + (isTorrent ? "torrent" : "Music".equals(kind)?"audio":"video"), title, true));
        state("active", title, null);
        VideoEngine transfer = isTorrent ? null : new VideoEngine(this);
        TorrentEngine torrentTransfer = isTorrent ? new TorrentEngine(this) : null;
        engine = transfer; torrent = torrentTransfer;
        VideoEngine.Progress callback = (value, phase) -> main.post(() -> {
            if (engine != transfer || torrent != torrentTransfer) return;
            long now=android.os.SystemClock.elapsedRealtime();
            if(now-lastUpdate<900&&value<99)return;
            lastUpdate=now;percent = value; state("active", phase, null);
            notifications.notify(NOTICE, notification("Downloading " + (isTorrent ? "torrent" : "Music".equals(kind)?"audio":"video"), title + " · " + phase, true));
        });
        if (transfer != null) transfer.setProgress(callback);
        boolean organize = intent.getBooleanExtra("organize", true);

        worker.execute(() -> {
            Uri file = null;
            String error = null;
            try {
                if(!NetworkPolicy.allowed(this)){throw new java.io.IOException("Check your network preferences and retry.");}
                file = isTorrent ? (TorrentEngine.resumable(this,jobId) ? torrentTransfer.download(jobId, callback) : torrentTransfer.download(url, callback)) : transfer.download(url, new VideoEngine.Format(selector, kind.equals("Music")?"Audio":"Video", container), title, organize);
            } catch (Exception e) { error = e.getMessage() == null ? "The media engine could not finish." : e.getMessage(); }
            final Uri result = file;
            final String failure = error;
            main.post(() -> {
                if(closed)return;
                if(result==null&&!cancelRequested&&!pauseRequested&&(interrupted||!NetworkPolicy.allowed(this))&&retries++<3){
                    waiting=true;state("active","Waiting for network",null);
                    notifications.notify(NOTICE,notification(title,"Waiting for network",true));
                    main.postDelayed(resumeNetwork,NetworkPolicy.allowed(this)?1200:120000);
                    return;
                }
                boolean ok = result != null;
                if (ok) percent = 100;
                state(ok ? "finished" : pauseRequested ? "paused" : cancelRequested ? "canceled" : "failed", ok ? title : pauseRequested ? "Paused · resume from saved pieces" : cancelRequested ? "Canceled by user" : failure, result);
                stopForeground(STOP_FOREGROUND_REMOVE);
                notifications.notify((int)(jobId%1000000000)+100, notification(ok ? kind + " saved" : pauseRequested ? "Torrent paused" : kind + " download stopped",
                        ok ? title : pauseRequested?"Resume from saved pieces":failure, false));
                engine = null; torrent = null;
                stopSelf();
            });
        });
        return START_NOT_STICKY;
    }

    @Override public void onTimeout(int startId, int fgsType) {
        if (engine != null) engine.cancel();
        if (torrent != null) torrent.pause();
        closed=true;
        state("failed", "Android reached its background transfer time limit.", null);
        stopForeground(STOP_FOREGROUND_REMOVE);
        stopSelf();
    }

    @Override public void onDestroy() {
        if (engine != null) engine.cancel();
        if (torrent != null) torrent.pause();
        closed=true;
        getSystemService(android.net.ConnectivityManager.class).unregisterNetworkCallback(monitor);
        main.removeCallbacks(resumeNetwork);worker.shutdown();
        super.onDestroy();
    }
}





