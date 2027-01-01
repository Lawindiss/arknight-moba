using UnityEngine;
using Card254=AshLan.HexCatalog254.Card;

namespace AshLan
{
    public sealed partial class LanClient
    {
        GUIStyle hexSection,hexTitle,hexCopy,hexSmall,hexName,hexCode,hexCenter,hexWhite,hexIndex;
        bool HexAction(Rect box,string caption,bool available=true)
        {
            bool enabled=GUI.enabled;
            GUI.enabled=enabled && available;
            bool clicked=LayoutAction(box,caption,available);
            GUI.enabled=enabled;
            return clicked;
        }
        static readonly Color HexSignal=new Color32(255,206,55,255);
        static readonly string[] HexSteps={"开局","3 分","6 分","9 分","12 分","15 分"};
        static readonly string[] HexDigits={"1","2","3","4","5","6"};
        static readonly string[] HexConfirm={"1    确认强化","2    确认强化","3    确认强化"};
        static Rect HexTop(Rect area)=>new Rect(Mathf.Floor(area.xMax-274),46,266,34);

        void HexStyles()
        {
            if(hexTitle!=null)return;
            DeploymentStyles();InitPrts();
            hexSection=DeployStyle(12,Color.white,true);
            hexTitle=DeployStyle(19,Color.white,true);
            hexCopy=DeployStyle(12,PrtsGrey);
            hexCopy.alignment=TextAnchor.UpperLeft;
            hexSmall=DeployStyle(10,PrtsGrey,true);
            hexName=DeployStyle(12,PrtsBlack,true);
            hexCenter=DeployStyle(11,PrtsBlack,true);
            hexWhite=DeployStyle(10,Color.white,true);
            hexCode=DeployStyle(9,PrtsCyan,true);
            hexIndex=DeployStyle(9,PrtsPale);
            hexCenter.alignment=hexWhite.alignment=hexIndex.alignment=TextAnchor.MiddleCenter;
        }
        static void HexTex(Rect r,string name)
        {
            var tex=HexCatalog254.Art(name);
            if(tex!=null)GUI.DrawTexture(r,tex,ScaleMode.ScaleToFit);
        }
        void HexArt(float x,float y,Card254 c)
        {
            var tier=HexCatalog254.Grade(c);
            HexTex(new Rect(x,y,168,216),tier.frame);
            HexTex(new Rect(x+6,y+13,43,43),tier.badge);
            GUI.Label(new Rect(x+108,y+20,58,18),c.Category,hexCenter);
            if(c.category=="covenant")
            {
                Color prev=GUI.color;
                GUI.color=new Color(0,0,0,.56f);
                HexTex(new Rect(x+34,y+48,104,104),c.icon);
                GUI.color=prev;
            }
            HexTex(new Rect(x+33,y+46,104,104),c.icon);
            GUI.Label(new Rect(x+40,y+156,115,31),c.name,c.name.Length>9?hexSmall:hexName);
            HexTex(new Rect(x+127,y+177,44,42),tier.tv);
        }
        string hexTimer;
        int lastHexSecond=-1;
        void HexStrip(Rect a,Unit me)
        {
            var h=me.hex254;var bar=HexTop(a);
            bool offer=HasOffer(h);
            int n=h.selected?.Length??0;
            var e=Event.current;
            bool down=e.type==EventType.MouseDown && e.button==0;
            DeployFill(bar,new Color32(18,23,27,235));
            DeployFill(new Rect(bar.x,bar.y,3,34),offer?HexSignal:PrtsCyan);
            var key=new Rect(bar.x+5,bar.y+3,65,28);
            if(down && key.Contains(e.mousePosition)){e.Use();ToggleHex(true);return;}
            if(key.Contains(e.mousePosition))DeployFill(key,PrtsGrey);
            GUI.Label(new Rect(key.x,key.y,65,14),HexRecovering?"H   重连中":offer?"H   待选择":"H   海克斯",hexWhite);
            int remain=Mathf.Max(0,Mathf.CeilToInt(h.round*180-localView.time));
            if(lastHexSecond!=remain)
            {
                lastHexSecond=remain;
                hexTimer=(remain/60)+":"+(remain%60).ToString("D2");
            }
            GUI.Label(new Rect(key.x,key.y+14,65,14),h.round>=6?"强化完成":offer?"点击展开":hexTimer,hexIndex);
            for(int i=0;i<6;i++)
            {
                var r=new Rect(bar.x+73+32*i,bar.y+3,28,28);
                var c=i<n?HexCatalog254.Get(h.selected[i]):null;
                DeployFill(r,PrtsGrey);
                if(c==null){GUI.Label(r,HexDigits[i],hexIndex);continue;}
                if(down && r.Contains(e.mousePosition)){e.Use();HexUse(me,c.id);return;}
                HexTex(r,c.icon);
                float cd=HexCooldown(h,c.id);
                if(cd>0){DeployFill(r,new Color(0,0,0,.78f));GUI.Label(r,Mathf.CeilToInt(cd).ToString(),hexWhite);}
                var hot=new Rect(r.x,r.y,10,11);
                bool active=c.category=="active";
                DeployFill(hot,active?HexSignal:PrtsBlack);
                GUI.Label(hot,HexDigits[i],active?hexCenter:hexWhite);
                DeployFill(new Rect(r.x,r.yMax-2,28,2),HexCatalog254.Hue(c));
                if(r.Contains(e.mousePosition) || aiming==HexCast && hexTarget==c.id)
                {
                    PrtsFrame(r,PrtsCyan);
                    var tip=new Rect(bar.x,bar.yMax+2,bar.width,22);
                    DeployFill(tip,PrtsBlack);
                    GUI.Label(tip,c.name+"    /    "+(!active?"查看详情":aiming==HexCast && hexTarget==c.id?"左键施放 · 右键取消":"点击或按 "+HexDigits[i]+" 使用"),hexWhite);
                }
            }
        }
        void HexOption(Rect r,HexSeat254 h,int i)
        {
            var c=HexCatalog254.Get(h.cards[i]);
            if(c==null)return;
            DeployFill(r,LayoutPaper);
            DeployFill(new Rect(r.x,r.y,r.width,4),HexCatalog254.Hue(c));
            HexArt(Mathf.Round(r.center.x-84),r.y+12,c);
            GUI.Label(new Rect(r.x+9,r.y+237,r.width-18,73),c.description,hexCopy);
            if(LayoutAction(new Rect(r.x+9,r.yMax-40,50,31),"详情"))ToggleHex(true,c.id);
            if(HexAction(new Rect(r.x+62,r.yMax-40,r.width-71,31),HexRecovering?"重连中":HexPending(h)?"正在确认":HexConfirm[i],!HexRecovering))
                ChooseHex(h,i);
        }
        void HexDetails(Rect r,Unit me,Card254 c)
        {
            var h=me.hex254;
            DeployFill(r,LayoutPaper);
            HexArt(r.x+31,r.y+54,c);
            float x=r.x+229,w=r.width-252;
            DeployFill(new Rect(x,r.y+24,w,3),HexCatalog254.Hue(c));
            BattleLabel(new Rect(x,r.y+34,w,25),c.Category+"    /    "+HexCatalog254.Grade(c).roman+"    /    "+c.name,hexSection,LayoutInk);
            string conflict=c.category=="active"?"同类只保留一项，更高阶会替换原技能。\n":c.category=="projectile"?"同类只保留一项，更高阶会替换原投掷物。\n":"";
            string copy=conflict+c.description+"\n\n"+string.Join("\n\n",c.rules??System.Array.Empty<string>());
            var scroll=new Rect(x,r.y+71,w,r.height-135);
            float height=hexCopy.CalcHeight(new GUIContent(copy),w-22)+6;
            var inner=new Rect(0,0,w-22,height);
            hexScroll=GUI.BeginScrollView(scroll,hexScroll,inner);
            GUI.Label(inner,copy,hexCopy);GUI.EndScrollView();
            if(LayoutAction(new Rect(x,r.yMax-48,102,32),"返回"))ToggleHex(true);
            int pick=HasOffer(h)?System.Array.IndexOf(h.cards,c.id):-1;
            if(pick>=0)
            {
                if(HexAction(new Rect(x+w-170,r.yMax-48,170,32),HexRecovering?"重连中":"确认强化",!HexRecovering))ChooseHex(h,pick);
            }
            else if(c.category=="active" && HasHex(h,c.id))
            {
                if(HexAction(new Rect(x+w-170,r.yMax-48,170,32),HexRecovering?"重连中":"使用技能",!HexRecovering))HexUse(me,c.id);
            }
        }
        void HexInventory(Rect r,HexSeat254 h)
        {
            for(int i=0;i<6;i++)
            {
                var tile=new Rect(r.x+i%2*(r.width+8)/2,r.y+i/2*119,(r.width-8)/2,111);
                var c=i<(h.selected?.Length??0)?HexCatalog254.Get(h.selected[i]):null;
                DeployFill(tile,c==null?PrtsPale:LayoutPaper);
                if(c==null){GUI.Label(tile,"—     待强化     —",hexCenter);continue;}
                DeployFill(new Rect(tile.x,tile.y,4,tile.height),HexCatalog254.Hue(c));
                if(c.category=="covenant")DeployFill(new Rect(tile.x+10,tile.y+24,63,63),PrtsGrey);
                HexTex(new Rect(tile.x+11,tile.y+25,61,61),c.icon);
                BattleLabel(new Rect(tile.x+82,tile.y+9,tile.width-90,19),HexDigits[i]+"   "+c.name+"   /   "+c.Category,hexSection,LayoutInk);
                GUI.Label(new Rect(tile.x+82,tile.y+33,tile.width-90,72),c.description,hexCopy);
                if(tile.Contains(Event.current.mousePosition))PrtsFrame(tile,PrtsCyan,2);
                if(GUI.Button(tile,GUIContent.none,GUIStyle.none))ToggleHex(true,c.id);
            }
        }
        void DrawHex254(Rect a,Unit me)
        {
            HexStyles();
            var h=me.hex254;
            if(!hexPanel){HexStrip(a,me);return;}
#if UNITY_STANDALONE_WIN
            if(smokeHexFrame!=null)h=smokeHexFrame;
#endif
            bool offer=HasOffer(h);
            var focus=HexCatalog254.Get(hexFocus);
            var p=new Rect(Mathf.Round(a.center.x-358),Mathf.Round(a.center.y-224),716,448);
            DeployFill(a,new Color(.025f,.045f,.065f,.62f));
            DeployFill(p,LayoutCanvas);
            hexCopy.normal.textColor=LayoutInk;
            DeployFill(new Rect(p.x,p.y,p.width,60),PanelNavy);
            DeployFill(new Rect(p.x,p.y,4,60),PrtsCyan);
            GUI.Label(new Rect(p.x+15,p.y+6,230,15),"PRTS     /     HEX  PROTOCOL",hexCode);
            GUI.Label(new Rect(p.x+15,p.y+20,265,32),focus!=null?"强化详情":offer?"第 "+(h.round+1)+" 次强化选择":"我的强化   "+h.round+" / 6",hexTitle);
            for(int i=0;i<6;i++)
            {
                var node=new Rect(p.x+308+i*57,p.y+10,30,23);
                bool next=offer && i==h.round,done=i<h.round;
                if(i<5)DeployFill(new Rect(node.xMax,node.y+11,27,1),done?PrtsCyan:PrtsGrey);
                DeployFill(node,next?HexSignal:done?PrtsCyan:PrtsGrey);
                GUI.Label(node,"0"+HexDigits[i],next||done?hexCenter:hexWhite);
                GUI.Label(new Rect(node.x-7,node.yMax+2,44,16),HexSteps[i],hexIndex);
            }
            if(PrtsButton(new Rect(p.xMax-45,p.y+12,32,32),"×"))ToggleHex(false);
            var body=new Rect(p.x+10,p.y+70,696,349);
            if(focus!=null)HexDetails(body,me,focus);
            else if(offer)
            {
                for(int i=0;i<Mathf.Min(3,h.cards.Length);i++)
                    HexOption(new Rect(body.x+235*i,body.y,226,body.height),h,i);
            }
            else HexInventory(body,h);
            BattleLabel(new Rect(p.x+13,p.yMax-27,687,25),HexRecovering?"正在重连房主，恢复后可提交选择或施放技能。可收起后重新展开。":offer?"选择一项强化    /    对局持续进行，可收起后重新展开":"点击查看详情    /    按对应数字键使用额外技能",hexWhite,LayoutInk);
        }
    }
}
