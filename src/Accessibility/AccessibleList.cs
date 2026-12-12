using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// Keep keyboard focus on the control and accessibility focus on its active row.
internal sealed class AccessibleList : Control {
    string[] items=new string[0];
    int index;
    readonly int itemCount;
    public int SelectedIndex { get { return items.Length==0 ? -1 : index; } }

    public AccessibleList(string accessibleName,int itemCount) {
        if(itemCount<1) throw new ArgumentOutOfRangeException("itemCount");
        this.itemCount=itemCount;
        Height=itemCount*RowHeight;
        AccessibleName=accessibleName;
        AccessibleRole=AccessibleRole.List;
        TabStop=true;
        DoubleBuffered=true;
        SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw,true);
    }

    sealed class Peer : ControlAccessibleObject {
        readonly AccessibleList list;
        public Peer(AccessibleList owner) : base(owner) { list=owner; }
        readonly List<Row> children=new List<Row>();
        public override int GetChildCount() { return list.items.Length; }
        public override AccessibleObject GetChild(int i) {
            if(i<0 || i>=GetChildCount()) return null;
            while(children.Count<=i) children.Add(new Row(list,children.Count));
            return children[i];
        }
        public override AccessibleObject GetSelected() { return GetChild(list.index); }
        public override AccessibleObject GetFocused() { return list.Focused ? GetSelected() : null; }
        public override AccessibleObject HitTest(int x,int y) {
            if(!Bounds.Contains(x,y)) return null;
            return GetChild(list.PointToClient(new Point(x,y)).Y/list.RowHeight) ?? this;
        }
    }
    sealed class Row : AccessibleObject {
        readonly AccessibleList list;
        readonly int number;
        public Row(AccessibleList owner,int i) { list=owner; number=i; }
        public override AccessibleObject Parent { get { return list.AccessibilityObject; } }
        public override AccessibleRole Role { get { return AccessibleRole.ListItem; } }
        public override string Name {
            get { return Loc.T("bindingPosition",list.items[number],number+1,list.items.Length); }
            set {}
        }
        public override Rectangle Bounds {
            get { return list.RectangleToScreen(list.RowBounds(number)); }
        }
        public override AccessibleStates State {
            get {
                var state=AccessibleStates.Focusable | AccessibleStates.Selectable;
                if(number==list.index) {
                    state|=AccessibleStates.Selected;
                    if(list.Focused) state|=AccessibleStates.Focused;
                }
                return state;
            }
        }
        public override AccessibleObject Navigate(AccessibleNavigation direction) {
            switch(direction) {
                case AccessibleNavigation.Next:
                case AccessibleNavigation.Down: return Parent.GetChild(number+1);
                case AccessibleNavigation.Previous:
                case AccessibleNavigation.Up: return Parent.GetChild(number-1);
                default: return null;
            }
        }
        public override void Select(AccessibleSelection flags) {
            if((flags & (AccessibleSelection.TakeFocus|AccessibleSelection.TakeSelection))!=0)
                list.SelectIndex(number);
            if((flags & AccessibleSelection.TakeFocus)!=0) list.Focus();
        }
    }
    protected override AccessibleObject CreateAccessibilityInstance() { return new Peer(this); }

    public void SetItems(string[] next) {
        if(next==null) throw new ArgumentNullException("next");
        if(next.Length!=itemCount) throw new ArgumentException("Expected one label per row.","next");
        items=(string[])next.Clone();
        Invalidate();
    }

    internal void SelectIndex(int target) {
        if(items.Length==0) return;
        target=Math.Max(0,Math.Min(items.Length-1,target));
        if(index==target) return;
        index=target;
        Invalidate();
        if(Focused) {
            AccessibilityNotifyClients(AccessibleEvents.Focus,index);
            AccessibilityNotifyClients(AccessibleEvents.Selection,index);
        }
    }

    protected override bool ProcessCmdKey(ref Message msg,Keys key) {
        switch(key) {
            case Keys.Up: SelectIndex(index-1); return true;
            case Keys.Down: SelectIndex(index+1); return true;
            case Keys.PageUp:
            case Keys.Home: SelectIndex(0); return true;
            case Keys.PageDown:
            case Keys.End: SelectIndex(items.Length-1); return true;
            default: return base.ProcessCmdKey(ref msg,key);
        }
    }
    int RowHeight { get { return Font.Height+5; } }
    Rectangle RowBounds(int i) { return new Rectangle(0,i*RowHeight,ClientSize.Width,RowHeight); }
    protected override void OnFontChanged(EventArgs e) {
        base.OnFontChanged(e);
        Height=itemCount*RowHeight;
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        if(e.Button==MouseButtons.Left) {
            SelectIndex(e.Y/RowHeight);
            Focus();
        }
        base.OnMouseDown(e);
    }
    protected override void OnGotFocus(EventArgs e) {
        base.OnGotFocus(e);
        Invalidate();
        if(Focused && items.Length>0) AccessibilityNotifyClients(AccessibleEvents.Focus,index);
    }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.Clear(SystemColors.Window);
        for(int i=0;i<items.Length;i++) {
            var rect=RowBounds(i);
            bool active=i==index && Focused;
            if(i==index) e.Graphics.FillRectangle(active?SystemBrushes.Highlight:SystemBrushes.Control,rect);
            var color=active?SystemColors.HighlightText:(i==index?SystemColors.ControlText:SystemColors.WindowText);
            TextRenderer.DrawText(e.Graphics,items[i],Font,rect,color,
                TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
            if(active) ControlPaint.DrawFocusRectangle(e.Graphics,rect,color,SystemColors.Highlight);
        }
    }
}
