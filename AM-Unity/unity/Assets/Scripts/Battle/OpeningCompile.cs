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
            72422, 72730, 72740, 72902, 94045, 97960, 115944, 117339, 123683, 125092,
            129936, 130644, 142563, 144229, 146881, 148249, 151439, 151525, 151541, 151697,
            153519, 153703, 159107, 159288, 166955, 167097, 167454, 169082, 170566, 170975,
            181747, 185033, 188608, 188838, 189946, 190065, 190667, 191200, 198800, 201275,
            201285, 204303, 213451, 214052, 214062, 214799, 219282, 219491, 222501, 222643,
            223527, 223644, 229545, 230705, 233025, 233218, 245649, 247967, 257952, 259587,
            263272, 263567, 269431, 270860, 274980, 275337, 287157, 290388, 290398, 290823,
            294442, 294622, 297477, 297546, 297559, 297628, 297638, 297746, 298074, 298634,
            302569, 303033, 303143, 303329, 307772, 308152, 310510, 310698, 315191, 315272,
            315384, 317196, 324632, 327792, 327802, 328708, 339996, 341762, 341772, 342063,
            353700, 355831, 355841, 356140, 362223, 362572, 383569, 384147, 412749, 417710,
            417720, 417835, 421710, 422326, 422336, 422592, 434024, 436645, 449441, 450006,
            451240, 451414, 479980, 480057, 494188, 497155, 497170, 497900, 509734, 510373,
            510667, 510847, 515255, 515383, 532597, 532641, 533117, 533254, 540150, 540747,
            546789, 547570, 559693, 561581, 573839, 574466, 577066, 577152, 592590, 592832,
            593104, 594740, 598867, 599108, 602756, 602807, 608739, 610043, 610503, 610597,
            620686, 621319, 649552, 650843, 650853, 651137, 686037, 686408, 688764, 689521,
            697766, 698183, 704209, 704364, 710835, 711073, 734357, 735735, 745205, 746399,
            764748, 765455, 779196, 780127, 786349, 786625, 791126, 791697, 792964, 794446,
            800947, 801674, 819858, 821689, 837267, 837832, 843413, 844552, 848412, 849045,
            881407, 882118, 894138, 894615, 909220, 909716, 931244, 932221, 944061, 944173,
            959050, 961571, 974188, 974293, 992773, 992978, 1002263, 1002590, 1007688, 1011065,
            1034045, 1034163, 1047322, 1047466, 1058501, 1058840, 1089829, 1090523, 1113142, 1113299,
            1121584, 1121751, 1150279, 1150578,
        };

        const string SourceSha = "FE9CF4DEF77CAD67F3A4C2947E522D4AC4122A45145667A0A7D23E0E8FEB5110";
        const string GroupedSha = "FE1F4E8FD73AA66126A67405214047F272D13D20B6064D9FCA13DAE758A82A46";

        static string Digest(SHA256 sha, byte[] bytes) =>
            BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

        // Positions are UTF-8 offsets in the immutable reviewed Core. Each hook is
        // guarded by the solo match symbol. In particular, only E can spend
        // a petal mark in solo play. The original E hit/timeout logic remains.
        // Check grouping before additions, then verify the entire result.
        const int RecoveryAt87=217466, ContactAt87=364675;
        const string PlainSha87="24EFBD2DCE951EC5BEE0C36291857AA73815F3DD2CB10067EAB8B3D78E39ADBF";
        const string GroupedSha87="80838B877157CB946D5D110747818C1D0F7D3314720E7AC870FC5346B515A2C6";
        static readonly byte[] Recovery87=System.Text.Encoding.ASCII.GetBytes(
            "this[ashContact87]?baseDuration159*.72:");
        static readonly byte[] Contact87=System.Text.Encoding.ASCII.GetBytes(
            "if(c&&this[ashContact87])return this[ashContact87](O.damage,p,u,n,magic,trueDmg,slot,args);");

        // Preserve the full AI chain (including retreat and equipment). Trial hooks only
        // dispatch to the Windows solo planner installed by SpringRules125 on its own rival.
        static readonly int[] SoloOffsets={ 52146, RecoveryAt87, ContactAt87, 477941, 484363, 735804, 746439, 892061, 912767, 1110989, 1112193, 1124204 };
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
            if(original==null || original.Length!=1156032)return original;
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
            if (original == null || original.Length != 1156032) return original;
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
