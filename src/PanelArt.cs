using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class PanelArt {
    public static bool Light;public static Color Mint=Color.FromArgb(88,229,197), Ink=Color.FromArgb(242,247,255), Muted=Color.FromArgb(162,180,204);
    public static void Box(Graphics g, RectangleF r,float radius,Color a,Color b){
        using(var path=DrawingStyle.Round(r,radius))
        using(var fill=new LinearGradientBrush(r,a,b,24f))
        using(var line=new Pen(Color.FromArgb(22,255,255,255))){
            g.FillPath(fill,path);g.DrawPath(line,path);
        }
    }
    public static void Glyph(Graphics g,float x,float y,float scale,string key){
        var save=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
        key=key.ToLowerInvariant();
        bool kb=key.Contains("键盘")||key.Contains("hi98")||key.Contains("hi75")||key.Contains("keyboard");
        bool mouse=key.Contains("鼠标")||key.Contains("mouse")||key.Contains("g3m")||key.Contains("gpw")||key.Contains("g pro");
        bool audio=key.Contains("耳机")||key.Contains("buds")||key.Contains("pods")||key.Contains("head");
        Color c=kb?Color.FromArgb(137,185,255):mouse?Mint:audio?Color.FromArgb(196,164,255):Color.FromArgb(151,215,241);
        if(Light)c=kb?Color.FromArgb(34,94,170):mouse?Mint:audio?Color.FromArgb(116,66,177):Color.SteelBlue;
        Box(g,new RectangleF(0,0,46,46),14,Color.FromArgb(46,c),Color.FromArgb(16,c));
        using(var p=new Pen(c,1.8f))using(var b=new SolidBrush(c)){
            p.StartCap=p.EndCap=LineCap.Round;
            if(kb){
                using(var path=DrawingStyle.Round(new RectangleF(9,14,28,18),4))g.DrawPath(p,path);
                for(int i=0;i<5;i++)for(int j=0;j<2;j++)g.FillEllipse(b,13+4.5f*i,18+j*4,2,2);
                g.DrawLine(p,18,27,28,27);g.DrawLine(p,14,27,15,27);g.DrawLine(p,31,27,32,27);
            }else if(mouse){
                using(var path=DrawingStyle.Round(new RectangleF(14,9,18,28),9))g.DrawPath(p,path);
                g.DrawLine(p,23,14,23,18);g.DrawLine(p,14,22,32,22);g.DrawLine(p,23,10,23,12);
            }else if(audio){
                g.DrawArc(p,11,11,24,24,180,180);g.DrawArc(p,15,15,16,16,205,130);g.DrawArc(p,22,26,11,10,0,95);
                foreach(int pos in new[]{11,29})using(var path=DrawingStyle.Round(new RectangleF(pos,22,6,11),3))g.DrawPath(p,path);
            }else{
                g.FillEllipse(b,21,21,4,4);
                foreach(int d in new[]{14,25})foreach(int ang in new[]{-52,128})g.DrawArc(p,23-d/2f,23-d/2f,d,d,ang,104);
            }
        }
        g.Restore(save);
    }
    public static void Card(Graphics g,OverviewItem item,float y,float w,float s,int threshold,float phase,float displayed,bool hover){
        var st=item.Status;int? n=st.Battery==null?(int?)null:st.Battery.Percent;
        bool charging=st.ChargeText=="正在充电";
        Color level=!n.HasValue?Muted:n<=10?Color.FromArgb(255,110,125):n<=threshold&&threshold>0?Color.FromArgb(255,190,96):Mint;
        if(Light&&n.HasValue&&n<=threshold)level=n<=10?Color.Firebrick:Color.FromArgb(161,90,0);
        using(var shadow=DrawingStyle.Round(new RectangleF(3,y+4,w-6,104*s),15*s))using(var fill=new SolidBrush(Color.FromArgb(Light?18:48,0,0,0)))g.FillPath(fill,shadow);
        Box(g,new RectangleF(1,y+1,w-2,104*s),15*s,Light?Color.White:hover?Color.FromArgb(45,64,90):Color.FromArgb(33,46,67),Light?(hover?Color.FromArgb(219,241,250):Color.FromArgb(248,251,255)):Color.FromArgb(24,34,51));
        Glyph(g,15*s,y+30*s,s,item.Name+" "+item.Id);
        float x=w-51*s,cy=y+53*s;
        using(var track=new Pen(Light?Color.FromArgb(217,230,240):Color.FromArgb(53,70,92),5*s))
        using(var gradient=new LinearGradientBrush(new PointF(x-32*s,cy-32*s),new PointF(x+32*s,cy+32*s),level,level==Mint?(Light?Color.FromArgb(21,129,205):Color.FromArgb(92,165,255)):ControlPaint.Light(level)))
        using(var line=new Pen(gradient,5*s)){
            var circle=new RectangleF(x-32*s,cy-32*s,64*s,64*s);
            g.DrawEllipse(track,circle);line.StartCap=line.EndCap=LineCap.Round;
            if(displayed>0)g.DrawArc(line,circle,-90,System.Math.Min(360,displayed*3.6f));
            if(charging&&n>0){
                line.Color=Color.FromArgb(165,255,255,255);
                g.DrawArc(line,circle,-90+phase*n.Value*3.2f,n.Value*.4f);
            }
        }
        using(var f=new Font("Segoe UI",18*s,FontStyle.Bold,GraphicsUnit.Pixel))
        TextRenderer.DrawText(g,n.HasValue?n.Value+"%":"—",f,new Rectangle((int)(x-31*s),(int)(cy-16*s),(int)(62*s),(int)(32*s)),level,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
        string detail=st.ChargeText!=null?st.ChargeText+" · "+(st.Source??"").Split(new[]{" · ⚡ "},System.StringSplitOptions.None)[0]:n.HasValue?st.Source:st.Detail;
        bool generic=item.Name=="LEOBOG 键盘（型号未确认）";string[] rows={generic?"LEOBOG 键盘":item.Name,st.Connection,generic&&detail=="设备上报"?"设备上报 · 型号待确认":detail};
        Color dot=st.Tone==1||item.Online==true?Mint:st.Tone==2?Color.FromArgb(255,190,96):Muted;
        using(var b=new SolidBrush(dot))g.FillEllipse(b,76*s,y+51*s,6*s,6*s);
        for(int j=0;j<3;j++){
            int left=j==1?88:75;
            using(var font=new Font("Microsoft YaHei UI",s*(j==0?16:12),j==0?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            TextRenderer.DrawText(g,rows[j]??"",font,new Rectangle((int)(left*s),(int)(y+(j==0?16:j==1?42:64)*s),(int)(w-(left+95)*s),(int)(24*s)),j==0?Ink:j==1?(Light?Color.FromArgb(55,80,105):Color.FromArgb(211,223,240)):charging?Mint:Muted,TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter);
        }
    }
}
