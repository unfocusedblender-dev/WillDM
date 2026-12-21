package app.willdm;
import android.content.*;
import android.net.*;
final class NetworkPolicy {
    static boolean allowed(Context context){
        ConnectivityManager manager=context.getSystemService(ConnectivityManager.class);
        NetworkCapabilities caps=manager.getNetworkCapabilities(manager.getActiveNetwork());
        SharedPreferences p=context.getSharedPreferences("library",0);
        return caps!=null&&caps.hasCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET)
            &&(!p.getBoolean("wifi",false)||caps.hasCapability(NetworkCapabilities.NET_CAPABILITY_NOT_METERED))
            &&(p.getBoolean("roaming",false)||caps.hasCapability(NetworkCapabilities.NET_CAPABILITY_NOT_ROAMING));
    }
}
