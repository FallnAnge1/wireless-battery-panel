using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using System.Windows.Forms;
using System.Runtime.InteropServices;

public sealed class LastLevel {
    public string Id,Physical,Name,Transport;
    public DateTime Utc;
    public int Percent;
    [XmlIgnore]public DateTime Missing,Waiting;
    [XmlIgnore]public int MissCount;
}
sealed class LastReadings {
    readonly Dictionary<string,LastLevel> levels=new Dictionary<string,LastLevel>();
    readonly string path;
    static readonly XmlSerializer format=new XmlSerializer(typeof(List<LastLevel>));
    bool changed;
    public LastReadings(string root){
        path=Path.Combine(root,"last-levels.xml");
        try{
            if(File.Exists(path))using(var file=File.OpenRead(path)){
                foreach(var v in (List<LastLevel>)format.Deserialize(file))
                    if(v!=null&&!String.IsNullOrEmpty(v.Id)&&!String.IsNullOrEmpty(v.Name)&&v.Percent>=0&&v.Percent<=100&&v.Utc>DateTime.MinValue&&v.Utc<=DateTime.UtcNow.AddMinutes(1))levels[v.Id]=v;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidOperationException){}
    }
    void Save(){
        if(!changed)return;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using(var file=File.Create(path+".tmp"))format.Serialize(file,levels.Values.ToList());
            if(File.Exists(path))File.Replace(path+".tmp",path,null);else File.Move(path+".tmp",path);
            changed=false;
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidOperationException){}
    }
    static void Display(OverviewItem card,LastLevel last,DateTime now,bool boot){
        var local=last.Utc.ToLocalTime();
        string stamp=local.ToString(local.Date==now.ToLocalTime().Date?"HH:mm:ss":"MM-dd HH:mm");
        string hint=boot?"正在检测":last.Missing!=default(DateTime)?"确认连接中":
            (now-last.Waiting).TotalSeconds>=60?"可能休眠":"等待响应";
        card.Online=null;
        card.Status=new ConnectionMonitor.Status{Battery=new Receiver.Reading{Percent=last.Percent},Tone=2,
            Connection=last.Transport+" · "+hint,Source="上次电量 · "+stamp,SampleTime=local,IsLast=true};
    }
    public List<OverviewItem> Startup(){
        var list=new List<OverviewItem>();
        foreach(var v in levels.Values){
            var c=new OverviewItem{Id=v.Id,Name=v.Name,Transport=v.Transport};
            Display(c,v,DateTime.UtcNow,true);list.Add(c);
        }
        return list;
    }
    public void Apply(List<OverviewItem> cards,InventorySnapshot scan,DateTime now){
        var observed=new HashSet<string>();
        foreach(var c in cards){
            if(String.IsNullOrEmpty(c.Id))continue;
            observed.Add(c.Id);
            var d=scan==null?null:scan.Devices.Find(e=>e.Id==c.Id);
            LastLevel last;levels.TryGetValue(c.Id,out last);
            if(d==null && last==null)continue;
            string physical=d==null?null:d.NameKey??d.ContainerId;
            bool bt=c.Transport=="蓝牙";
            bool absent=d!=null&&d.Connected==false&&c.Status.Battery==null;
            if(last!=null&&d!=null&&!absent&&(last.Transport!=d.Transport||
                (!String.IsNullOrEmpty(physical)&&!String.IsNullOrEmpty(last.Physical)&&last.Physical!=physical))){
                levels.Remove(c.Id);changed=true;last=null;
            }
            if(d!=null&&c.Status.Battery!=null&&!c.Status.IsLast){
                if(c.Id!="hi98"&&!d.IsG3m&&!d.IsLogitech&&!bt&&d.ReaderPath==null)continue;
                var at=c.Status.SampleTime;
                if(at==default(DateTime))at=d.SampledAt;
                if(at==default(DateTime))at=scan.Scanned;
                var utc=at==default(DateTime)?now:at.ToUniversalTime();
                int value=c.Status.Battery.Percent;
                if(last==null||last.Utc!=utc||last.Percent!=value||last.Name!=c.Name||last.Physical!=physical){
                    levels[c.Id]=new LastLevel{Id=c.Id,Physical=physical,Name=c.Name,Transport=c.Transport,Percent=value,Utc=utc};
                    changed=true;
                }else{last.Missing=last.Waiting=default(DateTime);last.MissCount=0;}
                c.Online=true;continue;
            }
            if(last==null)continue;
            if(absent&&bt&&scan.BluetoothOk){levels.Remove(c.Id);changed=true;continue;}
            if(absent&&scan.UsbOk&&!bt){
                if(ConfirmMissing(last,now))continue;
            }else if(d!=null&&!absent){last.Missing=default(DateTime);last.MissCount=0;}
            if(last.Waiting==default(DateTime))last.Waiting=now;
            Display(c,last,now,false);
        }
        foreach(var last in levels.Values.ToList()){
            if(observed.Contains(last.Id))continue;
            if(scan!=null&&(last.Transport=="蓝牙"?scan.BluetoothOk:scan.UsbOk)&&ConfirmMissing(last,now))continue;
            if(last.Waiting==default(DateTime))last.Waiting=now;
            var c=new OverviewItem{Id=last.Id,Name=last.Name,Transport=last.Transport};
            Display(c,last,now,false);cards.Add(c);
        }
        Save();
    }
    bool ConfirmMissing(LastLevel last,DateTime now){
        if(last.Missing==default(DateTime))last.Missing=now;
        if(++last.MissCount<2||(now-last.Missing).TotalSeconds<60)return false;
        levels.Remove(last.Id);changed=true;return true;
    }
}
sealed partial class BatteryWindow {
    readonly LastReadings memory=new LastReadings(AppStorage.Root);
    readonly Timer retry=new Timer(),resumeCheck=new Timer{Interval=1000};
    [StructLayout(LayoutKind.Sequential)]struct IdleInfo {public uint Size,Tick;}
    [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref IdleInfo info);
    bool wasIdle;
    static bool Idle(){
        var data=new IdleInfo{Size=8};
        return GetLastInputInfo(ref data)&&unchecked((uint)Environment.TickCount-data.Tick)>6000;
    }
    readonly Dictionary<string,int> retryCounts=new Dictionary<string,int>();
    void StartMemory(){
        resumeCheck.Tick+=async(s,e)=>{
            if(busy||exiting||retry.Enabled)return;
            bool idle=Idle(),resumed=wasIdle&&!idle;
            wasIdle=idle;
            if(resumed)await RefreshBattery(true,false,true);
        };
        retry.Tick+=async(s,e)=>{
            if(busy)return;
            retry.Stop();await RefreshBattery(true,true);
        };
        var list=memory.Startup();
        if(list.Count>0){
            overview.SetCards(list.OrderBy(c=>c.Id=="hi98"?0:1).ThenBy(c=>c.Name).ToList());
            Reorder();ApplyAppearance();time.Text="正在更新设备电量…";
        }
    }
    void PlanRetry(bool isRetry,bool exception){
        retry.Stop();
        var waiting=new HashSet<string>();
        foreach(var c in overview.Cards)
            if(c.Id!=null&&(c.Status.IsLast||c.Pending))waiting.Add(c.Id);
        if(exception&&waiting.Count==0)waiting.Add("scan");
        foreach(var id in retryCounts.Keys.Where(id=>!waiting.Contains(id)).ToList())retryCounts.Remove(id);
        if(waiting.Count==0){resumeCheck.Stop();wasIdle=false;}
        else if(!resumeCheck.Enabled){wasIdle=Idle();resumeCheck.Start();}
        int next=3;
        foreach(string id in waiting){
            int attempt;
            if(!retryCounts.TryGetValue(id,out attempt))attempt=0;
            else if(isRetry)attempt=Math.Min(3,attempt+1);
            retryCounts[id]=attempt;next=Math.Min(next,attempt);
        }
        if(next<3){retry.Interval=new[]{2000,4000,8000}[next];retry.Start();}
    }
}
