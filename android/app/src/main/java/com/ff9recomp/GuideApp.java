package com.ff9recomp;

import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.content.pm.ResolveInfo;

import java.util.ArrayList;
import java.util.List;
import java.util.TreeMap;

/**
 * The app the second screen's book opens (Settings > Second screen > Guide; GitHub #127): any
 * installed one the player picks, such as a browser, a PDF reader or a guide app. Nothing is
 * downloaded. With no choice made, Pixel Guide when it is installed, as versions before 1.0.68 did.
 */
final class GuideApp {
    static final String KEY = "guide_app";      // a package, NONE, or "" (no choice made)
    static final String NONE = "none";
    private static final String PIXEL_GUIDE = "app.nanostack.pixelguide";

    /** The chosen app's package, "" when there is none. */
    static String chosen(SharedPreferences p) {
        String a = p.getString(KEY, "");
        return a.equals(NONE) ? "" : a.isEmpty() ? PIXEL_GUIDE : a;
    }

    /** What opens the chosen app; null: none chosen, or not installed (any more). */
    static Intent intent(Context c, SharedPreferences p) {
        String a = chosen(p);
        if (a.isEmpty()) return null;
        try { return c.getPackageManager().getLaunchIntentForPackage(a); }
        catch (RuntimeException e) { return null; }
    }

    /** The app's name, null when it is not installed. */
    static String name(Context c, String pkg) {
        PackageManager pm = c.getPackageManager();
        try { return pm.getApplicationLabel(pm.getApplicationInfo(pkg, 0)).toString(); }
        catch (PackageManager.NameNotFoundException e) { return null; }
    }

    /** Every app with an icon in the home screen, but this one: { name, package }, by name. */
    static List<String[]> installed(Context c) {
        TreeMap<String, String[]> byName = new TreeMap<>();
        PackageManager pm = c.getPackageManager();
        for (ResolveInfo r : pm.queryIntentActivities(new Intent(Intent.ACTION_MAIN).addCategory(Intent.CATEGORY_LAUNCHER), 0)) {
            String pkg = r.activityInfo.packageName;
            if (pkg.equals(c.getPackageName())) continue;
            String n = name(c, pkg);
            if (n == null) n = pkg;
            byName.put(n.toLowerCase(java.util.Locale.ROOT) + "\n" + pkg, new String[] { n, pkg });
        }
        return new ArrayList<>(byName.values());
    }

    private GuideApp() { }
}
