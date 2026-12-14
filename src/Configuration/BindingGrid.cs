using System;
using System.Windows.Forms;

// A single Tab stop. The same buttons stay alive on edits and player changes.
internal sealed class BindingGrid : TableLayoutPanel {
    sealed class KeyButton : Button {
        public bool Assigned { get; private set; }
        public void UpdateBinding(string value,string description) {
            if(AccessibleName==description) return;
            Assigned=value!=Loc.T("unbound");
            Text=Assigned ? value : "\u2014";
            AccessibleName=description;
            if(IsHandleCreated && Focused) AccessibilityNotifyClients(AccessibleEvents.NameChange,-1);
        }
    }
    readonly KeyButton[] cells=new KeyButton[Bindings.ActionCount*3];
    readonly Label[] actions=new Label[Bindings.ActionCount];
    int current;
    internal int SelectedIndex { get { return current; } }
    internal bool CanClear { get { return cells[current].Assigned; } }
    internal event Action SelectionUpdated=delegate {};
    public event Action<int,bool> Edit;
    internal Button Cell(int index) { return cells[index]; }
    public BindingGrid() {
        SuspendLayout();
        ColumnCount=4;
        RowCount=Bindings.ActionCount+1;
        Dock=DockStyle.Top;
        AutoSize=true;
        Enabled=false;
        AccessibleName=Loc.T("bindings");
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent,31));
        for(int s=0;s<3;s++) {
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent,23));
            Controls.Add(new Label {AutoSize=true,Anchor=AnchorStyles.None,Text=Loc.T("slotNumber",s+1)},s+1,0);
        }
        for(int a=0;a<actions.Length;a++) {
            actions[a]=new Label {Dock=DockStyle.Fill,TextAlign=System.Drawing.ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
            Controls.Add(actions[a],0,a+1);
            for(int s=0;s<3;s++) {
                int i=a*3+s;
                var b=cells[i]=new KeyButton {TabStop=i==0,TabIndex=i,Height=Font.Height+10,
                    Dock=DockStyle.Top,Margin=new Padding(2),UseMnemonic=false,AutoEllipsis=true};
                b.FontChanged+=delegate { b.Height=b.Font.Height+10; };
                b.Enter+=delegate { cells[current].TabStop=false; current=i; b.TabStop=true; SelectionUpdated(); };
                b.Click+=delegate { Edit(i,false); };
                b.MouseUp+=delegate(object sender,MouseEventArgs e) {
                    if(e.Button==MouseButtons.Right && b.ClientRectangle.Contains(e.Location)) {
                        b.Focus();
                        if(b.Assigned) Edit(i,true);
                    }
                };
                Controls.Add(b,s+1,a+1);
            }
        }
        ResumeLayout(false);
    }
    public void ShowPlayer(int player,string[] names,string[] values,string[] descriptions) {
        SuspendLayout();
        try {
            for(int i=0;i<cells.Length;i++) {
                int k=player*cells.Length+i;
                if(i%3==0) actions[i/3].Text=names[k/3];
                cells[i].UpdateBinding(values[k],descriptions[k]);
            }
            Enabled=true;
        } finally { ResumeLayout(true); }
        SelectionUpdated();
    }
    const int cellsPerPlayer=Bindings.ActionCount*3;
    internal static int Destination(int i,Keys key) {
        switch(key) {
            case Keys.Left: return i%3==0 ? i : i-1;
            case Keys.Right: return i%3==2 ? i : i+1;
            case Keys.Up: return i<3 ? i : i-3;
            case Keys.Down: return i>=cellsPerPlayer-3 ? i : i+3;
            case Keys.Home: return i%3;
            case Keys.End: return cellsPerPlayer-3+i%3;
            default: return -1;
        }
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key) {
        if(ContainsFocus) {
            int dest=Destination(current,key);
            if(dest>=0) { cells[dest].Focus(); return true; }
            if(key==Keys.Enter || key==Keys.Delete) {
                if((key!=Keys.Delete || CanClear) && (msg.LParam.ToInt64() & (1L<<30))==0) Edit(current,key==Keys.Delete);
                return true;
            }
        }
        return base.ProcessCmdKey(ref msg,key);
    }
}
