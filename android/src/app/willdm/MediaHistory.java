package app.willdm;

import android.content.Context;
import android.content.SharedPreferences;
import org.json.JSONArray;
import org.json.JSONObject;
import java.util.ArrayList;
import java.util.List;

final class MediaHistory {
    static final class Entry {
        final long id,size;
        final String title, phase, message, file, kind, url;
        final int progress;
        Entry(JSONObject json) {
            size=json.optLong("size");id = json.optLong("id"); title = json.optString("title");
            phase = json.optString("phase"); message = json.optString("message");
            file = json.optString("file"); kind = json.optString("kind", "Video");
            url = json.optString("url"); progress = json.optInt("progress", -1);
        }
    }

    private static Entry live;
    private static SharedPreferences store(Context context) {
        return context.getSharedPreferences("media-library", Context.MODE_PRIVATE);
    }

    private static JSONObject read(Context context) {
        try { return new JSONObject(store(context).getString("entries", "{}")); }
        catch (Exception e) { return new JSONObject(); }
    }

    static synchronized List<Entry> list(Context context) {
        JSONObject json = read(context);
        List<Entry> entries = new ArrayList<>();
        java.util.Iterator<String> keys = json.keys();
        while (keys.hasNext()) {
            JSONObject item = json.optJSONObject(keys.next());
            if (item != null) entries.add(live!=null&&live.id==item.optLong("id")?live:new Entry(item));
        }
        entries.sort((a,b) -> Long.compare(b.id, a.id));
        return entries;
    }

    static synchronized void update(Context context, long id, String url, String title, String kind,
                                    String phase, String message, String file, int progress) {
        if(phase.equals("active")&&live!=null&&live.id==id){
            try{live=new Entry(new JSONObject().put("id",id).put("url",url).put("title",title).put("kind",kind).put("phase",phase).put("message",message).put("file",file).put("progress",progress));return;}catch(Exception ignored){}
        }
        JSONObject entries = read(context);
        try {
            long size=0;
            if(phase.equals("finished")&&!file.isEmpty())try(android.os.ParcelFileDescriptor p=context.getContentResolver().openFileDescriptor(android.net.Uri.parse(file),"r")){if(p!=null)size=p.getStatSize();}catch(Exception ignored){}
            entries.put(Long.toString(id), new JSONObject().put("id",id).put("url",url)
                    .put("title",title).put("kind",kind).put("phase",phase).put("message",message)
                    .put("file",file).put("size",size).put("progress",progress));
            if(phase.equals("active"))live=new Entry(entries.getJSONObject(Long.toString(id)));
            else if(live!=null&&live.id==id)live=null;
            store(context).edit().putString("entries",entries.toString()).apply();
        } catch (Exception e) { throw new IllegalStateException("Could not save transfer history", e); }
    }

    static synchronized void remove(Context context, long id) {
        JSONObject entries = read(context);
        entries.remove(Long.toString(id));
        store(context).edit().putString("entries",entries.toString()).apply();
    }
}
