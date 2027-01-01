#if UNITY_STANDALONE_WIN
using System;
using System.Security.Cryptography;

namespace AshLan
{
    // Group selected function expressions at load time to hint eager compilation.
    // Offsets are UTF-8 bytes in a single reviewed Core payload. No match is run.
    internal static class OpeningCompile
    {
        static readonly int[] Bounds =
        {
            79355, 79663, 79673, 79835, 101009, 104959, 122943, 124338, 130682, 132091,
            136935, 137643, 149562, 151228, 153880, 155248, 158438, 158524, 158540, 158696,
            160518, 160702, 166106, 166287, 173985, 174127, 174484, 176148, 177632, 178041,
            188844, 192166, 195741, 195971, 197079, 197198, 197800, 198333, 206026, 208532,
            208542, 211630, 220809, 221410, 221420, 222157, 226640, 226849, 229859, 230001,
            230885, 231002, 236903, 238063, 240383, 240576, 253007, 255325, 265388, 267058,
            270743, 271038, 276902, 278331, 282490, 282910, 295155, 298483, 298493, 298918,
            302537, 302717, 305572, 305641, 305654, 305723, 305733, 305841, 306169, 306729,
            310664, 311128, 311238, 311424, 315867, 316247, 318605, 318793, 323286, 323367,
            323479, 325291, 332789, 336092, 336102, 337008, 348362, 350212, 350222, 350513,
            362150, 364281, 364291, 364590, 370673, 371022, 396094, 396692, 426064, 431049,
            431059, 431174, 435133, 435749, 435759, 436015, 447447, 450068, 462864, 463429,
            464663, 464837, 493493, 493570, 511489, 514456, 514471, 515275, 528042, 528681,
            528975, 529155, 533563, 533691, 550905, 550949, 551425, 551562, 558458, 559055,
            565097, 565878, 578001, 579889, 592147, 592774, 595374, 595460, 611024, 611266,
            611538, 613174, 617301, 617542, 621190, 621241, 627173, 628477, 628937, 629031,
            639120, 639753, 667986, 669277, 669287, 669571, 704471, 704842, 707198, 707955,
            716200, 716617, 722643, 722798, 729355, 729593, 752997, 754375, 763845, 765039,
            783388, 784095, 797956, 798887, 805109, 805385, 809886, 810457, 811724, 813206,
            819707, 820434, 838618, 840449, 856027, 856592, 862173, 863312, 867172, 867805,
            900230, 900941, 912961, 913438, 928043, 928539, 950182, 951159, 962999, 963111,
            977988, 980509, 993126, 993231, 1011711, 1011916, 1021201, 1021528, 1026626, 1030003,
            1052983, 1053101, 1066260, 1066404, 1077439, 1077778, 1108887, 1109581, 1132292, 1132449,
            1140734, 1140901, 1169568, 1169867,
        };

        const string SourceSha = "83A74EA7A8448F5F4A612C084710435CB9D6E6749765FE8A5731728C9CF53E41";
        const string GroupedSha = "465A083C7CC1CC8C071575756AEBA628FC7CFC1F11FE6B79EFE0654B4DAB8D89";

        static string Digest(SHA256 sha, byte[] bytes) =>
            BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

        // Positions are UTF-8 offsets in the immutable reviewed Core. Each hook is
        // guarded by the solo match symbol. In particular, only E can spend
        // a petal mark in solo play. The original E hit/timeout logic remains.
        // Check grouping before additions, then verify the entire result.
        const int RecoveryAt87=224824, ContactAt87=373125;
        const string PlainSha87="2D940EDDEF1C2D9BF187234815FE1F5803F9CE9D8146037B36D5BD37136CD63B";
        const string GroupedSha87="C7F80D084F7EA3A19FD139CD5AA57D9CC3F66916438846218F40BA902765C360";
        static readonly byte[] Recovery87=System.Text.Encoding.ASCII.GetBytes(
            "this[ashContact87]?baseDuration159*.72:");
        static readonly byte[] Contact87=System.Text.Encoding.ASCII.GetBytes(
            "if(c&&this[ashContact87])return this[ashContact87](O.damage,p,u,n,magic,trueDmg,slot,args);");

