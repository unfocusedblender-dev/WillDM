package app.willdm;

import android.content.ContentValues;
import android.content.Context;
import android.net.Uri;
import android.os.Environment;
import android.provider.MediaStore;
import org.json.JSONArray;
import org.json.JSONObject;
import java.io.*;
import java.util.*;

final class VideoEngine {
    static final class Format {
        final String selector, label, container;
        Format(String selector, String label, String container) {
            this.selector = selector; this.label = label; this.container = container;
        }
    }
    static final class Track {
        final String label;
        final boolean original;
        final Map<String,Format> variants=new LinkedHashMap<>();
        final Map<Integer, Format> qualities = new TreeMap<>(Collections.reverseOrder());
        Track(String label, boolean original) { this.label = label; this.original = original; }
        @Override public String toString() { return label; }
    }
    static final class Video {
        String thumbnail="",duration="";
        final String title;
        final List<Track> tracks;
        Video(String title, List<Track> tracks) { this.title = title; this.tracks = tracks; }
    }
    private final Context context;
    private final File nativeDir, runtime;
    private volatile Process process;
    private volatile boolean cancelled;
    interface Progress { void update(int percent, String phase); }
    private Progress progress;
    void setProgress(Progress callback) { progress = callback; }

    VideoEngine(Context context) {
        this.context = context.getApplicationContext();
        nativeDir = new File(context.getApplicationInfo().nativeLibraryDir);
        runtime = new File(context.getFilesDir(), "media-runtime-0181");
    }

    void cancel() {
        cancelled = true;
        Process current = process;
        if (current != null) current.destroy();
    }

    private void checkCancelled() throws InterruptedIOException {
        if (cancelled) throw new InterruptedIOException("Video operation canceled.");
    }

    void initialize() throws Exception {
        synchronized (VideoEngine.class) {
            File ready = new File(runtime, ".ready");
            if (ready.exists()) { refreshToolLinks(); return; }
            if (!runtime.isDirectory() && !runtime.mkdirs()) throw new IOException("Cannot create media workspace.");
            for (String archive : new String[]{"libpython.zip.so", "libffmpeg.zip.so"}) {
                File source = new File(nativeDir, archive);
                if (!source.isFile()) throw new IOException("The media engine is unavailable on this device.");
                File dest = new File(runtime, archive.equals("libpython.zip.so") ? "python" : "ffmpeg-runtime");
                if (!dest.isDirectory() && !dest.mkdirs()) throw new IOException("Cannot create media runtime directory.");
                unzip(source, dest);
            }
            try (InputStream input = context.getAssets().open("yt-dlp");
                    OutputStream output = new FileOutputStream(new File(runtime, "yt-dlp"))) {
                copy(input, output);
            }
            refreshToolLinks();
            if (!ready.createNewFile()) throw new IOException("Cannot initialize media engine.");
        }
    }

    private void refreshToolLinks() throws Exception {
        // Android replaces the native-library path on every in-place APK update.
        for (String tool : new String[]{"ffmpeg", "ffprobe"}) {
            File link = new File(runtime, tool);
            String target = new File(nativeDir, "lib" + tool + ".so").getPath();
            try {
                if (target.equals(android.system.Os.readlink(link.getPath()))) continue;
            } catch (android.system.ErrnoException e) {
                if (e.errno != android.system.OsConstants.ENOENT) throw e;
            }
            File replacement = new File(runtime, tool + "-" + UUID.randomUUID());
            try {
                android.system.Os.symlink(target, replacement.getPath());
                android.system.Os.rename(replacement.getPath(), link.getPath());
            } finally { replacement.delete(); }
        }
    }

    static void unzip(File archive, File directory) throws Exception {
        String root = directory.getCanonicalPath() + File.separator;
        try (org.apache.commons.compress.archivers.zip.ZipFile zip =
                     new org.apache.commons.compress.archivers.zip.ZipFile(archive)) {
            Enumeration<org.apache.commons.compress.archivers.zip.ZipArchiveEntry> entries = zip.getEntries();
            while (entries.hasMoreElements()) {
                org.apache.commons.compress.archivers.zip.ZipArchiveEntry entry = entries.nextElement();
                File dest = new File(directory, entry.getName());
                if (!dest.getCanonicalPath().startsWith(root)) throw new IOException("Invalid runtime archive path.");
                if (entry.isDirectory()) {
                    dest.mkdirs();
                    continue;
                }
                dest.getParentFile().mkdirs();
                if (entry.isUnixSymlink()) {
                    String target = zip.getUnixSymlink(entry);
                    if (new File(target).isAbsolute()
                            || !new File(dest.getParentFile(), target).getCanonicalPath().startsWith(root))
                        throw new IOException("Invalid runtime symlink.");
                    if (!dest.exists()) {
                        try { android.system.Os.symlink(target, dest.getPath()); }
                        catch (android.system.ErrnoException e) {
                            if (e.errno != android.system.OsConstants.EEXIST) throw e;
                        }
                    }
                } else {
                    try (InputStream input = zip.getInputStream(entry); OutputStream output = new FileOutputStream(dest)) {
                        copy(input, output);
                    }
                }
            }
        }
    }

