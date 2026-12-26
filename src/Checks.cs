using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
sealed partial class BatteryWindow{
    void Shot(Control c,string dir,string name){
        using(var img=new Bitmap(c.Width,c.Height)){c.DrawToBitmap(img,new Rectangle(0,0,c.Width,c.Height));img.Save(Path.Combine(dir,name+".png"));}
    }
    void CheckTrayToggle(NotifyIcon icon){
        var release=typeof(NotifyIcon).GetMethod("OnMouseUp",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        Action<MouseButtons> click=button=>release.Invoke(icon,new object[]{new MouseEventArgs(button,1,0,0,0)});
        Hide();
        click(MouseButtons.Left);if(!Visible)throw new Exception("Show");
        click(MouseButtons.Right);if(!Visible||icon.ContextMenuStrip!=menu)throw new Exception("Menu");
        click(MouseButtons.Left);if(Visible)throw new Exception("Hide");
        click(MouseButtons.Right);if(Visible)throw new Exception("Right click");
        click(MouseButtons.Left);if(!Visible)throw new Exception("Restore");
    }
    async Task SuiteCheck(string directory){
        timer.Stop();ReadingCheck(directory);
        var original=overview.Cards.ToList();
        prefs.Theme=1;ApplyTheme();Shot(this,directory,"dark");
        history.Record(original);
        prefs.Order=new List<string>{original[1].Id,original[0].Id};
        Reorder();
        if(overview.Cards[0]!=original[1])throw new Exception("Order");
        prefs.Separate=true;SyncDeviceTrays();
        if(deviceTrays.Count!=original.Count||tray.Visible)throw new Exception("Separate");
        foreach(var item in deviceTrays.Values)CheckTrayToggle(item.Notify);
        prefs.Separate=false;prefs.Order.Clear();overview.SetCards(original);SyncDeviceTrays();
        if(deviceTrays.Count!=0||!tray.Visible)throw new Exception("Merge");
        CheckTrayToggle(tray);
        var stored=new History();
        if(!stored.Series.ContainsKey(original[0].Id))throw new Exception("History persistence");
        history.Record(new List<OverviewItem>());
        if(history.Series[original[0].Id].Last().Level!=-1)throw new Exception("Gap");
        history.Record(original);
        var now=DateTime.UtcNow;
        var series=history.Series[original[0].Id];series.Clear();
        for(int i=0;i<=288;i++)if(i<130||i>158)series.Add(new History.Sample{At=now.AddMinutes(-1440+i*5),Level=i<160?98-i/4:i<215?58+(i-160)*2/3:94-(i-215)/4});
        for(int page=0;page<4;page++){
            OpenCenter(page);await Task.Delay(90);Shot(center,directory,"page"+page);
            if(page==3){var graph=center.Controls[0].Controls.OfType<Trend>().First();graph.Hours=168;graph.Refresh();Shot(center,directory,"week");}
        }
        center.Close();
        OpenCenter(1);await Task.Delay(60);
        var opts=center.Controls[0].Controls.OfType<Choice>().ToArray();
        opts[1].choices.Items[1].PerformClick();
        if(!Preferences.Load().Separate||deviceTrays.Count!=original.Count)throw new Exception("Settings independent mode");
        opts[1].choices.Items[0].PerformClick();
        opts[3].choices.Items[3].PerformClick();
        if(timer.Interval!=60000||Preferences.Load().RefreshMode!=3)throw new Exception("Refresh setting");
        opts[3].choices.Items[0].PerformClick();
        center.Close();OpenCenter(2);await Task.Delay(60);
        center.Controls[0].Controls.OfType<Button>().First(v=>v.Text=="下移").PerformClick();
        if(Preferences.Load().Order[0]!=original[1].Id||overview.Cards[0].Id!=original[1].Id)throw new Exception("Move device");
        center.Controls[0].Controls.OfType<Button>().First(v=>v.Text=="上移").PerformClick();
        center.Close();
        prefs.Theme=2;ApplyTheme();Shot(this,directory,"light");
        OpenCenter(0);await Task.Delay(80);Shot(center,directory,"light-center");center.Close();
        prefs.Theme=1;ApplyTheme();Shot(this,directory,"dark");
        var m=Message.Create(Handle,0x218,(IntPtr)18,IntPtr.Zero);WndProc(ref m);
        if(!wake.Enabled)throw new Exception("Resume");wake.Stop();
        m=Message.Create(Handle,0x219,(IntPtr)7,IntPtr.Zero);WndProc(ref m);
        if(!wake.Enabled)throw new Exception("Device change");wake.Stop();
        File.WriteAllText(Path.Combine(directory,"suite.txt"),"PASS");
    }
}
