package app.willdm;

import android.content.Context;
import java.io.*;
import java.util.*;

final class DomainFilter {
    private static volatile String[] domains;
    private static boolean loading;
    static synchronized void prepare(Context context){
        if(loading||domains!=null)return;
        loading=true;
        Context app=context.getApplicationContext();
        new Thread(()->{
            try(BufferedReader r=new BufferedReader(new InputStreamReader(app.getAssets().open("filters/light.txt"),"UTF-8"))){
                ArrayList<String> entries=new ArrayList<>(110000);
                for(String line;(line=r.readLine())!=null;)if(!line.isEmpty()&&!line.startsWith("#"))entries.add(line.trim());
                Collections.sort(entries);
                domains=entries.toArray(new String[0]);
                EasyRules.load(app);
            }catch(IOException e){synchronized(DomainFilter.class){loading=false;}}
        },"Browser filters").start();
    }
    static int count(){return domains==null?0:domains.length;}
    static boolean matches(String value){
        String[] list=domains;
        if(value==null||list==null)return false;
        String name=value.toLowerCase(Locale.ROOT);
        if(name.endsWith("."))name=name.substring(0,name.length()-1);
        for(int p=name.indexOf('.');p>=0;p=name.indexOf('.')){
            if(Arrays.binarySearch(list,name)>=0)return true;
            name=name.substring(p+1);
        }
        return false;
    }
}
