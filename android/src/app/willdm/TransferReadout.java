package app.willdm;

import java.util.regex.*;

/** Present engine measurements without exposing the console output to the UI. */
final class TransferReadout {
    String state, amount="", speed="", eta="", upload="", uploaded="", connections="", seeds="";
    int percent=-1;
    static final Pattern FIELD=Pattern.compile("(?:^|\\s)(Connections|Seeds|DL|UL|ETA|Size)\\s+([^\\s]+)");
    static final Pattern TIME=Pattern.compile("(\\d+)([dhms])");
    static String duration(long seconds){
        if(seconds>=3600)return seconds/3600+"h "+seconds/60%60+"m";
        if(seconds>=60)return seconds/60+"m "+seconds%60+"s";
        return seconds+"s";
    }
    static String units(String s){
        if(s==null||s.contains("Unknown")||s.contains("N/A")||s.contains("NA"))return "";
        return s.trim().replaceAll("(?<=\\d)(?=[KMGT]?i?B)"," ").replace("KiB","KB").replace("MiB","MB").replace("GiB","GB").replace("TiB","TB");
    }
    static String rate(String value){
        String s=units(value);
        return s.isEmpty()||s.endsWith("/s")?s:s+"/s";
    }
    void parse(String msg){
        if(msg.contains(" • ")){
            state=msg.startsWith("Seeding")?"Seeding":"Downloading";
            Matcher m=FIELD.matcher(msg);
            while(m.find()){
                String v=m.group(2);
                switch(m.group(1)){
                    case "Size":amount=units(v).replace("/"," / ");break;
                    case "Connections":connections=v;break;
                    case "Seeds":seeds=v;break;
                    case "DL":speed=rate(v);break;
                    case "UL":
                        int i=v.indexOf('(');
                        upload=rate(i<0?v:v.substring(0,i));
                        if(i>=0)uploaded=units(v.substring(i+1).replace(")",""));
                        break;
                    case "ETA":
                        Matcher t=TIME.matcher(v);StringBuilder b=new StringBuilder();
                        while(t.find())b.append(t.group()).append(" ");
                        eta=b.toString().trim();break;
                }
            }
        }else if(msg.contains(" · ")){
            String[] fields=msg.split(" · ");
            if(fields.length>=3){
                amount=units(fields[0]);speed=rate(fields[1]);eta=units(fields[2]);
            }
        }else if(msg.equals("Saving file")||msg.equals("Waiting for network")||msg.equals("Merging tracks"))state=msg;
    }
}
