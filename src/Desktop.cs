using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Collections.Generic;

sealed partial class BatteryWindow {
    readonly Timer wake=new Timer();
    void ApplyTheme(){
        bool light=prefs.Theme==2;
        if(prefs.Theme==0)try{using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))light=k!=null&&Convert.ToInt32(k.GetValue("AppsUseLightTheme",1))==1;}catch{}
        PanelArt.Light=light;
        PanelArt.Ink=light?Color.FromArgb(22,42,65):Color.FromArgb(242,247,255);
        PanelArt.Muted=light?Color.FromArgb(77,99,124):Color.FromArgb(162,180,204);
        PanelArt.Mint=light?Color.FromArgb(0,119,103):Color.FromArgb(88,229,197);
        BackColor=overview.BackColor=light?Color.FromArgb(232,239,247):Color.FromArgb(14,21,34);
        Controls[0].ForeColor=Controls[1].ForeColor=PanelArt.Ink;
        time.ForeColor=PanelArt.Muted;options.ForeColor=PanelArt.Mint;
        menu.Renderer=light?(ToolStripRenderer)new ToolStripSystemRenderer():new DarkMenuRenderer();
        Invalidate(true);
    }
    void Schedule(){
        int seconds=prefs.RefreshMode==1?10:prefs.RefreshMode==2?30:prefs.RefreshMode==3?60:
            overview.Cards.Exists(c=>c.Status.ChargeText=="正在充电")?8:
            overview.Cards.Exists(c=>c.Status.IsLast||c.Pending)?10:overview.Cards.Count==0?45:overview.Cards.Exists(c=>c.Online==false||c.Status.Battery==null)?12:
            Visible?15:40;
        timer.Interval=seconds*1000;
    }
    void Reorder(){
        overview.SetCards(overview.Cards.OrderBy(c=>{int rank=prefs.Order.IndexOf(c.Id);return rank<0?int.MaxValue:rank;}).ToList());
        SyncDeviceTrays();
    }
    void AttachTray(NotifyIcon icon){
        icon.ContextMenuStrip=menu;
        icon.MouseUp+=(s,e)=>{
            if(e.Button!=MouseButtons.Left||exiting)return;
            if(Visible)Hide();
            else {Show();Activate();}
        };
    }
    void SetupDesktop(){
        ApplyTheme();AttachTray(tray);VisibleChanged+=(s,e)=>{if(!exiting)Schedule();};
        wake.Interval=1600;wake.Tick+=async(s,e)=>{if(busy)return;wake.Stop();await RefreshBattery(true);};
        menu.Items.Insert(menu.Items.Count-1,new ToolStripMenuItem("设置…",null,(s,e)=>OpenCenter(0)));
        menu.Items.Insert(menu.Items.Count-1,new ToolStripMenuItem("电量记录…",null,(s,e)=>OpenCenter(3)));
    }
    protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(exiting||!IsHandleCreated||wake==null||prefs==null)return;
        if((m.Msg==0x218&&(m.WParam.ToInt32()==18||m.WParam.ToInt32()==7))||
           (m.Msg==0x219&&(m.WParam.ToInt32()==7||m.WParam.ToInt32()==0x8000||m.WParam.ToInt32()==0x8004))){
            wake.Stop();wake.Start();
        }
        if(m.Msg==0x1A&&Controls.Count>9)BeginInvoke(new Action(()=>{if(!exiting){if(prefs.Theme==0){ApplyTheme();if(center!=null&&!center.IsDisposed)OpenCenter(0);}SyncDeviceTrays();}}));
    }
    void DisposeDesktop(){
        wake.Dispose();
        if(center!=null&&!center.IsDisposed)center.Dispose();
    }
    void Individual(){
        var ids=new HashSet<string>();
        if(prefs.Separate)foreach(var card in overview.Cards){
            if(String.IsNullOrEmpty(card.Id))continue;
            ids.Add(card.Id);DeviceTray item;
            if(!deviceTrays.TryGetValue(card.Id,out item)){
                item=new DeviceTray();deviceTrays[card.Id]=item;AttachTray(item.Notify);
            }
            item.Update(card,prefs.Threshold,prefs.TrayStyle);
        }
        foreach(var id in deviceTrays.Keys.Where(id=>!ids.Contains(id)).ToList()){deviceTrays[id].Dispose();deviceTrays.Remove(id);}
        if(tray.Visible!=(ids.Count==0))tray.Visible=ids.Count==0;
    }
}
