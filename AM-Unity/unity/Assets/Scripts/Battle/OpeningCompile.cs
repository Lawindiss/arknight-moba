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
            71600, 71908, 71918, 72080, 93223, 97138, 115122, 116517, 122861, 124270,
            129114, 129822, 141741, 143407, 146059, 147427, 150617, 150703, 150719, 150875,
            152697, 152881, 158285, 158466, 166133, 166275, 166632, 168260, 169744, 170153,
            180925, 184211, 187786, 188016, 189124, 189243, 189845, 190378, 197978, 200453,
            200463, 203481, 212629, 213230, 213240, 213977, 218460, 218669, 221679, 221821,
            222705, 222822, 228723, 229883, 232203, 232396, 244827, 247145, 257130, 258765,
            262450, 262745, 268609, 270038, 274158, 274515, 286335, 289566, 289576, 290001,
            293620, 293800, 296655, 296724, 296737, 296806, 296816, 296924, 297252, 297812,
            301747, 302211, 302321, 302507, 306950, 307330, 309688, 309876, 314369, 314450,
            314562, 316374, 323810, 326970, 326980, 327886, 339174, 340940, 340950, 341241,
            352878, 355009, 355019, 355318, 361401, 361750, 382747, 383325, 411927, 416888,
            416898, 417013, 420888, 421504, 421514, 421770, 433202, 435823, 448619, 449184,
            450418, 450592, 479158, 479235, 493366, 496333, 496348, 497078, 508912, 509551,
            509845, 510025, 514433, 514561, 531775, 531819, 532295, 532432, 539328, 539925,
            545967, 546748, 558871, 560759, 573017, 573644, 576244, 576330, 591768, 592010,
            592282, 593918, 598045, 598286, 601934, 601985, 607917, 609221, 609681, 609775,
            619864, 620497, 648730, 650021, 650031, 650315, 685215, 685586, 687942, 688699,
            696944, 697361, 703387, 703542, 710013, 710251, 733535, 734913, 744383, 745577,
            763926, 764633, 778374, 779305, 785527, 785803, 790304, 790875, 792142, 793624,
            800125, 800852, 819036, 820867, 836445, 837010, 842591, 843730, 847590, 848223,
            880585, 881296, 893316, 893793, 908398, 908894, 930422, 931399, 943239, 943351,
            958228, 960749, 973366, 973471, 991951, 992156, 1001441, 1001768, 1006866, 1010243,
            1033223, 1033341, 1046500, 1046644, 1057679, 1058018, 1089007, 1089701, 1112320, 1112477,
            1120762, 1120929, 1149457, 1149756,
        };

        const string SourceSha = "AF8CAF7759075BAF2EA407908817626B4613306300671470EBE79F254F918616";
        const string GroupedSha = "D6813559834B68D7DAA1206583E50E80F98E6B2F0A01662D5E55D2B60DFC18C8";

        static string Digest(SHA256 sha, byte[] bytes) =>
            BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

        // Positions are UTF-8 offsets in the immutable reviewed Core. Each hook is
        // guarded by the solo match symbol. In particular, only E can spend
        // a petal mark in solo play. The original E hit/timeout logic remains.
        // Check grouping before additions, then verify the entire result.
        const int RecoveryAt87=216644, ContactAt87=363853;
        const string PlainSha87="CD13FE7A2424911C00A4CC68320FE55F71D4ACC4D47378BDCAAFF3DEFF28D190";
        const string GroupedSha87="83FFB25FE4A927FF34281E87D0A92F290A7612D933A064E8FFA32EFB1F30E60A";
        static readonly byte[] Recovery87=System.Text.Encoding.ASCII.GetBytes(
            "this[ashContact87]?baseDuration159*.72:");
        static readonly byte[] Contact87=System.Text.Encoding.ASCII.GetBytes(
            "if(c&&this[ashContact87])return this[ashContact87](O.damage,p,u,n,magic,trueDmg,slot,args);");

        // Preserve the full AI chain (including retreat and equipment). Trial hooks only
        // dispatch to the Windows solo planner installed by SpringRules125 on its own rival.
        static readonly int[] SoloOffsets={ 51324, RecoveryAt87, ContactAt87, 477119, 483541, 734982, 745617, 891239, 911945, 1110167, 1111371, 1123382 };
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
            if(original==null || original.Length!=1155210)return original;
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
            if (original == null || original.Length != 1155210) return original;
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
