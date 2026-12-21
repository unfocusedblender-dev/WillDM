package app.willdm;

import java.util.Locale;

final class BrowserRules {
    private static final String[] ADS={
        "doubleclick.net","googlesyndication.com","googleadservices.com","adservice.google.com",
        "ads.yahoo.com","adnxs.com","adsrvr.org","pubmatic.com","rubiconproject.com",
        "openx.net","criteo.com","criteo.net","taboola.com","outbrain.com","amazon-adsystem.com",
        "adform.net","ads-twitter.com","moatads.com","popads.net","popcash.net","adcolony.com"
    };
    static boolean blocked(String host){
        if(host==null)return false;
        host=host.toLowerCase(Locale.ROOT).replaceFirst("[.]$","");
        for(String domain:ADS)if(host.equals(domain)||host.endsWith("."+domain))return true;
        return false;
    }
    static boolean youtube(String host){
        if(host==null)return false;
        String h=host.toLowerCase(Locale.ROOT);
        return h.equals("youtube.com")||h.endsWith(".youtube.com")||
               h.equals("youtube-nocookie.com")||h.endsWith(".youtube-nocookie.com");
    }
    static boolean partner(String host){
        if(host==null)return false;
        String h=host.toLowerCase(Locale.ROOT);
        return h.equals("faphouse.com")||h.endsWith(".faphouse.com")||h.equals("starmate.me")||h.endsWith(".starmate.me");
    }
    static boolean adRequest(android.net.Uri uri){
        if(blocked(uri.getHost())||partner(uri.getHost())||DomainFilter.matches(uri.getHost()))return true;
        if(!youtube(uri.getHost()))return false;
        String path=uri.getPath();
        return path!=null&&(path.startsWith("/pagead/")||path.startsWith("/api/stats/ads")||
            path.startsWith("/get_midroll_info")||path.startsWith("/youtubei/v1/player/ad_break")||
            path.startsWith("/ptracking/ads/")||path.startsWith("/ad_data/"));
    }

    // Scope every DOM operation to YouTube, including callbacks queued before a navigation.
    private static final String GUARD="if(location.protocol!=='https:'||!['youtube.com','youtube-nocookie.com'].some(d=>location.hostname===d||location.hostname.endsWith('.'+d)))return;";
    private static final String HIDE=
        "ytm-ad-slot-renderer,ytm-promoted-sparkles-web-renderer,ytm-promoted-video-renderer,"+
        "ytm-display-ad-renderer,ytm-companion-ad-renderer,ytm-in-feed-ad-layout-renderer,"+
        "ytm-promoted-sparkles-text-search-renderer,ytm-statement-banner-renderer[is-ad],"+
        "ytd-ad-slot-renderer,ytd-promoted-sparkles-web-renderer,ytd-display-ad-renderer,"+
        "ytd-in-feed-ad-layout-renderer,ytd-promoted-video-renderer,ytd-companion-slot-renderer,"+
        "ytd-action-companion-ad-renderer,ytd-player-legacy-desktop-watch-ads-renderer,"+
        "ytd-banner-promo-renderer[is-ad],#masthead-ad,"+
        "ytm-rich-item-renderer:has(ytm-ad-slot-renderer),ytd-rich-item-renderer:has(ytd-ad-slot-renderer)";
    static final String APPLY="(()=>{"+GUARD+
        "if(!document.documentElement)return;let style=document.querySelector('style#willdm-yt-filter');"+
        "if(!style){style=document.createElement('style');style.id='willdm-yt-filter';"+
        "style.textContent='"+HIDE.replace(",ytm-rich-item-renderer:has","{display:none!important}ytm-rich-item-renderer:has")+"{display:none!important}';"+
        "(document.head||document.documentElement).appendChild(style);}"+
        "})()";
    static final String CLEAR="(()=>{"+GUARD+"document.querySelector('style#willdm-yt-filter')?.remove()})()";
    static boolean videoPage(String value){
        try{
            java.net.URI u=java.net.URI.create(value);
            String path=u.getPath();
            switch(FileRules.videoPlatform(u)){
                case "Web":return true;
                case "YouTube":return u.getHost().equalsIgnoreCase("youtu.be")||path.startsWith("/watch")||path.startsWith("/shorts/")||path.startsWith("/embed/")||path.startsWith("/live/");
                case "Instagram":return path.matches("/(reels?|tv|p)/.+");
                case "Facebook":return path.contains("/videos/")||path.contains("/reel/")||path.startsWith("/watch")||u.getHost().equals("fb.watch");
                default:return false;
            }
        }catch(Exception e){return false;}
    }
}

