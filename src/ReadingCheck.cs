using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

sealed partial class BatteryWindow {
    void ReadingCheck(string directory){
        var old=overview.Cards.ToList();
        string root=Path.Combine(directory,"memory");
        var mem=new LastReadings(root);
        var stamp=DateTime.UtcNow.AddMinutes(-4);
        var inv=new InventorySnapshot{UsbOk=true,BluetoothOk=true,Scanned=stamp};
        var kb=new DeviceEntry{Id="hi98",Name="HI98 Pro",Transport="2.4G",NameKey="usb:keyboard"};
        var mouse=new DeviceEntry{Id="usb:mouse",Name="G3M PRO",Transport="2.4G",NameKey="usb:mouse",IsG3m=true};
        inv.Devices.Add(kb);inv.Devices.Add(mouse);
        Func<DeviceEntry,int?,OverviewItem> card=(d,n)=>new OverviewItem{Id=d.Id,Name=d.Name,Transport=d.Transport,
            Online=n.HasValue,Status=new ConnectionMonitor.Status{SampleTime=stamp,Tone=1,Connection="2.4G · 已连接",
            ChargeText=n.HasValue?"正在充电":null,Battery=n.HasValue?new Receiver.Reading{Percent=n.Value}:null}};
        var list=new List<OverviewItem>{card(kb,94),card(mouse,38)};
        mem.Apply(list,inv,stamp);
        mem=new LastReadings(root);
        var startup=mem.Startup();
        if(startup.Count!=2||startup.Any(c=>!c.Status.IsLast||c.Status.ChargeText!=null))throw new Exception("Restart data");
        list=new List<OverviewItem>{card(kb,null),card(mouse,37)};
        mem.Apply(list,inv,stamp.AddSeconds(3));
        if(list[0].Status.Battery.Percent!=94||!list[0].Status.IsLast||list[0].Status.SampleTime.ToUniversalTime()!=stamp||list[1].Status.IsLast)throw new Exception("Independent cache");
        list=new List<OverviewItem>{card(kb,null),card(mouse,null)};
        mem.Apply(list,inv,stamp.AddSeconds(71));overview.SetCards(list);ApplyAppearance();SyncDeviceTrays();
        if(iconValue!=94||!tray.Text.Contains("37%")||glow.Enabled||!list[0].Status.Connection.Contains("休眠"))throw new Exception("Sleep");
        time.Text="共 2 个设备 · 等待更新";Shot(this,directory,"last-level");
        PlanRetry(false,false);if(!retry.Enabled||retry.Interval!=2000)throw new Exception("Retry 1");
        PlanRetry(true,false);if(retry.Interval!=4000)throw new Exception("Retry 2");
        PlanRetry(true,false);if(retry.Interval!=8000)throw new Exception("Retry 3");
        PlanRetry(true,false);if(retry.Enabled)throw new Exception("Retry cutoff");
        var failed=new List<OverviewItem>();mem.Apply(failed,null,stamp.AddSeconds(80));
        if(failed.Count!=2||failed.Any(c=>!c.Status.IsLast))throw new Exception("Timeout fallback");
        var book=new History();book.Record(failed);
        if(book.Series.ContainsKey(mouse.Id))throw new Exception("Cached history");
        list=new List<OverviewItem>{card(kb,91),card(mouse,0)};
        mem.Apply(list,inv,stamp.AddSeconds(89));overview.SetCards(list);SyncDeviceTrays();PlanRetry(false,false);
        if(iconValue!=91||retryCounts.Count!=0||list.Any(c=>c.Status.IsLast)||list[1].Status.Battery.Percent!=0)throw new Exception("Recovery");
        inv.Devices.Remove(mouse);
        var one=new List<OverviewItem>{card(kb,91)};mem.Apply(one,inv,stamp.AddSeconds(90));
        if(one.Count!=2)throw new Exception("Transient scan");
        one=new List<OverviewItem>{card(kb,91)};mem.Apply(one,inv,stamp.AddSeconds(151));
        if(one.Count!=1||new LastReadings(root).Startup().Count!=1)throw new Exception("USB removal");
        kb.NameKey="usb:replacement";
        one=new List<OverviewItem>{card(kb,null)};mem.Apply(one,inv,stamp.AddSeconds(160));
        if(one[0].Status.Battery!=null||new LastReadings(root).Startup().Count!=0)throw new Exception("Replaced device reused battery");
        var fresh=new LastReadings(root);
        var headset=new DeviceEntry{Id="bt:test",Name="蓝牙耳机",Transport="蓝牙",Connected=true};
        inv.Devices.Add(headset);
        fresh.Apply(new List<OverviewItem>{card(headset,86)},inv,stamp.AddSeconds(165));
        headset.Connected=false;
        var offline=new List<OverviewItem>{card(headset,null)};
        fresh.Apply(offline,inv,stamp.AddSeconds(170));
        if(fresh.Startup().Count!=0||offline[0].Status.Battery!=null)throw new Exception("Bluetooth disconnect");
        overview.SetCards(old);ApplyAppearance();SyncDeviceTrays();
        File.WriteAllText(Path.Combine(directory,"cache-check.txt"),"PASS restart, missing read, timestamps, independent readings, sleep, tray, retries, timeouts, history, recovery, zero, removal and replacement");
    }
}
