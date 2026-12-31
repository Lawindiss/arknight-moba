#if UNITY_STANDALONE_WIN
using System.Collections;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Drive the guest through the actual terminal instead of constructing both peers directly.
        IEnumerator VerifyHallRoomJoin()
        {
            var ui=SmokeHallLayout();
            var host=new MatchOptions {team="E",hero="eyja",map="sanctuary-forest-185"};
            smokePeer=new NativeRoom(host,frontCatalog,true,"127.0.0.1","测试房主",
                loopbackOnly:true,loopbackPort:0);
            try
            {
                yield return HallClick(ui.Battle);
                yield return HallClick(ui.Mode(0));
                yield return DialogClick(603,141);
                lanAddress=NativeRoom.LanEndpoint("127.0.0.1",smokePeer.RoomPort);
                LobbyCheck(lanSetup && JoinHint()==null && !JoinedRoom,"preview LAN guest address");
                yield return DialogClick(749,387);
                yield return LobbyWait(()=>LobbyConnected && LobbyPlayers.Length==2,"terminal guest");
                LobbyCheck(!LobbyHost && LobbyWaiting && hallDialog==HallDialog.None && !awaitingSeat,
                    "joined from the terminal as a guest");
                yield return LobbyShot("17-guest");
                Debug.Log("HALL_JOIN_PASS terminal LAN guest");
            }
            finally
            {
                smokePeer.Dispose();
                smokePeer=null;
                CloseLocal();
            }
        }

        IEnumerator VerifyBattleTerminal()
        {
            yield return LobbyWait(()=>!initialSelection,"enter lobby");
            var ui=SmokeHallLayout();
            IEnumerator Escape()=>LobbyInput(SmokeInput.Escape,Vector2.zero);
            void Dialog(HallDialog page)=>LobbyCheck(hallDialog==page,"expected "+page+", got "+hallDialog);
            yield return LobbyShot("Lobby");
            hallSmokeHover=ui.Battle.center;
            yield return LobbyShot("Hover");
            LobbyCheck(hoveredTile=="Battle","hovered entry");
            hallSmokeHover=null;
            for(int i=1;i<=4;i++)
            {
                yield return HallClick(ui.Portrait(i%4));
                LobbyCheck(options.hero==ShowcaseIds[i%4] && coverId==options.hero,"portrait "+i);
                if(i<4)yield return LobbyShot("Operator"+i);
            }
            yield return HallClick(ui.Shop);
            Dialog(HallDialog.Shop);
            var shopStart=new Vector2(ui.width*.5f-454,(ui.height-ShopHeight)*.5f);
            touchLayoutSmoke=true;
            yield return LobbyInput(SmokeInput.Down,(shopStart+new Vector2(712,266))*ui.scale);
            yield return LobbyInput(SmokeInput.Up,(shopStart+new Vector2(145,266))*ui.scale);
            touchLayoutSmoke=false;
            LobbyCheck(hallListPage==1 && shopSelection==4,"swipe equipment without tapping");
            yield return DialogClick(640,132,ShopHeight);
            yield return DialogClick(820,132,ShopHeight);
            LobbyCheck(hallListPage==1 && shopSelection==4,"next equipment page");
            yield return DialogClick(640,132,ShopHeight);
            LobbyCheck(hallListPage==0 && shopSelection==0,"previous equipment page");
            yield return DialogClick(337,259,ShopHeight);
            LobbyCheck(shopSelection==1,"shop selection");
            yield return LobbyShot("Shop");
            var selected=hallResults[shopSelection];
            FilterHallChoices(selected.name);
            LobbyCheck(hallResults.Contains(selected) && shopSelection==0,"filter equipment");
            FilterHallChoices("no such equipment 00");
            LobbyCheck(hallResults.Count==0,"empty filter");
            yield return DialogClick(560,132,ShopHeight);
            LobbyCheck(hallResults.Count==frontCatalog.items.Length,"clear filter");
            yield return DialogClick(637,ShopHeight-54,ShopHeight);
            LobbyCheck(hallPage==HallPage.Loadout && hallDialog==HallDialog.None,"equipment to loadout");
            yield return Escape();
            yield return HallClick(ui.Comms);
            Dialog(HallDialog.Comms);
            yield return DialogClick(99,332);
            LobbyCheck(commSection==2,"private channel");
            yield return LobbyShot("Comms");
            yield return DialogClick(663,560);
            Dialog(HallDialog.Network);
            yield return Escape();
            LobbyCheck(!NetworkSetup && hallPage==HallPage.Home,"network cancel to home");
            yield return HallClick(ui.Battle);
            LobbyCheck(hallPage==HallPage.Terminal,"battle terminal");
            yield return LobbyShot("Terminal");
            hallSmokeHover=ui.Mode(3).center;
            yield return LobbyShot("ModeHover");
            LobbyCheck(terminalMode==3 && !NetworkSetup,"hover should only preview");
            touchLayoutSmoke=true;
            hallSmokeHover=ui.Mode(2).center;
            yield return null;
            LobbyCheck(terminalMode==3,"touch ignores hover");
            yield return HallClick(ui.Mode(2));
            LobbyCheck(terminalMode==2,"touch selects a preview");
            touchLayoutSmoke=false;
            hallSmokeHover=null;
            for(int i=0;i<5;i++)
            {
                yield return HallClick(ui.Slide(i));
                yield return LobbyShot("Mode"+i);
                LobbyCheck(terminalMode==i && modePreviews[i]!=null,"preview "+i);
            }
            yield return HallClick(ui.Launch);
            Dialog(HallDialog.Custom);
            yield return DialogClick(442,265);
            LobbyCheck(frontCatalog.maps[customMapIndex].teamSize==1,"duel size");
            yield return LobbyShot("Custom");
            yield return DialogClick(191,553);
            LobbyCheck(hallPage==HallPage.Rules && options.map=="prts-duel149h","custom map");
            yield return Escape();
            yield return HallClick(ui.Mode(0));
            Dialog(HallDialog.Network);
            yield return LobbyShot("Multiplayer");
            invite="01234567";
            yield return DialogClick(749,387);
            LobbyCheck(!JoinedRoom && !busy && !frontTransition && hallDialog==HallDialog.Network &&
                notice==JoinHint(),"invalid invitation does not connect");
            invite="";
            notice="";
            yield return DialogClick(603,141);
            LobbyCheck(lanSetup && !internetSetup,"LAN");
            yield return DialogClick(752,141);
            LobbyCheck(webSetup && !lanSetup,"web");
            yield return LobbyShot("Web");
            yield return Escape();
            LobbyCheck(!NetworkSetup && !JoinedRoom && !busy,"no automatic connect");
            yield return HallClick(ui.Party);
            Dialog(HallDialog.Party);
            yield return LobbyShot("Party");
            yield return DialogClick(671,560);
            Dialog(HallDialog.Network);
            yield return Escape();
            yield return HallClick(ui.Roster);
            Dialog(HallDialog.Roster);
            yield return DialogClick(130,251,550);
            yield return DialogClick(228,486,550);
            LobbyCheck(hallRoster.Count==4,"cancel shortlist");
            yield return HallClick(ui.Roster);
            yield return LobbyShot("Roster");
            yield return DialogClick(820,132,550);
            LobbyCheck(hallListPage==1 && stagedRoster.Count==4,"preselection survives paging");
            FilterHallChoices("jmdkss");
            LobbyCheck(hallResults.Count==1 && hallResults[0].id=="texas2","operator search by pinyin");
            FilterHallChoices("");
            yield return DialogClick(130,251,550);
            yield return DialogClick(644,486,550);
            LobbyCheck(hallRoster.Count==3 && !hallRoster.Contains("chen") && options.hero=="chen","commit shortlist");
            yield return HallClick(ui.Mode(1));
            yield return HallClick(ui.Launch);
            yield return LobbyShot("Pick");
            LobbyCheck(System.Array.TrueForAll(modePreviews,clip=>clip==null),"previews released before battle");
            LobbyCheck(hallPage==HallPage.Pick && rosterMatches[0].id==hallRoster[0],"shortlist in free pick");
            yield return Escape();
            yield return HallClick(ui.Back);
            LobbyCheck(hallPage==HallPage.Home && !hallHidden,"back home");
            Debug.Log("BATTLE_TERMINAL_PASS");
        }
    }
}
#endif
