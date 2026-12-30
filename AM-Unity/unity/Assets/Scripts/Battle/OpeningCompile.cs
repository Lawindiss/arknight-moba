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
            72412, 72720, 72730, 72892, 94035, 97950, 115934, 117329, 123673, 125082,
            129926, 130634, 142553, 144219, 146871, 148239, 151429, 151515, 151531, 151687,
            153509, 153693, 159097, 159278, 166945, 167087, 167444, 169072, 170556, 170965,
            181737, 185023, 188598, 188828, 189936, 190055, 190657, 191190, 198790, 201265,
            201275, 204293, 213441, 214042, 214052, 214789, 219272, 219481, 222491, 222633,
            223517, 223634, 229535, 230695, 233015, 233208, 245639, 247957, 257942, 259577,
            263262, 263557, 269421, 270850, 274970, 275327, 287147, 290378, 290388, 290813,
            294432, 294612, 297467, 297536, 297549, 297618, 297628, 297736, 298064, 298624,
            302559, 303023, 303133, 303319, 307762, 308142, 310500, 310688, 315181, 315262,
            315374, 317186, 324622, 327782, 327792, 328698, 339986, 341752, 341762, 342053,
            353690, 355821, 355831, 356130, 362213, 362562, 383559, 384137, 412739, 417700,
            417710, 417825, 421700, 422316, 422326, 422582, 434014, 436635, 449431, 449996,
            451230, 451404, 479970, 480047, 494178, 497145, 497160, 497890, 509724, 510363,
            510657, 510837, 515245, 515373, 532587, 532631, 533107, 533244, 540140, 540737,
            546779, 547560, 559683, 561571, 573829, 574456, 577056, 577142, 592580, 592822,
            593094, 594730, 598857, 599098, 602746, 602797, 608729, 610033, 610493, 610587,
            620676, 621309, 649542, 650833, 650843, 651127, 686027, 686398, 688754, 689511,
            697756, 698173, 704199, 704354, 710825, 711063, 734347, 735725, 745195, 746389,
            764738, 765445, 779186, 780117, 786339, 786615, 791116, 791687, 792954, 794436,
            800937, 801664, 819848, 821679, 837257, 837822, 843403, 844542, 848402, 849035,
            881397, 882108, 894128, 894605, 909210, 909706, 931234, 932211, 944051, 944163,
            959040, 961561, 974178, 974283, 992763, 992968, 1002253, 1002580, 1007678, 1011055,
            1034035, 1034153, 1047312, 1047456, 1058491, 1058830, 1089819, 1090513, 1113132, 1113289,
            1121574, 1121741, 1150269, 1150568,
        };

        const string SourceSha = "72112F86D4B7DDD461AE08574E1B858E295249BD712A33E89489278B2FD6E269";
        const string GroupedSha = "8AC349CAE776487E261F24BEDEC7DB9F0554C0C30A6F954FC48BFB1323F04E00";

        static string Digest(SHA256 sha, byte[] bytes) =>
            BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

        // Positions are UTF-8 offsets in the immutable reviewed Core. Each hook is
        // guarded by the solo match symbol. In particular, only E can spend
        // a petal mark in solo play. The original E hit/timeout logic remains.
        // Check grouping before additions, then verify the entire result.
        const int RecoveryAt87=217456, ContactAt87=364665;
        const string PlainSha87="1557B0D63969DD705B5345D18BAD7166BED7E018BFFB63144FD2C271EACF8D7C";
        const string GroupedSha87="8B9C95340F68A998E506543C1ED5BDADCDD12D184E95CA5C2D47338BCE1AD96B";
        static readonly byte[] Recovery87=System.Text.Encoding.ASCII.GetBytes(
            "this[ashContact87]?baseDuration159*.72:");
        static readonly byte[] Contact87=System.Text.Encoding.ASCII.GetBytes(
            "if(c&&this[ashContact87])return this[ashContact87](O.damage,p,u,n,magic,trueDmg,slot,args);");

        // Preserve the full AI chain (including retreat and equipment). Trial hooks only
        // dispatch to the Windows solo planner installed by SpringRules125 on its own rival.
        static readonly int[] SoloOffsets={ 52136, RecoveryAt87, ContactAt87, 477931, 484353, 735794, 746429, 892051, 912757, 1110979, 1112183, 1124194 };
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
            if(original==null || original.Length!=1156022)return original;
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
            if (original == null || original.Length != 1156022) return original;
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
