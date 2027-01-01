using System.Text;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // This is a local display name. Room credentials are issued only
        // after creating or joining a room, exactly as in the web client.
        string terminalKey="ash.terminal.quickAlias.v1";
        string terminalDraft="", terminalAlias;
        bool terminalEntered, terminalRemember, terminalInitialized;
        string TerminalAlias => terminalAlias;
        GUIStyle terminalSub,terminalField,terminalInfo,terminalCaption,terminalHint;
        GUIStyle terminalWhite,terminalWhiteSmall,terminalCenter;
        int terminalPercent=-1;
        string progressCaption;
        static readonly Color Signal=new Color32(255,208,82,255);
        static readonly Color Cobalt=new Color32(33,113,172,255);
        static readonly Color Muted=new Color32(169,182,193,255);
        Texture2D horizontalFade,verticalFade;

        // White alpha ramps let the same compact textures shade both the menus
        // and portraits. They are allocated once, including on mobile.
        void Fade(Rect area,Color tint,bool vertical=false,bool reverse=false)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var texture=vertical?verticalFade:horizontalFade;
            if(texture==null)
            {
                const int samples=128;
                texture=new Texture2D(vertical?1:samples,vertical?samples:1,TextureFormat.RGBA32,false)
                    {wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
                for(int i=0;i<samples;i++)
                {
                    float a=Mathf.SmoothStep(1,0,(float)i/(samples-1));
                    texture.SetPixel(vertical?0:i,vertical?i:0,new Color(1,1,1,a));
                }
                texture.Apply(false,true);
                if(vertical)verticalFade=texture;else horizontalFade=texture;
            }
            if(!reverse)GUI.DrawTexture(area,texture,ScaleMode.StretchToFill,true,0,tint,0,0);
            else
            {
                var prior=GUI.color;
                GUI.color=tint;
                GUI.DrawTextureWithTexCoords(area,texture,vertical?new Rect(0,1,1,-1):new Rect(1,0,-1,1));
                GUI.color=prior;
            }
        }

#if UNITY_EDITOR
        internal void ReleasePreviewFades()
        {
            if(horizontalFade!=null)DestroyImmediate(horizontalFade);
            if(verticalFade!=null)DestroyImmediate(verticalFade);
            ReleaseMarks();
        }
