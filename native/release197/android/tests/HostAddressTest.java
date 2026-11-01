package cn.prts.arknightmoba;

import java.net.URI;
import java.util.ArrayList;
import java.util.List;

/** Executes the actual app validator on an ordinary JDK, without Android framework stubs. */
public final class HostAddressTest {
    interface Check { void run() throws Exception; }
    static final List<String> results = new ArrayList<>();
    static int passed, failed;
    static void check(String name, Check action) {
        try { action.run(); passed++; results.add("{\"name\":"+json(name)+",\"passed\":true}"); }
        catch (Throwable e) { failed++; results.add("{\"name\":"+json(name)+",\"passed\":false,\"error\":"+json(e.toString())+"}"); }
    }
    static void equal(Object actual, Object expected) {
        if (!expected.equals(actual)) throw new AssertionError("Expected "+expected+"; received "+actual);
    }
    static void accept(String name, String input, String expected) {
        check(name, () -> equal(HostAddress.connectUrl(input), expected));
    }
    static void reject(String name, String... inputs) {
        check(name, () -> {
            for (String input : inputs) {
                try { String actual=HostAddress.connectUrl(input); throw new AssertionError("Accepted invalid address: "+input+" -> "+actual); }
                catch (IllegalArgumentException expected) { if(expected.getMessage()==null||expected.getMessage().isEmpty())throw new AssertionError("Missing actionable validation message"); }
            }
        });
    }
    static String json(String value) {
        StringBuilder s=new StringBuilder("\"");
        for(char c:value.toCharArray()) {
            if(c=='"'||c=='\\')s.append('\\').append(c);
            else if(c=='\n')s.append("\\n");else if(c=='\r')s.append("\\r");else if(c=='\t')s.append("\\t");
            else if(c<32)s.append(String.format("\\u%04x",(int)c));else s.append(c);
        }
        return s.append('"').toString();
    }
    public static void main(String[] args) {
        accept("Bare LAN IPv4 gains http, a root path and forced mobile/LAN flags", "192.168.1.8:8787", "http://192.168.1.8:8787/?mobile=1&lan=1");
        accept("HTTP without an explicit port remains on the default port", "http://10.0.0.9", "http://10.0.0.9/?mobile=1&lan=1");
        accept("HTTPS hostname is normalized while path, raw query and fragment are preserved", "HTTPS://Moba.Example.com:8443/play/index.html?code=123456&name=A%20B#ready", "https://moba.example.com:8443/play/index.html?code=123456&name=A%20B&mobile=1&lan=1#ready");
        accept("Outer spaces from clipboard are trimmed", "  192.168.1.8:8787  ", "http://192.168.1.8:8787/?mobile=1&lan=1");
        accept("IPv6 literal retains brackets and an explicit port", "http://[2001:db8::1234]:8787/play", "http://[2001:db8::1234]:8787/play?mobile=1&lan=1");
        accept("Bare bracketed private IPv6 is supported", "[fd00::1234]:8787", "http://[fd00::1234]:8787/?mobile=1&lan=1");
        accept("Hostname and hyphenated local domain do not require a DNS lookup", "host-name.lan:8787", "http://host-name.lan:8787/?mobile=1&lan=1");
        accept("Encoded UTF-8 path and plus/query values remain byte-equivalent", "https://example.com/%E6%88%BF%E9%97%B4?q=a%2Bb&empty=", "https://example.com/%E6%88%BF%E9%97%B4?q=a%2Bb&empty=&mobile=1&lan=1");
        accept("Duplicate and encoded mobile/LAN parameters are replaced once", "http://192.168.1.8:8787/?mobile=0&lan=0&m%6Fbile=off&l%61n=off&code=12", "http://192.168.1.8:8787/?code=12&mobile=1&lan=1");
        accept("Unrelated query names and query paths are not treated as filesystem traversal", "http://example.com/?Mobile=0&landing=2&next=%2F..%2Froom", "http://example.com/?Mobile=0&landing=2&next=%2F..%2Froom&mobile=1&lan=1");
        accept("Explicit port 1 is accepted", "192.168.1.8:1", "http://192.168.1.8:1/?mobile=1&lan=1");
        accept("Explicit port 65535 is accepted", "192.168.1.8:65535", "http://192.168.1.8:65535/?mobile=1&lan=1");
        accept("A normal trailing DNS root dot is normalized", "https://example.com./", "https://example.com/?mobile=1&lan=1");
        check("Origins normalize scheme, DNS case and omitted default ports", () -> {
            equal(HostAddress.origin(HostAddress.validate("HTTP://EXAMPLE.COM")),HostAddress.origin(HostAddress.validate("http://example.com:80/")));
            equal(HostAddress.origin(HostAddress.validate("https://example.com")),HostAddress.origin(HostAddress.validate("https://example.com:443/")));
            if(HostAddress.origin(HostAddress.validate("http://example.com:8787")).equals(HostAddress.origin(HostAddress.validate("http://example.com:8788"))))throw new AssertionError("Different server ports were conflated");
        });
        check("IPv6 origins compare consistently for the same literal and default port", () -> equal(HostAddress.origin(HostAddress.validate("http://[2001:db8::1]")),HostAddress.origin(HostAddress.validate("http://[2001:db8::1]:80/"))));
        check("Expanded IPv6 input and its browser-normalized spelling retain the same origin", () -> equal(HostAddress.origin(HostAddress.validate("http://[2001:0db8:0000:0000:0000:0000:0000:0001]:8787")),HostAddress.origin(HostAddress.validate("http://[2001:db8::1]:8787/"))));
        reject("Empty or missing input has an actionable validation error", null, "", " \t\n");
        reject("Localhost names are blocked including root dots and subdomains", "localhost:8787", "LOCALHOST.:8787", "room.localhost:8787");
        reject("The private Android asset origin cannot be supplied as a host", "https://appassets.androidplatform.net", "https://APPASSETS.ANDROIDPLATFORM.NET.:443/");
        reject("IPv4 loopback and unspecified addresses cannot target the phone itself", "127.0.0.1:8787", "127.255.255.254:80", "0.0.0.0:8787");
        reject("IPv6 loopback, unspecified and IPv4-mapped loopback are blocked", "http://[::1]:8787", "http://[::]:8787", "http://[::ffff:127.0.0.1]:8787");
        reject("Only standard decimal four-part IPv4 is accepted", "2130706433:8787", "0x7f000001:8787", "127.1:8787", "192.168.1:8787", "192.168.001.8:8787", "999.168.1.8:8787");
        reject("Invalid ports are rejected", "192.168.1.8:0", "192.168.1.8:65536", "192.168.1.8:-1", "192.168.1.8:", "192.168.1.8:abc");
        reject("Non-web schemes cannot launch native or local resources", "file:///etc/passwd", "ftp://example.com", "intent://example.com", "javascript:alert(1)", "data:text/html,test");
        reject("Usernames, passwords and authority confusion are rejected", "http://user:pass@example.com", "http://user@example.com", "http://example.com@127.0.0.1", "http://user%40name@example.com");
        reject("Internal whitespace, control characters and backslashes are rejected", "http://example .com", "http://example.com/a b", "http://example.com/\nroom", "http://example.com\\room", "http://example.com/\u0000", "\thttp://example.com", "http://example.com\r\n");
        reject("Malformed percent escaping cannot reach the WebView", "http://example.com/%", "http://example.com/%Q0", "http://example.com/?m%GG=0");
        reject("Invalid hostname labels are rejected", "http://a..example.com", "http://-example.com", "http://example-.com", "http://host_name.example.com");
        reject("IPv6 requires brackets and does not accept interface/zone identifiers", "http://2001:db8::1:8787", "http://[fe80::1234%25wlan0]:8787", "http://[2001:db8:::1]:8787");
        reject("Literal dot and parent segments cannot traverse the supplied server path", "http://example.com/../game", "http://example.com/room/../../game", "http://example.com/./game");
        reject("Percent-encoded dot segments cannot bypass path traversal checks", "http://example.com/%2e%2e/game", "http://example.com/room/.%2e/game", "http://example.com/%2E/game");
        reject("Double-encoded traversal is rejected rather than delegated to server decoders", "http://example.com/%252e%252e/game", "http://example.com/room/%252e%252e/game");
        reject("Encoded path separators cannot disguise traversal boundaries", "http://example.com/..%2fsecret", "http://example.com/%2e%2e%5csecret");
        String longHost=new String(new char[64]).replace('\0','a')+".com";
        reject("Oversized DNS labels are rejected", "http://"+longHost);
        StringBuilder tooLong=new StringBuilder("http://example.com/");while(tooLong.length()<2050)tooLong.append('a');
        reject("Oversized URLs are rejected",tooLong.toString());
        System.out.println("{\"tests\":"+results.size()+",\"passed\":"+passed+",\"failed\":"+failed+",\"results\":["+String.join(",",results)+"]}");
        if(failed>0)System.exit(1);
    }
}
