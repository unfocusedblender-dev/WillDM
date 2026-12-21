package app.willdm;

import android.content.*;
import android.net.Uri;
import android.os.Environment;
import android.provider.MediaStore;
import java.io.*;
import java.util.*;
import java.util.regex.*;

final class TorrentEngine {
    private final Context context;
    private volatile Process process;
    private volatile boolean canceled;
    TorrentEngine(Context context) { this.context = context.getApplicationContext(); }
    void cancel() { canceled = true; if (process != null) process.destroy(); }

    private volatile boolean paused;
    void pause() { paused = true; if (process != null) process.destroy(); }
    static File workspace(Context context,long id) { return new File(context.getFilesDir(),"torrent-job-"+id); }
    static boolean resumable(Context context,long id) { return new File(workspace(context,id),"selection.txt").isFile(); }
    static void discard(Context context,long id) { clean(workspace(context,id)); }

    private void initialize() throws Exception {
        new VideoEngine(context).initialize();
        File runtime = new File(context.getFilesDir(),"torrent-runtime");
        synchronized(TorrentEngine.class) {
            if(!runtime.isDirectory()&&!runtime.mkdirs())throw new IOException("Torrent runtime unavailable.");
            File ready=new File(runtime,".ready");
            if(!ready.exists()){
                VideoEngine.unzip(new File(context.getApplicationInfo().nativeLibraryDir,"libaria2c.zip.so"),runtime);
                ready.createNewFile();
            }
        }
    }

    private Process launch(List<String> options,File log) throws Exception {
        initialize();
        if(canceled || paused)throw new InterruptedIOException("Transfer stopped.");
        File python=new File(context.getFilesDir(),"media-runtime-0181/python/usr");
        File runtime=new File(context.getFilesDir(),"torrent-runtime");
        List<String> args=new ArrayList<>();
        args.add(new File(context.getApplicationInfo().nativeLibraryDir,"libaria2c.so").getPath());
        args.add("--ca-certificate="+new File(python,"etc/tls/cert.pem").getPath());
        args.addAll(options);
        ProcessBuilder builder=new ProcessBuilder(args).redirectErrorStream(true).redirectOutput(log);
        builder.environment().put("LD_LIBRARY_PATH",new File(runtime,"usr/lib").getPath()+":"+new File(python,"lib").getPath());
        process=builder.start();
        if(canceled || paused)process.destroy();
        return process;
    }

    TorrentMeta prepare(String source,long id) throws Exception {
        File work=workspace(context,id);
        if(!work.isDirectory()&&!work.mkdirs())throw new IOException("Cannot prepare torrent.");
        File metadata=new File(work,"input.torrent");
        if(source.startsWith("magnet:?")){
            File log=new File(work,"metadata.log");
            Process task=launch(Arrays.asList("--dir="+work.getPath(),"--bt-metadata-only=true","--bt-save-metadata=true",
                    "--bt-stop-timeout=60","--seed-time=0","--console-log-level=warn",source),log);
            if(!task.waitFor(75,java.util.concurrent.TimeUnit.SECONDS)){task.destroy();throw new IOException("No torrent metadata received from peers. Try again later.");}
            if(canceled)throw new InterruptedIOException("Metadata canceled.");
            File[] files=work.listFiles((dir,name)->name.endsWith(".torrent")&&!name.equals("input.torrent"));
            if(task.exitValue()!=0||files==null||files.length!=1||!files[0].renameTo(metadata))throw new IOException("Unable to retrieve torrent metadata from peers.");
            process=null;
        } else {
            try(InputStream input=context.getContentResolver().openInputStream(Uri.parse(source));OutputStream out=new FileOutputStream(metadata)){
                if(input==null)throw new IOException("Unable to open torrent file.");
                copy(input,out);
            }
        }
        return TorrentMeta.read(metadata);
    }

    static void select(Context context,long id,List<Integer> indexes) throws Exception {
        File work=workspace(context,id);
        TorrentMeta meta=TorrentMeta.read(new File(work,"input.torrent"));
        if(indexes.isEmpty())throw new IOException("Choose at least one file.");
        for(int index:indexes)if(index<1||index>meta.files.size())throw new IOException("Invalid file index.");
        StringJoiner selected=new StringJoiner(",");
        for(int index:new TreeSet<>(indexes))selected.add(Integer.toString(index));
        File next=new File(work,"selection.tmp");
        java.nio.file.Files.write(next.toPath(),selected.toString().getBytes(java.nio.charset.StandardCharsets.UTF_8));
        android.system.Os.rename(next.getPath(),new File(work,"selection.txt").getPath());
    }

    Uri download(String source,VideoEngine.Progress progress) throws Exception {
        long id=System.currentTimeMillis();TorrentMeta m=prepare(source,id);
        List<Integer> all=new ArrayList<>();for(TorrentMeta.Item item:m.files)all.add(item.index);
        select(context,id,all);return download(id,progress);
    }