    private static void copy(InputStream input, OutputStream output) throws IOException {
        byte[] buffer = new byte[65536];
        for (int n; (n = input.read(buffer)) != -1;) output.write(buffer, 0, n);
    }

    private String run(List<String> options) throws Exception {
        initialize();
        checkCancelled();
        List<String> command = new ArrayList<>(Arrays.asList(
                new File(nativeDir, "libpython.so").getPath(), new File(runtime, "yt-dlp").getPath(),
                "--ignore-config", "--no-playlist", "--no-cache-dir", "--socket-timeout", "15",
                "--js-runtimes", "quickjs:" + new File(nativeDir, "libqjs.so").getPath(),
                "--ffmpeg-location", runtime.getPath(),
                "--no-warnings"));
        command.addAll(options);
        ProcessBuilder builder = new ProcessBuilder(command);
        Map<String, String> env = builder.environment();
        env.put("LD_LIBRARY_PATH", new File(runtime, "python/usr/lib").getPath() + ":" + new File(runtime, "ffmpeg-runtime/usr/lib").getPath());
        env.put("PYTHONHOME", new File(runtime, "python/usr").getPath());
        env.put("SSL_CERT_FILE", new File(runtime, "python/usr/etc/tls/cert.pem").getPath());
        env.put("TMPDIR", context.getCacheDir().getPath());
        File errors = File.createTempFile("media-error", ".txt", context.getCacheDir());
        File outputFile = File.createTempFile("media-output", ".txt", context.getCacheDir());
        builder.redirectError(errors);
        builder.redirectOutput(outputFile);
        try {
            process = builder.start();
            checkCancelled();
            if (progress != null) {
                try (RandomAccessFile stdout = new RandomAccessFile(outputFile, "r");
                     RandomAccessFile stderr = new RandomAccessFile(errors, "r")) {
                    while (!process.waitFor(750, java.util.concurrent.TimeUnit.MILLISECONDS)) {
                        checkCancelled();
                        readProgress(stdout);
                        readProgress(stderr);
                    }
                    readProgress(stdout); readProgress(stderr);
                }
            }
            int code = process.waitFor();
            checkCancelled();
            if (code != 0) {
                String detail = "The media engine exited with code " + code + ".";
                try (BufferedReader reader = new BufferedReader(new InputStreamReader(new FileInputStream(errors), "UTF-8"))) {
                    for (int i = 0; i < 60; i++) {
                        String line = reader.readLine();
                        if (line == null) break;
                        if (line.startsWith("ERROR:") || line.contains("CANNOT LINK EXECUTABLE")
                                || line.contains("Permission denied") || line.contains("Error loading")) {
                            detail = line.replaceAll("https?://\\S+", "[link]");
                        }
                    }
                }
                throw new IOException(detail.substring(0, Math.min(detail.length(), 480)));
            }
            if (outputFile.length() > 16000000) throw new IOException("Video metadata is too large.");
            try (InputStream input = new FileInputStream(outputFile)) {
                ByteArrayOutputStream output = new ByteArrayOutputStream();
                copy(input, output);
                return output.toString("UTF-8").trim();
            }
        } finally {
            if (process != null) process.destroy();
            process = null;
            errors.delete();
            outputFile.delete();
        }
    }

    private void readProgress(RandomAccessFile file) throws IOException {
        String line;
        while ((line = file.readLine()) != null) {
            line=new String(line.getBytes(java.nio.charset.StandardCharsets.ISO_8859_1),java.nio.charset.StandardCharsets.UTF_8);
            if(line.contains("[Merger]")&&progress!=null)progress.update(99,"Merging tracks");
            if (!line.startsWith("WILLDM_PROGRESS:")) continue;
            String value = line.substring("WILLDM_PROGRESS:".length()).trim().replace("%", "");
            try {
                int percent = Math.min(99, Math.max(0, (int)Double.parseDouble(value.split("[|]")[0].trim())));
                progress.update(percent,value.contains("|")?value.substring(value.indexOf('|')+1).trim():"Downloading media");
            } catch (NumberFormatException ignored) {}
        }
    }

