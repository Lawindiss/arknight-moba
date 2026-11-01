package cn.prts.arknightmoba;
import java.io.*;
import java.security.*;
/** Real signed APK fallback read for Amiya's fourth-skill SVG. */
public final class SpecificSvg1513 {
    public static void main(String[] args) throws Exception {
        if(args.length!=3)throw new IllegalArgumentException("APK, asset, SHA256 required");
        LocalAssetStore.Opener broken=p->{throw new FileNotFoundException("Forced AssetManager fallback");};
        try(LocalAssetStore store=new LocalAssetStore(broken,new File[]{new File(args[0])});InputStream in=store.open("game/"+args[1]);ByteArrayOutputStream out=new ByteArrayOutputStream()){
            byte[] chunk=new byte[8192];int n;while((n=in.read(chunk))!=-1)out.write(chunk,0,n);
            byte[] data=out.toByteArray();StringBuilder h=new StringBuilder();for(byte b:MessageDigest.getInstance("SHA-256").digest(data))h.append(String.format("%02x",b&255));
            if(!h.toString().equals(args[2])||!new String(data,"UTF-8").contains("<svg"))throw new AssertionError("Signed SVG differs");
            System.out.println("{\"passed\":true,\"bytes\":"+data.length+",\"sha256\":\""+h+"\",\"assetManagerFailureFallback\":true}");
        }
    }
}
