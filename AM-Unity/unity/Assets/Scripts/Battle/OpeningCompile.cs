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
            74767, 75075, 75085, 75247, 96390, 100305, 118289, 119684, 126028, 127437,
            132281, 132989, 144908, 146574, 149226, 150594, 153784, 153870, 153886, 154042,
            155864, 156048, 161452, 161633, 169300, 169442, 169799, 171427, 172911, 173320,
            184092, 187378, 190953, 191183, 192291, 192410, 193012, 193545, 201145, 203620,
            203630, 206648, 215796, 216397, 216407, 217144, 221627, 221836, 224846, 224988,
            225872, 225989, 231890, 233050, 235370, 235563, 247994, 250312, 260297, 261932,
            265617, 265912, 271776, 273205, 277325, 277682, 289502, 292733, 292743, 293168,
            296787, 296967, 299822, 299891, 299904, 299973, 299983, 300091, 300419, 300979,
            304914, 305378, 305488, 305674, 310117, 310497, 312855, 313043, 317536, 317617,
            317729, 319541, 326977, 330137, 330147, 331053, 342341, 344107, 344117, 344408,
            356045, 358176, 358186, 358485, 364568, 364917, 389989, 390587, 419959, 424944,
            424954, 425069, 429028, 429644, 429654, 429910, 441342, 443963, 456759, 457324,
            458558, 458732, 487298, 487375, 501506, 504473, 504488, 505218, 517052, 517691,
            517985, 518165, 522573, 522701, 539915, 539959, 540435, 540572, 547468, 548065,
            554107, 554888, 567011, 568899, 581157, 581784, 584384, 584470, 599908, 600150,
            600422, 602058, 606185, 606426, 610074, 610125, 616057, 617361, 617821, 617915,
            628004, 628637, 656870, 658161, 658171, 658455, 693355, 693726, 696082, 696839,
            705084, 705501, 711527, 711682, 718153, 718391, 741675, 743053, 752523, 753717,
            772066, 772773, 786514, 787445, 793667, 793943, 798444, 799015, 800282, 801764,
            808265, 808992, 827176, 829007, 844585, 845150, 850731, 851870, 855730, 856363,
            888725, 889436, 901456, 901933, 916538, 917034, 938562, 939539, 951379, 951491,
            966368, 968889, 981506, 981611, 1000091, 1000296, 1009581, 1009908, 1015006, 1018383,
            1041363, 1041481, 1054640, 1054784, 1065819, 1066158, 1097147, 1097841, 1120460, 1120617,
            1128902, 1129069, 1157597, 1157896,
        };

        const string SourceSha = "A69CEDABB45808FB04484408455FD9A1C2E78FE6879F99A7BD2BFDDAE3800813";
        const string GroupedSha = "47CB04C1202C82A996E2FA929FFF560951B41517DB1A2CCD927A44EA931ABC0E";

        static string Digest(SHA256 sha, byte[] bytes) =>
            BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

        // Positions are UTF-8 offsets in the immutable reviewed Core. Each hook is
        // guarded by the solo match symbol. In particular, only E can spend
        // a petal mark in solo play. The original E hit/timeout logic remains.
        // Check grouping before additions, then verify the entire result.
        const int RecoveryAt87=219811, ContactAt87=367020;
        const string PlainSha87="87446F19D56B3671048D94938D265B7D620DBD03F4D81A2EBEB9F6AE2E083278";
        const string GroupedSha87="7BC8CFFFDA5B45ECBE3F909A16B48B51E0DF72EFBC9CDA7133320D11CEC0DB22";
        static readonly byte[] Recovery87=System.Text.Encoding.ASCII.GetBytes(
            "this[ashContact87]?baseDuration159*.72:");
        static readonly byte[] Contact87=System.Text.Encoding.ASCII.GetBytes(
            "if(c&&this[ashContact87])return this[ashContact87](O.damage,p,u,n,magic,trueDmg,slot,args);");

        // Preserve the full AI chain (including retreat and equipment). Trial hooks only
        // dispatch to the Windows solo planner installed by SpringRules125 on its own rival.
        static readonly int[] SoloOffsets={ 53676, RecoveryAt87, ContactAt87, 485259, 491681, 743122, 753757, 899379, 920085, 1118307, 1119511, 1131522 };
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
            if(original==null || original.Length!=1163350)return original;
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
            if (original == null || original.Length != 1163350) return original;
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