    // Retain just the latest small extraction in memory for the confirmation step.
    private static String lastUrl,metadata;
    private static long expires;
    private static final Map<String, Video> recent = new LinkedHashMap<>();
    private static final Map<String, Long> fetched = new HashMap<>();
    Video probe(String url) throws Exception {
        synchronized (recent) {
            Video cached = recent.get(url);
            if (cached != null && System.currentTimeMillis() - fetched.get(url) < 300000) return cached;
        }
        String raw=run(Arrays.asList("--skip-download","--dump-single-json","--",url));
        Video video=parse(new JSONObject(raw));
        synchronized (recent) {
            lastUrl=url;metadata=raw.length()<=3000000?raw:null;expires=System.currentTimeMillis()+120000;
            if (recent.size() >= 8) { recent.clear(); fetched.clear(); }
            recent.put(url, video); fetched.put(url, System.currentTimeMillis());
        }
        return video;
    }
    static Video parse(JSONObject info) throws Exception {
        if (protectedStream(info)) throw new IOException("Protected videos are unsupported.");
        JSONArray streams = info.getJSONArray("formats");
        Map<String, Track> tracks = new LinkedHashMap<>();
        List<JSONObject> videos = new ArrayList<>(), audio = new ArrayList<>();
        for (int i = 0; i < streams.length(); i++) {
            JSONObject stream = streams.getJSONObject(i);
            if (protectedStream(stream) || !stream.optString("format_id").matches("[A-Za-z0-9_.-]+")) continue;
            if (codec(stream, "vcodec") && stream.optInt("height") > 0) videos.add(stream);
            else if ("none".equals(stream.optString("vcodec")) && codec(stream, "acodec")) audio.add(stream);
        }
        videos.sort(Comparator.comparing((JSONObject v) -> !"mp4".equals(v.optString("ext"))));
        audio.sort(Comparator.comparing((JSONObject a) -> !"m4a".equals(a.optString("ext")))
                .thenComparing(Comparator.comparingDouble((JSONObject a) -> a.optDouble("abr", 0)).reversed()));
        for (JSONObject video : videos) {
            if (codec(video, "acodec")) add(tracks, video, video, false);
            else for (JSONObject track : audio) add(tracks, video, track, true);
        }
        List<Track> result = new ArrayList<>(tracks.values());
        result.removeIf(track -> track.qualities.isEmpty());
        result.sort(Comparator.comparing((Track track) -> !track.original).thenComparing(track -> track.label));
        if (result.isEmpty()) throw new IOException("No unprotected video and audio combinations are available.");
        Video out=new Video(info.optString("title","Video"),result);
        out.thumbnail=info.optString("thumbnail","");out.duration=info.optString("duration_string","");
        return out;
    }

    private static boolean protectedStream(JSONObject stream) {
        return !stream.isNull("has_drm") && !"false".equalsIgnoreCase(stream.optString("has_drm"));
    }

    private static boolean codec(JSONObject f, String key) {
        return !f.isNull(key) && !"none".equals(f.optString(key)) && !f.optString(key).isEmpty();
    }

