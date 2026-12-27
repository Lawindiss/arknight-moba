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
        GUIStyle terminalTitle,terminalSub,terminalField,terminalInfo,terminalHint;
        GUIStyle terminalWhite,terminalWhiteSmall,terminalNumber;
        GUIStyle terminalPale,terminalLabel,terminalAction,terminalCode;
        int terminalPercent=-1;
        string progressCaption;
        static readonly Color Signal=new Color32(255,218,54,255);
        static readonly Color Cobalt=new Color32(35,81,231,255);
        static readonly Color Muted=new Color32(78,93,110,255);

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
            if(terminalRemember)PlayerPrefs.SetString(terminalKey,terminalAlias);
            else PlayerPrefs.DeleteKey(terminalKey);
            PlayerPrefs.Save();
            terminalEntered=true;
            if(Event.current!=null)GUI.FocusControl(null);
        }

        void ReturnToTerminal()
        {
            if(busy || frontTransition || room!=null || nativeRoom!=null || localView!=null)return;
            terminalEntered=false;
            deploymentSetup=webSetup=smallDossier=false;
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
            if(terminalTitle!=null)return;
            terminalTitle=TerminalText(52,Color.white,true);
            terminalPale=TerminalText(11,PrtsPale);
            terminalLabel=TerminalText(12,Color.white);
            terminalAction=TerminalText(17,PrtsBlack,true);
            terminalCode=TerminalText(10,PrtsCyan,true);
            terminalSub=TerminalText(12,Ink,true);
            terminalInfo=TerminalText(12,Ink);
            terminalHint=TerminalText(11,Muted);
            terminalNumber=TerminalText(13,PrtsCyan,true,TextAnchor.MiddleRight);
            terminalWhite=TerminalText(14,Color.white,true);
            terminalWhiteSmall=TerminalText(10,Color.white,true);
            terminalField=TerminalText(14,Ink,true);
            terminalField.padding=new RectOffset(4,4,1,1);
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

        static void TerminalMark(float x,float y,float side)
        {
            var p=new Vector2(x,y);
            DeployFill(new Rect(x,y,side,side),Ink);
            Vector2 At(float u,float v)=>p+new Vector2(u*side,v*side);
            TerminalLine(At(.16f,.77f),At(.51f,.19f),side*.115f,Color.white);
            TerminalLine(At(.46f,.19f),At(.83f,.77f),side*.115f,Color.white);
            TerminalLine(At(.4f,.72f),At(.59f,.72f),side*.12f,Signal);
        }

        static void TerminalArrow(Vector2 center,Color color,float size)
        {
            var tip=center+Vector2.right*size*.6f;
            TerminalLine(center-new Vector2(size*.35f,size),tip,2,color);
            TerminalLine(center+new Vector2(-size*.35f,size),tip,2,color);
        }

        bool TerminalPrimary(Rect area,string text,bool light=false,bool preview=false)
        {
            bool over=!preview && GUI.enabled && area.Contains(Event.current.mousePosition);
            bool hit=!preview && GUI.Button(area,GUIContent.none,GUIStyle.none);
            if(hit)UiSound(UiCue.Confirm);
            if(Event.current.type!=EventType.Repaint)return hit;
            DeployFill(area,over?Color.white:light?Signal:PrtsCyan);
            float block=Mathf.Min(area.height,area.width*.25f);
            DeployFill(new Rect(area.xMax-block,area.y,block,area.height),new Color(1,1,1,.23f));
            TerminalLine(new Vector2(area.xMax-block-11,area.yMax-1),new Vector2(area.xMax-block+8,area.y+1),
                2,new Color(1,1,1,.38f));
            GUI.Label(new Rect(area.x+13,area.y,area.width-block-10,area.height),text,terminalAction);
            TerminalArrow(new Vector2(area.xMax-block*.5f+(over?2:0),area.center.y),PrtsBlack,5);
            return hit;
        }

        void DrawTerminal(float width,float height,bool preview=false)
        {
            if(width<=0 || height<=0)return;
            float fit=Mathf.Min(1,Mathf.Min(width/314f,height/328f));
            var prior=GUI.matrix;
            if(fit<1)
            {
                GUI.matrix=prior*Matrix4x4.Scale(new Vector3(fit,fit,1));
                width/=fit;height/=fit;
            }
            PrepareTerminalStyles();
            bool login=!preview && frontReady && !frontTransition;
            var screen=new Rect(0,0,width,height);
            DeployFill(screen,Paper);
            if(deploymentCity!=null)GUI.DrawTexture(screen,deploymentCity,ScaleMode.ScaleAndCrop);
            float left=Mathf.Clamp(width*.076f,18,112);
            float w=Mathf.Min(Mathf.Max(258,width*.31f),Mathf.Min(356,width-2*left));
            // Keep the terminal readable over the existing city art at every aspect ratio.
            float edge=Mathf.Min(width,left+w+Mathf.Clamp(width*.035f,12,45));
            var veil=new Color32(14,19,24,245);
            DeployFill(new Rect(0,0,edge,height),veil);
            PrtsShade(new Rect(edge,0,Mathf.Min(width-edge,width*.25f),height),veil,true);
            PrtsShade(new Rect(0,height*.64f,width,height*.36f),new Color32(8,12,15,137));
            float brandY=Mathf.Clamp(height*.069f,10,42);
            TerminalLine(new Vector2(left+3,brandY+23),new Vector2(left+16,brandY+1),7,PrtsCyan);
            TerminalLine(new Vector2(left+14,brandY+23),new Vector2(left+22,brandY+10),6,Color.white);
            TerminalLine(new Vector2(left+25,brandY+23),new Vector2(left+29,brandY+17),5,PrtsCyan);
            GUI.Label(new Rect(left+41,brandY-4,200,20),"PRTS   /   切城",terminalWhite);
            GUI.Label(new Rect(left+41,brandY+12,200,16),"TACTICAL  TERMINAL",terminalCode);

            bool compact=height<402;
            float top=compact?height*.17f:Mathf.Max(59,height*.225f);
            int font=Mathf.RoundToInt(Mathf.Min(w*.215f,Mathf.Min(height*.12f,71)));
            terminalTitle.fontSize=font;
            GUI.Label(new Rect(left-3,top-4,w+15,font*1.36f),"灰烬交汇",terminalTitle);
            float subY=top+font*1.34f;
            DeployFill(new Rect(left,subY+6,28,4),PrtsCyan);
            GUI.Label(new Rect(left+37,subY-3,w-35,21),"A S H    C O N V E R G E N C E",terminalWhiteSmall);

            float y=Mathf.Max(subY+26,height*.505f);
            if(login)
            {
                float fieldH=compact?30:36,buttonH=compact?36:43;
                y=Mathf.Min(y,height-fieldH-buttonH-91);
                var box=new Rect(left,y+21,w,fieldH);
                GUI.Label(new Rect(left,y-1,w,19),"本机登录",terminalWhiteSmall);
                GUI.Label(new Rect(left+65,y-1,w-65,19),"代号也将用于联机房间",terminalPale);
                const string field="ash-terminal-alias";
                bool enter=Event.current.type==EventType.KeyDown &&
                    (Event.current.keyCode==KeyCode.Return || Event.current.keyCode==KeyCode.KeypadEnter) &&
                    string.IsNullOrEmpty(Input.compositionString);
                if(enter){Event.current.Use();UiSound(UiCue.Confirm);}
                DeployFill(box,new Color(1,1,1,.95f));
                DeployFill(new Rect(box.x,box.yMax-1.5f,w,1.5f),GUI.GetNameOfFocusedControl()==field?PrtsCyan:Muted);
                GUI.Label(new Rect(left+11,box.y,47,box.height),"代号",terminalSub);
                DeployFill(new Rect(left+49,box.y+9,1,fieldH-18),Line);
                var input=new Rect(left+56,box.y+1,w-64,fieldH-3);
                GUI.SetNextControlName(field);
                terminalDraft=GUI.TextField(input,terminalDraft,16,terminalField);
                if(terminalDraft.Length==0 && GUI.GetNameOfFocusedControl()!=field)
                    GUI.Label(new Rect(input.x+4,input.y,input.width-5,input.height),"博士",terminalHint);
                var check=new Rect(left,box.yMax+3,w,27);
                if(GUI.Button(check,GUIContent.none,GUIStyle.none)){UiSound(UiCue.Toggle);terminalRemember=!terminalRemember;}
                var square=new Rect(left,check.y+7,13,13);
                DeployFill(square,terminalRemember?Cobalt:PrtsPale);
                if(!terminalRemember)DeployFill(new Rect(left+1,square.y+1,11,11),PrtsGrey);
                else
                {
                    var p=square.center;
                    TerminalLine(p+new Vector2(-4,0),p+new Vector2(-1,3),1.6f,Color.white);
                    TerminalLine(p+new Vector2(-1,3),p+new Vector2(4,-3),1.6f,Color.white);
                }
                GUI.Label(new Rect(left+20,check.y,w-20,27),"记住代号，下次直接进入编成",terminalLabel);
                if(TerminalPrimary(new Rect(left,check.yMax+4,w,buttonH),"进入编成") || enter)EnterTerminal();
            }
            else if(preview)
            {
                TerminalPrimary(new Rect(left,y,w,43),"进入编成",false,true);
                GUI.Label(new Rect(left,y+50,w,22),"在 Unity 中按 Play 运行",terminalLabel);
            }
            else
            {
                int percent=Mathf.Clamp(Mathf.RoundToInt(loadFraction*100),0,100);
                if(terminalPercent!=percent){terminalPercent=percent;progressCaption=percent+"%";}
                GUI.Label(new Rect(left,y,w-48,26),loadFailure==null?loadStage:"载入未完成",terminalWhite);
                GUI.Label(new Rect(left+w-46,y,46,26),progressCaption,terminalNumber);
                DeployFill(new Rect(left,y+33,w,5),Line);
                DeployFill(new Rect(left,y+33,w*percent/100,5),PrtsCyan);
                if(loadFailure!=null)
                {
                    GUI.Label(new Rect(left,y+43,w,22),loadFailure,terminalLabel);
                    if(TerminalPrimary(new Rect(left,y+68,w,36),"重新载入"))StartCoroutine(LoadFrontEnd());
                }
                else GUI.Label(new Rect(left,y+45,w,23),frontTransition?"准备进入战场":"正在准备本机资源",terminalPale);
            }
            if(height>=395)
            {
                float bottom=height-Mathf.Clamp(height*.07f,21,42);
                for(int i=0;i<3;i++)
                    TerminalLine(new Vector2(left+i*6,bottom+4),new Vector2(left+i*6+5,bottom-4),3,PrtsCyan);
                GUI.Label(new Rect(left+27,bottom-10,w,20),"切城   /   战术演习系统",terminalPale);
            }
            if(fit<1)GUI.matrix=prior;
        }
    }
}
