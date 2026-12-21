package app.willdm;

import java.io.*;
import java.nio.charset.StandardCharsets;
import java.util.*;

final class TorrentMeta {
    static final class Item {
        final int index; final String path; final long length;
        Item(int index, String path, long length) { this.index=index; this.path=path; this.length=length; }
    }
    final String title; final List<Item> files;
    TorrentMeta(String title,List<Item> files){this.title=title;this.files=files;}

    static TorrentMeta read(File file) throws IOException {
        if (file.length() < 1 || file.length() > 16*1024*1024) throw new IOException("Torrent metadata is too large or empty.");
        byte[] bytes=java.nio.file.Files.readAllBytes(file.toPath());
        Object value=new Decoder(bytes).read(0);
        Map<?,?> info=map(map(value).get("info"));
        String title=component(info.get("name"));
        List<Item> files=new ArrayList<>();
        if (info.get("files") instanceof List) {
            for(Object entry:(List<?>)info.get("files")) {
                Map<?,?> f=map(entry);
                Object parts=f.get("path");
                if(!(parts instanceof List)||((List<?>)parts).isEmpty())throw new IOException("Invalid torrent path.");
                StringBuilder path=new StringBuilder(title);
                for(Object part:(List<?>)parts)path.append('/').append(component(part));
                files.add(new Item(files.size()+1,path.toString(),length(f.get("length"))));
                if(files.size()>20000)throw new IOException("Torrent has too many files.");
            }
        } else files.add(new Item(1,title,length(info.get("length"))));
        if(files.isEmpty())throw new IOException("No torrent files.");
        Set<String> paths=new HashSet<>();
        for(Item item:files)if(!paths.add(item.path))throw new IOException("Duplicate torrent path.");
        return new TorrentMeta(title,files);
    }
    static Map<?,?> map(Object o)throws IOException{if(!(o instanceof Map))throw new IOException("Invalid torrent metadata.");return (Map<?,?>)o;}
    static long length(Object o)throws IOException{if(!(o instanceof Long)||(Long)o<0)throw new IOException("Invalid torrent length.");return (Long)o;}
    static String component(Object o)throws IOException{
        if(!(o instanceof byte[]))throw new IOException("Invalid torrent filename.");
        String s=new String((byte[])o,StandardCharsets.UTF_8);
        if(s.isEmpty()||s.equals(".")||s.equals("..")||s.indexOf('/')>=0||s.indexOf('\\')>=0||s.indexOf(0)>=0)
            throw new IOException("Unsafe torrent filename.");
        return s;
    }
    private static final class Decoder {
        final byte[] data; int p;
        Decoder(byte[] data){this.data=data;}
        int peek()throws IOException{if(p>=data.length)throw new EOFException("Incomplete torrent metadata.");return data[p]&255;}
        Object read(int depth)throws IOException{
            if(depth>40)throw new IOException("Torrent metadata is too deeply nested.");
            int c=peek();
            if(c=='i'){p++;int start=p;while(peek()!='e')p++;try{return Long.parseLong(new String(data,start,p++-start,StandardCharsets.US_ASCII));}catch(NumberFormatException e){throw new IOException("Invalid torrent number.");}}
            if(c=='l'){p++;List<Object> list=new ArrayList<>();while(peek()!='e')list.add(read(depth+1));p++;return list;}
            if(c=='d'){p++;Map<String,Object> map=new HashMap<>();while(peek()!='e'){Object key=read(depth+1);if(!(key instanceof byte[]))throw new IOException("Invalid torrent key.");map.put(new String((byte[])key,StandardCharsets.UTF_8),read(depth+1));}p++;return map;}
            int count=0; while(peek()!=':'){int digit=peek()-'0';if(digit<0||digit>9||count>data.length/10)throw new IOException("Invalid torrent string.");count=count*10+digit;p++;}p++;
            if(count>data.length-p)throw new EOFException("Incomplete torrent string.");
            byte[] result=Arrays.copyOfRange(data,p,p+count);p+=count;return result;
        }
    }
}