    private static void add(Map<String, Track> tracks, JSONObject video, JSONObject audio, boolean merge) {
        String language = audio.isNull("language") ? "" : audio.optString("language");
        String note = audio.optString("format_note", "").toLowerCase(Locale.ROOT);
        double rank = audio.optDouble("language_preference", 0);
        String role = note.contains("descriptive") || note.contains("audio description") ? "Audio description"
                : rank >= 10 || note.contains("original") ? "Original"
                : note.contains("auto-dub") ? "Auto-dubbed"
                : note.contains("dubbed") ? "Dubbed"
                : rank == 5 || note.contains("default") ? "Default" : "";
        String name = language.isEmpty() || language.equals("und") ? "Language unreported"
                : Locale.forLanguageTag(language).getDisplayName(Locale.ENGLISH) + " (" + language + ")";
        Track track = tracks.computeIfAbsent(language + "|" + role, key ->
                new Track(name + (role.isEmpty() ? "" : " · " + role), role.equals("Original")));
        String selector = audio.optString("format_id");
        if (language.matches("[A-Za-z0-9_-]+")) selector += "[language=" + language + "]";
        // yt-dlp treats negative numeric operands in format filters as strings.
        // Keep the exact format ID and language guard for those tracks.
        if (!audio.isNull("language_preference") && rank >= 0 && Double.isFinite(rank))
            selector += "[language_preference=" + rank + "]";
        if(merge){
            String ext=audio.optString("ext");
            if(ext.equals("m4a")||ext.equals("webm"))
                track.variants.putIfAbsent("audio"+ext,new Format(selector,"Audio only · "+ext.toUpperCase(Locale.ROOT)+estimate(audio,null),ext));
        }
        if (merge) selector = video.optString("format_id") + "+" + selector;
        String container = video.optString("ext");
        if (merge) {
            if ("mp4".equals(container) && "m4a".equals(audio.optString("ext"))) container = "mp4";
            else if ("webm".equals(container) && "webm".equals(audio.optString("ext"))) container = "webm";
            else container = "mkv";
        }
        if (!Arrays.asList("mp4", "webm", "mkv").contains(container)) return;
        int height = video.optInt("height");
        Format choice = new Format(selector, height + "p  ·  " + container.toUpperCase(Locale.ROOT)+estimate(video,merge?audio:null), container);
        track.variants.putIfAbsent(height+container,choice);
        Format current = track.qualities.get(height);
        if (current == null || (!current.container.equals("mp4") && container.equals("mp4"))) track.qualities.put(height, choice);
    }
    static String estimate(JSONObject a,JSONObject b){
        long n=a.optLong("filesize",a.optLong("filesize_approx",0)),m=b==null?0:b.optLong("filesize",b.optLong("filesize_approx",0));
        return n<=0||b!=null&&m<=0?"":String.format(Locale.getDefault()," · ~%.1f MB",(n+m)/1048576.);
    }
    Uri download(String url, Format format, String name, boolean organize) throws Exception {
        File workspace = new File(context.getCacheDir(), "video-" + UUID.randomUUID());
        if (!workspace.mkdir()) throw new IOException("Cannot prepare the video destination.");
        try {
            List<String> args=new ArrayList<>(Arrays.asList("--progress", "--newline", "--progress-template", "download:WILLDM_PROGRESS:%(progress._percent_str)s|%(progress._downloaded_bytes_str)s / %(progress._total_bytes_str)s · %(progress._speed_str)s · %(progress._eta_str)s", "--no-part", "--no-mtime",
                    "--no-simulate", "--print", "after_move:filepath", "--merge-output-format", format.container.equals("m4a")?"mp4":format.container,
                    "-f", format.selector, "-o", new File(workspace, "video.%(ext)s").getPath()));
            String raw;
            synchronized(recent){
                raw=url.equals(lastUrl)&&System.currentTimeMillis()<expires?metadata:null;
                if(raw!=null)metadata=null;
            }
            if(raw!=null){
                File info=new File(workspace,"source.json");
                java.nio.file.Files.write(info.toPath(),raw.getBytes(java.nio.charset.StandardCharsets.UTF_8));
                args.add("--load-info-json");args.add(info.getPath());
            }else{args.add("--");args.add(url);}
            String reported=run(args);
            if(progress!=null)progress.update(99,"Saving file");
            String[] lines = reported.split("\\r?\\n");
            File temp = new File(lines[lines.length - 1]);
            String extension = temp.getName().replaceFirst("^.*[.]", "").toLowerCase(Locale.ROOT);
            if (!workspace.getCanonicalFile().equals(temp.getCanonicalFile().getParentFile())
                    || !temp.isFile() || temp.length() == 0 || !Arrays.asList("mp4", "webm", "mkv","m4a").contains(extension)) {
                throw new IOException("The media engine did not finish a playable video file.");
            }
            checkCancelled();
            boolean audio=format.label.startsWith("Audio");
            ContentValues fields = new ContentValues();
            fields.put(MediaStore.Downloads.DISPLAY_NAME, FileRules.safeName(name) + "." + extension);
            fields.put(MediaStore.Downloads.MIME_TYPE, audio?(extension.equals("m4a")?"audio/mp4":"audio/webm"):extension.equals("mkv") ? "video/x-matroska" : "video/" + extension);
            fields.put(MediaStore.Downloads.RELATIVE_PATH, Environment.DIRECTORY_DOWNLOADS + "/WillDM" + (organize ? (audio?"/Music":"/Video") : ""));
            fields.put(MediaStore.Downloads.IS_PENDING, 1);
            android.content.ContentResolver resolver = context.getContentResolver();
            Uri target = resolver.insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, fields);
            if (target == null) throw new IOException("Android could not create the video file.");
            try {
                try (InputStream input = new FileInputStream(temp); OutputStream output = resolver.openOutputStream(target)) {
                    if (output == null) throw new IOException("Android could not open the video destination.");
                    copy(input, output);
                }
                fields.clear();
                fields.put(MediaStore.Downloads.IS_PENDING, 0);
                resolver.update(target, fields, null, null);
                return target;
            } catch (Exception e) {
                resolver.delete(target, null, null);
                throw e;
            }
        } finally {
            File[] files = workspace.listFiles();
            if (files != null) for (File file : files) file.delete();
            workspace.delete();
        }
    }
}













