using System;
using System.IO;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // The package host and a full Editor build use identical project artwork.
        // In the Editor use the importer and in the staged build the checked UI bundle.
        Texture2D JointImage(string key)
        {
            var original=Resources.Load<Texture2D>("FrontEnd/"+key);
            if(original!=null)return original;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(string.IsNullOrEmpty(key) || key.Contains("..") || key.IndexOfAny(new[]{'\\',':'})>=0 ||
                key.StartsWith("/",StringComparison.Ordinal))return null;
            string file=Path.Combine(Application.streamingAssetsPath,"JointUI",key+".png");
            if(!File.Exists(file))return null;
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(tex.LoadImage(File.ReadAllBytes(file),true))
            {
                tex.name="JointUI/"+key;
                tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
                return tex;
            }
            Destroy(tex);
#endif
            return null;
        }
        const string HallVoiceToken="pc-local-selection";
        bool CurrentSelectionSound=>voiceDraft21B==HallVoiceToken?
            draftView==null && localView==null && !frontTransition && terminalEntered:
            draftView!=null && draftView.id==voiceDraft21B;
        void PreviewSelection(string hero)
        {
            StopDraftVoice25B();
            if(!DraftAudible25B || string.IsNullOrEmpty(hero) || draftView!=null || frontTransition)return;
            var file=DraftSoundPath21B(hero);
            if(file==null)return;
            voiceDraft21B=HallVoiceToken;voicePick21B=hero;
            StartCoroutine(LoadDraftSound21B(file,voiceGeneration21B));
        }
        static readonly string[] FormNames={"术师","近卫","医疗"};
        string OperatorKeys(string id)=>LayoutKeys(id,MouseScheme);
        string SummonKeys=>LayoutKeys(editingSeat?editHero:options.hero,MouseScheme).Substring(4,2);
        bool DesktopHexMap=>PcSettingsSupported && !TouchInterface &&
            (options.map=="sanctuary-forest-185" || options.map=="summoners-rift-14-1" || options.map=="prts-duel149h");
        bool OperatorRulesP0=>localView?.balanceP0==true;
        bool soundMuted=>combatMute && feedbackMute;
        bool hallRestoreUi,hallRestoreBattle;
        void ToggleSound()
        {
            bool mute=!soundMuted;
            if(mute){hallRestoreUi=feedbackMute;hallRestoreBattle=combatMute;}
            ChangeSound(true,feedbackVolume,mute || hallRestoreUi);
            ChangeSound(false,combatVolume,mute || hallRestoreBattle);
            SaveSoundSettings();
        }
        void ToggleRecording()
        {
            options.record=!options.record;
            PlayerPrefs.SetInt(HallPref("record"),options.record?1:0);
            PlayerPrefs.Save();
        }
        void ToggleAutoBuy()
        {
            autoEquipWanted=PlayerPrefs.GetInt(autoEquipPrefsKey,1)==0;
            PlayerPrefs.SetInt(autoEquipPrefsKey,autoEquipWanted?1:0);
            PlayerPrefs.Save();
        }
    }
}
