using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // The player can see their own confirmed loadout from the first
        // loading frame. No extra timer or opponent data is needed.
        void DrawMatchLoading(float width,float height)
        {
            if(Event.current.type!=EventType.Repaint)return;
            DeploymentStyles();
            var screen=new Rect(0,0,width,height);
            CityBackdrop(screen);
            var safe=MobileSafe(screen);
            float fit=Mathf.Min(safe.width/777f,safe.height/465f);
            if(fit<=0)return;
            var prior=GUI.matrix;
            GUI.matrix=prior*Matrix4x4.TRS(safe.center,Quaternion.identity,new Vector3(fit,fit,1))*
                Matrix4x4.Translate(new Vector3(-388,-232,0));
            bool duel=options.map=="prts-duel149h";
            var map=new Rect(42,46,211,365);
            SkySurface(map);
            string mode=options.trial?"干员试炼":options.training?"自由训练":FixedLineup?"固定阵容":
                options.draft?"禁选对战":duel?"单挑对决":"自由选人";
            SkyText(new Rect(map.x+16,map.y+9,map.width-32,31),mode,16,Ivory,LeftText);
            var image=SkySquare(map.center-Vector2.up*9,map.width-18);
            var texture=MapThumbnail(options.map);
            if(texture!=null) GUI.DrawTexture(image,texture,ScaleMode.ScaleToFit);
            else DrawMark(InsetBox(image,45),Mark.Workshop,Muted);
            SkyText(new Rect(map.x+8,map.yMax-73,map.width-16,38),MapLabel(options.map),18,Ivory);
            SkyText(new Rect(map.x+8,map.yMax-40,map.width-16,24),duel?"1 v 1":"5 v 5",13,Gilt);

            const float x=284,w=446;
            var hero=RosterHero(options.hero);
            SkyText(new Rect(x,48,w,35),"准备出战",22,Ivory,LeftText,shadow:true);
            SkyText(new Rect(x,48,w,35),TeamName(options.team),15,options.team=="A"?Frost:BattleRed,RightText,shadow:true);
            var panel=new Rect(x,95,w,161);
            OperatorBanner(panel,hero,"出战干员");
            Glass(panel,Bevel,1,1);
            for(int i=0;i<2;i++)
            {
                var item=new Rect(x+i*(w+7)*.5f,264,(w-7)*.5f,48);
                SkySurface(item);
                int index=System.Array.IndexOf(summonerIds,options.summons[i]);
                SpellIcon(new Rect(item.x+12,item.y+6,36,36),index);
                SkyText(new Rect(item.x+62,item.y,120,item.height),SpellLabel(options.summons[i]),14,Ivory,LeftText);
            }
            SkyText(new Rect(x,341,w-67,26),loadStage,13,Body,LeftText);
            SkyText(new Rect(x+w-75,341,75,26),Mathf.RoundToInt(100*loadFraction)+"%",14,Gilt,RightText);
            DeployFill(new Rect(x,374,w,3),Line);
            DeployFill(new Rect(x,374,w*loadFraction,3),Gilt);
            string hint=TouchInterface?"拖动技能瞄准，移到取消区再松手可取消施法。":
                MouseScheme?"右键移动，按 A 索敌。按 Tab 查看战绩。":"按 WASD 移动，左键普攻。按 Tab 查看战绩。";
            SkyText(new Rect(x,388,w,25),hint,12,Muted,LeftText,false);
            GUI.matrix=prior;
        }
    }
}
