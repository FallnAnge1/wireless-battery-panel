using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;

sealed partial class BatteryWindow {
    readonly History history=new History();
    Form center;
    Color surface {get{return PanelArt.Light?Color.White:Color.FromArgb(29,41,60);}}
    void OpenCenter(int page){
        if(center!=null&&!center.IsDisposed){center.Close();}
        var f=center=new Form{Text="无线设备电量  ·  设置",Icon=Icon,FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(666,445),TopMost=true,BackColor=BackColor,ForeColor=PanelArt.Ink,Font=new Font("Microsoft YaHei UI",10)};
        var panel=new Panel{Bounds=new Rectangle(156,16,494,413),BackColor=surface,ForeColor=PanelArt.Ink};
        f.Controls.Add(panel);
        var nav=new List<Button>();
        string[] tabs={"外观与启动","托盘与刷新","设备管理","电量记录"};
        var cards=new List<OverviewItem>(overview.Cards.FindAll(c=>!String.IsNullOrEmpty(c.Id)));
        Action<int> show=null;
        show=index=>{
            while(panel.Controls.Count>0)panel.Controls[0].Dispose();
            for(int i=0;i<nav.Count;i++){nav[i].BackColor=i==index?surface:f.BackColor;nav[i].ForeColor=i==index?PanelArt.Mint:f.ForeColor;}
            Caption(panel,tabs[index],22,14,440,32,true);
            if(index==0){
                Pick(panel,"面板主题",64,new[]{"跟随 Windows","深色","浅色"},prefs.Theme,n=>{prefs.Theme=n;SavePreferences();ApplyTheme();f.BeginInvoke(new Action(()=>{if(!f.IsDisposed)OpenCenter(0);}));});
                MenuPick(panel,3,115,prefs.Scale+"%");
                MenuPick(panel,4,166,prefs.Opacity+"%");
                Toggle(panel,229,locked);Toggle(panel,274,trayOnly);Toggle(panel,319,startup);
                Caption(panel,"修改后自动保存",22,367,420,25,false).ForeColor=PanelArt.Muted;
            }else if(index==1){
                MenuPick(panel,9,62,null);
                Pick(panel,"图标布局",114,new[]{"合并显示前两台","每台设备独立显示"},prefs.Separate?1:0,n=>{prefs.Separate=n==1;SyncDeviceTrays();SavePreferences();});
                MenuPick(panel,5,166,null);
                Pick(panel,"自动刷新",218,new[]{"智能调节","固定 10 秒","固定 30 秒","固定 60 秒"},prefs.RefreshMode,n=>{prefs.RefreshMode=n;Schedule();SavePreferences();});
                Caption(panel,"单击托盘图标显示或隐藏悬浮窗，右键打开菜单。\n智能模式在充电时加快检测，后台空闲时降低频率。",22,278,455,74,false).ForeColor=PanelArt.Muted;
                var preview=new PictureBox{Bounds=new Rectangle(24,355,445,42),BackColor=Color.FromArgb(30,34,43)};
                preview.Paint+=(a,b)=>{for(int i=0;i<3;i++)using(var icon=TrayArtwork.Render(28,i==0?98:i==1?100:8,20,prefs.TrayStyle,false,i==0?73:i==1?18:(int?)null,!prefs.Separate))b.Graphics.DrawImageUnscaled(icon,73+140*i,7);};
                panel.Controls.Add(preview);
            }else if(index==2){
                Caption(panel,"选择设备调整顺序，合并图标按列表前两台显示。",22,48,455,30,false).ForeColor=PanelArt.Muted;
                var list=new ListBox{Bounds=new Rectangle(24,90,320,198),BorderStyle=BorderStyle.None,BackColor=f.BackColor,ForeColor=f.ForeColor,IntegralHeight=false,HorizontalScrollbar=true};
                panel.Controls.Add(list);
                Action<int> fill=pos=>{list.Items.Clear();foreach(var c in cards)list.Items.Add("  "+(list.Items.Count+1)+"    "+c.Name);if(cards.Count>0)list.SelectedIndex=pos;};
                fill(0);
                Action<int> move=delta=>{
                    int i=list.SelectedIndex,j=i+delta;if(i<0||j<0||j>=cards.Count)return;
                    var entry=cards[i];cards.RemoveAt(i);cards.Insert(j,entry);fill(j);
                    prefs.Order=cards.Select(c=>c.Id).Concat(prefs.Order).Distinct().ToList();
                    SavePreferences();Reorder();
                };
                ActionButton(panel,"上移",358,90,108,()=>move(-1));
                ActionButton(panel,"下移",358,140,108,()=>move(1));
                ActionButton(panel,"重命名",358,190,108,()=>{if(list.SelectedIndex>=0){EditDeviceName(cards[list.SelectedIndex].Id);OpenCenter(2);}});
                MenuPick(panel,12,305,null);
                ActionButton(panel,"导出设备诊断",24,357,160,()=>menu.Items[13].PerformClick());
            }else{
                var keys=cards.Select(c=>c.Id).Concat(history.Series.Keys).Distinct().ToList();
                var names=keys.Select(k=>cards.Exists(c=>c.Id==k)?cards.Find(c=>c.Id==k).Name:history.Names[k]).ToArray();
                var graph=new Trend{Bounds=new Rectangle(14,106,466,235),Data=history,Key=keys.FirstOrDefault(),BackColor=surface,ForeColor=PanelArt.Muted};
                panel.Controls.Add(graph);
                var devices=Combo(panel,20,61,260,names.Length==0?new[]{"等待连接"}:names,0);
                devices.Changed+=(s,e)=>{graph.Key=keys[devices.SelectedIndex];graph.Invalidate();};
                var span=Combo(panel,296,61,176,new[]{"最近 24 小时","最近 7 天"},0);
                span.Changed+=(s,e)=>{graph.Hours=span.SelectedIndex==0?24:168;graph.Invalidate();};
                Caption(panel,history.Error!=""?history.Error:"本机滚动保存 7 天 · 电量变化时记录，稳定时每 5 分钟采样",20,350,465,54,false).ForeColor=PanelArt.Muted;
            }
        };
        Caption(f,"设置",20,21,120,42,true);
        for(int i=0;i<tabs.Length;i++){int j=i;nav.Add(ActionButton(f,tabs[i],12,78+i*54,133,()=>show(j)));}
        Caption(f,"v2.16.4",26,385,112,28,false).ForeColor=PanelArt.Muted;
        var redraw=new System.Windows.Forms.Timer{Interval=15000};
        redraw.Tick+=(s,e)=>{
            if(!f.Visible)return;
            if(panel.Controls.OfType<ListBox>().Any()&&!cards.Select(c=>c.Id).SequenceEqual(overview.Cards.Where(c=>c.Id!=null).Select(c=>c.Id))){
                cards=overview.Cards.Where(c=>c.Id!=null).ToList();show(2);
            }
            foreach(var chart in panel.Controls.OfType<Trend>())chart.Invalidate();
        };
        f.FormClosed+=(s,e)=>redraw.Dispose();redraw.Start();
        show(page);f.Show();f.Activate();
    }
    static Label Caption(Control host,string text,int x,int y,int w,int h,bool large){
        var l=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
        if(large)l.Font=new Font("Microsoft YaHei UI",14,FontStyle.Bold);
        host.Controls.Add(l);return l;
    }
    Button ActionButton(Control host,string text,int x,int y,int w,Action act){
        var b=new Button{Text=text,Bounds=new Rectangle(x,y,w,39),FlatStyle=FlatStyle.Flat,BackColor=BackColor,ForeColor=PanelArt.Mint,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>act();host.Controls.Add(b);return b;
    }
    sealed class Choice:Button {
        public int SelectedIndex;
        public event EventHandler Changed;
        readonly string[] values;
        internal readonly ContextMenuStrip choices=new ContextMenuStrip();
        public Choice(string[] entries,int selected){
            values=entries;SelectedIndex=Math.Max(0,Math.Min(entries.Length-1,selected));
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;
            AccessibleName=entries[SelectedIndex];
            if(!PanelArt.Light)choices.Renderer=new DarkMenuRenderer();
            for(int i=0;i<entries.Length;i++){
                int j=i;
                choices.Items.Add(new ToolStripMenuItem(entries[i],null,(s,e)=>{
                    if(SelectedIndex==j)return;SelectedIndex=j;AccessibleName=values[j];Invalidate();
                    if(Changed!=null)Changed(this,EventArgs.Empty);
                }));
            }
        }
        protected override void OnClick(EventArgs e){
            for(int i=0;i<choices.Items.Count;i++)((ToolStripMenuItem)choices.Items[i]).Checked=i==SelectedIndex;
            choices.MinimumSize=new Size(Width,0);choices.Show(this,new Point(0,Height));
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Parent.BackColor);
            using(var shape=DrawingStyle.Round(new RectangleF(1,1,Width-2,Height-2),7))
            using(var fill=new SolidBrush(BackColor))
            using(var border=new Pen(Focused?PanelArt.Mint:Color.FromArgb(50,PanelArt.Muted))){
                g.FillPath(fill,shape);g.DrawPath(border,shape);
            }
            TextRenderer.DrawText(g,values[SelectedIndex],Font,new Rectangle(9,0,Width-38,Height),ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            using(var pen=new Pen(PanelArt.Muted,1.6f))g.DrawLines(pen,new[]{new Point(Width-24,15),new Point(Width-19,20),new Point(Width-14,15)});
        }
        protected override void Dispose(bool disposing){if(disposing)choices.Dispose();base.Dispose(disposing);}
    }
    Choice Combo(Control host,int x,int y,int w,string[] names,int selected){
        var box=new Choice(names,selected){Bounds=new Rectangle(x,y,w,35),BackColor=BackColor,ForeColor=PanelArt.Ink};
        host.Controls.Add(box);return box;
    }
    void Pick(Control p,string title,int y,string[] names,int n,Action<int> change){
        Caption(p,title,24,y,205,31,false);
        var choice=Combo(p,227,y,240,names,n);
        choice.Changed+=(s,e)=>{change(choice.SelectedIndex);p.Invalidate(true);};
    }
    void MenuPick(Control p,int index,int y,string text){
        var m=(ToolStripMenuItem)menu.Items[index];var items=m.DropDownItems.Cast<ToolStripMenuItem>().ToList();
        Pick(p,m.Text,y,items.Select(i=>i.Text).ToArray(),items.FindIndex(i=>i.Checked),n=>items[n].PerformClick());
    }
    void Toggle(Control p,int y,ToolStripMenuItem m){
        var box=new CheckBox{Text=m.Text,Checked=m.Checked,Bounds=new Rectangle(25,y,435,30)};
        box.Click+=(s,e)=>{m.PerformClick();box.Checked=m.Checked;};p.Controls.Add(box);
    }
}
