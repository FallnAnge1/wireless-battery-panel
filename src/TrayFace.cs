using System;
using System.Drawing;
using System.Drawing.Drawing2D;

static class TrayFace {
    // Hand-hinted digits for the six pixels available on a 16px taskbar.
    static readonly string[] tiny={
        "699996","262227","69124F","E1611E","359F11","F8E11E","688E96","F12244","696996","697116"
    };
    static Color Accent(int? n,int threshold,int row,bool deep){
        if(!n.HasValue)return deep?Color.FromArgb(74,91,113):Color.FromArgb(174,191,212);
        if(n<=10)return deep?Color.FromArgb(184,27,53):Color.FromArgb(255,124,138);
        if(threshold>0&&n<=threshold)return deep?Color.FromArgb(153,83,0):Color.FromArgb(255,193,87);
        return row==0?(deep?Color.FromArgb(0,108,91):Color.FromArgb(98,237,199)):(deep?Color.FromArgb(34,81,172):Color.FromArgb(148,194,255));
    }
    static void Number(Graphics g,RectangleF box,int? n,Color color,bool tinyMode){
        using(var ink=new SolidBrush(color)){
            float cx=box.X+box.Width/2,cy=box.Y+box.Height/2;
            if(!n.HasValue){
                float h=Math.Max(1,(float)Math.Round(box.Height*.17)),w=(float)Math.Round(box.Width*.44);
                g.FillRectangle(ink,(float)Math.Round(cx-w/2),(float)Math.Floor(cy-h/2),w,h);return;
            }
            string text=n.Value.ToString();
            if(tinyMode){
                int width=text.Length*5-1;
                int left=(int)Math.Round(cx-width*.5),top=(int)Math.Round(cy-3);
                var old=g.SmoothingMode;g.SmoothingMode=SmoothingMode.None;
                for(int i=0;i<text.Length;i++)for(int r=0;r<6;r++){
                    int bits=Convert.ToInt32(tiny[text[i]-'0'][r].ToString(),16);
                    for(int col=0;col<4;col++)if((bits&(8>>col))!=0)g.FillRectangle(ink,left+5*i+col,top+r,1,1);
                }
                g.SmoothingMode=old;return;
            }
            using(var path=new GraphicsPath())using(var family=new FontFamily("Segoe UI")){
                path.AddString(text,family,(int)FontStyle.Bold,64,PointF.Empty,StringFormat.GenericTypographic);
                var b=path.GetBounds();
                float sy=Math.Min(box.Height,box.Width/b.Width*b.Height*1.23f)/b.Height;
                float sx=Math.Min(box.Width/b.Width,sy*1.07f);
                using(var m=new Matrix(sx,0,0,sy,cx-(b.Left+b.Width/2)*sx,cy-(b.Top+b.Height/2)*sy))path.Transform(m);
                g.FillPath(ink,path);
            }
        }
    }
    public static void Draw(Graphics g,int size,int? first,int? second,bool dual,int threshold,int style,bool light){
        g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;
        float u=size/16f,h=dual?size/2f:size;
        for(int r=0;r<(dual?2:1);r++){
            int? n=r==0?first:second;
            float y=r*h;
            bool badge=style==3;
            Color accent=Accent(n,threshold,r,light&&!badge);
            Color ink=badge?Color.FromArgb(10,27,45):accent;
            float height=h-2*u,width=size-2*u,center=y+h/2;
            if(badge){
                var rect=new RectangleF(0,y+(dual&&r==1?.45f*u:0),size,h-(dual?.45f*u:0));
                using(var path=DrawingStyle.Round(rect,(dual?1.8f:3.8f)*u))
                using(var fill=new LinearGradientBrush(rect,ControlPaintLight(accent),accent,80f)){
                    g.FillPath(fill,path);
                    if(light)using(var edge=new Pen(Color.FromArgb(110,20,46,71),.85f*u))g.DrawPath(edge,path);
                }
                if(!dual){width=13.7f*u;height=11.2f*u;}
            }
            if(style==1){
                center-=.6f*u;height=h-2.2f*u;
                using(var track=new SolidBrush(Color.FromArgb(65,accent)))g.FillRectangle(track,u,y+h-u,14*u,u);
                if(n.HasValue)using(var fill=new SolidBrush(accent))g.FillRectangle(fill,u,y+h-u,14*u*n.Value/100f,u);
            }
            if(style==2){
                float top=dual?y+.75f*u:3*u,bh=dual?6.5f*u:10*u;
                using(var shape=DrawingStyle.Round(new RectangleF(.6f*u,top,13.3f*u,bh),1.4f*u))
                using(var pen=new Pen(accent,1.1f*u))
                using(var fill=new SolidBrush(accent)){
                    g.DrawPath(pen,shape);g.FillRectangle(fill,15*u,center-1.4f*u,u,2.8f*u);
                    if(n.HasValue&&n>0)g.FillRectangle(fill,2.2f*u,top+1.6f*u,10.1f*u*n.Value/100f,bh-3.2f*u);
                    if(!n.HasValue)g.FillRectangle(fill,5*u,center-.5f*u,4*u,u);
                }
                continue;
            }
            Number(g,new RectangleF((size-width)/2,center-height/2,width,height),n,ink,dual&&size==16);
        }
    }
    static Color ControlPaintLight(Color c){return Color.FromArgb(c.R+(255-c.R)/5,c.G+(255-c.G)/5,c.B+(255-c.B)/5);}
    static readonly string[] seven={
        "0E11111111110E","040C040404040E","0E11010204081F","1E01010E01011E","02060A121F0202",
        "1F10101E01011E","0E10101E11110E","1F010204080808","0E11110E11110E","0E11110F01010E"
    };
    static void Crisp(Graphics g,int? n,int center,int top,Color c){
        using(var brush=new SolidBrush(c)){
            if(!n.HasValue){g.FillRectangle(brush,center-3,top+3,6,1);return;}
            string digits=n.Value.ToString();
            int x=center-(digits.Length==3?7:digits.Length==2?5:2);
            foreach(char d in digits){
                bool narrow=d=='1'&&digits.Length==3;
                for(int y=0;y<7;y++){
                    int bits=Convert.ToInt32(seven[d-'0'].Substring(2*y,2),16);
                    for(int j=0;j<5;j++)if((bits&(16>>j))!=0)g.FillRectangle(brush,x+j-(narrow?1:0),top+y,1,1);
                }
                x+=narrow?4:6;
            }
        }
    }
    static Color Mix(Color a,Color b,float amount){
        return Color.FromArgb((int)(a.R+(b.R-a.R)*amount),(int)(a.G+(b.G-a.G)*amount),(int)(a.B+(b.B-a.B)*amount));
    }
    public static void Desktop(Graphics g,int size,int? first,int? second,bool dual,int threshold,int style,bool light,int charging,float pulse){
        g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;
        float u=size/16f,h=dual?size/2f:size;
        bool plate=style==5,rail=style==6,deep=light&&!plate;
        if(plate){
            var box=new RectangleF(0,0,size,size);
            using(var p=DrawingStyle.Round(box,3*u))
            using(var b=new LinearGradientBrush(box,Color.FromArgb(47,64,84),Color.FromArgb(13,23,39),90f))
            using(var edge=new Pen(Color.FromArgb(95,136,167,196),u)){
                g.FillPath(b,p);g.DrawPath(edge,p);
            }
        }
        for(int row=0;row<(dual?2:1);row++){
            int? n=row==0?first:second;
            bool active=(charging&(1<<row))!=0;
            Color ink=Accent(n,threshold,row,deep);
            if(n.HasValue&&n>10&&n>threshold&&!deep)ink=row==0?Color.FromArgb(119,248,212):Color.FromArgb(152,207,255);
            if(active)ink=Mix(ink,deep?Color.Black:Color.White,.62f*pulse);
            float y=row*h;
            bool compact=dual&&size==16;
            float inset=rail?3*u:0;
            if(rail&&(!active||n==100)){
                int length=(int)(h-2*u),x=0,top=(int)(y+u),w=Math.Max(2,(int)(2*u));
                int value=n.HasValue?(int)Math.Ceiling(length*n.Value/100f):0;
                g.SmoothingMode=SmoothingMode.None;
                using(var b=new SolidBrush(Color.FromArgb(75,ink)))g.FillRectangle(b,x,top,w,length);
                using(var b=new SolidBrush(ink))g.FillRectangle(b,x,top+length-value,w,value);
                if(active&&value>0)using(var b=new SolidBrush(deep?Color.Black:Color.White))g.FillRectangle(b,x,top+length-1-(int)((value-1)*pulse),w,1);
                g.SmoothingMode=SmoothingMode.AntiAlias;
            }
            if(active&&(!dual||n<100)){
                float bw=dual?3*u:4*u;
                float bh=dual?6*u:9*u;
                float bx=dual?0:0.2f*u,by=y+(h-bh)/2;
                if(rail)bx=0;
                using(var b=new SolidBrush(Mix(ink,deep?Color.Black:Color.White,pulse)))
                    g.FillPolygon(b,new[]{new PointF(bx+bw*.70f,by),new PointF(bx,by+bh*.57f),new PointF(bx+bw*.43f,by+bh*.57f),new PointF(bx+bw*.22f,by+bh),new PointF(bx+bw,by+bh*.39f),new PointF(bx+bw*.58f,by+bh*.39f)});
                inset=bw+.4f*u;
            }
            if(compact&&rail&&n==100){
                g.SmoothingMode=SmoothingMode.None;
                using(var brush=new SolidBrush(ink)){
                    int t=row*9;
                    g.FillRectangle(brush,4,t,1,7);g.FillRectangle(brush,3,t+1,1,1);
                    foreach(int x in new[]{6,11}){
                        g.FillRectangle(brush,x+1,t,2,1);g.FillRectangle(brush,x+1,t+6,2,1);
                        g.FillRectangle(brush,x,t+1,1,5);g.FillRectangle(brush,x+3,t+1,1,5);
                    }
                }
                g.SmoothingMode=SmoothingMode.AntiAlias;
            }else if(compact&&!plate){
                g.SmoothingMode=SmoothingMode.None;
                Crisp(g,n,rail||active&&n<100?9:7+(n==100||n<10||!n.HasValue?1:0),row*9,ink);
                g.SmoothingMode=SmoothingMode.AntiAlias;
            }else{
                float margin=plate?u:0;
                float height=dual?(plate?6:7)*u:(plate?11:13)*u;
                Number(g,new RectangleF(inset+margin,y+(h-height)/2,size-inset-2*margin,height),n,ink,compact&&plate);
            }
        }
    }

}
