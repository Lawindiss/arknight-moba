#if UNITY_STANDALONE_WIN
using System;
using UnityEngine;

namespace AshLan
{
    // This choice is intentionally absent from MatchOptions, prefs, draft packets and replay IDs.
    public sealed partial class LanClient
    {
        bool standardRequested92;
        bool CanSelectStandard92 => Sanctuary92.Review && !webSetup && !connected &&
            string.IsNullOrEmpty(token) && room==null && nativeRoom==null && playingReplay==null &&
            localView==null && options!=null && !options.training && (options.seats==null || options.seats.Length==0);

        bool TakeStandard92(bool fromDraft)
        {
            bool selected=standardRequested92 && CanSelectStandard92 && !options.trial &&
                !options.dukeTrial && options.map==Sanctuary92.Id;
            // Offline BP enters twice. The first call creates seats, the second actually begins the game.
            standardRequested92=selected && options.draft && !fromDraft;
            return selected && !standardRequested92;
        }

        void DrawSanctuary92(Rect row)
        {
            const float gap=3;
            float width=(row.width-gap)*.5f;
            for(int i=0;i<2;i++)
            {
                bool standard=i==1;
                var rect=new Rect(row.x+i*(width+gap),row.y,width,row.height);
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none))
                {
                    options.map=Sanctuary92.Id;
                    standardRequested92=standard;
                    notice="";
                    UiSound(UiCue.Select);
                }
                if(Event.current.type!=EventType.Repaint)continue;
                bool active=options.map==Sanctuary92.Id && standardRequested92==standard;
                string textureKey=standard?Sanctuary92.Root+"Chart":"Relief/Tideworks/Minimap";
                if(!mapThumbnails.TryGetValue(textureKey,out var texture))
                    mapThumbnails[textureKey]=texture=Resources.Load<Texture2D>(textureKey);
                DeployFill(rect,PrtsBlack);
                if(texture!=null)
                {
                    GUI.DrawTexture(rect,texture,ScaleMode.ScaleAndCrop);
                    PrtsShade(rect,PrtsBlack,true);
                    DeployFill(rect,new Color(0,0,0,.37f));
                }
                if(active || rect.Contains(Event.current.mousePosition))PrtsFrame(rect,active?PrtsCyan:Card,1.6f);
                if(active)DeployFill(new Rect(rect.x,rect.y,3,rect.height),PrtsCyan);
                string tag=standard?(width>=82?"单机  /  审核":"审核"):(width>=82?"5V5  /  默认":"5V5");
                string label=(width>=94?"圣堂 · ":"")+(standard?"标准":"扩展");
                GUI.Label(new Rect(rect.x+7,rect.y+1,width-9,rect.height*.43f),tag,prSub);
                GUI.Label(new Rect(rect.x+7,rect.y+rect.height*.4f,width-9,rect.height*.56f),label,prName);
            }
        }
    }
}
#endif