#endif

        void CityBackdrop(Rect screen)
        {
            if(Event.current.type!=EventType.Repaint)return;
            DeployFill(screen,Ink);
            Fade(screen,new Color32(68,77,86,158),true,true);
            var wedge=new Rect(screen.width*.4f,0,screen.width*.6f,screen.height);
            SlopedFill(wedge,screen.width*.21f,new Color32(10,14,16,84));
        }

        internal static string CleanAlias(string raw)
        {
            if(string.IsNullOrWhiteSpace(raw))return "";
            var text=new StringBuilder(16);
            for(int i=0;i<raw.Length && text.Length<16;i++)
            {
                char c=raw[i];
                if(c=='<' || c=='>' || char.IsControl(c) || char.IsLowSurrogate(c))continue;
                if(char.IsHighSurrogate(c))
                {
                    if(i+1>=raw.Length || !char.IsLowSurrogate(raw[i+1]))continue;
                    if(text.Length>14)break;
                    text.Append(c);
                    c=raw[++i];
                }
                text.Append(c);
            }
            return text.ToString().Trim();
        }

        void RestoreTerminal()
        {
            if(terminalInitialized)return;
            terminalInitialized=true;
            terminalDraft=CleanAlias(PlayerPrefs.GetString(terminalKey,""));
            terminalRemember=terminalEntered=terminalDraft.Length>0;
            terminalAlias=terminalEntered?terminalDraft:null;
        }

        void EnterTerminal()
        {
            var alias=CleanAlias(terminalDraft);
            terminalAlias=alias.Length==0?"博士":alias;
            terminalDraft=terminalAlias;
            PersistAlias();
            terminalEntered=true;
            ResetHall();
            if(Event.current!=null)GUI.FocusControl(null);
        }

        void ReturnToTerminal()
        {
            if(busy || frontTransition || room!=null || nativeRoom!=null || localView!=null)return;
            terminalEntered=false;
            ResetHall();
            ResetLobby();
            options.scrim=null;
            notice="";
            ResetRosterBrowser();
            if(Event.current!=null)GUI.FocusControl(null);
        }

        static GUIStyle TerminalText(int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            var style=DeployStyle(size,color,bold);
            style.alignment=anchor;
            style.wordWrap=false;
            style.richText=false;
            style.hover.textColor=style.active.textColor=style.focused.textColor=color;
            return style;
        }

        void PrepareTerminalStyles()
        {
            if(terminalField!=null)return;
            terminalSub=TerminalText(12,Body,true);
            terminalInfo=TerminalText(12,Body);
            terminalCaption=TerminalText(10,Muted);
            terminalHint=TerminalText(11,Muted);
            terminalWhite=TerminalText(14,Color.white,true);
            terminalWhiteSmall=TerminalText(10,Body,true);
            terminalCenter=TerminalText(12,Signal,true,TextAnchor.MiddleCenter);
            terminalField=TerminalText(14,HallInk,true);
            terminalField.padding=new RectOffset(11,35,1,1);
        }

        static void TerminalLine(Vector2 from,Vector2 to,float size,Color color)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var delta=to-from;
            var before=GUI.matrix;
            GUI.matrix=before*Matrix4x4.TRS(from,
                Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg),Vector3.one);
            DeployFill(new Rect(0,-size*.5f,delta.magnitude,size),color);
            GUI.matrix=before;
        }

        void TerminalArrow(Vector2 center,Color color,float size)
        {
            DrawMark(SkySquare(center,size*2.1f),Mark.Chevron,color);
        }

        void DrawTerminal(float width,float height,bool preview=false)
        {
            PrepareTerminalStyles();
            bool login=!preview && frontReady && !frontTransition;
            var screen=new Rect(0,0,width,height);
            DrawPoster(screen,titlePortrait);
            var safe=MobileSafe(screen);
            float fit=Mathf.Min(safe.width/635,safe.height/423,1.6f);
            if(fit<=0)return;
            var prior=GUI.matrix;
            GUI.matrix=prior*Matrix4x4.TRS(safe.position,Quaternion.identity,new Vector3(fit,fit,1));
            width=safe.width/fit;
            height=safe.height/fit;
#if UNITY_STANDALONE_WIN
            PumpLobbySmokeInput();
#endif
            float w=Mathf.Clamp(width*.345f,236,334);
            float center=width*.763f;
            float left=center-w*.5f;
            float y=height*.5f-174;
            bool deploying=frontTransition && frontCatalog!=null;
            float logo=Mathf.Min(w,232);
            HallSprite(new Rect(left,y+28,logo,logo*.29f),"Logo");
            var surface=new Rect(left-17,y+123,w+34,login?226:199);
            HallShadow(surface);
            DeployFill(surface,new Color32(11,31,48,236));
            DeployFill(new Rect(surface.x,surface.y,surface.width,3),HallCyan);
            if(login)
            {
                const string field="ash-terminal-alias";
                bool enter=Event.current.type==EventType.KeyDown &&
                    (Event.current.keyCode==KeyCode.Return || Event.current.keyCode==KeyCode.KeypadEnter) &&
                    string.IsNullOrEmpty(Input.compositionString);
                if(enter)Event.current.Use();
                var caption=new Rect(left,y+144,w,28);
                SkyText(caption,"本机登录",17,Ivory,LeftText);
                SkyText(caption,"LOCAL PROFILE",11,Body,RightText,false);
                var box=new Rect(left,y+180,w,44);
                bool focused=GUI.GetNameOfFocusedControl()==field;
                DeployFill(box,Color.white);
                DeployFill(new Rect(left,box.yMax-2,w,2),focused?HallCyan:SkyOver(box)?Frost:Line);
                GUI.SetNextControlName(field);
                terminalDraft=GUI.TextField(box,terminalDraft,16,terminalField);
                if(terminalDraft.Length==0 && !focused)
                    SkyText(new Rect(left+11,box.y,w-46,box.height),"输入代号，留空使用「博士」",13,HallGray,LeftText,false);
                DrawMark(SkySquare(new Vector2(box.xMax-19,box.center.y),16),Mark.Edit,focused?HallBlue:HallGray);
                var check=new Rect(left,y+229,w,39);
                if(GUI.Button(check,GUIContent.none,GUIStyle.none))terminalRemember=!terminalRemember;
                var square=new Rect(left,check.center.y-8,16,16);
                if(terminalRemember)
                {
                    DeployFill(square,HallCyan);
                    DrawMark(InsetBox(square,1),Mark.Check,Ink);
                }
                else Glass(square,SkyOver(check)?HallCyan:Muted,1,1.4f);
                SkyText(new Rect(left+24,check.y,w-24,check.height),"在本机记住代号，下次直接进入",12,Body,LeftText,false);
                if(HallButton(new Rect(left,y+282,w,48),"进入大厅    ›",HallOrange,Color.white,19) || enter)EnterTerminal();
            }
            else if(preview)
            {
                DeployFill(new Rect(left,y+216,w,47),HallOrange);
                SkyText(new Rect(left,y+216,w,47),"进入大厅    ›",19,Color.white);
                SkyText(new Rect(left,y+273,w,25),"在 Unity 中按 Play 运行",12,Body,bold:false);
            }
            else
            {
                y+=176;
                int percent=Mathf.Clamp(Mathf.RoundToInt(loadFraction*100),0,100);
                if(terminalPercent!=percent){terminalPercent=percent;progressCaption=percent+"%";}
                SkyText(new Rect(left,y,w-48,26),loadFailure==null?loadStage:"载入未完成",14,Ivory,LeftText);
                SkyText(new Rect(left+w-46,y,46,26),progressCaption,14,HallCyan,RightText);
                DeployFill(new Rect(left,y+38,w,3),Line);
                DeployFill(new Rect(left,y+38,w*percent/100,3),HallCyan);
                if(loadFailure!=null)
                {
                    SkyText(new Rect(left,y+52,w,22),loadFailure,12,BattleRed);
                    if(HallButton(new Rect(left,y+84,w,36),"重新载入",HallOrange,Color.white,16))StartCoroutine(LoadFrontEnd());
                }
                else SkyText(new Rect(left,y+54,w,25),deploying?"准备进入战场":"正在准备本机资源",12,Body,bold:false);
            }
            GUI.matrix=prior;
        }
    }
}
