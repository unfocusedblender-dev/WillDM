package app.willdm;

import java.net.URI;
import java.util.Locale;

final class FileRules {
    static URI source(String input) {
        URI uri = URI.create(input.trim());
        if (!"https".equalsIgnoreCase(uri.getScheme()) || uri.getHost() == null || uri.getUserInfo() != null) {
            throw new IllegalArgumentException("Enter a direct HTTPS file link.");
        }
        if (!videoPlatform(uri).isEmpty()) {
            throw new IllegalArgumentException("This link opens a video page. Use the video download picker.");
        }
        return uri;
    }

    static String videoPlatform(URI uri) {
        if (isYouTube(uri)) return "YouTube";
        if (uri.getHost() == null) return "";
        String host = uri.getHost().toLowerCase(Locale.ROOT).replaceFirst("[.]$", "");
        if (supportedPlayer(host,uri.getPath())) return "Web";
        if (host.equals("instagram.com") || host.endsWith(".instagram.com")) return "Instagram";
        if (host.equals("fb.watch") || host.equals("facebook.com") || host.endsWith(".facebook.com")) return "Facebook";
        return "";
    }

    static boolean supportedPlayer(String host,String path){
        return host!=null&&path!=null&&path.startsWith("/videos/")&&
            host.toLowerCase(Locale.ROOT).matches("(?:[a-z0-9-]+[.])*(?:xhamster[0-9]*[.](?:com|desi)|xhamster[.]one|xhms[.]pro|xhday[.]com|xhvid[.]com)");
    }

    static boolean isYouTube(URI uri) {
        if (uri.getHost() == null) return false;
        String host = uri.getHost().toLowerCase(Locale.ROOT).replaceFirst("[.]$", "");
        return host.equals("youtu.be") || host.equals("youtube.com") || host.endsWith(".youtube.com");
    }

    static boolean isYouTube(String value) {
        try { return isYouTube(URI.create(value)); }
        catch (IllegalArgumentException e) { return false; }
    }

    static String safeName(String value) {
        String name = value.replaceAll("[\\\\/:*?\"<>|\\p{Cntrl}]", "_").replaceAll("^[. ]+|[. ]+$", "");
        if (name.isEmpty()) return "download.bin";
        return name.length() <= 128 ? name : name.substring(0, 96) + name.substring(name.length() - 32);
    }

    static String fromUrl(URI uri) {
        String path = uri.getPath();
        return safeName(path.substring(path.lastIndexOf('/') + 1));
    }

    static String category(String fileName) {
        String lower = fileName.toLowerCase(Locale.ROOT);
        int dot = lower.lastIndexOf('.');
        String extension = dot < 0 ? "" : lower.substring(dot + 1);
        switch (extension) {
            case "mp4": case "mkv": case "avi": case "mov": case "webm": case "m4v": case "ts": return "Video";
            case "mp3": case "wav": case "flac": case "m4a": case "ogg": case "aac": case "opus": return "Music";
            case "pdf": case "doc": case "docx": case "xls": case "xlsx": case "ppt": case "pptx":
            case "txt": case "csv": case "epub": return "Documents";
            case "zip": case "rar": case "7z": case "tar": case "gz": case "bz2": case "xz": return "Archives";
            case "exe": case "msi": case "msix": case "apk": case "xapk": case "iso": return "Programs";
            case "png": case "jpg": case "jpeg": case "gif": case "webp": case "bmp": case "svg":
            case "heic": case "avif": return "Images";
            case "torrent": return "Torrents";
            default: return "Other";
        }
    }

    static void checkHeaders(URI uri) {
        // HEAD is advisory. Some file hosts only support GET, which Android will handle.
        for (int i = 0; i < 5; i++) {
            java.net.HttpURLConnection connection = null;
            try {
                connection = (java.net.HttpURLConnection) uri.toURL().openConnection();
                connection.setInstanceFollowRedirects(false);
                connection.setRequestMethod("HEAD");
                connection.setConnectTimeout(3000);
                connection.setReadTimeout(3000);
                int status = connection.getResponseCode();
                if (status == 301 || status == 302 || status == 303 || status == 307 || status == 308) {
                    String location = connection.getHeaderField("Location");
                    if (location == null) return;
                    uri = source(uri.resolve(location).toString());
                    continue;
                }
                if (status >= 200 && status < 300 && isPage(connection.getContentType())) {
                    throw new IllegalArgumentException("This link points to a web page. Paste the direct file link instead.");
                }
                return;
            } catch (java.io.IOException e) { return; }
            finally { if (connection != null) connection.disconnect(); }
        }
    }

    static boolean isPage(String mime) {
        if (mime == null) return false;
        String type = mime.split(";", 2)[0].trim().toLowerCase(Locale.ROOT);
        return type.equals("text/html") || type.equals("application/xhtml+xml")
                || type.equals("text/uri-list") || type.equals("application/internet-shortcut");
    }
}




