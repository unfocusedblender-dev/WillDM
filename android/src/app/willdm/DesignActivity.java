package app.willdm;

import android.app.Activity;
import android.app.AlertDialog;
import android.app.DownloadManager;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.res.ColorStateList;
import android.database.Cursor;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.os.Bundle;
import android.os.Environment;
import android.os.Handler;
import android.os.Looper;
import android.text.InputType;
import android.text.TextWatcher;
import android.text.Editable;
import android.view.View;
import android.widget.*;
import org.json.JSONArray;
import org.json.JSONObject;
import java.util.ArrayList;
import java.util.Locale;

import android.view.*;
import android.graphics.drawable.Drawable;
import static app.willdm.R.drawable.*;

abstract class DesignActivity extends Activity {
    int NAVY=0xff112435, TEAL=0xff007866, MUTED=0xff536678, SURFACE=0xfff4f7fa,
        WHITE=Color.WHITE, MINT=0xffd9f5ee, ERROR=0xffaf3434, WARN=0xff865100;
    SharedPreferences prefs;
    boolean dark;
    @Override public void onCreate(Bundle state){
        prefs=getSharedPreferences("library",MODE_PRIVATE);
        int mode=prefs.getInt("theme",0);
        dark=mode==2 || mode==0 && (getResources().getConfiguration().uiMode & 48)==32;
        if(dark){
            setTheme(android.R.style.Theme_Material_NoActionBar);
            NAVY=0xffeff7ff;TEAL=0xff68e4c6;MUTED=0xffacc0d1;SURFACE=0xff0b1621;
            WHITE=0xff152636;MINT=0xff173e40;ERROR=0xffff9999;WARN=0xffffca79;
        }
        super.onCreate(state);
    }
    void mount(LinearLayout root){
        root.setBackgroundColor(SURFACE);
        root.setOnApplyWindowInsetsListener((v,i)->{
            android.graphics.Insets e=android.os.Build.VERSION.SDK_INT>=30 ?
                i.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout()|WindowInsets.Type.ime()):i.getSystemWindowInsets();
            int x=Math.max(0,(v.getWidth()-dp(760))/2);
            v.setPadding(e.left+x,e.top,e.right+x,e.bottom);return i;
        });
        getWindow().getDecorView().setSystemUiVisibility(dark?0:View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR|View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR);
        getWindow().setStatusBarColor(SURFACE);getWindow().setNavigationBarColor(SURFACE);
        setContentView(root);
    }
    int dp(float n) { return Math.round(getResources().getDisplayMetrics().density * n); }
    LinearLayout stack() { LinearLayout row = new LinearLayout(this); row.setOrientation(1); return row; }
    LinearLayout row() {
        LinearLayout row = new LinearLayout(this);
        row.setGravity(android.view.Gravity.CENTER_VERTICAL);
        return row;
    }
    GradientDrawable shape(int color, int radius) {
        GradientDrawable bg = new GradientDrawable();
        bg.setColor(color); bg.setCornerRadius(dp(radius)); return bg;
    }
    TextView label(String text, int size, int color, boolean bold) {
        TextView view = new TextView(this);
        view.setText(text); view.setTextSize(size); view.setTextColor(color);
        if (bold) view.setTypeface(Typeface.create("sans-serif-medium", Typeface.NORMAL));
        return view;
    }
    TextView button(String title, int bg, int fg, Runnable action) {
        TextView view = label(title, 14, fg, true);
        view.setBackground(new android.graphics.drawable.RippleDrawable(
                ColorStateList.valueOf(0x25478383), shape(bg, 12), null));
        view.setGravity(android.view.Gravity.CENTER);
        view.setPadding(dp(14), dp(8), dp(14), dp(8)); view.setMinHeight(dp(48));
        view.setFocusable(true); view.setOnClickListener(v -> action.run());
        return view;
    }
    void space(LinearLayout parent, int height) {
        parent.addView(new View(this), new LinearLayout.LayoutParams(1, dp(height)));
    }

    LinearLayout.LayoutParams flex(){return new LinearLayout.LayoutParams(0,-2,1);}
    void pad(View v,int x,int y){v.setPadding(dp(x),dp(y),dp(x),dp(y));}
    Drawable glyph(int id,int color){
        Drawable d=getDrawable(id).mutate(); if(color!=0)d.setTint(color);return d;
    }
    TextView icon(int id,String desc,Runnable action){
        TextView t=button("",0,NAVY,action);t.setContentDescription(desc);t.setTooltipText(desc);
        t.setMinWidth(dp(48));t.setTextSize(0);pad(t,12,12);
        t.setCompoundDrawablesWithIntrinsicBounds(glyph(id,NAVY),null,null,null);return t;
    }
    void appear(View v){
        if(!android.animation.ValueAnimator.areAnimatorsEnabled())return;
        v.setAlpha(.55f);v.setTranslationY(dp(6));
        v.animate().alpha(1).translationY(0).setDuration(180).setInterpolator(new android.view.animation.DecelerateInterpolator()).start();
    }
    class Sheet extends android.app.Dialog {
        final LinearLayout body=stack();
        TextView submit;
        void action(String title,Runnable onClick){
            space(body,12);submit=button(title,TEAL,WHITE,onClick);body.addView(submit);
        }
        void destructive(String title,Runnable onClick){
            space(body,8);body.addView(button(title,dark?0xff492832:0xffffe8e8,ERROR,()->{dismiss();onClick.run();}));
        }
        Sheet(String title){
            super(DesignActivity.this);
            requestWindowFeature(Window.FEATURE_NO_TITLE);
            ScrollView scroll=new ScrollView(DesignActivity.this);
            scroll.setBackground(shape(WHITE,24));pad(body,20,16);
            LinearLayout head=row();head.addView(label(title,20,NAVY,true),flex());
            head.addView(icon(ic_close,"Close",this::cancel));body.addView(head);space(body,8);
            scroll.addView(body);setContentView(scroll);
            getWindow().setGravity(Gravity.BOTTOM);
            getWindow().setBackgroundDrawableResource(android.R.color.transparent);
            getWindow().setLayout(Math.min(dp(560),getResources().getDisplayMetrics().widthPixels),-2);
            getWindow().setWindowAnimations(android.R.style.Animation_InputMethod);
            getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE);
            setCanceledOnTouchOutside(true);
        }
        void option(String title,Runnable action){
            TextView t=button(title,0,NAVY,()->{dismiss();action.run();});
            t.setGravity(Gravity.START|Gravity.CENTER_VERTICAL);body.addView(t);
        }
    }
    void message(String title,String detail){
        Sheet sh=new Sheet(title);sh.body.addView(label(detail,15,MUTED,false));sh.action("Close",sh::dismiss);sh.show();
    }
    void selectOption(String title,String[] items,int current,java.util.function.IntConsumer choose){
        Sheet sh=new Sheet(title);
        for(int i=0;i<items.length;i++){
            int k=i;TextView t=button(items[i],i==current?MINT:0,i==current?TEAL:NAVY,()->{sh.dismiss();choose.accept(k);});
            t.setGravity(Gravity.START|Gravity.CENTER_VERTICAL);
            if(i==current)t.setCompoundDrawablesWithIntrinsicBounds(null,null,glyph(ic_check,TEAL),null);
            sh.body.addView(t);
        }
        sh.show();
    }
    Spinner choices(LinearLayout parent,String name,String[] values,int index){
        parent.addView(label(name,13,MUTED,true));
        Spinner s=new Spinner(this,Spinner.MODE_DIALOG){
            @Override public boolean performClick(){
                selectOption(name,values,getSelectedItemPosition(),this::setSelection);return true;
            }
        };s.setPrompt(name);s.setContentDescription(name);
        ArrayAdapter<String> adapter=new ArrayAdapter<String>(this,android.R.layout.simple_spinner_item,values){
            public View getView(int p,View v,ViewGroup g){
                TextView t=label(getItem(p),16,NAVY,true);pad(t,8,10);return t;
            }
        };
        adapter.setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item);
        s.setAdapter(adapter);s.setMinimumHeight(dp(48));s.setSelection(Math.max(0,index));parent.addView(s);
        space(parent,12);return s;
    }
    void toast(String msg){Toast.makeText(this,msg,Toast.LENGTH_LONG).show();}
}
