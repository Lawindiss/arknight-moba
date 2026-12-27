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
            65571, 65879, 65889, 66051, 86983, 90898, 107892, 109287, 115631, 117040,
            121884, 122592, 134511, 136177, 138829, 140197, 143387, 143473, 143489, 143645,
            145467, 145651, 151055, 151236, 158903, 159045, 159402, 161030, 162514, 162923,
            173695, 176981, 180556, 180786, 181894, 182013, 182615, 183148, 190748, 193223,
            193233, 196251, 205399, 206000, 206010, 206747, 211230, 211439, 214449, 214591,
            215475, 215592, 220988, 222127, 224447, 224640, 237071, 239389, 249374, 251009,
            254694, 254989, 260851, 262280, 266400, 266757, 278426, 281657, 281667, 282092,
            285711, 285891, 288746, 288815, 288828, 288897, 288907, 289015, 289343, 289903,
            293838, 294302, 294412, 294598, 299041, 299421, 301779, 301967, 306460, 306541,
            306653, 308465, 315901, 319061, 319071, 319977, 331265, 333031, 333041, 333332,
            344969, 347100, 347110, 347409, 353492, 353841, 374838, 375416, 403889, 408850,
            408860, 408975, 412850, 413466, 413476, 413732, 425164, 427785, 440581, 441146,
            442380, 442554, 471120, 471197, 485249, 488216, 488231, 488961, 500795, 501434,
            501728, 501908, 506316, 506444, 523357, 523401, 523877, 524014, 530910, 531507,
            537549, 538330, 550453, 552341, 564588, 565215, 567815, 567901, 583339, 583581,
            583853, 585489, 589616, 589857, 593505, 593556, 599303, 600607, 601067, 601161,
            611250, 611883, 638504, 639795, 639805, 640089, 674298, 674669, 677025, 677782,
            686027, 686444, 692470, 692625, 698053, 698291, 721541, 722919, 732389, 733583,
            751932, 752639, 766380, 767311, 772295, 772571, 777072, 777643, 778910, 780392,
            786893, 787620, 805804, 807635, 823213, 823778, 829359, 830498, 834358, 834991,
            867156, 867867, 879887, 880364, 894481, 894977, 916505, 917482, 929322, 929434,
            944311, 946832, 959449, 959554, 978034, 978239, 987524, 987851, 992949, 996326,
            1019306, 1019424, 1032583, 1032727, 1043762, 1044101, 1074880, 1075574, 1098239, 1098396,
            1106681, 1106848, 1134878, 1135177,
        };

        const string SourceSha = "CB73806EBAD5C0E5C710EC430DEBEA70E38591973DBBD93E8E1F762E3F6DB70A";
        const string GroupedSha = "C11E9B1BAEA199E53365E4096D2D351BE50DFF6AD55657E3C30B27C0123E62B3";

        static string Digest(SHA256 sha, byte[] bytes) =>
            BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

        // These two offsets are in the unmodified 30/31 Core payload. Keep the
        // eager grouping check BEFORE inserting either instance extension point.
        const int RecoveryAt87=209414, ContactAt87=355944;
        const string PlainSha87="5DE2640BE7CA109C462008BD9867D55994A13ED65FF27B5718A9BB7EE4C07EF8";
        const string GroupedSha87="CBC869F883DA8A1938431EA896D50CB6F529190030CA5D826A38D2D1AFB8FE9F";
        static readonly byte[] Recovery87=System.Text.Encoding.ASCII.GetBytes(
            "this[ashContact87]?baseDuration159*.72:");
        static readonly byte[] Contact87=System.Text.Encoding.ASCII.GetBytes(
            "if(c&&this[ashContact87])return this[ashContact87](O.damage,p,u,n,magic,trueDmg,slot,args);");

        internal static byte[] Prepare87(byte[] original,bool eager,out bool ready)
        {
            ready=false;
            if(original==null || original.Length!=1140631)return original;
            using(var sha=SHA256.Create())
            {
                int reserve=Recovery87.Length+Contact87.Length;
                byte[] buffer;
                int r=RecoveryAt87,c=ContactAt87;
                if(eager)
                {
                    buffer=Prepare(original,reserve);
                    if(ReferenceEquals(buffer,original))return original;
                    foreach(int pos in Bounds)
                    {
                        if(pos<=RecoveryAt87)r++;
                        if(pos<=ContactAt87)c++;
                    }
                }
                else
                {
                    if(Digest(sha,original)!=SourceSha)return original;
                    buffer=new byte[original.Length+reserve];
                    Buffer.BlockCopy(original,0,buffer,0,original.Length);
                }
                // Reuse the private buffer. The asset and original remain intact.
                Buffer.BlockCopy(buffer,c,buffer,c+reserve,buffer.Length-reserve-c);
                Buffer.BlockCopy(buffer,r,buffer,r+Recovery87.Length,c-r);
                Buffer.BlockCopy(Recovery87,0,buffer,r,Recovery87.Length);
                Buffer.BlockCopy(Contact87,0,buffer,c+Recovery87.Length,Contact87.Length);
                ready=Digest(sha,buffer)==(eager?GroupedSha87:PlainSha87);
                return ready?buffer:eager?Prepare(original):original;
            }
        }

        internal static byte[] Prepare(byte[] original) => Prepare(original,0);

        static byte[] Prepare(byte[] original,int reserve)
        {
            if (original == null || original.Length != 1140631) return original;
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
