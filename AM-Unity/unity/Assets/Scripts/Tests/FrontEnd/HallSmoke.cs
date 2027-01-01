#if UNITY_STANDALONE_WIN
using System.Collections;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        HallLayout SmokeHallLayout()
        {
            float w=Screen.width/InterfaceScale,h=Screen.height/InterfaceScale;
            float fit=Mathf.Min(1,w/774,h/457);
            return new HallLayout(w/fit,h/fit);
        }

        // IMGUI re-reads the OS pointer when its matrix or clip group changes.
        // Only the scripted player has an injected pointer to reproject.
        Vector2? hallSmokeHover;
        void ProjectHallSmokePointer(float scale,Vector2 origin)
        {
            if(lobbyFolder==null)return;
            if(Event.current.isMouse)Event.current.mousePosition=tapPosition/scale-origin;
            else if(Event.current.type==EventType.Repaint)
                Event.current.mousePosition=(hallSmokeHover??new Vector2(-1,-1))-origin;
        }

        IEnumerator HallClick(Rect area)
        {
            var ui=SmokeHallLayout();
            return LobbyTap(area.center.x*ui.scale,area.center.y*ui.scale);
        }

        IEnumerator DialogClick(float x,float y,float height=620)
        {
            var ui=SmokeHallLayout();
            return LobbyTap((ui.width*.5f-454+x)*ui.scale,((ui.height-height)*.5f+y)*ui.scale);
        }

        IEnumerator LobbyClick(Rect area)=>LobbyTap(area.center.x,area.center.y);

        // A real second client can join this smoke host via a local device
        // bridge. Never bind the unattended host to the LAN or a public relay.
        IEnumerator VerifyDeviceRoom()
        {
            yield return LobbyWait(()=>!initialSelection,"device host setup");
            SetConnectionTab(1);
            options.team="A";
            options.hero="chen";
            options.map="sanctuary-forest-185";
            options.training=options.draft=options.record=false;
            LobbyCheck(EnsureLocalEngine(),"device host engine");
            OpenRoom(true,loopbackOnly:true,loopbackPort:0);
            LobbyCheck(nativeRoom?.Host==true,"device host room");
            localAddresses=new[]{"127.0.0.1"};
            var host=nativeRoom;
            bool departed=false,moved=false;
            float disconnectedAt=0;
            host.Received+=message=>
            {
                if(moved || message.type!="order" || message.order?.type!="move" ||
                    (message.order.x==0 && message.order.z==0))return;
                moved=true;
                Debug.Log("DEVICE_ROOM_GUEST_MOVED");
            };
            host.LostSeat+=_=>{departed=true;disconnectedAt=Time.realtimeSinceStartup;};
            host.RestoredSeat+=_=>{departed=false;moved=false;};
            Debug.Log("DEVICE_ROOM_PORT "+host.RoomPort);
            try
            {
                yield return LobbyWait(()=>host.Seats.Length==2,"device guest joined",150);
                yield return LobbyShot("01-guest");
                yield return LobbyWait(()=>host.CanStart,"device guest ready",120);
                StartLobbyBattle();
                yield return LobbyWait(()=>host.Playing && localView?.time>1,"device battle",60);
                LobbyCheck(localView.roster.Length==10,"device 5v5 roster");
                yield return LobbyShot("02-battle");
                // A stalled guest may briefly reconnect during deployment.
                // Require a real joystick input and allow that recovery before
                // checking what the host does after a device disconnects.
                yield return LobbyWait(()=>departed && Time.realtimeSinceStartup-disconnectedAt>5,
                    "device guest disconnected",180);
                LobbyCheck(moved,"guest disconnected before moving in battle");
                float left=localView.time;
                yield return LobbyWait(()=>localView.time>left+1,"room stopped after guest departure");
                LobbyCheck(nativeRoom==host && host.Playing,"guest disbanded the room");
                yield return LobbyShot("03-after");
                Debug.Log("DEVICE_ROOM_PASS 5v5 guest joined, moved, disconnected, host still live");
            }
            finally { CloseLocal(); }
        }

        IEnumerator VerifyHallBattle()
        {
            yield return LobbyWait(()=>!initialSelection,"hall setup");
            var home=SmokeHallLayout();
            var screen=DesktopBattleArea(out _);
            float fit=Mathf.Min(1,screen.width/774,screen.height/457);
            float w=screen.width/fit,h=screen.height/fit,edge=MenuEdge(w);
            yield return HallClick(home.Battle);
            yield return HallClick(home.Launch);
            LobbyCheck(hallPage==HallPage.Pick,"arena opens pick");
            options.team="A";
            options.record=false;
            yield return LobbyTap(w-edge-81,h-31);
            yield return new WaitForEndOfFrame();
            if(frontTransition && deployment!=null)SaveFrontFrame(lobbyFolder,"00-loading");
            yield return LobbyWait(()=>localView?.time>.25f && !frontTransition,"deploy player",60);
            yield return LobbyShot("01-live");
            StageFinalAttack();
            yield return LobbyWait(()=>localView?.winner=="A","final hit");
            yield return LobbyWait(()=>finale257==null,"crystal finale",10);
            yield return LobbyShot("02-result");
#if !UNITY_EDITOR
            if(ActiveMatch259 && !result259.legacy)yield return LobbyTap(1436,68);
            else
#endif
            {
                var pane=BattlePanelBounds(screen.width,screen.height);
                yield return LobbyTap(pane.width-95,34);
            }
            LobbyCheck(hallPage==HallPage.Home && terminalEntered && localView==null && !ExitPromptOpen,"settlement to hall");
            yield return LobbyShot("03-return");
            Debug.Log("HALL_FLOW_PASS free pick, deployment, final attack, results, return");
        }

        IEnumerator VerifyTerminal()
        {
            float w=Screen.width/InterfaceScale,h=Screen.height/InterfaceScale;
            float fit=Mathf.Min(w/635,h/423,1.6f);
            float center=w/fit*.763f,top=h/fit*.5f-174;
            LobbyCheck(!terminalEntered && !terminalRemember,"clean smoke login");
            terminalDraft="";
            yield return LobbyShot("00a-placeholder");
            terminalDraft="罗德岛";
            yield return LobbyTap(center,top+248);
            LobbyCheck(terminalRemember,"remember checkbox on");
            yield return LobbyShot("00b-remember");
            yield return LobbyTap(center,top+248);
            LobbyCheck(!terminalRemember,"remember checkbox off");
            yield return LobbyShot("00-login");
            yield return LobbyTap(center,top+306);
            LobbyCheck(terminalEntered && TerminalAlias=="罗德岛" && !PlayerPrefs.HasKey(terminalKey),
                "login button without persistence");
            Debug.Log("TERMINAL_INPUT_PASS remember on/off and enter hall");
        }

        IEnumerator VerifyHall()
        {
            yield return LobbyShot("01-hall");
            // Compare a warm poster with the default cool cover without persisting a selection.
            string previousHero=options.hero;
            try
            {
                options.hero="exusiai";
                yield return LobbyShot("01c-colour");
                LobbyCheck(coverId=="exusiai" && activeCover!=null,"warm hall poster");
            }
            finally {options.hero=previousHero;}
            float sw=Screen.width/InterfaceScale,sh=Screen.height/InterfaceScale;
            float fit=Mathf.Min(1,sw/774,sh/457);
            float w=sw/fit,h=sh/fit,edge=MenuEdge(w);
            var ui=SmokeHallLayout();
            var area=new Rect(edge,53,w-edge*2,h-120);
            var settings=new Rect(edge,53,w-edge*2,h-68);
            IEnumerator Back()=>LobbyTap(edge+15,21);
            IEnumerator OpenSettings()=>LobbyTap(w-edge-22,21);
            IEnumerator Escape()=>LobbyInput(SmokeInput.Escape,Vector2.zero);
            void Page(HallPage expected)=>LobbyCheck(hallPage==expected,"expected "+expected+" got "+hallPage);
            Page(HallPage.Home);
            LobbyCheck(PortraitOf(RosterHero(options.hero))!=null && titlePortrait!=null && firstPortrait!=null,"deployed and title portraits");
            LobbyCheck(ui.Battle.yMax<ui.Loadout.y && ui.Operators.yMax<ui.Comms.y &&
                ui.Shop.xMax<ui.Comms.x && ui.Portrait(4).xMax<ui.Shop.x,"independent hall targets");
            yield return HallClick(ui.Operator);
            Page(HallPage.Operators);
            yield return Back();
            Page(HallPage.Home);
            yield return HallClick(ui.Battle);
            Page(HallPage.Terminal);
            yield return HallClick(ui.Mode(2));
            yield return HallClick(ui.Launch);
            Page(HallPage.Rules);
            yield return Back();
            Page(HallPage.Terminal);
            yield return HallClick(ui.Back);
            Page(HallPage.Home);
            yield return Escape();
            LobbyCheck(terminalEntered && hallPage==HallPage.Home,"escape at home");
            yield return HallClick(ui.ViewArt);
            LobbyCheck(hallHidden,"hide UI");
            yield return LobbyShot("01b-art");
            yield return LobbyTap(w/2,h/2);
            LobbyCheck(!hallHidden,"restore UI");
            bool muted=soundMuted;
            ToggleSound();
            LobbyCheck(soundMuted!=muted,"master mute");
            ToggleSound();
            LobbyCheck(soundMuted==muted,"unmute");
            yield return HallClick(ui.Profile);
            Page(HallPage.Profile);
            yield return LobbyShot("02-profile");
            float profileWidth=Mathf.Clamp(settings.width*.39f,272,392);
            float portraitX=(settings.x+profileWidth+12+settings.xMax)*.5f;
            yield return LobbyTap(portraitX,settings.center.y-5);
            string portrait=profileAvatar;
            LobbyCheck(portrait!=AvatarId,"choose a different portrait");
            profileAlias="  罗德岛 <七号>  ";
            yield return LobbyTap(edge+profileWidth*.5f,settings.yMax-39);
            Page(HallPage.Home);
            LobbyCheck(TerminalAlias=="罗德岛 七号" && PlayerPrefs.GetString(HallPref("portrait"))==portrait &&
                PlayerPrefs.GetString(HallPref("id"))==localDisplayId,"profile persistence");
            yield return HallClick(ui.Profile);
            profileAlias="罗德岛";
            profileAvatar=options.hero;
            yield return LobbyTap(edge+profileWidth*.5f,settings.yMax-39);
            Page(HallPage.Home);
            // Confirm an actual operator change through the directory. It
            // must update both quick play and the hero shown on the home page
            // while keeping an explicitly chosen profile icon independent.
            var original="ulpian";
            string icon=AvatarId;
            float gridX=edge+Mathf.Clamp(area.width*.365f,257,435)+13;
            IEnumerator SetHallHero(int col)
            {
                yield return HallClick(ui.Operator);
                Page(HallPage.Operators);
                yield return LobbyTap(gridX+(area.xMax-gridX)*(col+.5f)/6,area.y+73);
                yield return LobbyTap(w-edge-78,h-32);
                Page(HallPage.Home);
            }
            yield return SetHallHero(1);
            LobbyCheck(options.hero=="wisdel" && AvatarId==icon && activeCover!=null && coverId=="wisdel" &&
                PlayerPrefs.GetString(HallPref("hero"))==options.hero,"profile icon and active operator");
            yield return LobbyShot("02b-change");
            yield return SetHallHero(0);
            LobbyCheck(options.hero==original && AvatarId==icon && activeCover==null,"restore active operator");
            var legacy=RosterHero("talulah");
            LobbyCheck(legacy!=null && HallPortrait(legacy)==PortraitOf(legacy),"fallback to operator portrait");
            LobbyCheck(HallPortrait(RosterHero(original))==firstPortrait,"restore lobby illustration");
            yield return HallClick(ui.Settings);
            Page(HallPage.Settings);
            yield return LobbyShot("03-settings");
            bool record=options.record;
            yield return LobbyTap(settings.center.x+68,settings.y+61+Mathf.Clamp((settings.height-72)/4,67,98)*1.5f);
            LobbyCheck(record!=options.record,"record switch");
            yield return LobbyTap(settings.center.x+68,settings.y+61+Mathf.Clamp((settings.height-72)/4,67,98)*1.5f);
            LobbyCheck(record==options.record,"restore recording");
            for(int i=1;i<SettingsNames.Length;i++)
            {
                yield return LobbyClick(PreferenceTab(settings,i));
                LobbyCheck((int)settingsTab==i,"category "+i);
                yield return LobbyShot("03-settings-"+i);
                if(settingsTab==SettingsTab.Audio)
                {
                    float list=PreferenceTab(settings,0).width;
                    float bodyW=settings.width-list-8;
                    float pad=Mathf.Clamp(bodyW*.04f,18,36);
                    float center=settings.xMax-pad-58-(bodyW-pad*2)*.32f;
                    float y=settings.y+61+Mathf.Clamp((settings.height-72)/4,67,98)*1.5f;
                    yield return LobbyTap(center,y);
                    LobbyCheck(Mathf.Abs(masterLevel-.5f)<.03f && Mathf.Approximately(
                        PlayerPrefs.GetFloat(HallPref("level")),masterLevel),"master slider");
                    yield return LobbyTap(settings.xMax-pad-59,y);
                    LobbyCheck(masterLevel>.97f,"restore volume");
                }
            }
            yield return Escape();
            Page(HallPage.Home);
            yield return HallClick(ui.Battle);
            yield return HallClick(ui.More);
            Page(HallPage.Modes);
            yield return LobbyShot("04-modes");
            for(int i=0;i<4;i++)
            {
                yield return LobbyClick(GalleryCard(area,i,4));
                Page(i==1?HallPage.Rules:HallPage.Pick);
                LobbyCheck(options.draft==(i==1) && options.training==(i==3) &&
                    (options.map=="prts-duel149h")== (i==2),"mode "+i);
                if(i==0)yield return LobbyShot("05-pick");
                if(i==1)yield return LobbyShot("06-rules");
                yield return Back();
                Page(HallPage.Modes);
            }
            yield return Back();
            Page(HallPage.Terminal);
            yield return HallClick(ui.Back);
            Page(HallPage.Home);
            yield return HallClick(ui.Operators);
            Page(HallPage.Operators);
            yield return LobbyShot("07-roster");
            var primary=options.hero;
            float leftWidth=Mathf.Clamp(area.width*.365f,257,435);
            float gridStart=edge+leftWidth+13;
            yield return LobbyTap(gridStart+(area.xMax-gridStart)*.41f,area.y+73);
            LobbyCheck(ProfileId=="eyja" && options.hero==primary,"browsing changed active operator");
            yield return LobbyTap(edge+leftWidth*.5f,area.center.y);
            LobbyCheck(albumDetails,"collection detail");
            yield return LobbyShot("07b-profile");
            yield return OpenSettings();
            Page(HallPage.Settings);
            yield return Escape();
            Page(HallPage.Operators);
            LobbyCheck(albumDetails && ProfileId=="eyja","return to operator details");
            yield return Escape();
            LobbyCheck(options.hero==primary,"collection canceled");
            yield return HallClick(ui.Loadout);
            Page(HallPage.Loadout);
            yield return LobbyShot("08-loadout");
            float left=edge+area.width*.38f+10;
            float stepX=(area.xMax-left-31)*.25f;
            float skillTop=area.y+52+Mathf.Min(64,area.height*.175f);
            yield return LobbyTap(left+18+1.5f*stepX,skillTop+39);
            LobbyCheck(stagedSpells[0]=="ignite" && stagedSpells[1]=="flash" &&
                options.summons[0]=="flash","swap without committing");
            yield return OpenSettings();
            Page(HallPage.Settings);
            yield return Escape();
            Page(HallPage.Loadout);
            LobbyCheck(stagedSpells[0]=="ignite","loadout lost returning from settings");
            yield return LobbyTap(edge+area.width*.38f-51,area.y+24);
            Page(HallPage.Operators);
            yield return Back();
            Page(HallPage.Loadout);
            LobbyCheck(stagedSpells[0]=="ignite","loadout lost on roster return");
            yield return LobbyTap(w-edge-90,h-32);
            Page(HallPage.Home);
            LobbyCheck(options.summons[0]=="ignite" && PlayerPrefs.GetString(HallPref("second"))=="flash","save loadout");
            yield return HallClick(ui.Loadout);
            yield return LobbyTap(left+18+.5f*stepX,skillTop+39);
            yield return LobbyTap(w-edge-90,h-32);
            LobbyCheck(options.summons[0]=="flash","restore loadout");
            yield return HallClick(ui.Battle);
            yield return HallClick(ui.Shortcut(2));
            LobbyCheck(trialPrompt,"trial prompt");
            yield return LobbyShot("09-trials");
            yield return Escape();
            LobbyCheck(!trialPrompt,"cancel trial");
            yield return HallClick(ui.Shortcut(0));
            Page(HallPage.Practice);
            yield return LobbyShot("10-practice");
            yield return Back();
            yield return HallClick(ui.Mode(0));
            yield return DialogClick(654,553);
            Page(HallPage.Squad);
            yield return LobbyShot("11-squad");
            yield return Back();
            Page(HallPage.Terminal);
            yield return HallClick(ui.Back);
            Page(HallPage.Home);
            LobbyCheck(!NetworkSetup,"stale network page");
            Debug.Log("HALL_PLAYER_PASS");
        }
    }
}
#endif
