using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class History {
    internal class Sample {public DateTime At;public int Level;}
    public Dictionary<string,List<Sample>> Series=new Dictionary<string,List<Sample>>();
    public Dictionary<string,string> Names=new Dictionary<string,string>();
    public string Error="";
    string path=Path.Combine(AppStorage.Root,"history.tsv");
    DateTime clean;
    static string Encode(string s){return Convert.ToBase64String(Encoding.UTF8.GetBytes(s));}
    static string Decode(string s){return Encoding.UTF8.GetString(Convert.FromBase64String(s));}
    static string Line(string id,string name,Sample s){return s.At.Ticks+"\t"+s.Level+"\t"+Encode(id)+"\t"+Encode(name);}
    public History(){
        try{
            if(File.Exists(path))foreach(string row in File.ReadLines(path)){
                var p=row.Split('\t');long t;int n;
                if(p.Length!=4||!long.TryParse(p[0],out t)||t<DateTime.UtcNow.AddDays(-7).Ticks||t>DateTime.UtcNow.Ticks||!int.TryParse(p[1],out n)||n< -1||n>100)continue;
                try{Add(Decode(p[2]),Decode(p[3]),new Sample{At=new DateTime(t,DateTimeKind.Utc),Level=n});}catch(FormatException){}
            }
        }catch(Exception){Error="读取历史记录失败";}
    }
    void Add(string id,string name,Sample s){
        if(!Series.ContainsKey(id))Series[id]=new List<Sample>();
        Series[id].Add(s);Names[id]=name;
    }
    public void Record(List<OverviewItem> cards){
        var now=DateTime.UtcNow;var seen=new HashSet<string>();var lines=new List<string>();
        foreach(var item in cards){
            if(String.IsNullOrEmpty(item.Id)||item.Status.IsLast)continue;
            seen.Add(item.Id);
            int n=item.Status.Battery==null||item.Online==false?-1:item.Status.Battery.Percent;
            if(n<0)continue;
            if(Series.ContainsKey(item.Id)&&Series[item.Id].Count>0){
                var list=Series[item.Id];var last=list[list.Count-1];
                Names[item.Id]=item.Name;
                if(last.Level==n&&(now-last.At).TotalMinutes<5)continue;
            }
            var sample=new Sample{At=now,Level=n};
            Add(item.Id,item.Name,sample);lines.Add(Line(item.Id,item.Name,sample));
        }
        foreach(var entry in Series){
            var list=entry.Value;
            if(list.Count==0||list[list.Count-1].Level<0)continue;
            if(seen.Contains(entry.Key)&&cards.Exists(c=>c.Id==entry.Key&&c.Status.Battery!=null&&c.Online!=false))continue;
            var gap=new Sample{At=now,Level=-1};list.Add(gap);lines.Add(Line(entry.Key,Names[entry.Key],gap));
        }
        if(Error.Length>0)return;
        try{
            if(now>=clean){
                var keep=new List<string>();
                foreach(var entry in Series){
                    entry.Value.RemoveAll(s=>s.At<now.AddDays(-7));
                    foreach(var s in entry.Value)keep.Add(Line(entry.Key,Names[entry.Key],s));
                }
                File.WriteAllLines(path+".tmp",keep);
                if(File.Exists(path))File.Replace(path+".tmp",path,null);else File.Move(path+".tmp",path);
                clean=now.AddHours(6);
            }else if(lines.Count>0)File.AppendAllLines(path,lines);
        }catch(Exception){Error="历史记录暂存于内存，请检查目录权限";}
    }
}

sealed class Trend:Control {
    public History Data;public string Key;public int Hours=24;
    public Trend(){DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        var now=DateTime.UtcNow;var start=now.AddHours(-Hours);
        float x=51,w=Width-84,y=35,h=Height-82;
        using(var grid=new Pen(Color.FromArgb(40,ForeColor)))
        using(var ink=new SolidBrush(ForeColor))
        using(var dot=new SolidBrush(PanelArt.Mint))
        using(var line=new Pen(PanelArt.Mint,2)){
            for(int i=0;i<=4;i++){
                float yy=y+i*h/4;
                g.DrawLine(grid,x,yy,x+w,yy);g.DrawString((100-i*25)+"%",Font,ink,4,yy-9);
                var label=start.AddHours(Hours*i/4.0).ToLocalTime().ToString(Hours==24?"HH:mm":"MM/dd");
                g.DrawString(label,Font,ink,x+w*i/4-20,y+h+10);
            }
            PointF prev=PointF.Empty;DateTime at=DateTime.MinValue;int count=0;
            if(Key!=null&&Data.Series.ContainsKey(Key))foreach(var s in Data.Series[Key]){
                if(s.At<start||s.At>now)continue;
                if(s.Level<0){prev=PointF.Empty;continue;}
                var pt=new PointF(x+(float)((s.At-start).TotalHours/Hours)*w,y+h*(100-s.Level)/100);
                if(!prev.IsEmpty&&(s.At-at).TotalMinutes<12)g.DrawLine(line,prev,pt);
                else g.FillEllipse(dot,pt.X-3,pt.Y-3,6,6);
                prev=pt;at=s.At;count++;
            }
            if(!prev.IsEmpty)g.FillEllipse(dot,prev.X-4,prev.Y-4,8,8);
            if(count<2)TextRenderer.DrawText(g,count==0?"等待设备上报电量":"已记录首个读数，后续采样将形成曲线",Font,ClientRectangle,ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
    }
}
