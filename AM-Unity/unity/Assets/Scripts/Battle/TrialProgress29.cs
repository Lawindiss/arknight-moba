#if UNITY_STANDALONE_WIN
using System;
using UnityEngine;

namespace AshLan
{
    public partial class Snapshot
    {
        public string trialMatch29, trialAward29;
    }

    // Award only the active local attempt. A prior result, replay or ordinary
    // duel must not be able to write trial progress through a reused options object.
    internal static class TrialProgress29
    {
        internal const string Regent="theresisTrial", Duke="dukeTrial234";
        internal static bool Available(bool developer,int earned)=>developer || earned==1;
        internal static string EntryError(string hero,bool duke,bool regentOpen,bool dukeOpen)
        {
            if(!duke && hero=="theresis")return "请换一名干员挑战特雷西斯";
            if(string.IsNullOrEmpty(hero) || hero=="amiya" || hero=="weedy" ||
                (hero=="theresis" && !regentOpen) || (hero=="duke234" && !dukeOpen))
                return "请选择已解锁的可用干员参加试炼";
            return null;
        }
        internal static string Award(MatchOptions options,Snapshot view,string attempt,bool local)
        {
            if(!local || options==null || !options.trial || options.team!="A" || options.training ||
                options.hexMode || view?.winner!="A" || string.IsNullOrEmpty(attempt) ||
                view.trialMatch29!=attempt)return null;
            if(options.dukeTrial)
                return view.dukeCompleted234 && view.trialAward29=="duke234" ? Duke : null;
            var proof=view.theresisTrial?.completion;
            return view.trialAward29=="theresis" && proof?.winner=="A" &&
                string.IsNullOrEmpty(view.theresisTrial.invalidated) && proof.source=="baseDeath" &&
                proof.baseId=="baseE" && proof.playerId=="local" ? Regent : null;
        }
        internal static string Persist(string key,Func<string,int> read,Action<string,int> write,
            Action save,Action<string> remove)
        {
            if(key!=Regent && key!=Duke)return null;
            const string failure="试炼通过 · 本机保存失败";
            int before;
            try { before=read(key); }
            catch(Exception) { return failure; }
            if(before==1)return "试炼通过 · 已解锁";
            try
            {
                write(key,1);
                save();
                if(read(key)==1)return key==Duke?"试炼通过 · 已解锁血魔大君":"试炼通过 · 已解锁特雷西斯";
            }
            catch(Exception) { /* Roll back an unflushed unlock below. */ }
            try { if(before==-1)remove(key);else write(key,before); }
            catch(Exception) { /* Report failure even if rollback was unavailable. */ }
            return failure;
        }
    }

    public sealed partial class LanClient
    {
        string trialAttempt29, trialResult29;
        void RecordTrial29(Snapshot view)
        {
            if(trialAttempt29==null || string.IsNullOrEmpty(view?.winner) || trialResult29!=null)return;
            bool local=localMatch!=null && room==null && nativeRoom==null && playingReplay==null &&
                !connected && string.IsNullOrEmpty(token) && activeMap?.id=="prts-duel149h";
            string key=TrialProgress29.Award(options,view,trialAttempt29,local);
            if(key==null)return;
            trialResult29=TrialProgress29.Persist(key,k=>PlayerPrefs.GetInt(k,-1),
                PlayerPrefs.SetInt,PlayerPrefs.Save,PlayerPrefs.DeleteKey);
        }
    }
}
#endif
