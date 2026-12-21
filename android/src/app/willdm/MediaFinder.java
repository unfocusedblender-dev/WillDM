package app.willdm;

import android.net.Uri;
import java.util.*;
import org.json.JSONArray;

final class MediaFinder {
    // Only inspect resources the page exposes for playback, never a player's key material or cookies.
    static final String SCAN="(()=>{const out=[];"+
        "const add=s=>{if(s&&s.startsWith('https://')&&out.length<24&&!out.includes(s))out.push(s)};"+
        "const players=Array.from(document.querySelectorAll('video,audio')).sort((a,b)=>Number(a.paused)-Number(b.paused));"+
        "for(const p of players){if(p.mediaKeys||p.closest('[data-willdm-ad],.ad-showing,.advertisement'))continue;"+
        "add(p.currentSrc);add(p.src);for(const s of p.querySelectorAll('source'))add(s.src)}"+
        "for(const m of document.querySelectorAll('meta[property^=\\\"og:video\\\"],meta[name=\\\"twitter:player:stream\\\"]'))add(m.content);"+
        "for(const a of document.querySelectorAll('a[download],a[href*=\\\".mp4\\\"],a[href*=\\\".webm\\\"],a[href*=\\\".mp3\\\"]'))if(!a.closest('[data-willdm-ad]'))add(a.href);"+
        "return out})()";
    static boolean direct(String url){
        if(url==null||!url.startsWith("https://")||url.length()>8192)return false;
        Uri u=Uri.parse(url);
        if(u.getUserInfo()!=null||u.getHost()==null||u.getPath()==null||BrowserRules.adRequest(u))return false;
        return u.getPath().toLowerCase(Locale.ROOT).matches(".*[.](mp4|m4v|mov|webm|mp3|m4a|ogg|opus|flac|wav|mkv|aac)");
    }
    static List<String> read(String result){
        List<String> items=new ArrayList<>();
        try{
            JSONArray arr=new JSONArray(result);
            for(int i=0;i<arr.length()&&items.size()<16;i++){
                String url=arr.optString(i);
                if(direct(url)&&!items.contains(url))items.add(url);
            }
        }catch(Exception ignored){}
        return items;
    }
}
