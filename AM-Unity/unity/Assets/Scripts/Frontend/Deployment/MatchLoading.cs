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
            var hero=RosterHero(options.hero);
            DrawPoster(screen,HallPortrait(hero));
            var safe=MobileSafe(screen);
            float fit=Mathf.Min(safe.width/777f,safe.height/465f);
            if(fit<=0)return;
            var prior=GUI.matrix;
            GUI.matrix=prior*Matrix4x4.TRS(safe.center,Quaternion.identity,new Vector3(fit,fit,1))*
                Matrix4x4.Translate(new Vector3(-388,-232,0));
            var map=System.Array.Find(frontCatalog.maps,m=>m.id==options.map);
            int seats=map?.teamSize??5;
            string mode=options.trial?"干员试炼":options.training?"自由训练":FixedLineup?"固定阵容":
                options.draft?"禁选对战":options.hexMode?"海克斯":seats==1?"单挑对决":"自由选人";
            const float x=430,w=292;
            var panel=new Rect(x-20,63,w+40,341);
            HallShadow(panel);
            DeployFill(panel,new Color32(12,31,47,235));
            DeployFill(new Rect(panel.x,panel.y,panel.width,3),HallCyan);
            HallSprite(new Rect(x,85,130,38),"Logo");
            SkyText(new Rect(x,137,w,24),mode+"   /   "+MapLabel(options.map)+"   /   "+seats+"v"+seats,14,HallCyan,LeftText);
            SkyText(new Rect(x,169,w-72,39),hero?.LobbyName,25,Color.white,LeftText);
            SkyText(new Rect(x+w-65,169,65,39),TeamName(options.team),15,options.team=="A"?PickBlue:PickRed,RightText);
            for(int i=0;i<2;i++)
            {
                var r=new Rect(x+i*117,223,109,31);
                SpellIcon(new Rect(r.x,r.y,31,31),System.Array.IndexOf(summonerIds,options.summons[i]));
                SkyText(new Rect(r.x+41,r.y,65,31),SpellLabel(options.summons[i]),14,Body,LeftText);
            }
            float progress=Mathf.Clamp01(loadFraction);
            SkyText(new Rect(x,275,w-48,27),loadStage,13,Body,LeftText);
            SkyText(new Rect(x+w-48,275,48,27),Mathf.RoundToInt(100*progress)+"%",14,HallCyan,RightText);
            DeployFill(new Rect(x,310,w,4),Line);
            DeployFill(new Rect(x,310,w*progress,4),HallCyan);
            string hint=TouchInterface?"拖动技能瞄准，移到取消区再松手可取消施法。":
                MouseScheme?"右键点地移动，点敌普攻，按 A 索敌。按 Tab 查看战绩。":"WASD 或右键点地移动，左右键点敌普攻。按 Tab 查看战绩。";
            SkyText(new Rect(x,334,w,26),hint,11,Body,LeftText,false);
            GUI.matrix=prior;
        }
    }
}
