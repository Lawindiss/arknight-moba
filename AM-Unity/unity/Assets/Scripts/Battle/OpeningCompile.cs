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
            66593, 66901, 66911, 67073, 88005, 91920, 108914, 110309, 116653, 118062,
            122906, 123614, 135533, 137199, 139851, 141219, 144409, 144495, 144511, 144667,
            146489, 146673, 152077, 152258, 159925, 160067, 160424, 162052, 163536, 163945,
            174717, 178003, 181578, 181808, 182916, 183035, 183637, 184170, 191770, 194245,
            194255, 197273, 206421, 207022, 207032, 207769, 212252, 212461, 215471, 215613,
            216497, 216614, 222515, 223675, 225995, 226188, 238619, 240937, 250922, 252557,
            256242, 256537, 262399, 263828, 267948, 268305, 279974, 283205, 283215, 283640,
            287259, 287439, 290294, 290363, 290376, 290445, 290455, 290563, 290891, 291451,
            295386, 295850, 295960, 296146, 300589, 300969, 303327, 303515, 308008, 308089,
            308201, 310013, 317449, 320609, 320619, 321525, 332813, 334579, 334589, 334880,
            346517, 348648, 348658, 348957, 355040, 355389, 376386, 376964, 405437, 410398,
            410408, 410523, 414398, 415014, 415024, 415280, 426712, 429333, 442129, 442694,
            443928, 444102, 472668, 472745, 486797, 489764, 489779, 490509, 502343, 502982,
            503276, 503456, 507864, 507992, 524905, 524949, 525425, 525562, 532458, 533055,
            539097, 539878, 552001, 553889, 566136, 566763, 569363, 569449, 584887, 585129,
            585401, 587037, 591164, 591405, 595053, 595104, 600851, 602155, 602615, 602709,
            612798, 613431, 640052, 641343, 641353, 641637, 675846, 676217, 678573, 679330,
            687575, 687992, 694018, 694173, 700231, 700469, 723719, 725097, 734567, 735761,
            754110, 754817, 768558, 769489, 774473, 774749, 779250, 779821, 781088, 782570,
            789071, 789798, 807982, 809813, 825391, 825956, 831537, 832676, 836536, 837169,
            869531, 870242, 882262, 882739, 896856, 897352, 918880, 919857, 931697, 931809,
            946686, 949207, 961824, 961929, 980409, 980614, 989899, 990226, 995324, 998701,
            1021681, 1021799, 1034958, 1035102, 1046137, 1046476, 1077255, 1077949, 1100568, 1100725,
            1109010, 1109177, 1137705, 1138004,
        };

        const string SourceSha = "19690B9118A38151EDEE0A807FA49AB81A83449AD66CBAFD75A2E25F4B11870E";
        const string GroupedSha = "6ABCA46E5693B4EF7F3660BE020D9CD0AF5EF5429235F9CD0E7CA2F0B77F6C49";

        static string Digest(SHA256 sha, byte[] bytes) =>
            BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

        // Positions are UTF-8 offsets in the immutable reviewed Core. Each hook is
        // guarded by the solo match symbol. In particular, only E can spend
        // a petal mark in solo play. The original E hit/timeout logic remains.
        // Check grouping before additions, then verify the entire result.
        const int RecoveryAt87=210436, ContactAt87=357492;
        const string PlainSha87="65D027614F873D6C887CC7E841522D89590DCECCDFDC80A594DA5377F9D7F9DD";
        const string GroupedSha87="370A7D09345CCD681896B72411E7673CB5BBD2F275422BCA8BE1E8DA6A0F0581";
        static readonly byte[] Recovery87=System.Text.Encoding.ASCII.GetBytes(
            "this[ashContact87]?baseDuration159*.72:");
        static readonly byte[] Contact87=System.Text.Encoding.ASCII.GetBytes(
            "if(c&&this[ashContact87])return this[ashContact87](O.damage,p,u,n,magic,trueDmg,slot,args);");

        static readonly int[] SoloOffsets={ RecoveryAt87, ContactAt87, 477051, 1111630 };
        static readonly byte[][] SoloHooks={
            Recovery87, Contact87,
            System.Text.Encoding.ASCII.GetBytes("this[ashContact87]?p.maxHp*spec(this,p).r.shield:"),
            System.Text.Encoding.ASCII.GetBytes("!m[ashContact87]&&")
        };

        internal static byte[] Prepare87(byte[] original,bool eager,out bool ready)
        {
            ready=false;
            if(original==null || original.Length!=1143458)return original;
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
            if (original == null || original.Length != 1143458) return original;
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
