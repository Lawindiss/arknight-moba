using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        const string HallArt="FrontEnd/Hall/";
        static readonly Color HallInk=new Color32(20,36,50,255);
        static readonly Color HallBlue=new Color32(0,156,199,255);
        static readonly Color HallCyan=new Color32(33,220,255,255);
        static readonly Color HallOrange=new Color32(255,104,28,255);
        static readonly Color HallGray=new Color32(82,105,122,255);
        static readonly Color HallLine=new Color32(204,215,222,255);

        // All targets use the same 1600 x 900 design coordinates as the art.
        // Keep the terminal centred while the home controls follow the safe edges.
        readonly struct HallLayout
        {
            public readonly float scale,width,height,side,top;
            public HallLayout(float w,float h)
            {
                scale=Mathf.Min(w/1600,h/820);
                width=w/scale;
                height=h/scale;
                side=(width-1600)*.5f;
                top=(height-900)*.5f;
            }

            public Rect Center(float x,float y,float w,float h)=>new Rect(x+side,y+top,w,h);
            public Rect Profile=>new Rect(width-312,41,260,66);
            public Rect Settings=>new Rect(56,47,55,55);
            public Rect Mail=>new Rect(124,47,55,55);
            public Rect Sound=>new Rect(192,47,55,55);
            public Rect HomeTool(int i)=>new Rect(295+105*i,height-89,102,58);
            public Rect Summary=>new Rect(width-703,top+703,414,58);
            public Rect HomeQuick=>new Rect(width-280,top+703,177,58);
            public Rect ViewArt=>new Rect(56,height-89,90,58);
            public Rect Guide=>new Rect(170,height-89,118,58);
            public Rect Operator=>new Rect(68,height-340,675,145);
            public Rect Portrait(int i)=>new Rect(68+81*i,height-179,i==4?41:71,71);
            public Rect Battle=>new Rect(width-675,top+189,617,208);
            public Rect Loadout=>new Rect(width-691,top+411,308,167);
            public Rect Operators=>new Rect(width-385,top+411,308,167);
            public Rect Shop=>new Rect(width-700,top+591,301,93);
            public Rect Network=>new Rect(width-395,top+591,301,93);
            public Rect Back=>new Rect(0,37,266,70);
            public Rect Mode(int i)=>Center(195-20*i,220+100*i,280,80);
            public Rect Shortcut(int i)=>Center(986+116*i,180,114,60);
            public Rect Roster=>Center(515,200,320,240);
            public Rect Rules=>Center(495,460,320,240);
            public Rect Preview=>Center(855,260,580,440);
            public Rect Launch=>Center(894,604,193,61);
            public Rect Slide(int i)=>Center(1259+29*i,604,29,61);
            public Rect More=>Center(115,732,176,56);
            public Rect Hex=>Center(308,732,175,56);
            public Rect Quick=>Center(497,732,210,56);
        }

        [Serializable] sealed class HallRegion
        {
            public string key;
            public int x,y,w,h;
        }
        [Serializable] sealed class HallSheet { public HallRegion[] regions; }
        readonly Dictionary<string,Rect> hallRegions=new Dictionary<string,Rect>();
        Texture2D hallAtlas,hallCity,hallShade,boardCity;
        string lastAlias,hallAlias;
        float aliasWidth;
        Material hallSurface;
        bool surfaceChecked;
        bool HallEffects()
        {
            if(!surfaceChecked)
            {
                var shader=Resources.Load<Shader>(HallArt+"Surface");
                if(shader!=null && shader.isSupported)
                    hallSurface=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
                surfaceChecked=true;
            }
            return hallSurface!=null;
        }

        void HallSurface(Rect r,Texture texture,Rect uv,int pass)
        {
            Graphics.DrawTexture(r,texture,uv,0,0,0,0,Color.white,hallSurface,pass);
        }


        void HallSprite(Rect r,string key,float sweep=-1)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(hallAtlas==null)
            {
                hallAtlas=Resources.Load<Texture2D>(HallArt+"Controls");
                var sheet=JsonUtility.FromJson<HallSheet>(Resources.Load<TextAsset>(HallArt+"Regions").text);
                float w=hallAtlas.width,h=hallAtlas.height;
                foreach(var item in sheet.regions)
                    hallRegions[item.key]=new Rect(item.x/w,1-(item.y+item.h)/h,item.w/w,item.h/h);
            }
            var uv=hallRegions[key];
            if(sweep>=0 && HallEffects())
            {
                hallSurface.SetVector("_Region",new Vector4(uv.x,uv.y,uv.width,uv.height));
                hallSurface.SetFloat("_Sweep",sweep*1.8f-.47f);
                HallSurface(r,hallAtlas,uv,2);
            }
            else GUI.DrawTextureWithTexCoords(r,hallAtlas,uv);
        }

        bool HallHit(Rect r)
        {
            if(!GUI.Button(r,GUIContent.none,GUIStyle.none))return false;
            UiSound();
            return true;
        }

        void HallShadow(Rect r,float depth=1)
        {
            if(Event.current.type!=EventType.Repaint)return;
            r.y+=7*depth;
            if(!HallEffects()){DeployFill(r,Opacity(HallInk,.12f));return;}
            float blur=24*depth;
            var area=InsetBox(r,-blur);
            hallSurface.SetVector("_Size",new Vector4(area.width,area.height,blur,0));
            HallSurface(area,Texture2D.whiteTexture,new Rect(0,0,1,1),1);
        }

        // Shear the plate only. Labels and hit targets stay in screen coordinates.
        void HallPlate(Rect r,float lean,Color color)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var before=GUI.matrix;
            var slope=Matrix4x4.identity;
            slope.m01=-lean;
            slope.m03=r.center.y*lean;
            GUI.matrix=before*slope;
            DeployFill(r,color);
            GUI.matrix=before;
        }

        bool HallButton(Rect r,string label,Color background,Color foreground,int size=21)
        {
            bool hit=HallHit(r);
            if(Event.current.type!=EventType.Repaint)return hit;
            if(SkyOver(r))background=Color.Lerp(background,Color.white,.15f);
            DeployFill(r,background);
            SkyText(r,label,size,foreground);
            return hit;
        }

        void HallProfileLink(HallLayout ui,bool dark)
        {
            var r=ui.Profile;
            if(HallHit(r)){Navigate(HallPage.Profile);return;}
            if(Event.current.type!=EventType.Repaint)return;
            if(lastAlias!=TerminalAlias || hallAlias==null)
            {
                lastAlias=hallAlias=TerminalAlias??"博士";
                var style=TerminalText(23,Color.white,true);
                var label=new GUIContent(hallAlias);
                int end=hallAlias.Length;
                while(end>0 && style.CalcSize(label).x>r.width-109)
                {
                    if(char.IsLowSurrogate(lastAlias[--end]) && end>0)end--;
                    label.text=hallAlias=lastAlias.Substring(0,end)+"…";
                }
                aliasWidth=style.CalcSize(label).x;
            }
            r.xMin=r.xMax-Mathf.Clamp(119+aliasWidth,202,260);
            var rim=new Rect(r.x+5,r.y+5,57,57);
            DeployFill(rim,SkyOver(r)?HallCyan:Color.white);
            var hero=RosterHero(AvatarId);
            var icon=hero==null?null:PortraitOf(hero);
            if(icon!=null)GUI.DrawTexture(InsetBox(rim,1.5f),icon,ScaleMode.ScaleAndCrop);
            float x=r.x+76;
            var ink=dark?HallInk:Color.white;
            SkyText(new Rect(x,r.y+3,r.width-100,32),hallAlias,23,ink,LeftText,shadow:!dark);
            DeployFill(new Rect(x,r.y+43,8,8),dark?new Color32(0,153,113,255):new Color32(103,247,189,255));
            SkyText(new Rect(x+14,r.y+33,150,28),"本机",16,ink,LeftText,false,!dark);
            float a=r.xMax-13,b=r.center.y;
            TerminalLine(new Vector2(a-6,b-2),new Vector2(a,b+4),1.6f,ink);
            TerminalLine(new Vector2(a,b+4),new Vector2(a+6,b-2),1.6f,ink);
        }

        void DrawHallScreen(float width,float height)
        {
            if(MenuEscape() && !busy && !trialPrompt)
            {
                Event.current.Use();
                if(!string.IsNullOrEmpty(GUI.GetNameOfFocusedControl()))GUI.FocusControl(null);
                else if(hallDialog!=HallDialog.None)CloseHallDialog();
                else if(hallPage==HallPage.Equipment)EquipmentBack();
                else if(hallHidden)hallHidden=false;
                else if(hallPage!=HallPage.Home)PreviousPage();
                return;
            }
            var ui=new HallLayout(width,height);
            var before=GUI.matrix;
            bool enabled=GUI.enabled;
            GUI.matrix=before*Matrix4x4.Scale(new Vector3(ui.scale,ui.scale,1));
#if UNITY_STANDALONE_WIN
            ProjectHallSmokePointer(ui.scale,Vector2.zero);
#endif
            try
            {
                bool modal=hallDialog!=HallDialog.None;
                if(!modal || Event.current.type==EventType.Repaint)
                {
                    GUI.enabled=enabled && !modal;
                    if(hallPage==HallPage.Home)DrawHall(ui);
                    else if(hallPage==HallPage.Equipment)DrawEquipment(ui);
                    else DrawBattleTerminal(ui);
                }
                GUI.enabled=enabled;
                if(modal)DrawHallDialog(ui);
            }
            finally { GUI.matrix=before;GUI.enabled=enabled; }
        }
    }
}
