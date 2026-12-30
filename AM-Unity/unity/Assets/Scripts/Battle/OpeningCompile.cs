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
            71560, 71868, 71878, 72040, 93183, 97098, 114311, 115706, 122050, 123459,
            128303, 129011, 140930, 142596, 145248, 146616, 149806, 149892, 149908, 150064,
            151886, 152070, 157474, 157655, 165322, 165464, 165821, 167449, 168933, 169342,
            180114, 183400, 186975, 187205, 188313, 188432, 189034, 189567, 197167, 199642,
            199652, 202670, 211818, 212419, 212429, 213166, 217649, 217858, 220868, 221010,
            221894, 222011, 227912, 229072, 231392, 231585, 244016, 246334, 256319, 257954,
            261639, 261934, 267798, 269227, 273347, 273704, 285524, 288755, 288765, 289190,
            292809, 292989, 295844, 295913, 295926, 295995, 296005, 296113, 296441, 297001,
            300936, 301400, 301510, 301696, 306139, 306519, 308877, 309065, 313558, 313639,
            313751, 315563, 322999, 326159, 326169, 327075, 338363, 340129, 340139, 340430,
            352067, 354198, 354208, 354507, 360590, 360939, 381936, 382514, 411116, 416077,
            416087, 416202, 420077, 420693, 420703, 420959, 432391, 435012, 447808, 448373,
            449607, 449781, 478347, 478424, 492555, 495522, 495537, 496267, 508101, 508740,
            509034, 509214, 513622, 513750, 530964, 531008, 531484, 531621, 538517, 539114,
            545156, 545937, 558060, 559948, 572066, 572693, 575293, 575379, 590817, 591059,
            591331, 592967, 597094, 597335, 600983, 601034, 606966, 608270, 608730, 608824,
            618913, 619546, 647779, 649070, 649080, 649364, 684264, 684635, 686991, 687748,
            695993, 696410, 702436, 702591, 709062, 709300, 732584, 733962, 743432, 744626,
            762975, 763682, 777423, 778354, 784576, 784852, 789353, 789924, 791191, 792673,
            799174, 799901, 818085, 819916, 835494, 836059, 841640, 842779, 846639, 847272,
            879634, 880345, 892365, 892842, 907447, 907943, 929471, 930448, 942288, 942400,
            957277, 959798, 972415, 972520, 991000, 991205, 1000490, 1000817, 1005915, 1009292,
            1032272, 1032390, 1045549, 1045693, 1056728, 1057067, 1088056, 1088750, 1111369, 1111526,
            1119811, 1119978, 1148506, 1148805,
        };

        const string SourceSha = "70B93C980394BE0C9EA70CF8106DFA95B318EA238B896E6936612939257F73A5";
        const string GroupedSha = "409537BD2BE9A6AE12308D49BE1B80EE2D3CB1F3639CDF7ED450F97178804B7E";

        static string Digest(SHA256 sha, byte[] bytes) =>
            BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

        // Positions are UTF-8 offsets in the immutable reviewed Core. Each hook is
        // guarded by the solo match symbol. In particular, only E can spend
        // a petal mark in solo play. The original E hit/timeout logic remains.
        // Check grouping before additions, then verify the entire result.
        const int RecoveryAt87=215833, ContactAt87=363042;
        const string PlainSha87="58910BE4815135D9C6625A9B33EA3BEF69BEABAE3674A35897D3039ADC40DEB4";
        const string GroupedSha87="22FA686FC4E41BA8372D5F16CB3426594A30E24D134F5D17202D29538EFE6E48";
        static readonly byte[] Recovery87=System.Text.Encoding.ASCII.GetBytes(
            "this[ashContact87]?baseDuration159*.72:");
        static readonly byte[] Contact87=System.Text.Encoding.ASCII.GetBytes(
            "if(c&&this[ashContact87])return this[ashContact87](O.damage,p,u,n,magic,trueDmg,slot,args);");

        // Preserve the full AI chain (including retreat and equipment). Trial hooks only
        // dispatch to the Windows solo planner installed by SpringRules125 on its own rival.
        static readonly int[] SoloOffsets={ 51289, RecoveryAt87, ContactAt87, 476308, 482730, 734031, 744666, 890288, 910994, 1109216, 1110420, 1122431 };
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
            if(original==null || original.Length!=1154259)return original;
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
            if (original == null || original.Length != 1154259) return original;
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
