package cn.prts.arknightmoba;

public final class RendererDiagnosticsTest {
    private static int tests;
    private static void check(boolean condition, String name) {
        tests++;
        if (!condition) throw new AssertionError(name);
    }
    public static void main(String[] args) {
        check(!RendererDiagnostics.releaseGameOnHome(false, true, false), "initial terminal keeps its only host");
        check(!RendererDiagnostics.releaseGameOnHome(false, false, false), "unconfirmed return cannot discard a live match");
        check(RendererDiagnostics.releaseGameOnHome(true, false, false), "confirmed online or offline exit releases old game host");
        check(!RendererDiagnostics.releaseGameOnHome(true, false, true), "renderer failure already has a fresh host and must not reload");
        String page = "https://appassets.androidplatform.net/game/moba_single.html?mobile=1&token=SECRET#room";
        String source = "https://appassets.androidplatform.net/game/assets/runtime-05-test.js";
        String marker = "[ARK_BOOT177] 模型按需载入";
        check("https://appassets.androidplatform.net/game/moba_single.html".equals(RendererDiagnostics.displayPage(page)), "strip query and fragment");
        check("https://example.org:9000/battle".equals(RendererDiagnostics.displayPage("https://user:SECRET@example.org:9000/battle?token=SECRET#x")), "strip credentials");
        check("http://[::1]:8080/".equals(RendererDiagnostics.displayPage("http://[::1]:8080/?token=SECRET")), "IPv6 format");
        check("不可用".equals(RendererDiagnostics.displayPage("malformed address")), "invalid address");
        check("模型按需载入".equals(RendererDiagnostics.bootPhase(source, page, page, marker)), "trusted current local phase");
        check(RendererDiagnostics.bootPhase("https://example.org/game/runtime.js", page, page, marker) == null, "external source rejected");
        check(RendererDiagnostics.bootPhase(source, "https://example.org/game/moba_single.html", page, marker) == null, "external current page rejected");
        check(RendererDiagnostics.bootPhase(source, page, "https://appassets.androidplatform.net/game/other.html", marker) == null, "late page rejected");
        check(RendererDiagnostics.bootPhase(source, page, page, "arbitrary console text") == null, "arbitrary logs rejected");
        check(RendererDiagnostics.bootPhase(source, page, page, "[ARK_BOOT177]   ") == null, "empty marker rejected");
        check(RendererDiagnostics.bootPhase(source, page, page, "[ARK_BOOT177] first\nsecond\u0000third").equals("first second third"), "control characters collapsed");
        check(RendererDiagnostics.bootPhase(source, page, page, "[ARK_BOOT177] " + new String(new char[400]).replace('\0', 'x')).length() == 160, "phase length bounded");
        check(!RendererDiagnostics.trustedGameUrl("https://appassets.androidplatform.net.evil/game/test.js"), "host suffix rejected");
        check(!RendererDiagnostics.trustedGameUrl("http://appassets.androidplatform.net/game/test.js"), "plain HTTP rejected");
        check(!RendererDiagnostics.trustedGameUrl("https://appassets.androidplatform.net:9000/game/test.js"), "nonstandard port rejected");
        check(!RendererDiagnostics.trustedGameUrl("https://appassets.androidplatform.net/game/../shell/test.js"), "traversal rejected");
        check(!RendererDiagnostics.trustedGameUrl("https://appassets.androidplatform.net/game/%2e%2e/shell/test.js"), "encoded traversal rejected");
        check(!RendererDiagnostics.trustedGameUrl("https://user@appassets.androidplatform.net/game/test.js"), "credentials rejected");
        String identity = RendererDiagnostics.appIdentity("1.9.7", 1970100L, true);
        check(identity.contains("1.9.7 · android.1（versionCode=1970100）"), "actual package version and suffix");
        check(identity.contains("ark-moba-release-197") && identity.contains("64-bit"), "package build and host bitness");
        check(RendererDiagnostics.appIdentity("1.9.7", 1970100L, false).contains("32-bit"), "32-bit process distinct");
        check("Android loader: begin".equals(RendererDiagnostics.bootPhase("https://appassets.androidplatform.net/game/assets/android-loader1954-test.js", page, page, "[ARK_BOOT177] Android loader: begin")), "separate small loader accepted");
        String crash = RendererDiagnostics.rendererExit(true, identity, "com.google.android.webview 130.0", "OPPO PKD110", "14 / API 34", page, "模型按需载入", 1536L * 1024 * 1024, false, "2026-10-18");
        check(crash.contains("发生崩溃（didCrash=true）"), "crash classification");
        check(crash.contains("诊断时可用内存：1536 MiB；lowMemory=false"), "memory measured after exit");
        check(crash.contains("不代表崩溃前峰值或退出原因"), "memory cause limitation");
        check(!crash.contains("SECRET") && !crash.contains("mobile="), "private URL fields absent in diagnostic");
        check(crash.contains("WebView：com.google.android.webview 130.0") && crash.contains("机型：OPPO PKD110") && crash.contains("本地最后加载阶段：模型按需载入"), "diagnostic fields present");
        check(crash.contains(identity), "precise installed package identity survives crash diagnostic");
        String killed = RendererDiagnostics.rendererExit(false, identity, "未知", "OPPO PKD110", "14", page, "未收到阶段标记", -1, null, "now");
        check(killed.contains("被系统终止（didCrash=false）") && killed.contains("不能确定是否内存不足"), "system exit does not diagnose OOM");
        check(killed.contains("诊断时可用内存：不可用；lowMemory=不可用"), "unavailable memory distinct from zero");
        System.out.println("{\"passed\":true,\"tests\":" + tests + ",\"failed\":0,\"actualAndroidDeviceTested\":false}");
    }
}
