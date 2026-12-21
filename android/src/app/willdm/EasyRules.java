package app.willdm;

import android.content.Context;
import android.net.Uri;
import android.webkit.WebView;
import java.io.*;
import java.util.*;
import java.util.regex.Pattern;
import org.json.JSONObject;

/** A conservative subset of EasyList. Unsupported syntax never becomes a script. */
final class EasyRules {
    private static final Pattern DOMAIN=Pattern.compile("[a-z0-9][a-z0-9.-]*[.][a-z]{2,}");
    private static final Pattern CSS=Pattern.compile("(?:[.#][a-zA-Z_][a-zA-Z0-9_-]*|[a-zA-Z0-9-]*\\[[a-zA-Z0-9_-]+[\\^*$]?=\"[a-zA-Z0-9_:./?=&%-]+\"\\])");
    private static final Pattern PATH=Pattern.compile("/[a-zA-Z0-9./_-]{4,100}");
    private static volatile EasyRules active;
    private final Set<String> hosts=new HashSet<>(),paths=new HashSet<>();
    private final Map<String,Set<String>> hide=new HashMap<>(),allow=new HashMap<>();
    private final WeakHashMap<WebView,String> applied=new WeakHashMap<>();
    private int count;

    static void load(Context c)throws IOException{
        EasyRules rules=new EasyRules();
        try(BufferedReader r=new BufferedReader(new InputStreamReader(c.getAssets().open("filters/easylist.txt"),"UTF-8"))){
            for(String line;(line=r.readLine())!=null;)rules.parse(line);
        }
        active=rules;
    }
    void parse(String line){
        if(line.isEmpty()||line.startsWith("!")||line.startsWith("@@"))return;
        if(line.startsWith("||")&&line.endsWith("^")&&line.length()>4){
            String h=line.substring(2,line.length()-1);
            if(DOMAIN.matcher(h).matches()&&hosts.add(h))count++;
            return;
        }
        if(line.startsWith("/")&&PATH.matcher(line).matches()&&(line.endsWith("/")||line.endsWith(".js"))){
            if(paths.add(line.toLowerCase(Locale.ROOT)))count++;
            return;
        }
        int n=line.indexOf("##");boolean exception=n<0;
        if(exception)n=line.indexOf("#@#");
        if(n<0)return;
        String selector=line.substring(n+(exception?3:2));
        if(!CSS.matcher(selector).matches())return;
        String scope=line.substring(0,n);
        if(scope.contains("~"))return;
        for(String site:scope.split(",")){
            if(!site.isEmpty()&&!DOMAIN.matcher(site).matches())continue;
            (exception?allow:hide).computeIfAbsent(site,k->new LinkedHashSet<>()).add(selector);
        }
        count++;
    }
    static int count(){return active==null?0:active.count;}
    static boolean blocks(Uri u,boolean main){
        EasyRules rules=active;
        if(rules==null||u.getHost()==null)return false;
        String h=u.getHost().toLowerCase(Locale.ROOT);
        while(h.contains(".")){
            if(rules.hosts.contains(h))return true;
            h=h.substring(h.indexOf('.')+1);
        }
        if(main||u.getPath()==null)return false;
        String path=u.getPath().toLowerCase(Locale.ROOT);
        for(int i=path.indexOf('/');i>=0;i=path.indexOf('/',i+1)){
            int next=path.indexOf('/',i+1);
            int end=next<0?path.length():next+1;
            if(end-i<=101&&rules.paths.contains(path.substring(i,end)))return true;
            if(next>=0&&path.length()-i<=101&&rules.paths.contains(path.substring(i)))return true;
        }
        return false;
    }
    private String style(String host){
        Set<String> show=new HashSet<>(),selectors=new LinkedHashSet<>();
        List<String> scopes=new ArrayList<>();scopes.add("");
        if(FileRules.supportedPlayer(host,"/videos/test"))scopes.add("xhamster.com");
        while(host.contains(".")){scopes.add(host);host=host.substring(host.indexOf('.')+1);}
        for(String h:scopes){
            if(hide.containsKey(h))selectors.addAll(hide.get(h));
            if(allow.containsKey(h))show.addAll(allow.get(h));
        }
        selectors.removeAll(show);
        StringBuilder out=new StringBuilder();int n=0;
        for(String selector:selectors){
            if(n>0)out.append(',');
            out.append(selector);
            if(++n==64){out.append("{display:none!important}");n=0;}
        }
        if(n>0)out.append("{display:none!important}");
        return out.toString();
    }
    static void reset(WebView tab){if(active!=null)active.applied.remove(tab);}
    static void inject(WebView tab,String host,boolean enabled){
        EasyRules rules=active;
        if(rules==null||host==null)return;
        if(!enabled){
            reset(tab);tab.evaluateJavascript("document.querySelector('style#willdm-list')?.remove()",null);return;
        }
        if(host.equals(rules.applied.get(tab)))return;
        rules.applied.put(tab,host);
        tab.evaluateJavascript("(()=>{if(location.hostname!=="+JSONObject.quote(host)+"||!document.documentElement)return false;"+
            "let s=document.querySelector('style#willdm-list');if(!s){s=document.createElement('style');s.id='willdm-list';"+
            "s.textContent="+JSONObject.quote(rules.style(host))+";(document.head||document.documentElement).appendChild(s);}return true})()",
            result->{if(!"true".equals(result))reset(tab);});
    }
}
