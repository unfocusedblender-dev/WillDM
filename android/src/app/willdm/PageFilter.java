package app.willdm;

import android.net.Uri;
import android.webkit.WebView;

/** Cosmetic rules never hide the player or the controls that contain it. */
final class PageFilter {
    private static final String GENERAL =
        "ins.adsbygoogle,[data-ad-slot],[data-ad-unit],[data-ad-client],.ad-slot,.advertisement,"+
        ".ad-banner,.banner-ad,.adsbygoogle,.ad-container,.ad-wrapper,.advertising-banner,"+
        "iframe[src*='doubleclick.net'],iframe[src*='googlesyndication.com'],[id^='google_ads_iframe_']";
    private static final String PLAYER =
        "a[href*='faphouse.'],a[href*='starmate.'],iframe[src*='starmate.'],iframe[src*='faphouse.'],"+
        "[class*='faphouse' i],[class*='ad-banner' i],[class*='ad-container' i],[class*='ad-wrapper' i],"+
        "[class*='native-ad' i],[class*='nativeAd'],[class*='premium-banner' i],[class*='promo-banner' i],"+
        "[data-role='ad'],[data-testid*='advert'],[data-role*='banner'],[data-el='ad'],[data-ad-id],"+
        "[class*='containerBottomSpot'],[class*='containerPauseSpot'],[class*='-xbanner'],[class*='-jdbanner'],"+
        "[class*='-jcam'],[class*='-jcams'],[class*='cams-wgt'],[class^='xplayer-banner'],[data-testid*='banner-section'],"+
        "[class*='sponsor' i],[class*='under-player-ad'],[class*='top-banner'],[class*='ads-block']";
    private static final String CLEAN =
        "(()=>{document.querySelector('style#willdm-cards')?.remove();"+
        "document.querySelectorAll('[data-willdm-ad]').forEach(n=>{n.style.display=n.getAttribute('data-willdm-ad');n.removeAttribute('data-willdm-ad')});})()";
    private static final String STYLE =
        "if(!document.documentElement||location.protocol!=='https:')return;"+
        "if(!document.querySelector('style#willdm-cards')){const s=document.createElement('style');"+
        "s.id='willdm-cards';s.textContent=\""+GENERAL+",[data-willdm-ad]{display:none!important}\";"+
        "(document.head||document.documentElement).appendChild(s);}";
    private static final String INSPECT =
        "const hide=n=>{if(n&&!n.matches('html,body,main,video')&&!n.querySelector('video,main,article')){if(!n.hasAttribute('data-willdm-ad'))n.setAttribute('data-willdm-ad',n.style.display);if(n.style.display!=='none')n.style.setProperty('display','none','important')}};"+
        "document.querySelectorAll(\""+PLAYER+"\").forEach(hide);"+
        "for(const n of document.querySelectorAll('a,button,span,small,[role=button],div[role=link],div[class*=badge],div[class*=label],img[alt]')){"+
        "if(n.closest('[data-willdm-ad]'))continue;const t=(n.textContent||n.alt||'').trim();"+
        "if(!t||t.length>100||!(/^(ad|advertisement|sponsored|private show|join now|start private chat|live cams?|sponsored content)$/i.test(t)||/faphouse|starmate[.]me/i.test(t)))continue;"+
        "let p=n,match=null;for(let i=0;i<8&&p&&p!==document.body;i++,p=p.parentElement){"+
        "if(p.querySelector('video,article,main,h1,nav')||p.clientHeight>260||(p.textContent||'').length>360)break;"+
        "if(p.clientWidth>innerWidth*.5&&p.clientHeight>20)match=p;}"+
        "if(match)hide(match);else if(t.length>3)hide(n.closest('a,button'));}";
    static String pick(float x,float y){
        return "(()=>{const v=window.visualViewport;let n=document.elementFromPoint("+x+"*(v?v.width:innerWidth),"+y+"*(v?v.height:innerHeight));"+
            "if(!n||n.closest('video,audio,input,textarea,select'))return false;"+
            "let best=null;for(let i=0;n&&i<9;i++,n=n.parentElement){"+
            "if(n.matches('body,html,main,nav,form,header,footer')||n.querySelector('video,audio,main,form,h1,nav'))break;"+
            "const rect=n.getBoundingClientRect();if(rect.height>innerHeight*.47)break;"+
            "if(rect.height>8&&rect.width>20)best=n;"+
            "if(n.matches('iframe,[data-ad-slot],.advertisement')||rect.width>innerWidth*.75&&rect.height>50)break;}"+
            "if(!best)return false;best.setAttribute('data-willdm-manual',best.style.display);"+
            "best.style.setProperty('display','none','important');return true;})()";
    }
    static final String UNDO="(()=>{const list=document.querySelectorAll('[data-willdm-manual]');"+
        "if(!list.length)return false;for(const n of list){n.style.display=n.getAttribute('data-willdm-manual');n.removeAttribute('data-willdm-manual')}return true;})()";
    static void apply(WebView view,String url,boolean enabled){
        if(url==null||!url.startsWith("https://"))return;
        Uri uri=Uri.parse(url);
        EasyRules.inject(view,uri.getHost(),enabled&&!BrowserRules.youtube(uri.getHost()));
        if(BrowserRules.youtube(uri.getHost())){
            view.evaluateJavascript(enabled?BrowserRules.APPLY:BrowserRules.CLEAR,null);
            return;
        }
        if(!enabled){view.evaluateJavascript(CLEAN,null);return;}
        boolean player=FileRules.supportedPlayer(uri.getHost(),"/videos/test");
        String scoped=player?"if(location.hostname==="+org.json.JSONObject.quote(uri.getHost())+"){"+INSPECT+"}":"";
        view.evaluateJavascript("(()=>{"+STYLE+scoped+"})()",null);
    }
}

