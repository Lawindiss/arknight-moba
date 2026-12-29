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
            67250, 67558, 67568, 67730, 88873, 92788, 110002, 111397, 117741, 119150,
            123994, 124702, 136621, 138287, 140939, 142307, 145497, 145583, 145599, 145755,
            147577, 147761, 153165, 153346, 161013, 161155, 161512, 163140, 164624, 165033,
            175805, 179091, 182666, 182896, 184004, 184123, 184725, 185258, 192858, 195333,
            195343, 198361, 207509, 208110, 208120, 208857, 213340, 213549, 216559, 216701,
            217585, 217702, 223603, 224763, 227083, 227276, 239707, 242025, 252010, 253645,
            257330, 257625, 263489, 264918, 269038, 269395, 281215, 284446, 284456, 284881,
            288500, 288680, 291535, 291604, 291617, 291686, 291696, 291804, 292132, 292692,
            296627, 297091, 297201, 297387, 301830, 302210, 304568, 304756, 309249, 309330,
            309442, 311254, 318690, 321850, 321860, 322766, 334054, 335820, 335830, 336121,
            347758, 349889, 349899, 350198, 356281, 356630, 377627, 378205, 406678, 411639,
            411649, 411764, 415639, 416255, 416265, 416521, 427953, 430574, 443370, 443935,
            445169, 445343, 473909, 473986, 488117, 491084, 491099, 491829, 503663, 504302,
            504596, 504776, 509184, 509312, 526526, 526570, 527046, 527183, 534079, 534676,
            540718, 541499, 553622, 555510, 567757, 568384, 570984, 571070, 586508, 586750,
            587022, 588658, 592785, 593026, 596674, 596725, 602472, 603776, 604236, 604330,
            614419, 615052, 643285, 644576, 644586, 644870, 679770, 680141, 682497, 683254,
            691499, 691916, 697942, 698097, 704568, 704806, 728056, 729434, 738904, 740098,
            758447, 759154, 772895, 773826, 780048, 780324, 784825, 785396, 786663, 788145,
            794646, 795373, 813557, 815388, 830966, 831531, 837112, 838251, 842111, 842744,
            875106, 875817, 887837, 888314, 902919, 903415, 924943, 925920, 937760, 937872,
            952749, 955270, 967887, 967992, 986472, 986677, 995962, 996289, 1001387, 1004764,
            1027744, 1027862, 1041021, 1041165, 1052200, 1052539, 1083318, 1084012, 1106631, 1106788,
            1115073, 1115240, 1143768, 1144067,
        };

        const string SourceSha = "543093FEBF54C839338A2EAA9DC37BF5CA2A3025185BAEDB0C2B407FA99B088E";
        const string GroupedSha = "F8403AC5A9E8320D56B5A44A4D79F035031701747299D2C09B7796085A67DF9B";

        static string Digest(SHA256 sha, byte[] bytes) =>
            BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

        // Positions are UTF-8 offsets in the immutable reviewed Core. Each hook is
        // guarded by the solo match symbol. In particular, only E can spend
        // a petal mark in solo play. The original E hit/timeout logic remains.
        // Check grouping before additions, then verify the entire result.
        const int RecoveryAt87=211524, ContactAt87=358733;
        const string PlainSha87="FC43DE7107175FDBC0AB28C179A9F6E5B2789D84EAAF13AF8517F60831813499";
        const string GroupedSha87="3CD0FAA526AFB6B3DCE3AC2EFEDAE3D1DE04BA88E6DF216327269E3B4A38EEDE";
        static readonly byte[] Recovery87=System.Text.Encoding.ASCII.GetBytes(
            "this[ashContact87]?baseDuration159*.72:");
        static readonly byte[] Contact87=System.Text.Encoding.ASCII.GetBytes(
            "if(c&&this[ashContact87])return this[ashContact87](O.damage,p,u,n,magic,trueDmg,slot,args);");

        // Preserve the full AI chain (including retreat and equipment). Trial hooks only
        // dispatch to the Windows solo planner installed by SpringRules125 on its own rival.
        static readonly int[] SoloOffsets={ 46979, RecoveryAt87, ContactAt87, 478292, 729503, 740138, 885760, 906466, 1104478, 1105682, 1117693 };
        static readonly byte[][] SoloHooks={
            System.Text.Encoding.ASCII.GetBytes("if(this.trialAI257&&this.trialAI257.act(p,dt))return;"), // Trial decisions after shopping and learning
            Recovery87,
            Contact87,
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
            if(original==null || original.Length!=1149521)return original;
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
            if (original == null || original.Length != 1149521) return original;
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
