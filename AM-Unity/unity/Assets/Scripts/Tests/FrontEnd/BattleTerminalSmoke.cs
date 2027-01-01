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
                yield return HallClick(ui.Launch);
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
            var deployed=options.hero;
            for(int i=1;i<=4;i++)
            {
                yield return HallClick(ui.Portrait(i%4));
                LobbyCheck(options.hero==deployed && coverId==ShowcaseIds[i%4],"portrait "+i);
                if(i<4)yield return LobbyShot("Operator"+i);
            }
            bool mute=soundMuted;
            yield return HallClick(ui.Sound);
            LobbyCheck(soundMuted!=mute,"home sound");
            yield return HallClick(ui.Sound);
            string currentMap=options.map,team=options.team;
            var spells=(string[])options.summons.Clone();
            yield return HallClick(ui.Summary);
            LobbyCheck(hallPage==HallPage.Rules,"summary opens editable rules");
            SwitchLineup();
            yield return Escape();
            LobbyCheck(hallPage==HallPage.Home && !FixedLineup && options.map==currentMap && options.team==team &&
                options.hero==deployed && spells[0]==options.summons[0] && spells[1]==options.summons[1],
                "cancel rule changes");
            yield return HallClick(ui.Shop);
            LobbyCheck(hallPage==HallPage.Equipment && hallDialog==HallDialog.None,"full-screen directory");
            LobbyCheck(equipmentIndex.matches.Count==frontCatalog.items.Length,"actual equipment catalogue");
            yield return LobbyShot("Shop");
            touchLayoutSmoke=true;
            var from=new Vector2(590,585)*ui.scale;
            var to=new Vector2(590,232)*ui.scale;
            var firstItem=equipmentDetail;
            yield return LobbyInput(SmokeInput.Down,from);
            yield return LobbyInput(SmokeInput.Up,to);
            LobbyCheck(equipmentScroll.y>0 && equipmentDetail==firstItem,"scroll without tapping");
            yield return LobbyShot("ShopScrolled");
            touchLayoutSmoke=false;
            var withParts=equipmentIndex.matches.Find(m=>recipes.Find(m.entry.id)?.parts.Count>0);
            LobbyCheck(withParts!=null,"recipe source");
            equipmentQuery=withParts.entry.name;
            yield return null;
            yield return new WaitForEndOfFrame();
            equipmentDetail=withParts.entry;
            yield return LobbyShot("Recipe");
            LobbyCheck(recipes.Find(equipmentDetail.id).parts.Count>0,"actual materials");
            equipmentQuery=firstItem.name;
            yield return null;
            yield return new WaitForEndOfFrame();
            LobbyCheck(equipmentScroll.y==0 && equipmentIndex.matches.Exists(m=>m.entry==firstItem),"search items");
            equipmentQuery="no such equipment 00";
            yield return null;
            yield return new WaitForEndOfFrame();
            LobbyCheck(equipmentIndex.matches.Count==0 && equipmentDetail==null,"empty filter");
            yield return HallClick(new Rect(54,ui.height-166,178,51));
            LobbyCheck(equipmentIndex.matches.Count==frontCatalog.items.Length,"clear filter");
            yield return HallClick(new Rect(ui.width-274,ui.height-80,222,54));
            LobbyCheck(hallPage==HallPage.Loadout,"equipment to loadout");
            yield return Escape();
            LobbyCheck(hallPage==HallPage.Equipment,"return to directory");
            yield return Escape();
            yield return HallClick(ui.Network);
            Dialog(HallDialog.Network);
            yield return Escape();
            LobbyCheck(!NetworkSetup && hallPage==HallPage.Home,"network cancel to home");
            yield return HallClick(ui.Battle);
            LobbyCheck(hallPage==HallPage.Terminal,"battle terminal");
            yield return LobbyShot("Terminal");
            hallSmokeHover=ui.Mode(3).center;
            yield return LobbyShot("ModeHover");
            LobbyCheck(terminalMode==3 && selectedMode==1 && !NetworkSetup,"hover should only preview");
            touchLayoutSmoke=true;
            hallSmokeHover=ui.Mode(2).center;
            yield return null;
            yield return new WaitForEndOfFrame();
            LobbyCheck(terminalMode==1 && selectedMode==1,"touch ignores hover");
            yield return HallClick(ui.Mode(2));
            LobbyCheck(terminalMode==2 && selectedMode==2,"touch selects a mode");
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
            LobbyCheck(options.map==currentMap && hallPage==HallPage.Terminal,"custom rules cancel");
            yield return HallClick(ui.Mode(0));
            Dialog(HallDialog.None);
            yield return HallClick(ui.Launch);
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
            string oldServer=server;
            server="http://127.0.0.1";
            code="０１２ ３４５";
            yield return DialogClick(749,387);
            LobbyCheck(!busy && !JoinedRoom && code=="０１２ ３４５" && JoinHint()=="房间号首位不能为 0",
                "reject invalid web room and retain raw input");
            yield return LobbyShot("Web");
            code="";
            server=oldServer;
            yield return Escape();
            LobbyCheck(!NetworkSetup && !JoinedRoom && !busy,"no automatic connect");
            string beforeDuel=options.map;
            yield return HallClick(ui.Mode(3));
            yield return HallClick(ui.Launch);
            yield return LobbyShot("Duel");
            LobbyCheck(hallPage==HallPage.Pick && options.map=="prts-duel149h","duel uses its own map");
            InspectCard(RosterHero("eyja"));
            LobbyCheck(options.hero=="eyja","local pick draft");
            yield return Escape();
            LobbyCheck(options.hero==deployed && options.map==beforeDuel,"back discards local pick and duel map");
            yield return HallClick(ui.Rules);
            LobbyCheck(hallPage==HallPage.Rules,"rules card");
            yield return Escape();
            yield return HallClick(ui.Roster);
            LobbyCheck(hallPage==HallPage.Operators && !onlyFavorites,"empty favorites opens roster");
            ToggleFavorite("texas2");
            yield return Escape();
            yield return HallClick(ui.Roster);
            yield return LobbyShot("Favorites");
            LobbyCheck(onlyFavorites && rosterMatches.Count==1 && rosterMatches[0].id=="texas2","favorites directory");
            yield return Escape();
            yield return HallClick(ui.Mode(1));
            yield return HallClick(ui.Launch);
            yield return LobbyShot("Pick");
            LobbyCheck(System.Array.TrueForAll(modePreviews,clip=>clip==null),"previews released before battle");
            LobbyCheck(hallPage==HallPage.Pick && rosterMatches[0].id=="texas2" && options.hero==deployed,"favorite is not a reserved seat");
            yield return Escape();
            yield return HallClick(ui.Back);
            LobbyCheck(hallPage==HallPage.Home && !hallHidden,"back home");
            Debug.Log("BATTLE_TERMINAL_PASS");
        }
    }
}
#endif
