using System;

// The game owns navigation. Supply stable IDs and localized text from the
// visible menu. Skip unreadable frames and call Leave on confirmed exit.
sealed class MenuAnnouncer {
    readonly Func<string,bool> speak;
    string screen, item;

    internal MenuAnnouncer(Func<string,bool> speak) {
        this.speak=speak;
    }

    internal void Observe(string screenId,string title,string itemId,string label) {
        if(String.IsNullOrEmpty(screenId) || String.IsNullOrEmpty(itemId) ||
           String.IsNullOrWhiteSpace(title) || String.IsNullOrWhiteSpace(label)) return;
        if(screen==screenId && item==itemId) return;
        string line=screen==screenId || screenId=="fighters" || screenId=="towers" ? label : Loc.T("menuLanding",title,label);
        if(!speak(line)) return;
        screen=screenId;
        item=itemId;
    }

    internal bool InPauseMenu { get { return screen=="pauseMenu" || screen=="quitConfirm"; } }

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
        screen=item=null;
    }
}
