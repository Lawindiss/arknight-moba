// Generated from the verified 2.5.4 cue names. No dialogue or music entries.
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System.Collections.Generic;

namespace AshLan
{
    sealed partial class BattleMedia
    {
        readonly struct BattleCue
        {
            internal readonly string path;
            internal readonly float volume;
            internal BattleCue(string path, float volume) { this.path=path; this.volume=volume; }
        }

        static readonly Dictionary<string, Dictionary<string, BattleCue>> eventClips =
            new Dictionary<string, Dictionary<string, BattleCue>>
        {
            ["qiubai"]=new Dictionary<string, BattleCue>
            {
                ["attack"]=new BattleCue("Audio/1b433162cbe5e76e0041cfa6b6eff3edab87a8f8af6ff533fbe3d4044442bf11", 0.098f),
                ["far"]=new BattleCue("Audio/1bbe3cecfd52aef4ed5bfa02081218ea47902127f643e3c026f4fca7baf1a927", 0.19f),
                ["stab"]=new BattleCue("Audio/cd67ffef5687a651e295284f77988e4392b23f9e3dcedbea277c23a8c5269f7f", 0.105f),
                ["strong"]=new BattleCue("Audio/6bd5f8f6bb283ba6430dc556d11e823eef6bf0dc66bd04840a0361c6fcfaffff", 0.15f),
                ["hit"]=new BattleCue("Audio/7f0d794d67cd27df0321c4386ccf398d77d711bafb5506d540f8210faafa6c59", 0.13f),
                ["hitFar"]=new BattleCue("Audio/6d69b94eddcc4f18dab827665e0230c37421c68a94a6c42f2035251ed6f09960", 0.125f),
                ["hitStab"]=new BattleCue("Audio/246558c1a43a630623d02944bf6478039cbe368584ed79c68a65fc38fe73f265", 0.135f),
                ["qiubaiQ"]=new BattleCue("Audio/6bd5f8f6bb283ba6430dc556d11e823eef6bf0dc66bd04840a0361c6fcfaffff", 0.195f),
                ["hit0"]=new BattleCue("Audio/a2043e9fefb51556fe69e12e5ab41b0f95c1b3553150e9b68660f54ce0b72867", 0.135f),
                ["qiubaiE"]=new BattleCue("Audio/94cf6f5a0c87c568effc3e1181720a24aeedbad60642e2af83c4019a472ad847", 0.105f),
                ["hit1"]=new BattleCue("Audio/aa1dc5e9b310953beff1d7df01834817d859c098c875b1d284a59eda6e33b203", 0.096f),
                ["sheath"]=new BattleCue("Audio/d7f7bcf96aadce833d035dad08123dac07c558a09021a0f592bbdd7f4752dc72", 0.177f),
                ["qiubaiR"]=new BattleCue("Audio/c8d468288c9308cb56a496d24ede9b10ae15acb2b27c33bf48795241ef29c7e1", 0.14f),
                ["hit2"]=new BattleCue("Audio/c17ba04ebc0fa5caebfe35b7ff6a61f101ac72da97a705986bc3e2a3182f0f80", 0.109f),
                ["snow"]=new BattleCue("Audio/d7f7bcf96aadce833d035dad08123dac07c558a09021a0f592bbdd7f4752dc72", 0.162f),
            },
            ["hellagur"]=new Dictionary<string, BattleCue>
            {
                ["attack"]=new BattleCue("Audio/1a6bb27feb999019313d82ad518ab8ea1fc7a9b54755f308f870280ddc6c96d5", 0.18f),
                ["strong"]=new BattleCue("Audio/756f02c1a0d698c19fe3daf7f3575c236c83bfc35f117b75689edb5f11f9d9cd", 0.13f),
                ["hit"]=new BattleCue("Audio/8b66e8a55b710231e138985a273060d50fae04d033a03138327cb0758178cdf6", 0.112f),
                ["hellagurQ"]=new BattleCue("Audio/d44b5cf0d5747e8481f244f3e53bbfb599ad861c98cb075fe369f24565eb0603", 0.17f),
                ["hit0"]=new BattleCue("Audio/8b66e8a55b710231e138985a273060d50fae04d033a03138327cb0758178cdf6", 0.12f),
                ["hellagurE"]=new BattleCue("Audio/c8d468288c9308cb56a496d24ede9b10ae15acb2b27c33bf48795241ef29c7e1", 0.125f),
                ["block"]=new BattleCue("Audio/8b66e8a55b710231e138985a273060d50fae04d033a03138327cb0758178cdf6", 0.125f),
                ["hellagurR"]=new BattleCue("Audio/9eede9a7474516977a4b00c34cd5e686c00f4c5a57a827e9fb55a61f6728c820", 0.156f),
                ["slash"]=new BattleCue("Audio/756f02c1a0d698c19fe3daf7f3575c236c83bfc35f117b75689edb5f11f9d9cd", 0.063f),
                ["hit2"]=new BattleCue("Audio/8b66e8a55b710231e138985a273060d50fae04d033a03138327cb0758178cdf6", 0.078f),
            },
            ["chongyue"]=new Dictionary<string, BattleCue>
            {
                ["attack"]=new BattleCue("Audio/a7bfb50245b8d00ddf7ae82ff76a135bd47ea5ac1326f40f633302b5ea80e65c", 0.69f),
                ["strong"]=new BattleCue("Audio/9f7fab58b20012bfdb97a051cbf4a0629d172d52fdbb1daa51c78056667838e0", 0.082f),
                ["hit"]=new BattleCue("Audio/c61aee09f2a34a10beccb900b3a32e707d0b3d8bdb16a03992e9455b3ad74ad9", 0.205f),
                ["chongyueQ"]=new BattleCue("Audio/db1bf2fd95771a38bda15a87ba75d61b8a62891ff128eb3f47a5c69f33f382ab", 0.207f),
                ["hit0"]=new BattleCue("Audio/c2c9249c3e1b8ba576d82e984a05e6c0452493c7c0e7ea908e90820f4183f5a5", 0.126f),
                ["chongyueW"]=new BattleCue("Audio/e3078f0f210bc8766819d3d79e0b3e4a942646157ec425d3ec8fdac874ba97b1", 0.151f),
                ["hit1"]=new BattleCue("Audio/c61aee09f2a34a10beccb900b3a32e707d0b3d8bdb16a03992e9455b3ad74ad9", 0.128f),
                ["drop"]=new BattleCue("Audio/cd76c17ae62216e5a86ce6ab838410258c49724d747545e3636bfd96f126c2aa", 0.146f),
                ["chongyueE"]=new BattleCue("Audio/c8d468288c9308cb56a496d24ede9b10ae15acb2b27c33bf48795241ef29c7e1", 0.135f),
                ["finish"]=new BattleCue("Audio/88a665dea663a3ddc6b7512c6daf0cff616094246cf4291e2598429764bbde78", 0.15f),
                ["hit3"]=new BattleCue("Audio/c2c9249c3e1b8ba576d82e984a05e6c0452493c7c0e7ea908e90820f4183f5a5", 0.079f),
                ["chongyueR"]=new BattleCue("Audio/1b8b5e327370f09f2043ccd666b44c0b2a8e161ccb99cca30206146c2bf16217", 0.131f),
                ["grab"]=new BattleCue("Audio/db1bf2fd95771a38bda15a87ba75d61b8a62891ff128eb3f47a5c69f33f382ab", 0.13f),
                ["slam"]=new BattleCue("Audio/8960385f8700301ab70535a0fb325d092d0a4738ce1ff4bb5f8a673f6ca98275", 0.152f),
                ["hit2"]=new BattleCue("Audio/c61aee09f2a34a10beccb900b3a32e707d0b3d8bdb16a03992e9455b3ad74ad9", 0.118f),
            },
            ["crownslayer"]=new Dictionary<string, BattleCue>
            {
                ["attack"]=new BattleCue("Audio/ad396c10c13232eb2ba4f24fe4598e226e2f1515f3a90beba1bfbe1c12abe3f2", 0.276f),
                ["strong"]=new BattleCue("Audio/f79fb54697fc8aa3d25a3c111782178886c5c8478b515d5c9d023b44ea8eda9c", 0.203f),
                ["hit"]=new BattleCue("Audio/2d51957072688acc3a8f3d5d307584cb5307b632a8ba40f2a874262a803894e9", 0.155f),
                ["crownslayerQ"]=new BattleCue("Audio/c8d468288c9308cb56a496d24ede9b10ae15acb2b27c33bf48795241ef29c7e1", 0.113f),
                ["cut"]=new BattleCue("Audio/f79fb54697fc8aa3d25a3c111782178886c5c8478b515d5c9d023b44ea8eda9c", 0.224f),
                ["hit0"]=new BattleCue("Audio/438880a5a99e37bb0776761bacace872d3c9d102e7d535c7e3b65b307758d53b", 0.163f),
                ["crownslayerW"]=new BattleCue("Audio/489530a5b492e5a6959f2e3926a79d3bf9296c9956d892120f6a0b562bf33e57", 0.175f),
                ["land"]=new BattleCue("Audio/2ff719b0451dc8c6ca03e77f878a11e79507a1cce237bcf0add9a16c3cb9b362", 0.094f),
                ["hit1"]=new BattleCue("Audio/2d51957072688acc3a8f3d5d307584cb5307b632a8ba40f2a874262a803894e9", 0.09f),
                ["crownslayerE"]=new BattleCue("Audio/ca7173a70f9d4e02a07dfdd1944b3ae199a98a423e2b9b260815600812dd583e", 0.149f),
                ["hit3"]=new BattleCue("Audio/438880a5a99e37bb0776761bacace872d3c9d102e7d535c7e3b65b307758d53b", 0.163f),
                ["crownslayerR"]=new BattleCue("Audio/e5a1b733d7e4c3e597086d7683d5d7cf337aa973d63893219633b834e94ddd0e", 0.069f),
                ["smoke"]=new BattleCue("Audio/aaa63b2026bab39055c8553f8f92af11c8379308c4074df4841e92940b802f12", 0.077f),
                ["moveSmoke"]=new BattleCue("Audio/54917d4c0f4e53ac71bbcf8dc8e67815cdc128d4d76a27dff32de8fa087135ff", 0.09f),
                ["explode"]=new BattleCue("Audio/2ff719b0451dc8c6ca03e77f878a11e79507a1cce237bcf0add9a16c3cb9b362", 0.11f),
                ["hit2"]=new BattleCue("Audio/aaa63b2026bab39055c8553f8f92af11c8379308c4074df4841e92940b802f12", 0.065f),
            },
            ["talulah"]=new Dictionary<string, BattleCue>
            {
                ["basicSwing"]=new BattleCue("Audio/6445d342db57fad59ec6226961c9c8e5090089e69d34a1c40558398562eb0ba6", 0.2f),
                ["basicHit"]=new BattleCue("Audio/132d1b04747f88c4dbf16489dfe2d39b0eb2fb2bf130020ac64add4225f5daab", 0.2f),
                ["qSwing"]=new BattleCue("Audio/77d9533cd70de00d7827cde3603386a2252b49435c06f9581a6644e861cc824e", 0.2f),
                ["qImpact"]=new BattleCue("Audio/bea1772f415c010f1d5cfc70613041b6f9a3821dd80f9ccf72891239e046ffa1", 0.2f),
                ["wShield"]=new BattleCue("Audio/0b8c09c829ff6eb5c9f4c088656beae372e848b2602304fefddf4e2f6343e052", 0.2f),
                ["wSlash"]=new BattleCue("Audio/c042dab2245fa3d4499f468776ce41b9841241f451d1a18902cf720280ae642f", 0.2f),
                ["wImpact"]=new BattleCue("Audio/15f650abaac3d480a2a85565ad795400e30a9173b156561dfc38a6ab23d0ded3", 0.2f),
                ["rCast"]=new BattleCue("Audio/9ca3f469897f0329bbb0d4dd48b901e2ef4bd239d0fc43e32edafecb8e64b5b3", 0.2f),
                ["rWave"]=new BattleCue("Audio/e447c4e8a7de1a958115e5a11393dfc33bc4d7625f8deff992a060e691d920cf", 0.2f),
                ["rImpact"]=new BattleCue("Audio/e7fc15a658e5d573746a420bc0865badc5376658ca46f9d71db6cfd1c142482e", 0.2f),
            },
            ["kaltsit"]=new Dictionary<string, BattleCue>
            {
                ["healHit"]=new BattleCue("Audio/0b489d48c23c488ea5ae7d153fa2f3445ec9896460744e10830a7ff911ea3538", 0.29f),
                ["claw"]=new BattleCue("Audio/c77b7b8465163b00b3236c93d5034b0d459aa6141ece718112921a3dd8f2bfbd", 0.27f),
                ["impact"]=new BattleCue("Audio/7ae7ac2938567371a87bc849ced76a95d4d2a8b5374bb88353a4742e4d1e37b6", 0.2f),
                ["trueClaw"]=new BattleCue("Audio/4c78e9aa01ba2f36f12574e29e8a3452b433a63af353a68cee8b5769d509a1b7", 0.29f),
                ["trueImpact"]=new BattleCue("Audio/75a7da8d83f5f2ba30d229d6d5bba1ad0c7f3b812c785841849554a8aa032b4c", 0.25f),
                ["petSpawn"]=new BattleCue("Audio/0aad1b4b1971f87826a9eb1dc9d40542517e9a5c6df7e75030d9641ae199bf42", 0.31f),
                ["roar"]=new BattleCue("Audio/f57505d737f0ae73a4a1c044f8cacfa147c55f3a530585a60e3f0cebeec70649", 0.26f),
                ["explosion"]=new BattleCue("Audio/d597caed309f1741425e74a94a2192c8fb02e82d6dea4b206650087eeebc4b24", 0.3f),
                ["qStart"]=new BattleCue("Audio/10466d6e1e40b9750e04e33831e11b538cc9a347d4299f7c71ce5b2fdca8dec0", 0.29f),
                ["eCast"]=new BattleCue("Audio/c8d468288c9308cb56a496d24ede9b10ae15acb2b27c33bf48795241ef29c7e1", 0.27f),
                ["rStart"]=new BattleCue("Audio/73f9d50c94c6d8d9a9bccbb567c8772f5199e85a054923838d2b88524ea8783f", 0.31f),
            },
            ["ray"]=new Dictionary<string, BattleCue>
            {
                ["swing"]=new BattleCue("Audio/5424e5a1bbac38cd0cf2af2c477cde7f3fc13bc30f6603711a631fea85954c9c", 0.31f),
                ["rayDeploy"]=new BattleCue("Audio/fcec90f0d92bf621366f7cb34f4dffe4a74374ee12857e1a867d4e72f2c813a2", 0.31f),
                ["rayMimic"]=new BattleCue("Audio/fcec90f0d92bf621366f7cb34f4dffe4a74374ee12857e1a867d4e72f2c813a2", 0.31f),
                ["rayRecall"]=new BattleCue("Audio/ab616c4119d9760db3320d6b668232a77a28ebc32caabda73d30e7016ff87039", 0.31f),
                ["rayRoll"]=new BattleCue("Audio/b4c50c452c498a2d8237a073ae07cc8b79029d42d698e9f8dcca5822674133ee", 0.31f),
                ["rayAim"]=new BattleCue("Audio/c668f4ef5fa4274a22133d4aa06ce6c2800e0f975c4d4eaa681694ac7d01ee56", 0.31f),
                ["rayFire"]=new BattleCue("Audio/eb194d8303dc6c8c364fe5310a2eccd0613f31ed5f6f16b43a70440aac335f8d", 0.31f),
                ["rayHit"]=new BattleCue("Audio/4d722bfd39a2788269279eb93b1ee05122c9f1a8dec540653f1fb120a8d17c5a", 0.27f),
            },
            ["magallan"]=new Dictionary<string, BattleCue>
            {
                ["swing"]=new BattleCue("Audio/d4aeaae8f4deeea23e9cd42830b57c5aadbce50b8e50542884e883f045902743", 0.31f),
                ["hit"]=new BattleCue("Audio/4703984ff88765c0b069c955e982add096bfff79184308335e8bbaa763afe799", 0.27f),
                ["magFrost"]=new BattleCue("Audio/54c53e604608d5c1a37f7e60c5100b4f98da4da05a9209b717c9521247911815", 0.31f),
                ["magLaser"]=new BattleCue("Audio/f640221b82d7ac30b699913ea510a1ec294daae4a11aa952c6d72f06e8fb3999", 0.31f),
                ["magBomb"]=new BattleCue("Audio/c90010e79f6f213dbb48404bbfa3a643b1664ce4f241f99db14ee498b4f4db1a", 0.27f),
                ["frost"]=new BattleCue("Audio/1b814ed2e48e17372345081bfad1f341d045844c7f3d3aee38e602785d35f2e1", 0.31f),
                ["laser"]=new BattleCue("Audio/72bc8b6666cdaace1945a611c874bdd6dd95f9b41cbfbcb949792334be80d7f1", 0.31f),
                ["armed"]=new BattleCue("Audio/bbccc975ab0128d7312fd72b327808b4bb173257a322da66a030854c5c017c7c", 0.31f),
            },
            ["lee"]=new Dictionary<string, BattleCue>
            {
                ["swing"]=new BattleCue("Audio/8d4229a6b98309576a7f1857ba4f707f6033b00e52f359e22e77e65add2bc53b", 0.31f),
                ["hit"]=new BattleCue("Audio/5fdcd93d812a8f5a0feaf3cf63cfd75ea274226541ea1b3c819e437370b04800", 0.27f),
                ["leeCharm"]=new BattleCue("Audio/047bd20e7516c63221f82150bd69db75c029b6a830bd2aa88349eae913f6c9fc", 0.31f),
                ["attach"]=new BattleCue("Audio/f5677450abecc02cdfdf5a4d2b37d9b361fa82040d4cf7de81894fa3219b97e2", 0.27f),
                ["leeBurst"]=new BattleCue("Audio/4ba12f59f38b2ee5b95ff76dce6e1e0cd7b743c7c84dad867317ae7dcb958909", 0.27f),
                ["leeBlink"]=new BattleCue("Audio/719d760a64fc6fc6d1fc0ce10040acd877e82f73104bed2c56eae309f1fc8631", 0.27f),
                ["leeChannel"]=new BattleCue("Audio/21ae7f9f7d43a5bf1f221d52e11e1e41e131d6fae2066b2f8e4694ead0063b75", 0.31f),
                ["leeField"]=new BattleCue("Audio/cd20aabb07cfd73d1424ec1d11ce09062ea7ad5bf6e378c113941433500cf344", 0.27f),
                ["leeWave"]=new BattleCue("Audio/f5677450abecc02cdfdf5a4d2b37d9b361fa82040d4cf7de81894fa3219b97e2", 0.31f),
            },
            ["skadi"]=new Dictionary<string, BattleCue>
            {
                ["swing"]=new BattleCue("Audio/057e49dabb6d06af343908a59cf658b0f1a5e6888694ae7578fbc57e95303d7d", 0.32f),
                ["hit"]=new BattleCue("Audio/65e1fbade681e73e000b679db4e7baba837212caab67ce2eec649d05a2c670d7", 0.28f),
                ["qStart"]=new BattleCue("Audio/c8d468288c9308cb56a496d24ede9b10ae15acb2b27c33bf48795241ef29c7e1", 0.32f),
                ["rStart"]=new BattleCue("Audio/c8d468288c9308cb56a496d24ede9b10ae15acb2b27c33bf48795241ef29c7e1", 0.32f),
                ["eSlash"]=new BattleCue("Audio/057e49dabb6d06af343908a59cf658b0f1a5e6888694ae7578fbc57e95303d7d", 0.32f),
                ["eHit"]=new BattleCue("Audio/627b0108dd04ea74b34ab2d7acc16141f1f5f410e6360dd5f06123cd62ba612a", 0.28f),
            },
            ["ines"]=new Dictionary<string, BattleCue>
            {
                ["inesA"]=new BattleCue("Audio/9018e92ed986d9ca53289e69f42560564f247b5ec3b5514e103bcc0a071ad0a0", 0.52f),
                ["inesEA"]=new BattleCue("Audio/2bbf3889cac0bc340b54a4a71f81853638b937327f1bd15dc9917c2f40afe5cd", 0.52f),
                ["inesHit"]=new BattleCue("Audio/9774463bb13d6a0ed0dd2d1cd6104b9e9634af43b0ed4941cd69095ab06daf22", 0.4f),
                ["inesEH"]=new BattleCue("Audio/2b086cc2b2000e06954a0e013832f63efd155c76b034150b5766b1f61dcd84e5", 0.4f),
                ["inesQ"]=new BattleCue("Audio/9018e92ed986d9ca53289e69f42560564f247b5ec3b5514e103bcc0a071ad0a0", 0.6f),
                ["inesE"]=new BattleCue("Audio/c8d468288c9308cb56a496d24ede9b10ae15acb2b27c33bf48795241ef29c7e1", 0.6f),
                ["inesR"]=new BattleCue("Audio/ee85be1be2660b1983686f108ebf4c209c80c6f18b31695e90751ffac0af887d", 0.6f),
                ["inesPlace"]=new BattleCue("Audio/7f2104cda33ef1701be1d43bdb714be7196f438fe1332f825afb29899e25b25c", 0.48f),
                ["inesRH"]=new BattleCue("Audio/ca605f6d873aeacb3b901c1aac0785cb839268c6efd45a40f5dbe9bfe413de00", 0.52f),
                ["inesRoot"]=new BattleCue("Audio/aefc9023c48eecef48f3f572695dc0ad2eb23d10bab85fec1aec787af18c594f", 0.48f),
                ["inesQHit"]=new BattleCue("Audio/029eb938891a6bb8b1019bb1f41642993b247b5513e4951d2ac1cc37a1e439c0", 0.35f),
            },
            ["wang"]=new Dictionary<string, BattleCue>
            {
                ["whiteHit"]=new BattleCue("Audio/21c61bf23ce4aec278a71b68a0052350c2716f3e4a5e5f4e53bfaf8f85d13db4", 0.43f),
                ["chain"]=new BattleCue("Audio/583ab50aaf761fca61dca88af3a7665e55f823fbf656adee88004dcf071e824b", 0.43f),
            },
            ["theresis"]=new Dictionary<string, BattleCue>
            {
                ["qHit"]=new BattleCue("Audio/f8812bc15f9341379833fbe7437f078481eca15333d20ef0678c54a7720c6be4", 0.28f),
                ["shadeHit"]=new BattleCue("Audio/34defe1c5d767111d3363551e60660e8478b42184e8f60ecf03ee35d12894226", 0.19f),
                ["orbLaunch"]=new BattleCue("Audio/bd078d985cfdc371548478aeff39f2a8eda29e9ba3b774a98fb679bf0951004a", 0.43f),
                ["orbHit"]=new BattleCue("Audio/94b2b74061af518e7d9a985eed544c90d4c64dd0e0fbd3d1f27efe13d0b9db96", 0.28f),
                ["orbReach"]=new BattleCue("Audio/22a4ed1f935fe89671c11f335ae6265f50b7c467c35fd78672ebef757e74e886", 0.28f),
                ["shadeBorn"]=new BattleCue("Audio/eb04260bb1754d844e25032a7c0a585e6a8a822cdb16c8f274238f7d1e542c27", 0.34f),
                ["shadeDead"]=new BattleCue("Audio/b934ee635870317d3bf7de3fc7a992f059e79491fc5a49f810cc9732a2fdead9", 0.28f),
                ["attackSwing"]=new BattleCue("Audio/2d8ad39f21d7dfca68f0b6046d5b88c90f1e522fafe67b0d658c1e63157b72ee", 0.36f),
                ["attackHit"]=new BattleCue("Audio/022c769d7276322d243f0e2735066f0c3ea92d50a24d503dcc41a1f1003d9916", 0.31f),
            },
            ["viviana"]=new Dictionary<string, BattleCue>
            {
                ["swing"]=new BattleCue("Audio/8778f0db3376cb397be9792cdad64fb424d9643909de426dc45d6bbc423407bb", 0.31f),
                ["strong"]=new BattleCue("Audio/9b8f8dda2a5970f7ce3ea5a708f16bbfc0eaa9619a32223accc9b65b5ae0c04b", 0.31f),
                ["hit"]=new BattleCue("Audio/1a642e3a18ce41c889624f7613bd8ead57e72fad757a0eac103a869785d615c6", 0.26f),
                ["qCast"]=new BattleCue("Audio/96b66809cd91c8a5d5542c9d0ddb092c2805463812c49d4e0366e8bd9e5d10d9", 0.34f),
                ["qSlash"]=new BattleCue("Audio/f5a18d553f3c4d0dc0922ea6e574b5793869cc64becd9e44f03d6dd5589bdb1c", 0.25f),
                ["qFinal"]=new BattleCue("Audio/f5a18d553f3c4d0dc0922ea6e574b5793869cc64becd9e44f03d6dd5589bdb1c", 0.35f),
                ["qImpact"]=new BattleCue("Audio/4381988c0ff5fad4f586074341ff50dc156445a2987985940e7162fdf9c77895", 0.29f),
                ["eCast"]=new BattleCue("Audio/c8d468288c9308cb56a496d24ede9b10ae15acb2b27c33bf48795241ef29c7e1", 0.28f),
                ["eAttack"]=new BattleCue("Audio/5b7c8632bd1fbb270c36dcb66ced2d4c5f016d957673d69ad319ae88e806f72e", 0.34f),
                ["eContact"]=new BattleCue("Audio/cde28396ab5989d264b29fd696c9dd49e5285c9d9bd86ba31652af48d8f636be", 0.29f),
                ["rCharge"]=new BattleCue("Audio/96b66809cd91c8a5d5542c9d0ddb092c2805463812c49d4e0366e8bd9e5d10d9", 0.26f),
                ["rRelease"]=new BattleCue("Audio/9b8f8dda2a5970f7ce3ea5a708f16bbfc0eaa9619a32223accc9b65b5ae0c04b", 0.38f),
                ["rImpact"]=new BattleCue("Audio/5212ac55150489c2b31513ecaba9bdda9495765670d9fd621944063abf7bf3c9", 0.35f),
                ["shieldStart"]=new BattleCue("Audio/0481f2dafbc938483b5ff97eed1941e6267cac2fb52cedba2c806ccb8ded04a5", 0.3f),
            },
            ["duke234"]=new Dictionary<string, BattleCue>
            {
                ["r"]=new BattleCue("Audio/9398e5b5c0c53faf7b654dffbc146ce881fdea471c16e64cf29b7e5094c3cc09", 0.164f),
                ["column250"]=new BattleCue("Audio/888c8b6ec3812084451b9b212af2fe5a0ba3d2b3e9ecd4a3162e47623df37e3f", 0.084f),
                ["columnPet250"]=new BattleCue("Audio/35b0b903a7ff1fa1bef1403f943a3181f80568f32486f1c2ef5d3c2fb95c0523", 0.036f),
                ["take"]=new BattleCue("Audio/17e5d799592dcf0f0cb5a2e3241fec2cc41b08bc51797c9141f30cba7603f7f9", 0.105f),
                ["return"]=new BattleCue("Audio/3c2ba7ec814414c1f60a711a5d9c7b5b55ea24da9421334267963342192e254b", 0.105f),
                ["guard"]=new BattleCue("Audio/69cc03c91018462cc23f6d0e1ca93da742d4dec39cfdf9f2639319ef9c131574", 0.11f),
                ["stun"]=new BattleCue("Audio/798b5f4319922e524b3856ce0afc0d795cffc3c7583125d6979f816293cdfca8", 0.068f),
                ["amberBreak"]=new BattleCue("Audio/a5061488b499d6535f7ccf179cdcfdb18e445e2870be41d77673c7f7bcb483d5", 0.068f),
            },
            ["gladiia"]=new Dictionary<string, BattleCue>
            {
                ["a"]=new BattleCue("Audio/7300f2c862ad8b9563405ba6c9cf3d0142865be989f06f6760eb8449ad2f11bc", 0.4f),
                ["hit"]=new BattleCue("Audio/82d8714912100851dc49f66105bbe10850751d741f2e04e0e2dedc0a8b16d216", 0.25f),
                ["q"]=new BattleCue("Audio/e7d10c97b5fa2b45e71dbca6cfe008ba5f1cc1e591b44c87b65f5d25e36d3248", 0.4f),
                ["qhit"]=new BattleCue("Audio/a54d9727abb077d8e4a389a84c7e9793fbb85bcfe0f26da530fd29637e23ff69", 0.3f),
                ["e"]=new BattleCue("Audio/99937a40339449b6e83a6da50ea399bad1298ac7b8a486afe85365d46078a2b1", 0.4f),
                ["ehit"]=new BattleCue("Audio/321e15716abce5489121f58783489502e9a6e7509467d16ee9407c160646a57a", 0.3f),
                ["rstart"]=new BattleCue("Audio/c8d468288c9308cb56a496d24ede9b10ae15acb2b27c33bf48795241ef29c7e1", 0.4f),
                ["rloop"]=new BattleCue("Audio/c0fe10b5cec175e87c8d367b26f1bd6164d41dbed1edbd1c5f9977f69aefbb06", 0.35f),
                ["rhit"]=new BattleCue("Audio/190180ca20a0103427807580649888dac7aeffadd22d00d5478dc43a4fe12656", 0.4f),
                ["rend"]=new BattleCue("Audio/a54d9727abb077d8e4a389a84c7e9793fbb85bcfe0f26da530fd29637e23ff69", 0.45f),
            },
        };
    }
}
#endif
