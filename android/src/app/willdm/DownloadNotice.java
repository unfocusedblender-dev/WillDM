package app.willdm;

import android.app.*;
import android.content.*;
import android.database.Cursor;

public final class DownloadNotice extends BroadcastReceiver {
    static final String LIBRARY="app.willdm.LIBRARY";
    private static final String CHANNEL="direct-results";

    @Override public void onReceive(Context c, Intent intent){
        if(!DownloadManager.ACTION_DOWNLOAD_COMPLETE.equals(intent.getAction()))return;
        long id=intent.getLongExtra(DownloadManager.EXTRA_DOWNLOAD_ID,-1);
        if(id<0)return;
        NotificationManager nm=c.getSystemService(NotificationManager.class);
        if(!nm.areNotificationsEnabled())return;
        DownloadManager dm=c.getSystemService(DownloadManager.class);
        try(Cursor row=dm.query(new DownloadManager.Query().setFilterById(id))){
            if(row==null||!row.moveToFirst())return;
            int status=row.getInt(row.getColumnIndexOrThrow(DownloadManager.COLUMN_STATUS));
            if(status!=DownloadManager.STATUS_SUCCESSFUL&&status!=DownloadManager.STATUS_FAILED)return;
            String name=row.getString(row.getColumnIndexOrThrow(DownloadManager.COLUMN_TITLE));
            String mime=row.getString(row.getColumnIndexOrThrow(DownloadManager.COLUMN_MEDIA_TYPE));
            String title=status==DownloadManager.STATUS_FAILED?"Download failed":FileRules.isPage(mime)?"Link returned a web page":"Download complete";
            nm.createNotificationChannel(new NotificationChannel(CHANNEL,"Download results",NotificationManager.IMPORTANCE_DEFAULT));
            PendingIntent open=PendingIntent.getActivity(c,0,new Intent(c,MainActivity.class).setAction(LIBRARY),
                PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
            nm.notify("direct",(int)id,new Notification.Builder(c,CHANNEL)
                .setSmallIcon(android.R.drawable.stat_sys_download_done).setContentTitle(title)
                .setContentText(name).setContentIntent(open).setAutoCancel(true).build());
        }catch(RuntimeException ignored){ /* The user may remove a download before delivery. */ }
    }
}
