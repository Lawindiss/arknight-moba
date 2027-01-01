using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color ShopSlate=new Color32(29,38,37,255),ShopButtonGrey=new Color32(55,69,66,255),
            ShopDisabled=new Color32(37,43,42,255),ShopNight=new Color32(13,15,16,255),
            ShopSea=new Color32(19,25,25,255),ShopGold=new Color32(243,207,121,255),
            ShopMist=new Color32(171,186,181,255),MarketMint=new Color32(53,229,191,255),
            MarketGreen=new Color32(22,109,83,255);
        GUIStyle merchantCopy;
        GUIStyle marketSearch;
        bool prtsStore,editingBuild,detailsOnly;
        GUIStyle prtsShopButton,prtsShopSearch;
        readonly List<ShopCatalog.Item>[] shopGroups={
            new List<ShopCatalog.Item>(),new List<ShopCatalog.Item>(),new List<ShopCatalog.Item>(),
            new List<ShopCatalog.Item>(),new List<ShopCatalog.Item>()};
        readonly bool[] foldedQuality=new bool[5];
        bool GroupByQuality=>shopCatalog.SortPrice==0 && shopCategory!=1;
        const float MarketHeader=30,MarketGap=14;
        string shopHover;
        bool showShopFilters;
        const float ShopRow=56;
        static readonly Color[] QualityColors={
            new Color32(225,231,236,255),new Color32(103,220,130,255),new Color32(90,169,255,255),
            new Color32(197,135,255,255),new Color32(255,199,71,255)};
        static readonly string[] QualityNames={"白色","绿色","蓝色","紫色","金色"};

        // Quality follows the original catalog price, never a quote, sale or match multiplier.
        static int QualityIndex(int cost)=>cost<=500?0:cost<1000?1:cost<2000?2:cost<3000?3:4;
        static Color EquipmentQualityColor(int cost)=>QualityColors[QualityIndex(cost)];

        static void DrawQualityBar(Rect icon,int cost)
        {
            DeployFill(new Rect(icon.x,icon.yMax-2,icon.width,2),EquipmentQualityColor(cost));
        }

        static int ShopOpeningCount(Rect panel)=>Mathf.Max(1,(int)((panel.width*.6f-60)/56))*Mathf.CeilToInt((panel.height-160)/ShopRow);

        void ShopFrame(Rect r,Color edge,Color fill,float border=1)
        {
            DeployFill(r,edge);
            DeployFill(new Rect(r.x+border,r.y+border,r.width-2*border,r.height-2*border),fill);
        }

        bool ShopTab(Rect r,string text,bool selected,bool vertical=false)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            bool hover=!TouchInterface && r.Contains(Event.current.mousePosition);
            if(selected || hover)DeployFill(r,selected?MarketGreen:ShopButtonGrey);
            if(selected)DeployFill(vertical?new Rect(r.x,r.y,4,r.height):
                new Rect(r.x,r.yMax-3,r.width,3),MarketMint);
            RecipeLabel(r,text,r.width<49?11:13,selected || hover?Color.white:RecipeText,false,selected);
            if(hit){GUI.FocusControl(null);UiSound(UiCue.Toggle);}
            return hit;
        }

        void ShopTile(Rect icon,EquipmentRecipes.Entry item,bool selected,bool owned=false)
        {
            if(Event.current.type!=EventType.Repaint)return;
            bool hover=!TouchInterface && icon.Contains(Event.current.mousePosition);
            if(hover)shopHover=item.name;
            DeployFill(new Rect(icon.x+1,icon.y+2,icon.width,icon.height),new Color(0,0,0,.25f));
            DeployFill(icon,selected?new Color32(18,65,55,255):hover?ShopButtonGrey:ShopSlate);
            PrtsShade(icon,selected?new Color32(13,159,132,182):new Color32(72,114,101,156));
            var art=new Rect(icon.x+2,icon.y+1,icon.width-4,icon.height-4);
            DrawRecipeIcon(item,art);
            DrawQualityBar(icon,item.cost);
            if(owned)
            {
                var tag=new Rect(icon.xMax-13,icon.y-2,15,15);
                DeployFill(tag,MarketMint);
                DrawMark(tag,Mark.Check,ShopNight);
            }
        }

        // The catalog and the blueprint share a grid, with opposite contrast.
        static void MarketGridPaper(Rect r,Color fill,Color line)
        {
            if(Event.current.type!=EventType.Repaint)return;
            DeployFill(r,fill);
            for(float x=r.x+12;x<r.xMax;x+=24)DeployFill(new Rect(x,r.y,.6f,r.height),line);
            for(float y=r.y+12;y<r.yMax;y+=24)DeployFill(new Rect(r.x,y,r.width,.6f),line);
        }

        static void MarketSlashes(Rect r,Color ink)
        {
            if(Event.current.type!=EventType.Repaint)return;
            float run=r.height*.48f;
            for(float x=r.x+2;x<r.xMax-run;x+=6)
                TerminalLine(new Vector2(x,r.yMax),new Vector2(x+run,r.y),2,ink);
        }

        static readonly string[] MerchantLines={
            "早上好，中午好，以及晚上好。",
            "你给我源石，我给你货物，不用操心太多。",
            "罗德岛是企业，我是个生意人，咱们算同行。",
            "这不叫捡破烂，我只是拿走了别人不要的宝贝。",
            "想知道我的故事？朋友，好故事很贵的。",
            "为什么要帮你？你就当这是投资吧。",
            "没想到能在这个城堡遇到你，是来寻宝的？还是来找人的？",
            "虽然咱们是老朋友了，但是帐还是要算清楚的。",
            "提防你在这里遇到的所有人，剧团的成员就隐藏在其中。",
            "久违的再会，我的朋友，很高兴看到你安然无恙。",
            "咱们又见面了，我的朋友，这次想买点什么？",
            "别担心，消费能促进这个世界的进步。",
            "别嫌贵，收集这些破烂很费劲的。",
            "全副武装的社会一定是文明的社会。",
            "一点点垃圾，一点点恐怖的小玩意儿……",
            "这东西有什么用？好问题，其实我也不知道。",
            "有备无患，有备无患啊朋友。",
            "十个叙拉古人里有五个都是“家族成员”，提防一点。",
            "人们说拉特兰是一个没有矛盾没有仇恨的城市，你信么，我不信。",
            "想去萨米冰原深处旅游？那可是连乌萨斯帝国都畏惧三分的蛮荒之地。",
            "这东西有什么用？你买回去试试不就知道了！",
            "猩红剧团？他们是一群发疯的艺术家，也是一群残忍的恶棍。",
            "你有个来自猩红剧团的朋友？那可真是交友不慎啊。",
            "我曾经买过一箱蜜饼，但是全被一个佩洛小姑娘抢走了。",
            "高卢早已不复存在，亡国的遗骸吸引了不少人铤而走险。",
            "你需要人手，我明白的，那就别犹豫了。",
            "这比你大老远找信使便宜多了。",
            "你们罗德岛还真是什么怪人都有啊……",
            "大家都有要照顾的生意，我懂。",
            "你需要一点帮助，但找人帮忙不是免费的。",
            "想要找打手，萨卡兹人和黑钢都是不错的选择。",
            "荒地的生活充满痛苦，能活下去的都不简单。",
            "看看古堡里这些被欲望吞噬的倒霉蛋，希望你不是这样。",
            "要提防名字里带有“梅兰德”字样的哥伦比亚组织。",
            "能让我看看罗德岛的飞行器么？不行？太可惜了。",
            "“迷茫的菲林被自己过去的阴影笼罩，在古堡中徒劳地寻找仇敌。”"
        };

        // The equipment shop has no separate Black Forest item or cultivation screens.
        static readonly string[] MechanistLines={
            "有人找我帮忙，说在这里会发生一件大事，我就来了。",
            "我在这里不代表任何组织，开出的价只代表货物的真实价值。",
            "我的头盔？这个不能卖，你还是看看别的吧。",
            "不如你给我讲讲在黑流树海的发现？比如不太自然的东西。",
            "老实说你身上的装备不太行，嗐，哥伦比亚科技产品就那么回事。",
            "你身上有酒吗？没什么，突然想喝一杯。",
            "我来这里是阻止被滥用的技术毁灭大地的。怎么，你不信？",
            "嗯？我在思考幸运饼干的证明问题。",
            // 加工品
            "每一个加工品我都检查过了，没有质量问题。",
            "越是好用的加工品，其运作原理越简单。",
            "我打算之后带几个类似的加工品回去，应该没事吧？",
            "看得出来，你在黑流树海走得很艰难。",
            "如果用源石改造这个加工品会发生什么......",
            // 自然物
            "这些本地特色自然物很有趣吧？",
            "罗德岛的温室可培育不出这种东西，带回去也活不成吧。",
            "我已经取样了黑流，其成分可能是影响本地自然物生长的关键。",
            "这些不可食用，除非你喝得烂醉如泥。",
            "它们在你手里蠕动了——对，不是错觉。",
            // 概念体
            "轻拿轻放，这些概念体很脆弱。",
            "测试了三十多种材料后，我才打造出最适合盛放概念体的容器。",
            "你又是如何看待这些概念体的？",
            // 种子
            "想看看我的园圃吗？",
            "你有种子要培育吗？",
            "想要造出一个模拟黑流树海的生态环境可不容易。",
            // 培育完成
            "东西成熟了，但我也不确定是什么。",
            "不可预测也是科研的一环。",
            "果实变不回种子，我们得学会接受。"
        };

        // Keep flavor dialogue independent of the simulation's random stream.
        sealed class MerchantDeck
        {
            static readonly System.Random random=new System.Random();
            readonly string[] lines;
            int remaining;
            public MerchantDeck(params string[] source)
            {
                lines=(string[])source.Clone();
                remaining=lines.Length;
            }
            public string Next()
            {
                if(remaining==0)
                {
                    // The last draw is in slot zero. Exclude it at the round boundary.
                    int first=random.Next(1,lines.Length);
                    remaining=lines.Length-1;
                    (lines[first],lines[remaining])=(lines[remaining],lines[first]);
                }
                else
                {
                    int pick=random.Next(remaining);
                    remaining--;
                    (lines[pick],lines[remaining])=(lines[remaining],lines[pick]);
                }
                return lines[remaining];
            }
        }

        readonly MerchantDeck merchantDeck=new MerchantDeck(MerchantLines);
        readonly MerchantDeck mechanistDeck=new MerchantDeck(MechanistLines);
        readonly MerchantDeck purchaseLines=new MerchantDeck("不错。","相信我的眼光。","你很懂行嘛。");
        readonly MerchantDeck partsLines=new MerchantDeck("你果然在黑流树海里捡到了好零件。","我是搞技术的，回收价肯定不会坑你。","与其在你包里放着，不如交给我来研究。");
        readonly MerchantDeck selectionLines=new MerchantDeck("确定是这个？","行，我也相中了这个。","正确的决断。");
        readonly MerchantDeck saleLines=new MerchantDeck("这就结账。","成交，下次见。","合作愉快。");
        string pendingShopItem,merchantTeam;
        int pendingShopCount;
        bool pendingSale;
        float pendingShopUntil;

        static int HeldCount(Unit me,string id)
        {
            int count=0;
            if(me.items!=null)foreach(var item in me.items)if(item==id)count++;
            return count;
        }

        void SubmitShopTrade(Unit me,string id,bool sale)
        {
            if(me.team=="A")
            {
                pendingShopItem=id;
                pendingShopCount=HeldCount(me,id);
                pendingSale=sale;
                pendingShopUntil=Time.unscaledTime+5;
            }
            Order(new BattleOrder{type=sale?"sell":"buy",id=id});
        }

        void CheckShopTrade(Unit me)
        {
            if(pendingShopItem==null)return;
            int count=HeldCount(me,pendingShopItem);
            if(Time.unscaledTime>pendingShopUntil)pendingShopItem=null;
            else if(pendingSale?count<pendingShopCount:count>pendingShopCount)
            {
                merchantLine=(pendingSale?saleLines:purchaseLines).Next();
                pendingShopItem=null;
            }
        }
        readonly GUIContent merchantMessage=new GUIContent();
        string merchantLine,wrappedMerchantLine;
        int merchantColumns;

        // Balance short Chinese lines and keep punctuation with its phrase.
        void LayoutMerchantLine(string text,float width)
        {
            merchantCopy.fontSize=width<118 || width<130 && text.Length>30?11:12;
            int columns=Mathf.Max(5,(int)(width/merchantCopy.fontSize));
            if(text==wrappedMerchantLine && merchantColumns==columns)return;
            merchantColumns=columns;
            wrappedMerchantLine=text;
            var buffer=new System.Text.StringBuilder(text.Length+6);
            int start=0;
            while(text.Length-start>columns)
            {
                int left=text.Length-start;
                int lines=(left+columns-1)/columns;
                int end=start+(left+lines-1)/lines;
                while(end>start+1 && ("，。！？、；：……”".IndexOf(text[end])>=0 || text[end-1]=='“'))end--;
                buffer.Append(text,start,end-start).Append('\n');
                start=end;
            }
            merchantMessage.text=buffer.Append(text,start,text.Length-start).ToString();
        }

        Texture2D merchantPortrait,mechanistPortrait;

        Texture2D ShopPortrait(string team)
        {
            if(team=="A")
            {
                if(mechanistPortrait==null)mechanistPortrait=Resources.Load<Texture2D>("FrontEnd/ShopMechanist");
                return mechanistPortrait;
            }
            if(merchantPortrait==null)merchantPortrait=Resources.Load<Texture2D>("FrontEnd/ShopMerchant");
            return merchantPortrait;
        }

        void DrawShopMerchant(Rect panel,Unit me)
        {
            bool mechanist=me.team=="A";
            if(merchantTeam!=me.team)
            {
                merchantTeam=me.team;
                merchantLine=pendingShopItem=null;
            }
            if(mechanist)CheckShopTrade(me);
            bool over=panel.Contains(Event.current.mousePosition);
            if(!over && Event.current.rawType==EventType.MouseDown)merchantLine=null;
            if(GUI.Button(panel,GUIContent.none,GUIStyle.none))
            {
                GUI.FocusControl(null);
                storeTextFocused=false;
                var deck=mechanist?(bagSlot>=0?partsLines:mechanistDeck):merchantDeck;
                string next=deck.Next();
                merchantLine=mechanist && merchantLine==null && next==MechanistLines[0]?deck.Next():next;
                UiSound(UiCue.Tap);
            }
            if(Event.current.type!=EventType.Repaint)return;
            var portrait=ShopPortrait(me.team);
            if(portrait==null)return;

            GUI.BeginGroup(panel);
            float w=panel.width,h=panel.height;
            // Center the mechanic's visor and torso, leaving room for the tool arm.
            float size=mechanist?Mathf.Min(h*1.18f,w*1.8f):Mathf.Min(h*1.34f,w*2.03f);
            float x=mechanist?w*.45f-size*.44f:w*.35f-size*.45f;
            GUI.DrawTexture(new Rect(x,Mathf.Max(5,(h-size)*.4f),size,size),portrait,ScaleMode.ScaleToFit,true);
            PrtsShade(new Rect(0,h*.47f,w,h*.53f),ShopNight);
            string text=mechanist?MechanistLines[0]:
                editingBuild?"先挑好顺序，回到泉水就能照单购齐。":
                bagSlot>=0?"想把它换成源石锭？先看看还能合成什么。":
                recipePage?.quote?.Used.Count>0?"你带来的零件也算数，补上差价就好。":
                me.gold<500?"手头紧？先买件小东西，往后还能派上用场。":
                "慢慢挑。看上哪件，就点开看看它的来路。";
            if(merchantCopy==null)merchantCopy=DeployStyle(12,RecipeText);
            merchantCopy.alignment=TextAnchor.UpperLeft;
            LayoutMerchantLine(merchantLine??text,w-17);
            float bodyHeight=Mathf.Max(55,Mathf.Ceil(merchantCopy.CalcHeight(merchantMessage,w-17))+3);
            float y=h-bodyHeight-28;
            bool stacked=mechanist && w<184;
            float extra=stacked?16:0;
            PrtsShade(new Rect(3,y-extra,w-6,21+extra),over && !TouchInterface?MarketGreen:new Color32(45,121,88,204),true);
            float prompt=w>=136?41:18;
            if(stacked)RecipeLabel(new Rect(7,y-extra,w-14,21),"“Mechanist”，",12,Color.white,true,true);
            string name=mechanist?(stacked?"机械之心":"“Mechanist”，机械之心"):"古怪商人 坎诺特";
            RecipeLabel(new Rect(7,y,w-prompt-7,21),name,mechanist?12:(w>=150?13:11),Color.white,true,true);
            if(prompt>18)RecipeLabel(new Rect(w-prompt,y,prompt,21),merchantLine==null?"交谈 ›":"继续 ›",10,MarketMint);
            else DrawMark(new Rect(w-16,y+5,11,11),Mark.Chevron,MarketMint);
            GUI.Label(new Rect(10,y+25,w-17,bodyHeight),merchantMessage,merchantCopy);
            GUI.EndGroup();
        }

        void DrawMarket(Unit me,float width,float height,bool training,string[] recommended)
        {
            bool mobile=TouchInterface;
            prtsStore=!mobile;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            if(prtsStore && prtsShopButton==null)
            {
                InitPrts();
                prtsShopButton=TerminalText(11,Color.white,true,TextAnchor.MiddleCenter);
                prtsShopSearch=new GUIStyle(shopSearch);
            }
#endif
            var safe=MobileSafe(new Rect(0,0,width,height));
            float total=Mathf.Min(1160,safe.width-12),left=safe.center.x-total/2,top=Mathf.Max(38,safe.y+3);
            float bottom=safe.yMax-5,h=bottom-top;
            float side=Mathf.Min(total*.46f,Mathf.Clamp(total*.365f,292,425));
            float split=left+total-side,rail=mobile?Mathf.Clamp(total*.08f,45,85):0;
            var list=new Rect(left+9,top+8,split-left-19,h-69);
            var detail=new Rect(split+12,top+8,side-24,h-16);
            shopHover=null;
            float merchantWidth=Mathf.Clamp(list.width-rail-302,111,Mathf.Min(196,total*.164f));
            var merchant=new Rect(left,list.y+39,merchantWidth+7,list.height-39);
            DeployFill(new Rect(left,top,total,h),ShopNight);
            DeployFill(new Rect(split,top,side,h),ShopSea);
            DeployFill(new Rect(split-2,top,2,h),Color.black);
            float x=list.x,y=list.y,w=list.width;
            float titleWidth=merchant.xMax-x+14;
            if(titleWidth>=142)
            {
                RecipeLabel(new Rect(x+1,y-2,54,28),"PRTS",17,Color.white,true,true);
                DeployFill(new Rect(x+1,y+24,43,3),MarketMint);
                TerminalLine(new Vector2(x+50,y+26),new Vector2(x+60,y+2),1,ShopButtonGrey);
            }
            float tx=x+titleWidth-85;
            RecipeLabel(new Rect(tx,y-1,84,19),training?"训练商店":"装备商店",15,Color.white,true,true);
            RecipeLabel(new Rect(tx,y+17,85,11),"EQUIPMENT",9,ShopMist,true,true);
            var filters=new Rect(list.xMax-69,y,69,28);
            var search=new Rect(x+titleWidth,y,filters.x-x-titleWidth-35,28);
            if(marketSearch==null)
            {
                marketSearch=new GUIStyle(shopSearch){padding=new RectOffset(29,5,0,0)};
                marketSearch.normal.background=marketSearch.hover.background=
                    marketSearch.active.background=marketSearch.focused.background=null;
                marketSearch.normal.textColor=marketSearch.hover.textColor=
                    marketSearch.active.textColor=marketSearch.focused.textColor=Color.white;
            }
            DeployFill(search,ShopSlate);
            DrawMark(new Rect(search.x+6,y+5,18,18),Mark.Target,ShopMist);
            DeployFill(new Rect(search.x,y+27,search.width,1),storeTextFocused?MarketMint:ShopButtonGrey);
            if(Event.current.type==EventType.MouseDown && !search.Contains(Event.current.mousePosition))GUI.FocusControl(null);
            GUI.SetNextControlName(ShopSearchControl);
            query=GUI.TextField(search,query,80,marketSearch);
            RememberStoreFocus(GUI.GetNameOfFocusedControl());
            if(query.Length==0 && !storeTextFocused)
                RecipeLabel(new Rect(search.x+29,y,search.width-32,28),"搜索名称、属性或效果",12,ShopMist,true);
            if(ShopTab(new Rect(search.xMax,y,32,28),"×",false))query="";
            bool refined=shopCatalog.Stat>0 || shopCatalog.Tier>0 || shopCatalog.ActiveOnly || shopCatalog.SortPrice!=0;
            DeployFill(filters,ShopSlate);
            if(ShopTab(filters,showShopFilters?"收起":refined?"筛选 ·":"筛选",showShopFilters))
            {
                showShopFilters=!showShopFilters;
                shopCatalog.choosingStat=false;
            }
            y+=39;
            DrawShopMerchant(merchant,me);
            x=merchant.xMax+14+rail;
            w=list.xMax-x;
            var tabs=ShopCatalog.Categories;
            float step=mobile?merchant.height/tabs.Length:w/tabs.Length;
            for(int i=0;i<tabs.Length;i++)
            {
                var tab=mobile?new Rect(merchant.xMax+2,y+i*step,rail,step):new Rect(x+i*step,y,step,29);
                if(ShopTab(tab,tabs[i],i==shopCategory,mobile))shopCategory=i;
            }
            if(!mobile)y+=35;
            if(showShopFilters)
            {
                DrawRefinements(shopCatalog,new Rect(x,y,w,29));
                y+=35;
            }
            shopCatalog.Filter(shopCategory,recommended);
            bool changed=shopCatalog.Search(query);
            if(changed)
            {
                marketPressed=false;
                storeScroll=Vector2.zero;
                Array.Clear(foldedQuality,0,foldedQuality.Length);
                foreach(var group in shopGroups)group.Clear();
                if(GroupByQuality)
                {
                    foreach(var item in shopCatalog.matches)
                        shopGroups[QualityIndex(item.entry.cost)].Add(item);
                    foreach(var group in shopGroups)group.Sort(CompareOriginalPrice);
                }
                else shopGroups[0].AddRange(shopCatalog.matches);
            }
            if(training)editingBuild=false;
            if(recipePage?.shop!=shopCatalog || recipePage.current!=shopCatalog.Recipes?.Find(recipePage.current.id) ||
                changed && bagSlot<0 && recipePage.history.Count==0 && shopCatalog.matches.Count>0 &&
                !shopCatalog.matches.Contains(shopCatalog.Find(recipePage.current.id)))
            {
                CloseRecipe();
                for(int i=shopGroups.Length-1;i>=0;i--)if(shopGroups[i].Count>0)
                {OpenRecipe(shopCatalog,shopGroups[i][0].entry.id,false);break;}
            }
            var viewport=new Rect(x,y,w,list.yMax-y);
            DrawMarketGrid(viewport,me,recommended);
            DrawMarketBag(new Rect(left+6,bottom-50,split-left-12,44),me);
            float tw=detail.width/(training?2:3);
            if(ShopTab(new Rect(detail.x,detail.y,tw,31),"合成树",!editingBuild && !detailsOnly))
                editingBuild=detailsOnly=false;
            if(ShopTab(new Rect(detail.x+tw,detail.y,tw,31),"装备详情",!editingBuild && detailsOnly))
            {editingBuild=false;detailsOnly=true;}
            if(!training && ShopTab(new Rect(detail.x+tw*2,detail.y,tw,31),"配装",editingBuild))editingBuild=true;
            detail.yMin+=36;
            if(editingBuild)
            {
                DrawShopPlan(detail.center.x-133,detail.y+7,me);
                RecipeLabel(new Rect(detail.x,detail.y+205,detail.width,26),"点左侧图标编辑出装，点价格购买",12,ShopGold);
            }
            else DrawRecipePanel(detail,me,shopCatalog);
            if(shopHover!=null && !mobile)
            {
                var p=Event.current.mousePosition;
                float tip=shopHover.Length*12+16;
                var box=new Rect(Mathf.Clamp(p.x-tip/2,left,split+side-tip),p.y<top+34?p.y+24:p.y-33,tip,26);
                ShopFrame(box,MarketMint,ShopNight);
                RecipeLabel(box,shopHover,12,Color.white);
            }
        }

        Texture2D marketLight;

        // One small light map for all items. The item alpha also supplies its own cast shadow.
        Texture2D MarketLight()
        {
            if(marketLight!=null)return marketLight;
            const int width=192,height=144;
            var pixels=new Color32[width*height];
            var noise=new System.Random(45);
            for(int y=0;y<height;y++)
            for(int x=0;x<width;x++)
            {
                float u=(x+.5f)/width,v=(y+.5f)/height;
                float dx=(u-.5f)*2,dy=(v-.52f)*1.55f;
                float radius=Mathf.Sqrt(dx*dx+dy*dy);
                float glow=Mathf.Max(0,1-radius);
                float ray=u-v*.45f;
                float sheen=ray>-.23f && ray<.07f ? .06f : ray>.09f && ray<.115f ? .04f : 0;
                float rim=Mathf.Max(0,1-Mathf.Abs(radius-.65f)*90);
                float floor=Mathf.Exp(-100*(v-.11f)*(v-.11f));
                float light=.085f+.48f*glow*glow+.12f*glow+sheen+.1f*rim+
                    floor*(.08f+.12f*Mathf.Abs(dx))+.035f*(float)noise.NextDouble();
                pixels[y*width+x]=new Color(light,light,light,1);
            }
            marketLight=new Texture2D(width,height,TextureFormat.RGBA32,true){
                name="Shop display lighting",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            marketLight.SetPixels32(pixels);
            marketLight.Apply(true,true);
            return marketLight;
        }

        void PaintMarketCard(Rect icon,Rect buy,ContentEntry item,string price,bool blocked,bool selected,
            bool hover,bool owned,bool discounted,int position,bool recommended)
        {
            GUI.DrawTexture(icon,MarketLight(),ScaleMode.StretchToFill,true,0,
                selected?MarketMint:hover?Color.white:new Color32(196,205,205,255),0,0);
            var tex=media?.VisibleIcon(item.id);
            if(tex!=null)
            {
                var art=new Rect(icon.x+2,icon.y+1,icon.width-4,icon.height-4);
                var shadow=new Rect(art.x+1,art.y+2,art.width,art.height);
                GUI.DrawTexture(shadow,tex,ScaleMode.ScaleToFit,true,0,new Color(0,0,0,.56f),0,0);
                GUI.DrawTexture(art,tex,ScaleMode.ScaleToFit);
            }
            DrawQualityBar(icon,item.cost);
            if(owned || position>=0 || recommended)
            {
                var tag=new Rect(icon.x-2,icon.y-1,13,13);
                DeployFill(tag,owned?MarketMint:ShopGold);
                if(owned)DrawMark(tag,Mark.Check,ShopNight);
                else RecipeLabel(tag,position>=0?(position+1).ToString():"荐",10,ShopNight,false,true);
            }
            bool overPrice=hover && buy.Contains(Event.current.mousePosition);
            if(overPrice || selected)DeployFill(buy,MarketGreen);
            RecipeLabel(buy,price,blocked?11:13,blocked?ShopMist:overPrice || selected?Color.white:
                discounted?MarketMint:ShopGold,false,selected);
            if(hover)
                shopHover=item.name+"  ·  "+QualityNames[QualityIndex(item.cost)]+
                    (overPrice && !blocked?"  购买 "+price:"  原价 "+item.cost);
        }

        static int CompareOriginalPrice(ShopCatalog.Item a,ShopCatalog.Item b)
        {
            int price=b.entry.cost.CompareTo(a.entry.cost);
            return price!=0?price:string.CompareOrdinal(a.entry.id,b.entry.id);
        }

        void DrawQualityHeader(Rect r,int index,int count)
        {
            bool grouped=GroupByQuality;
            if(Event.current.type!=EventType.Repaint)return;
            Color color=grouped?QualityColors[index]:MarketMint;
            bool hover=grouped && !TouchInterface && r.Contains(Event.current.mousePosition);
            var band=new Rect(r.x+2,r.y+1,r.width-4,r.height-5);
            PrtsShade(band,new Color(color.r,color.g,color.b,hover ? .22f : .09f),true);
            if(grouped)
            {
                var gem=(Mark)((int)Mark.Triangle+index);
                DrawMark(new Rect(band.x+7,band.center.y-10,20,20),gem,color);
                DeployFill(new Rect(band.x+35,band.center.y-.5f,Mathf.Max(0,band.width-116),1),
                    new Color(color.r,color.g,color.b,hover ? .65f : .32f));
                RecipeLabel(new Rect(r.xMax-24,band.y,20,band.height),foldedQuality[index]?"+":"−",15,color);
            }
            else
            {
                string title=shopCatalog.SortPrice==0?"推荐出装":shopCatalog.SortPrice>0?"低价优先":"高价优先";
                RecipeLabel(new Rect(r.x+11,band.y,62,band.height),title,12,color,true,true);
            }
            RecipeLabel(new Rect(r.xMax-78,band.y,52,band.height),count+" 件",11,RecipeText);
        }

        static int MarketColumns(float width,bool touch)=>Mathf.Max(1,(int)(width/(touch?52:47)));
        static float MarketRowHeight(float room,bool touch)
        {
            float min=touch?65:ShopRow;
            return Mathf.Clamp(room/Mathf.Max(1,Mathf.FloorToInt(room/min)),min,min+12);
        }

        bool marketPressed,marketDragged;
        Vector2 marketOrigin;
        float marketScrollStart;

        // Resolve the primary touch in panel coordinates, before the nested
        // scroll view changes the event's coordinate system. The scrollbar
        // keeps its own gestures. Never turn the end of a drag into a sale.
        bool ReadMarketGesture(Rect view,out Vector2 release)
        {
            release=default;
            var e=Event.current;
            if(!TouchInterface || e.type==EventType.Ignore)
            {
                marketPressed=false;
                return false;
            }
            if(e.button!=0)return false;
            if(e.type==EventType.MouseDown)
            {
                marketPressed=GUIUtility.hotControl==0 && view.Contains(e.mousePosition);
                if(!marketPressed)return false;
                marketDragged=false;
                marketOrigin=e.mousePosition;
                marketScrollStart=storeScroll.y;
                GUIUtility.keyboardControl=0;
                e.Use();
                return false;
            }
            if(!marketPressed || (e.type!=EventType.MouseDrag && e.type!=EventType.MouseUp))return false;
            bool up=e.type==EventType.MouseUp;
            if(up)marketPressed=false;
            release=e.mousePosition;
            var travel=marketOrigin-release;
            marketDragged|=travel.sqrMagnitude>=64;
            if(marketDragged)storeScroll.y=marketScrollStart+travel.y;
            e.Use();
            return up && !marketDragged && view.Contains(release);
        }

        void DrawMarketGrid(Rect view,Unit me,string[] recommended)
        {
            if(DrawStatMenu(shopCatalog,view))return;
            if(shopCatalog.matches.Count==0)
            {
                RecipeLabel(new Rect(view.x,view.center.y-36,view.width,27),"没有符合筛选的装备",13,RecipeText);
                if(RecipeButton(new Rect(view.center.x-60,view.center.y,120,32),"清除全部筛选"))
                {shopCategory=0;shopCatalog.SetStat(0);shopCatalog.Refine(0,false,0);query="";}
                return;
            }
            float w=view.width-GUI.skin.verticalScrollbar.fixedWidth-4;
            bool touch=TouchInterface;
            int cols=MarketColumns(w,touch);
            float rowHeight=MarketRowHeight(view.height-MarketHeader,touch);
            float priceHeight=touch?23:18;
            float size=Mathf.Floor(Mathf.Min(w/cols-11,rowHeight-priceHeight-7));
            float cell=w/cols,height=0;
            bool tap=ReadMarketGesture(new Rect(view.x,view.y,w,view.height),out var release);
#if UNITY_STANDALONE_WIN
            if(lobbyFolder!=null && touch)
                shopSmokePoint=new Vector2(view.x+cell*.5f,view.y+MarketHeader+
                    Mathf.Min(2,Mathf.FloorToInt((view.height-MarketHeader-size)/rowHeight))*rowHeight+size*.5f+3);
#endif
            for(int k=shopGroups.Length-1;k>=0;k--)
            {
                int count=shopGroups[k].Count;
                if(count==0)continue;
                if(height>0)height+=MarketGap;
                // Only the visible portion of a header can receive a tap.
                float top=view.y+height-storeScroll.y;
                float start=Mathf.Max(view.y,top),endY=Mathf.Min(view.yMax,top+MarketHeader);
                var header=new Rect(view.x,start,w,endY-start);
                if(GroupByQuality && endY>start && (GUI.Button(header,GUIContent.none,GUIStyle.none) ||
                    (tap && header.Contains(marketOrigin) && header.Contains(release))))
                {
                    foldedQuality[k]=!foldedQuality[k];
                    UiSound(UiCue.Toggle);
                }
                height+=MarketHeader;
                if(!foldedQuality[k])height+=rowHeight*((count+cols-1)/cols);
            }
            storeScroll.y=Mathf.Clamp(storeScroll.y,0,Mathf.Max(0,height-view.height));
            bool inside=view.Contains(Event.current.mousePosition);
            storeScroll=GUI.BeginScrollView(view,storeScroll,new Rect(0,0,w,height),false,true);
            var pressInGrid=marketOrigin-view.position+new Vector2(0,marketScrollStart);
            var upInGrid=release-view.position+storeScroll;
            float y=0;
            for(int k=shopGroups.Length-1;k>=0;k--)
            {
                var group=shopGroups[k];
                if(group.Count==0)continue;
                if(y>0)y+=MarketGap;
                DrawQualityHeader(new Rect(0,y,w,MarketHeader),k,group.Count);
                y+=MarketHeader;
                if(foldedQuality[k])continue;
                int first=Mathf.Max(0,Mathf.FloorToInt((storeScroll.y-y)/rowHeight))*cols;
                int end=Mathf.Min(group.Count,Mathf.CeilToInt((storeScroll.y+view.height-y)/rowHeight)*cols);
                for(int i=first;i<end;i++)
                {
                    var e=group[i].entry;
                    float cx=(i%cols+.5f)*cell;
                    float top=y+i/cols*rowHeight+3;
                    var icon=new Rect(Mathf.Round(cx-size/2),top,size,size);
                    var buy=new Rect(cx-cell/2+2,icon.yMax+1,cell-4,priceHeight);
                    var card=new Rect(buy.x,top,buy.width,buy.yMax-top);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    if(inside && ActiveBook127 && Event.current.type==EventType.MouseDown && Event.current.button==1 &&
                        icon.Contains(Event.current.mousePosition)){OpenBook127(e.id);Event.current.Use();}
#endif
                    if(GUI.Button(icon,GUIContent.none,GUIStyle.none) ||
                        (tap && icon.Contains(pressInGrid) && icon.Contains(upInGrid)))
                    {
                        bagSlot=-1;
                        if(editingBuild)PickEquipment(e,!(me.customBuild171?.Length>0));
                        else OpenRecipe(shopCatalog,e.id);
                    }
                    var quote=QuoteShopCard(e,me,out int cost,out bool blocked);
                    if(GUI.Button(buy,GUIContent.none,GUIStyle.none) ||
                        (tap && buy.Contains(pressInGrid) && buy.Contains(upInGrid)))
                        RequestShopPurchase(e,me,cost,blocked);
                    if(Event.current.type!=EventType.Repaint)continue;
                    bool hovered=inside && !TouchInterface && card.Contains(Event.current.mousePosition);
                    bool selected=!editingBuild && recipePage?.current.id==e.id;
                    bool owned=Array.IndexOf(me.items??Array.Empty<string>(),e.id)>=0;
                    string price=blocked?(quote.Conflict?"互斥":"已满"):cost.ToString();
                    int pos=editingBuild?shopDraft.IndexOf(e.id):-1;
                    PaintMarketCard(icon,buy,e,price,blocked,selected,hovered,owned,quote?.Cost<e.cost,
                        pos,Array.IndexOf(recommended,e.id)>=0);
                }
                y+=rowHeight*((group.Count+cols-1)/cols);
            }
            GUI.EndScrollView();
            // Keep Unity's full-width thumb hit area for touch and mouse dragging.
            if(Event.current.type!=EventType.Repaint)return;
            float barWidth=GUI.skin.verticalScrollbar.fixedWidth;
            var track=new Rect(view.xMax-barWidth-1,view.y,barWidth+1,view.height);
            DeployFill(track,ShopNight);
            if(height<=view.height)return;
            float length=track.height-8;
            float thumb=Mathf.Clamp(length*view.height/height,16,length);
            float progress=Mathf.Clamp01(storeScroll.y/(height-view.height));
            bool over=!TouchInterface && track.Contains(Event.current.mousePosition);
            DeployFill(new Rect(track.center.x-1,track.y+4,2,length),ShopSlate);
            DeployFill(new Rect(track.center.x-2,track.y+4+progress*(length-thumb),4,thumb),
                over?MarketMint:ShopButtonGrey);
        }

        void DrawMarketBag(Rect bar,Unit me)
        {
            var held=me.items??Array.Empty<string>();
            if(bagSlot>=held.Length || bagSlot>=0 && held[bagSlot]!=bagSelection)bagSlot=-1;
            DeployFill(new Rect(bar.x,bar.y-4,bar.width,1),ShopButtonGrey);
            float step=Mathf.Min(44,(bar.width-166)/6);
            DrawMark(new Rect(bar.x+8,bar.y+1,16,16),Mark.Credit,MarketMint);
            RecipeLabel(new Rect(bar.x+22,bar.y,42,18),"源石锭",11,ShopMist);
            RecipeLabel(new Rect(bar.x,bar.y+16,64,26),Mathf.FloorToInt(me.gold).ToString(),15,MarketMint,false,true);
            for(int i=0;i<6;i++)
            {
                var r=new Rect(bar.x+66+i*step,bar.center.y-step/2+2,step-4,step-4);
                string id=i<held.Length?held[i]:null;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(id!=null && ActiveBook127 && r.Contains(Event.current.mousePosition) &&
                    Event.current.type==EventType.MouseDown && Event.current.button==1)
                {OpenBook127(id);Event.current.Use();}
#endif
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {
                    bagSlot=id==null || bagSlot==i?-1:i;
                    bagSelection=id;
                    if(me.team=="A" && bagSlot>=0)merchantLine=selectionLines.Next();
                    buildSlot=-1;
                    if(id!=null){editingBuild=false;OpenRecipe(shopCatalog,id);}
                }
                var item=shopCatalog.Recipes?.Find(id);
                if(item==null)
                {
                    ShopFrame(r,ShopButtonGrey,ShopSea);
                    RecipeLabel(r,"0"+(i+1),11,ShopMist);
                }
                else ShopTile(r,item,bagSlot==i);
            }
            var selected=bagSlot<0?null:shopCatalog.Find(held[bagSlot]);
            if(selected!=null && bar.width>515)
                RecipeLabel(new Rect(bar.xMax-185,bar.y,80,bar.height),"售价 "+EquipmentState30.Sale(selected.entry.cost,ShopFactor(me)),12,ShopGold);
            if(selected!=null && selected.use!=ShopCatalog.Use.Passive &&
                RecipeButton(new Rect(bar.xMax-99,bar.y+5,45,34),selected.use==ShopCatalog.Use.Instant?"使用":"瞄准"))
                UseShopItem(selected,bagSlot,me);
            if(RecipeButton(new Rect(bar.xMax-50,bar.y+5,50,34),"出售",false,selected!=null))
            {SubmitShopTrade(me,bagSelection,true);bagSlot=-1;}
        }
    }
}
