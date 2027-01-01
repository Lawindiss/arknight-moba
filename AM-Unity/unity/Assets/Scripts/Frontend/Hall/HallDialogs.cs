using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        enum HallDialog { None, Network, Custom, News }
        static readonly string[] HallDialogTitles={"","联机组队","自定义房间","终端公告"};
        HallDialog hallDialog;

        GUIStyle hallInput;
        string HallTextField(Rect r,string value,string field,int length=256)
        {
            if(hallInput==null)
            {
                hallInput=TerminalText(20,HallInk);
                hallInput.padding=new RectOffset(14,14,0,0);
            }
            DeployFill(r,Color.white);
            Glass(r,GUI.GetNameOfFocusedControl()==field?HallBlue:HallLine,0,2);
            GUI.SetNextControlName(field);
            return GUI.TextField(r,value,length,hallInput);
        }

        void OpenHallDialog(HallDialog page)
        {
            GUI.FocusControl(null);
            notice="";
            hallDialog=page;
            switch(page)
            {
                case HallDialog.Network:
                    SetConnectionTab(0);
                    hallRoomMode=options.draft?1:options.map=="prts-duel149h"?2:0;
                    break;
                case HallDialog.Custom:
                    customMapIndex=Mathf.Max(0,Array.FindIndex(frontCatalog.maps,x=>x.id==options.map));
                    customDraft=options.draft;
                    break;
                case HallDialog.News:
                    PlayerPrefs.SetString(HallPref("news"),Application.version);
                    PlayerPrefs.Save();
                    break;
            }
        }

        void CloseHallDialog()
        {
            if(hallDialog==HallDialog.None)return;
            if(hallDialog==HallDialog.Network)webSetup=internetSetup=lanSetup=false;
            if(Event.current!=null)GUI.FocusControl(null);
            hallDialog=HallDialog.None;
            notice="";
        }

        void DrawHallDialog(HallLayout ui)
        {
            var all=new Rect(0,0,ui.width,ui.height);
            DeployFill(all,new Color32(5,17,31,209));
            float height=hallDialog==HallDialog.News?410:620;
            var box=new Rect(all.center.x-454,all.center.y-height*.5f,908,height);
            if(Event.current.type==EventType.MouseDown && !box.Contains(Event.current.mousePosition))
            {
                Event.current.Use();
                CloseHallDialog();
                return;
            }
            HallShadow(box,2);
            var before=GUI.matrix;
            GUI.matrix=before*Matrix4x4.Translate(box.position);
#if UNITY_STANDALONE_WIN
            ProjectHallSmokePointer(ui.scale,box.position);
#endif
            try
            {
                DeployFill(new Rect(0,0,908,height),new Color32(237,241,243,255));
                DeployFill(new Rect(0,0,908,86),HallInk);
                DeployFill(new Rect(0,0,7,86),HallCyan);
                SkyText(new Rect(43,0,730,86),HallDialogTitles[(int)hallDialog],31,Color.white,LeftText);
                var close=new Rect(812,0,96,86);
                DrawMark(SkySquare(close.center,30),Mark.Close,SkyOver(close)?HallCyan:Color.white);
                if(HallHit(close)){CloseHallDialog();return;}
                switch(hallDialog)
                {
                    case HallDialog.Network:DrawHallNetwork();break;
                    case HallDialog.Custom:DrawHallCustom();break;
                    case HallDialog.News:
                        SkyText(new Rect(45,112,820,54),"联机组队",26,HallInk,LeftText);
                        SkyText(new Rect(45,165,820,54),"进入对战终端，选择公网房间、局域网或网页互通。",22,HallGray,LeftText,false);
                        SkyText(new Rect(45,223,820,42),"客户端版本   "+Application.version,18,HallGray,LeftText,false);
                        if(HallButton(new Rect(460,307,403,64),"前往对战终端",HallBlue,Color.white))Navigate(HallPage.Terminal);
                        break;
                }
            }
            finally {GUI.matrix=before;}
        }

        bool HallChip(Rect r,string text,bool on=false)
        {
            return HallButton(r,text,on?new Color32(20,76,97,255):HallLine,on?Color.white:HallInk,18);
        }

    }
}
