using System;

// The game owns navigation. Supply stable IDs and localized text from the
// visible menu. Skip unreadable frames and call Leave on confirmed exit.
sealed class MenuAnnouncer {
    readonly Func<string,bool> speak;
    string screen, item;
    int configValue;

    internal MenuAnnouncer(Func<string,bool> speak) {
        this.speak=speak;
    }

    internal void Observe(string screenId,string title,string itemId,string label) {
        if(String.IsNullOrEmpty(screenId) || String.IsNullOrEmpty(itemId) ||
           String.IsNullOrWhiteSpace(title) || String.IsNullOrWhiteSpace(label)) return;
        if(screen==screenId && item==itemId) return;
        string line=screen==screenId || screenId=="fighters" || screenId=="towers" || screenId=="options"
            ? label : Loc.T("menuLanding",title,label);
        if(!speak(line)) return;
        screen=screenId;
        item=itemId;
    }

    internal bool InPauseMenu { get { return screen=="pauseMenu" || screen=="quitConfirm"; } }

    static readonly string[] modes={"MORTAL KOMBAT","2 ON 2 KOMBAT","PRACTICE MODE","OPTIONS"};
    static readonly string[] options={"GAME KONFIGURE","KONTROL KONFIGURE",null,"SOUND AND MUSIC","EXIT KOMBAT"};

    internal void Mode(int choice) {
        Observe("main",Loc.T("gameMain"),"mode"+choice,Loc.T("gamePosition",modes[choice],choice+1,modes.Length));
    }

    bool noticeSpoken;
    internal void Option(int choice,bool notice=false) {
        string key="option"+choice;
        if(notice && choice==1) {
            if(!noticeSpoken && speak("USE OPTIONS MENU")) {
                screen="options";
                item=key;
                noticeSpoken=true;
            }
            return;
        }
        noticeSpoken=false;
        Observe("options",modes[3],key,Loc.T("gamePosition",options[choice]??Loc.T(key),choice+1,options.Length));
    }

    internal void Config(int choice,bool repeatBoundary=false) {
        int row=choice/GameConfig.Stride, value=choice%GameConfig.Stride;
        string key="configRow"+row;
        bool same=screen=="config" && item==key;
        bool unchanged=same && configValue==value;
        if(unchanged && !(repeatBoundary && (row==0 || choice==GameConfig.Exit))) return;
        string name=GameConfig.RowName(row);
        string label=name;
        if(value!=0) {
            int code=value%GameConfig.Editing;
            string state=GameConfig.ValueText(row,code);
            label=same && !unchanged?state:Loc.T("configLabel",name,state);
            if(value>=GameConfig.Editing && (!same || configValue<GameConfig.Editing))
                label=Loc.T("configEditing",label);
            else if(same && value<GameConfig.Editing && configValue>=GameConfig.Editing)
                label=Loc.T("configLabel",name,state);
        }
        if(!speak(label)) return;
        screen="config";
        item=key;
        configValue=value;
    }

    internal void Sound(int choice,bool repeatBoundary=false) {
        int row=choice/SoundConfig.Stride,value=choice%SoundConfig.Stride;
        string name=row==0?"EFFECTS VOLUME":row==1?"MUSIC VOLUME":"EXIT";
        bool same=screen=="sound" && item==name;
        if(same && configValue==value && !(repeatBoundary && row!=1)) return;
        string line=name;
        if(row!=2) {
            string level=(value%SoundConfig.Editing)+"%";
            bool editing=value>=SoundConfig.Editing;
            line=same && configValue!=value && editing?level:Loc.T("configLabel",name,level);
            if(editing && (!same || configValue<SoundConfig.Editing)) line=Loc.T("configEditing",line);
        }
        if(!speak(line)) return;
        screen="sound";
        item=name;
        configValue=value;
    }

    internal void PauseChoice(int choice) {
        bool confirm=choice>=2;
        string key=confirm ? (choice==2?"quitNo":"quitYes") : (choice==0?"pauseContinue":"pauseQuit");
        if(InPauseMenu && item==key) return;
        string line=Loc.T(key);
        if(confirm && screen!="quitConfirm") line=Loc.T("quitQuestion",line);
        if(!speak(line)) return;
        screen=confirm?"quitConfirm":"pauseMenu";
        item=key;
    }

    internal void ReportArena(string zone) {
        if(screen=="fighters")
            speak(zone==null ? Loc.T("arenaUnknown") : Loc.T("arenaLabel",Loc.T("arena."+zone)));
    }

    internal void Leave() {
        noticeSpoken=false;
        screen=item=null;
    }
}
