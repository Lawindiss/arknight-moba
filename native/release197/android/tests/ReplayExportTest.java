package cn.prts.arknightmoba;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.util.Base64;
public final class ReplayExportTest {
    static void expectFailure(Throwing test) throws Exception { try { test.run(); throw new AssertionError("Expected failure"); } catch(IOException expected) { } }
    interface Throwing { void run() throws Exception; }
    public static void main(String[] args) throws Exception {
        ReplayExport r=new ReplayExport(); ByteArrayOutputStream out=new ByteArrayOutputStream();
        expectFailure(()->r.append("eA=="));
        expectFailure(()->r.open(out,ReplayExport.MAX_BYTES+1));
        r.open(out,6);r.append(Base64.getEncoder().encodeToString(new byte[]{1,2,3}));
        expectFailure(()->r.finish());r.append(Base64.getEncoder().encodeToString(new byte[]{4,5,6}));r.finish();
        if(out.size()!=6)throw new AssertionError();expectFailure(()->r.append("eA=="));
        r.open(new ByteArrayOutputStream(),1);expectFailure(()->r.append("eHh4"));expectFailure(()->r.append("!"));r.cancel();
        expectFailure(()->r.finish());
        System.out.println("ReplayExportTest: bounded chunks, complete writes, invalid data, cancel all passed");
    }
}