    Uri download(long id,VideoEngine.Progress progress) throws Exception {
        File work=workspace(context,id),payload=new File(work,"payload"),metadata=new File(work,"input.torrent");
        TorrentMeta meta=TorrentMeta.read(metadata);
        String selected=new String(java.nio.file.Files.readAllBytes(new File(work,"selection.txt").toPath()),java.nio.charset.StandardCharsets.UTF_8).trim();
        Set<Integer> indexes=new HashSet<>();
        for(String value:selected.split(","))indexes.add(Integer.parseInt(value));
        if(!payload.isDirectory()&&!payload.mkdirs())throw new IOException("Cannot create torrent destination.");
        List<Uri> published=new ArrayList<>();
        boolean finished=false;
        try {
            File log=new File(work,"aria2.log");
            SharedPreferences prefs=context.getSharedPreferences("library",0);
            int minutes=new int[]{0,5,15}[prefs.getInt("seed",0)];
            String limit=new String[]{"0","512K","1M","5M"}[prefs.getInt("limit",0)];
            Process task=launch(Arrays.asList("--dir="+payload.getPath(),"--seed-time="+minutes,"--seed-ratio=0.0","--max-download-limit="+limit,"--allow-overwrite=false","--auto-file-renaming=false",
                    "--continue=true","--check-integrity=true","--file-allocation=none","--auto-save-interval=1",
                    "--summary-interval=1","--console-log-level=warn","--download-result=hide","--select-file="+selected,
                    metadata.getPath()),log);
            Pattern percent=Pattern.compile("\\((\\d+)%\\)");
            try(RandomAccessFile reader=new RandomAccessFile(log,"r")){
                while(!task.waitFor(1,java.util.concurrent.TimeUnit.SECONDS)){
                    String line;while((line=reader.readLine())!=null){
                        Matcher m=percent.matcher(line);if(m.find()){
                            int p=Integer.parseInt(m.group(1));
                            StringBuilder stats=new StringBuilder();
                            Matcher size=Pattern.compile("([0-9.]+[KMGT]?i?B/[0-9.]+[KMGT]?i?B)").matcher(line);
                            if(size.find())stats.append("Size ").append(size.group(1)).append("  ");
                            Matcher data=Pattern.compile("(CN|SD|UL|DL|ETA):([^ ]+)").matcher(line.replace("]",""));
                            while(data.find())stats.append(data.group(1).replace("CN","Connections").replace("SD","Seeds")).append(" ").append(data.group(2)).append("  ");
                            progress.update(p,(p==100&&minutes>0?"Seeding":"Receiving pieces")+" • "+stats);
                        }
                    }
                }
            }
            if(paused||canceled)throw new InterruptedIOException(paused?"Paused.":"Canceled.");
            if(task.exitValue()!=0)throw new IOException("Torrent transfer failed (aria2 exit "+task.exitValue()+").");
            for(TorrentMeta.Item item:meta.files)if(indexes.contains(item.index)){
                File file=new File(payload,item.path);
                if(!file.isFile()||file.length()!=item.length)throw new IOException("Selected file is incomplete: "+item.path);
                publish(payload,file,published);
            }
            if(published.isEmpty())throw new IOException("No selected files were saved.");
            finished=true;return published.size()==1?published.get(0):Uri.EMPTY;
        }catch(Exception e){for(Uri uri:published)context.getContentResolver().delete(uri,null,null);throw e;}
        finally{
            if(process!=null)process.destroy();process=null;
            if(finished||canceled)clean(work);
        }
    }

    private void publish(File root, File file, List<Uri> saved) throws IOException {
        if (canceled || paused) throw new InterruptedIOException("Transfer stopped.");
        if (!file.getCanonicalPath().startsWith(root.getCanonicalPath() + File.separator) && !file.equals(root))
            throw new IOException("Invalid torrent output path.");
        if (file.isDirectory()) {
            File[] children = file.listFiles();
            if (children != null) for (File child : children) publish(root,child,saved);
            return;
        }
        if (file.getName().endsWith(".aria2")) return;
        String relative = root.toURI().relativize(file.getParentFile().toURI()).getPath();
        ContentValues fields = new ContentValues();
        fields.put(MediaStore.Downloads.DISPLAY_NAME, FileRules.safeName(file.getName()));
        fields.put(MediaStore.Downloads.RELATIVE_PATH, Environment.DIRECTORY_DOWNLOADS + "/"+new String[]{"WillDM/Torrents/","WillDM/","WillDM/Shared/"}[context.getSharedPreferences("library",0).getInt("folder",0)] + relative);
        fields.put(MediaStore.Downloads.MIME_TYPE, "application/octet-stream");
        fields.put(MediaStore.Downloads.IS_PENDING, 1);
        ContentResolver resolver = context.getContentResolver();
        Uri uri = resolver.insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, fields);
        if (uri == null) throw new IOException("Could not save torrent file.");
        saved.add(uri);
        try (InputStream input = new FileInputStream(file); OutputStream output = resolver.openOutputStream(uri)) {
            if (output == null) throw new IOException("Could not open torrent destination.");
            copy(input, output);
        }
        fields.clear(); fields.put(MediaStore.Downloads.IS_PENDING,0); resolver.update(uri,fields,null,null);
    }

    private void copy(InputStream input, OutputStream output) throws IOException {
        byte[] buffer = new byte[65536];
        for (int n; (n = input.read(buffer)) != -1;) {if(canceled||paused)throw new InterruptedIOException("Transfer stopped.");output.write(buffer,0,n);}
    }
    private static void clean(File file) {
        if (!java.nio.file.Files.isSymbolicLink(file.toPath()) && file.isDirectory()) { File[] files = file.listFiles(); if (files != null) for (File f : files) clean(f); }
        file.delete();
    }
}