        // Preserve the full AI chain (including retreat and equipment). Trial hooks only
        // dispatch to the Windows solo planner installed by SpringRules125 on its own rival.
        static readonly int[] SoloOffsets={ 58204, RecoveryAt87, ContactAt87, 491454, 501637, 754444, 765079, 910884, 931590, 1130139, 1131343, 1143354 };
        static readonly byte[][] SoloHooks={
            System.Text.Encoding.ASCII.GetBytes("if(this.trialAI257&&this.trialAI257.act(p,dt))return;"), // Trial decisions after shopping and learning
            Recovery87,
            Contact87,
            // Apply Q reward only at the existing offline stat stage.
            System.Text.Encoding.ASCII.GetBytes("this[ashContact87]?spec(this,p).q.reward:"),
            System.Text.Encoding.ASCII.GetBytes("this[ashContact87]?p.maxHp*spec(this,p).r.shield:"),
            System.Text.Encoding.ASCII.GetBytes("!this.trialAI257?.owns(p)&&"), // Regent spell sequence
            System.Text.Encoding.ASCII.GetBytes("!this.trialAI257?.owns(p)&&"), // Trial chest override
            System.Text.Encoding.ASCII.GetBytes("!(m.trialAI257?.owns(p)&&p.silence23>0)&&"), // Walk home when silence prevents starting a recall
            System.Text.Encoding.ASCII.GetBytes("this.trialAI257?.owns(p)||"), // Shared search override
            System.Text.Encoding.ASCII.GetBytes("!this.trialAI257?.owns(p)&&"), // Duke pre-retreat cast
            System.Text.Encoding.ASCII.GetBytes("m.trialAI257?.owns(p)?m.trialAI257.cleanse():"), // Duke self-cleanse follows the same blood reserve
            System.Text.Encoding.ASCII.GetBytes("!m[ashContact87]&&"),
        };

        internal static byte[] Prepare87(byte[] original,bool eager,out bool ready)
        {
            ready=false;
            if(original==null || original.Length!=1184846)return original;
            using(var sha=SHA256.Create())
            {
                int reserve=0;
                foreach(var hook in SoloHooks)reserve+=hook.Length;
                byte[] buffer;
                if(eager)
                {
                    buffer=Prepare(original,reserve);
                    if(ReferenceEquals(buffer,original))return original;
                }
                else
                {
                    if(Digest(sha,original)!=SourceSha)return original;
                    buffer=new byte[original.Length+reserve];
                    Buffer.BlockCopy(original,0,buffer,0,original.Length);
                }
                // Expand backwards into the reserved tail. Move each span once.
                int end=buffer.Length-reserve;
                for(int i=SoloHooks.Length-1;i>=0;i--)
                {
                    int at=SoloOffsets[i];
                    if(eager)foreach(int pos in Bounds)
                    {
                        if(pos>SoloOffsets[i])break;
                        at++;
                    }
                    var hook=SoloHooks[i];
                    Buffer.BlockCopy(buffer,at,buffer,at+reserve,end-at);
                    reserve-=hook.Length;
                    Buffer.BlockCopy(hook,0,buffer,at+reserve,hook.Length);
                    end=at;
                }
                ready=Digest(sha,buffer)==(eager?GroupedSha87:PlainSha87);
                return ready?buffer:eager?Prepare(original):original;
            }
        }

        internal static byte[] Prepare(byte[] original) => Prepare(original,0);

        static byte[] Prepare(byte[] original,int reserve)
        {
            if (original == null || original.Length != 1184846) return original;
            using (var sha = SHA256.Create())
            {
                if (Digest(sha, original) != SourceSha) return original;
                var grouped = new byte[original.Length + Bounds.Length + reserve];
                int from = 0;
                for (int i = 0; i < Bounds.Length; i++)
                {
                    int to = Bounds[i];
                    Buffer.BlockCopy(original, from, grouped, from + i, to - from);
                    grouped[to + i] = (byte)((i & 1) == 0 ? '(' : ')');
                    from = to;
                }
                Buffer.BlockCopy(original, from, grouped, from + Bounds.Length, original.Length - from);
                string digest=BitConverter.ToString(sha.ComputeHash(grouped,0,grouped.Length-reserve)).Replace("-", "");
                return digest==GroupedSha?grouped:original;
            }
        }
    }
}

#endif
