package cn.prts.arknightmoba;

import java.io.*;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.*;
import java.util.zip.*;

/** Exercise the shipped APK entries through the actual pure-Java fallback reader. */
public final class LocalAssetStoreTest {
    static int passed, failed;
    static final List<String> results = new ArrayList<>();
    interface Check { void run() throws Exception; }
    static void check(String name, Check fn) {
        try { fn.run(); passed++; results.add("{\"name\":\""+name+"\",\"passed\":true}"); }
        catch (Throwable t) { failed++; results.add("{\"name\":\""+name+"\",\"passed\":false,\"error\":\""+t.getClass().getSimpleName()+"\"}"); t.printStackTrace(System.err); }
    }
    static void require(boolean value) { if (!value) throw new AssertionError(); }
    static byte[] bytes(InputStream in) throws IOException { try(InputStream stream=in;ByteArrayOutputStream out=new ByteArrayOutputStream()){byte[] b=new byte[16384];int n;while((n=stream.read(b))!=-1)out.write(b,0,n);return out.toByteArray();} }
    public static void main(String[] args) throws Exception {
        if(args.length!=2)throw new IllegalArgumentException("Usage: LocalAssetStoreTest <signed.apk> <expected-game-assets from asset-snapshot.json>");
        File apk=new File(args[0]);
        int expectedAssets=Integer.parseInt(args[1]);
        if(expectedAssets<=0)throw new IllegalArgumentException("Expected asset count must be positive");
        LocalAssetStore.Opener broken=p->{throw new FileNotFoundException("Simulated AssetManager failure");};
        try(LocalAssetStore store=new LocalAssetStore(broken,new File[]{apk});ZipFile zip=new ZipFile(apk)){
            check("Fallback reads the real packaged terminal",()->{String html=store.readText("shell/index.html");require(html.contains("/offline")&&html.contains("离线作战"));});
            check("Fallback reads the real offline document",()->require(store.readText("game/moba_single.html").contains("runtime-")));
            check("All "+expectedAssets+" packaged game resources survive AssetManager failure",()->{int n=0;for(Enumeration<? extends ZipEntry> en=zip.entries();en.hasMoreElements();){ZipEntry e=en.nextElement();if(e.getName().startsWith("assets/game/assets/")&&!e.isDirectory()){require(Arrays.equals(bytes(store.open(e.getName().substring(7))),bytes(zip.getInputStream(e))));n++;}}require(n==expectedAssets);});
            check("Missing resource stays local and throws a useful error",()->{try{store.open("game/not-present.js");throw new AssertionError();}catch(FileNotFoundException expected){require(expected.getMessage().contains("Bundled resource missing"));}});
            check("Traversal and unexpected paths are rejected",()->{for(String p:new String[]{"../shell/index.html","/shell/index.html","game/../shell/index.html","game//file","game/a%2fb","game\\file","signing.json","game/a?x=1","game/a#x"}){require(!LocalAssetStore.validPath(p));try{store.open(p);throw new AssertionError(p);}catch(IOException expected){}}});
            check("Primary AssetManager remains the fast path",()->{try(LocalAssetStore primary=new LocalAssetStore(p->new ByteArrayInputStream("primary".getBytes(StandardCharsets.UTF_8)),new File[]{apk})){require(primary.readText("shell/index.html").equals("primary"));}});
            check("Runtime failure also uses APK fallback",()->{try(LocalAssetStore alternate=new LocalAssetStore(p->{throw new IllegalStateException("Provider failure");},new File[]{apk})){require(alternate.readText("shell/index.html").contains("/offline"));}});
            check("Closed store cannot reopen resources",()->{LocalAssetStore closed=new LocalAssetStore(broken,new File[]{apk});closed.close();try{closed.open("shell/index.html");throw new AssertionError();}catch(IOException expected){require(expected.getMessage().contains("closed"));}});
        }
        System.out.println("{\"tests\":"+(passed+failed)+",\"passed\":"+passed+",\"failed\":"+failed+",\"results\":["+String.join(",",results)+"]}");
        if(failed>0)System.exit(1);
    }
}
