using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class NameEditorDialog:Form {
    static readonly Color Surface=Color.FromArgb(20,28,40),Field=Color.FromArgb(29,41,56),Ink=Color.FromArgb(231,239,248),Muted=Color.FromArgb(142,161,182),Mint=Color.FromArgb(109,231,194);
    int selectedDevice;readonly TextBox name=new TextBox();readonly Label count=new Label();
    public int SelectedDevice {get{return selectedDevice;}}
    public string CustomName {get{return name.Text;}}
    public NameEditorDialog(List<string> labels,List<string> aliases,int selected){
        Text="设备自定义名称";ClientSize=new Size(440,354);FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;BackColor=Surface;ForeColor=Ink;Font=new Font("Microsoft YaHei UI",9);AutoScaleMode=AutoScaleMode.Dpi;DoubleBuffered=true;
        AddText("自定义设备名称",24,22,350,28,14,Ink,true);
        AddText("让设备显示为你熟悉的名字",25,57,370,22,9,Muted,false);
        var close=new SoftButton("×",false){Bounds=new Rectangle(389,17,30,30),DialogResult=DialogResult.Cancel};Controls.Add(close);
        AddText("选择设备",25,98,300,20,9,Muted,false);
        var choose=new SoftButton("",false){Bounds=new Rectangle(25,124,390,38),LeftAligned=true};Controls.Add(choose);
        var deviceMenu=new ContextMenuStrip {Renderer=new DarkMenuRenderer(),ShowImageMargin=false,Font=Font,BackColor=Field,ForeColor=Ink};
        Action<int> select=index=>{selectedDevice=index;choose.Text=labels[index]+"   ⌄";name.Text=aliases[index]??"";};
        for(int i=0;i<labels.Count;i++){int index=i;deviceMenu.Items.Add(labels[i],null,(s,e)=>select(index));}
        choose.Click+=(s,e)=>deviceMenu.Show(choose,new Point(0,choose.Height+4));FormClosed+=(s,e)=>deviceMenu.Dispose();
        AddText("显示名称",25,176,300,20,9,Muted,false);
        var input=new InputSurface {Bounds=new Rectangle(25,202,390,46)};Controls.Add(input);
        name.BorderStyle=BorderStyle.None;name.BackColor=Field;name.ForeColor=Ink;name.MaxLength=40;name.Font=new Font("Microsoft YaHei UI",10);name.Bounds=new Rectangle(13,12,362,25);input.Controls.Add(name);name.Enter+=(s,e)=>{input.Active=true;input.Invalidate();};name.Leave+=(s,e)=>{input.Active=false;input.Invalidate();};
        count.SetBounds(354,256,61,20);count.TextAlign=ContentAlignment.MiddleRight;count.ForeColor=Muted;Controls.Add(count);
        AddText("留空并保存，即可恢复自动名称",25,256,320,20,8,Muted,false);
        name.TextChanged+=(s,e)=>count.Text=name.Text.Length+" / 40";
        var reset=new SoftButton("恢复自动名称",false){Bounds=new Rectangle(25,300,144,34)};reset.Click+=(s,e)=>{name.Clear();name.Focus();};Controls.Add(reset);
        var cancel=new SoftButton("取消",false){Bounds=new Rectangle(235,300,80,34),DialogResult=DialogResult.Cancel};Controls.Add(cancel);
        var save=new SoftButton("保存",true){Bounds=new Rectangle(327,300,88,34),DialogResult=DialogResult.OK};Controls.Add(save);AcceptButton=save;CancelButton=cancel;
        select(Math.Max(0,Math.Min(selected,labels.Count-1)));count.Text=name.Text.Length+" / 40";
        MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left&&e.Y<88){ReleaseCapture();SendMessage(Handle,0xa1,new IntPtr(2),IntPtr.Zero);}};
        Shown+=(s,e)=>{name.Focus();name.SelectAll();};
    }
    void AddText(string text,int x,int y,int w,int h,float size,Color color,bool bold){Controls.Add(new Label {Text=text,Bounds=new Rectangle(x,y,w,h),Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,BackColor=Surface});}
    protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);using(var shape=DrawingStyle.Round(new RectangleF(0,0,Width,Height),16)){var old=Region;Region=new Region(shape);if(old!=null)old.Dispose();}}
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using(var shape=DrawingStyle.Round(new RectangleF(.5f,.5f,Width-1,Height-1),16))using(var border=new Pen(Color.FromArgb(57,75,94)))e.Graphics.DrawPath(border,shape);}
    [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool ReleaseCapture();
    [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
    sealed class InputSurface:Panel {public bool Active;public InputSurface(){DoubleBuffered=true;BackColor=Surface;}protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using(var shape=DrawingStyle.Round(new RectangleF(.5f,.5f,Width-1,Height-1),9))using(var fill=new SolidBrush(Field))using(var pen=new Pen(Active?Mint:Color.FromArgb(53,70,88))){e.Graphics.FillPath(fill,shape);e.Graphics.DrawPath(pen,shape);}}}
    sealed class SoftButton:Button {
        readonly bool primary;bool hover;public bool LeftAligned;
        public SoftButton(string text,bool accent){Text=text;primary=accent;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Surface;ForeColor=Ink;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);}
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e){e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;Color fill=primary?(hover?Color.FromArgb(143,243,213):Mint):(hover?Color.FromArgb(43,58,75):Color.FromArgb(29,41,56));using(var shape=DrawingStyle.Round(new RectangleF(.5f,.5f,Width-1,Height-1),8))using(var brush=new SolidBrush(fill)){e.Graphics.FillPath(brush,shape);if(Focused)using(var outline=new Pen(primary?Color.FromArgb(218,255,243):Mint))e.Graphics.DrawPath(outline,shape);}TextRenderer.DrawText(e.Graphics,Text,Font,LeftAligned?new Rectangle(12,0,Width-24,Height):ClientRectangle,primary?Color.FromArgb(14,41,35):Ink,(LeftAligned?TextFormatFlags.Left|TextFormatFlags.EndEllipsis:TextFormatFlags.HorizontalCenter)|TextFormatFlags.VerticalCenter);}
    }
}
