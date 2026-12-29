#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color night35=new Color32(14,16,19,255),paper35=new Color32(245,242,233,255),
            pale35=new Color32(188,193,198,255),red35=new Color32(237,64,49,255),
            yellow35=new Color32(255,198,90,255),dark35=new Color32(39,44,50,255);
        TrialAtlas35 atlas35;
        Texture2D header35;
        bool selecting35,duke35;
        int focus35;
        int[] picks35;
        readonly bool[] alt35=new bool[2];
        string note35="";
        readonly Dictionary<int,GUIStyle> text35=new Dictionary<int,GUIStyle>();
        GUIStyle Type35(int size,bool heavy,TextAnchor align,bool wrap)
        {
            int key=size*100+(int)align+(heavy?10:0)+(wrap?20:0);
            if(!text35.TryGetValue(key,out var style))
            {
                style=new GUIStyle(GUI.skin.label){font=interfaceFont,fontSize=size,fontStyle=heavy?FontStyle.Bold:FontStyle.Normal,
                    alignment=align,richText=false,wordWrap=wrap,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
                text35.Add(key,style);
            }
            return style;
        }
        void Word35(Rect box,string text,int size,Color color,bool heavy=false,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false)
        {
            var style=Type35(size,heavy,align,wrap);style.normal.textColor=color;
            GUI.Label(box,text??"",style);
        }
        bool Key35(Rect rect,string title,Color bg,Color ink,int size=19,UiCue cue=UiCue.Toggle)
        {
            bool hover=GUI.enabled&&rect.Contains(Event.current.mousePosition);
            DeployFill(rect,hover?Color.Lerp(bg,Color.white,.16f):bg);
            Word35(rect,title,size,ink,true,TextAnchor.MiddleCenter);
            if(!GUI.Button(rect,GUIContent.none,GUIStyle.none))return false;
            UiSound(cue);return true;
        }
        void OpenContracts35(bool duke)
        {
            if(selecting35||frontTransition||deployment!=null||battlefield!=null||room!=null||nativeRoom!=null)return;
            string problem=TrialProgress29.EntryError(options.hero,duke,PlayerPrefs.GetInt(TrialProgress29.Regent)==1,PlayerPrefs.GetInt(TrialProgress29.Duke)==1);
            if(problem!=null){notice=problem;return;}
            try
            {
                atlas35??=TrialAtlas35.Load();
                header35=TrialAtlas35.Read(duke?"DHD.jpg":"THD.jpg");
                duke35=duke;picks35=new int[12];focus35=duke?4:0;alt35[0]=alt35[1]=false;
                note35="";selecting35=true;options.trialCode35=null;
            }
            catch(Exception e)
            {
                Debug.LogWarning("CC35 selector: "+e.Message);
                CloseSelector35();notice="合约素材不完整，已保留原试炼入口";
                options.scrim=null;options.trialCode35=null;LaunchDeployment(true,duke:duke);
            }
        }
        void CloseSelector35()
        {
            selecting35=false;if(header35!=null)Destroy(header35);header35=null;
        }
        void StartTrial35()
        {
            if(!selecting35)return;
            string reason=TrialProgress29.EntryError(options.hero,duke35,PlayerPrefs.GetInt(TrialProgress29.Regent)==1,PlayerPrefs.GetInt(TrialProgress29.Duke)==1);
            if(reason!=null){note35=reason;return;}
            var code=Contract35.Code(duke35,picks35);
            CloseSelector35();options.scrim=null;options.trialCode35=code;
            LaunchDeployment(true,duke:duke35);
            if(!frontTransition)options.trialCode35=null;
        }
        void Apply35(string code,bool paste=false)
        {
            if(!Contract35.Try(code,duke35,out var v)){note35="合约码无效或不属于本次行动";return;}
            picks35=v;alt35[0]=v[10]<0;alt35[1]=v[11]<0;
            focus35=Mathf.Max(0,Array.FindIndex(v,x=>x!=0));note35=paste?"已读取合约码":"";
        }
        void Slot35(TrialBook35 book,int slot,Rect box)
        {
            var ev=Event.current;int value=picks35[slot],grade=Math.Abs(value);
            if(box.Contains(ev.mousePosition))focus35=slot;
            bool alt=slot>=10&&alt35[slot-10];
            Clause35 item=book.Get(slot,alt?-1:1);
            var color=value!=0?grade==3?yellow35:red35:pale35;
            float x=box.x,y=box.y;
            DeployFill(box,value!=0?new Color32(48,34,35,255):new Color32(27,31,36,255));
            if(focus35==slot)DeployFill(box,new Color(1,1,1,.052f));
            DeployFill(new Rect(x,y,4,box.height),focus35==slot?paper35:value!=0?color:dark35);
            string icon=book.id+slot+"_"+(alt&&grade==0?-1:value);
            var old=GUI.color;if(alt&&grade==0)GUI.color=new Color(.62f,.62f,.62f,.65f);
            atlas35.Icon(icon,new Rect(x+13,y+16,62,71));GUI.color=old;
            Word35(new Rect(x+86,y+10,234,37),item.label,22,paper35,true);
            Word35(new Rect(x+87,y+54,102,30),item.id+"   /   "+(grade==0?"未签":new[]{"","I","II","III"}[grade]),16,color,true);
            if(slot>=10)
            {
                if(Key35(new Rect(x+179,y+52,51,35),alt?"B ⇄":"A ⇄",dark35,yellow35,16))
                {alt35[slot-10]=!alt;picks35[slot]=-value;focus35=slot;note35="";}
            }
            else Word35(new Rect(x+178,y+54,54,30),grade==0?"":"+"+grade,18,color,true);
            float w=55;
            for(int n=0;n<=item.levels.Length;n++)
            {
                bool selected=n==grade;
                if(Key35(new Rect(x+243+n*w,y+28,w-5,48),n==0?"—":n.ToString(),
                    !selected?dark35:n==0?new Color32(87,92,98,255):red35,!selected?pale35:paper35,22))
                {picks35[slot]=n*(alt?-1:1);focus35=slot;note35="";}
            }
        }
        void Canvas35(Action draw)
        {
            var matrix=GUI.matrix;var tint=GUI.color;var enabled=GUI.enabled;
            try
            {
                GUI.color=Color.white;GUI.enabled=true;GUI.matrix=Matrix4x4.identity;
                DeployFill(new Rect(0,0,Screen.width,Screen.height),night35);
                float k=Mathf.Min(Screen.width/1600f,Screen.height/900f);
                GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*k)*.5f,(Screen.height-900*k)*.5f,0),Quaternion.identity,new Vector3(k,k,1));
                draw();
            }
            finally{GUI.matrix=matrix;GUI.enabled=enabled;GUI.color=tint;}
        }
        void DrawContracts35()
        {
            var e=Event.current;
            if(e.type==EventType.KeyDown&&e.keyCode==KeyCode.Escape){e.Use();UiSound(UiCue.Back);CloseSelector35();return;}
            var b=atlas35.trials[duke35?1:0];
            int grade=Contract35.Sum(picks35);
            string code=Contract35.Code(duke35,picks35);
            GUI.DrawTextureWithTexCoords(new Rect(0,0,1600,181),header35,new Rect(0,.46f,1,.20111f));
            DeployFill(new Rect(0,0,1600,181),new Color(0,0,0,.32f));
            DeployFill(new Rect(55,37,7,103),red35);
            Word35(new Rect(83,32,706,28),"危机合约     /     "+b.en+"      ·      "+b.stage,19,pale35,true);
            Word35(new Rect(78,61,345,85),b.title,59,paper35,true);
            Word35(new Rect(361,94,485,48),b.boss+"的试炼",23,paper35,true);
            DeployFill(new Rect(1252,0,294,181),new Color(.035f,.04f,.05f,.89f));
            Word35(new Rect(1271,15,130,142),grade.ToString(),92,grade==35?yellow35:paper35,true,TextAnchor.MiddleCenter);
            Word35(new Rect(1416,57,125,34),"危机等级",23,paper35,true);
            Word35(new Rect(1417,94,120,28),"RISK    /    35",15,pale35,true);
            for(int i=0;i<35;i++)DeployFill(new Rect(1254+i*8.33f,165,6,5),i<grade?grade==35?yellow35:red35:dark35);
            Word35(new Rect(56,188,131,48),"快速选约",20,pale35,true);
            for(int i=0;i<5;i++)
            {
                var text=i==0?"原试炼":new[]{"","08","18","26","35"}[i];
                var preset=i==0?"CC35-"+b.id+"-000000000000":b.presets[i-1];
                if(Key35(new Rect(172+i*106,194,99,39),text,preset==code?paper35:dark35,preset==code?night35:paper35))
                    Apply35(preset);
            }
            Word35(new Rect(734,189,808,46),"每项只取一档，A / B 可切换分支。通关后按已签档位合计得分。",19,pale35,false,TextAnchor.MiddleRight);
            for(int g=0;g<3;g++)
            {
                float x=55+505*g;
                DeployFill(new Rect(x,250,480,2),g==0?pale35:g==1?red35:yellow35);
                Word35(new Rect(x,251,319,47),"0"+(g+1)+"     "+(g==0?"通用合约":g==1?"首领强化":b.group),22,paper35,true);
                Word35(new Rect(x+350,250,119,49),"+"+Contract35.Sum(picks35,g*4,4),24,yellow35,true,TextAnchor.MiddleRight);
                for(int j=0;j<4;j++)Slot35(b,4*g+j,new Rect(x,301+j*105,480,99));
            }
            var sel=b.Get(focus35,focus35>=10&&alt35[focus35-10]?-1:1);
            int lv=Math.Abs(picks35[focus35]);
            Word35(new Rect(56,724,247,44),sel.label+"  /  "+(lv==0?"预览 I":new[]{"","I","II","III"}[lv]),20,yellow35,true);
            Word35(new Rect(306,716,1239,56),sel.levels[Math.Max(0,lv-1)],20,paper35,false,TextAnchor.MiddleLeft,true);
            Word35(new Rect(56,769,1490,42),sel.rule,17,pale35,false,TextAnchor.UpperLeft,true);
            DeployFill(new Rect(55,815,1490,1),new Color32(87,91,96,255));
            if(Key35(new Rect(55,830,146,54),"返回",dark35,paper35,21,UiCue.Back)){CloseSelector35();return;}
            Word35(new Rect(228,831,291,52),code,19,paper35,true);
            if(Key35(new Rect(531,836,120,42),"复制",dark35,paper35,18))
            {GUIUtility.systemCopyBuffer=code;note35="已复制合约码";}
            if(Key35(new Rect(662,836,120,42),"粘贴",dark35,paper35,18))
                Apply35((GUIUtility.systemCopyBuffer??"").Trim().ToUpperInvariant(),true);
            Word35(new Rect(805,828,419,58),string.IsNullOrEmpty(note35)?"出战干员   /   "+(BattleHero(options.hero)?.name??options.hero):note35,19,pale35,true);
            if(Key35(new Rect(1252,828,293,59),grade==0?"开始原试炼   ›":"签订合约并出战   ›",red35,paper35,23,UiCue.Confirm))
                StartTrial35();
        }
    }
}
#endif
