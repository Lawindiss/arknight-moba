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
            75313, 75621, 75631, 75793, 96967, 100917, 118901, 120296, 126640, 128049,
            132893, 133601, 145520, 147186, 149838, 151206, 154396, 154482, 154498, 154654,
            156476, 156660, 162064, 162245, 169943, 170085, 170442, 172106, 173590, 173999,
            184802, 188124, 191699, 191929, 193037, 193156, 193758, 194291, 201984, 204490,
            204500, 207588, 216767, 217368, 217378, 218115, 222598, 222807, 225817, 225959,
            226843, 226960, 232861, 234021, 236341, 236534, 248965, 251283, 261346, 263016,
            266701, 266996, 272860, 274289, 278409, 278766, 290648, 293976, 293986, 294411,
            298030, 298210, 301065, 301134, 301147, 301216, 301226, 301334, 301662, 302222,
            306157, 306621, 306731, 306917, 311360, 311740, 314098, 314286, 318779, 318860,
            318972, 320784, 328282, 331585, 331595, 332501, 343855, 345705, 345715, 346006,
            357643, 359774, 359784, 360083, 366166, 366515, 391587, 392185, 421557, 426542,
            426552, 426667, 430626, 431242, 431252, 431508, 442940, 445561, 458357, 458922,
            460156, 460330, 488986, 489063, 506982, 509949, 509964, 510768, 523535, 524174,
            524468, 524648, 529056, 529184, 546398, 546442, 546918, 547055, 553951, 554548,
            560590, 561371, 573494, 575382, 587640, 588267, 590867, 590953, 606517, 606759,
            607031, 608667, 612794, 613035, 616683, 616734, 622666, 623970, 624430, 624524,
            634613, 635246, 663479, 664770, 664780, 665064, 699964, 700335, 702691, 703448,
            711693, 712110, 718136, 718291, 724848, 725086, 748490, 749868, 759338, 760532,
            778881, 779588, 793449, 794380, 800602, 800878, 805379, 805950, 807217, 808699,
            815200, 815927, 834111, 835942, 851520, 852085, 857666, 858805, 862665, 863298,
            895723, 896434, 908454, 908931, 923536, 924032, 945675, 946652, 958492, 958604,
            973481, 976002, 988619, 988724, 1007204, 1007409, 1016694, 1017021, 1022119, 1025496,
            1048476, 1048594, 1061753, 1061897, 1072932, 1073271, 1104380, 1105074, 1127785, 1127942,
            1136227, 1136394, 1165061, 1165360,
        };

        const string SourceSha = "E113641ADB69D57FD2958AB0B23C336A935AD4D3591A326E6F8184470A424D01";
        const string GroupedSha = "EE4A7F0BE8E71C63A2614C68CD3124FBF7FA93CE363B235B930A391408689C7A";

        static string Digest(SHA256 sha, byte[] bytes) =>
            BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

        // Positions are UTF-8 offsets in the immutable reviewed Core. Each hook is
        // guarded by the solo match symbol. In particular, only E can spend
        // a petal mark in solo play. The original E hit/timeout logic remains.
        // Check grouping before additions, then verify the entire result.
        const int RecoveryAt87=220782, ContactAt87=368618;
        const string PlainSha87="7936564076EC27E4662C64CF038C77A48FF8D2DC4EBC2491023A999BB7282F29";
        const string GroupedSha87="3D1F3F22FAE2617601FA782B5ABBC46F7CF632076AACF89AE8F166E32D781E22";
        static readonly byte[] Recovery87=System.Text.Encoding.ASCII.GetBytes(
            "this[ashContact87]?baseDuration159*.72:");
        static readonly byte[] Contact87=System.Text.Encoding.ASCII.GetBytes(
            "if(c&&this[ashContact87])return this[ashContact87](O.damage,p,u,n,magic,trueDmg,slot,args);");

        // Preserve the full AI chain (including retreat and equipment). Trial hooks only
        // dispatch to the Windows solo planner installed by SpringRules125 on its own rival.
        static readonly int[] SoloOffsets={ 54187, RecoveryAt87, ContactAt87, 486947, 497130, 749937, 760572, 906377, 927083, 1125632, 1126836, 1138847 };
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
            if(original==null || original.Length!=1180339)return original;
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
            if (original == null || original.Length != 1180339) return original;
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
