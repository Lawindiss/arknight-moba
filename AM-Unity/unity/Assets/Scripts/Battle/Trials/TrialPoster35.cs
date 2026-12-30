#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Globalization;
using UnityEngine;
using Object=UnityEngine.Object;

namespace AshLan
{
    // Separate the optional local callsign from the gameplay identifier. Text is rasterised by
    // the Windows text service, with no markup interpretation and no OS account lookup.
    internal static class TrialAlias35
    {
        [StructLayout(LayoutKind.Sequential)] struct Size {internal int w,h;}
        [StructLayout(LayoutKind.Sequential)] struct Dib
        {
            public int size,w,h;public short planes,bits;
            public int compression,bytes,xppm,yppm,used,important;
        }
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref Dib info,uint use,out IntPtr bits,IntPtr memory,uint offset);
        [DllImport("gdi32.dll",CharSet=CharSet.Unicode)] static extern IntPtr CreateFontW(int h,int w,int a,int b,int weight,uint i,uint u,uint s,uint charset,uint outp,uint clip,uint quality,uint family,string face);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern uint SetTextColor(IntPtr dc,uint value);
        [DllImport("gdi32.dll")] static extern int SetBkMode(IntPtr dc,int mode);
        [DllImport("gdi32.dll",CharSet=CharSet.Unicode)] static extern bool GetTextExtentPoint32W(IntPtr dc,string s,int len,out Size extent);
        [DllImport("gdi32.dll",CharSet=CharSet.Unicode)] static extern bool TextOutW(IntPtr dc,int x,int y,string text,int count);
        internal static Texture2D Name(string label)
        {
            if(string.IsNullOrWhiteSpace(label)||label=="Player")return null;
            var dc=CreateCompatibleDC(IntPtr.Zero);
            if(dc==IntPtr.Zero)return null;
            IntPtr font=IntPtr.Zero,bmp=IntPtr.Zero,oldFont=IntPtr.Zero,oldBmp=IntPtr.Zero;
            try
            {
                font=CreateFontW(-90,0,0,0,900,0,0,0,1,0,0,4,0,"Microsoft YaHei UI");
                if(font==IntPtr.Zero)return null;
                oldFont=SelectObject(dc,font);
                if(!GetTextExtentPoint32W(dc,label,label.Length,out Size ext)||ext.w<1||ext.w>4090||ext.h<1||ext.h>280)return null;
                int w=ext.w+6,h=ext.h+6;
                var dib=new Dib{size=40,w=w,h=h,planes=1,bits=32};
                bmp=CreateDIBSection(dc,ref dib,0,out IntPtr ptr,IntPtr.Zero,0);
                if(bmp==IntPtr.Zero||ptr==IntPtr.Zero)return null;
                oldBmp=SelectObject(dc,bmp);
                var raw=new byte[w*h*4];Marshal.Copy(raw,0,ptr,raw.Length);
                SetTextColor(dc,0xffffff);SetBkMode(dc,1);
                if(!TextOutW(dc,3,3,label,label.Length))return null;
                Marshal.Copy(ptr,raw,0,raw.Length);
                int left=w,right=0,low=h,high=0;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(raw[(y*w+x)*4]>0)
                {left=Math.Min(x,left);right=Math.Max(x,right);low=Math.Min(y,low);high=Math.Max(y,high);}
                if(right<left||high<low)return null;
                int width=right-left+1,height=high-low+1;
                var pixels=new Color32[width*height];
                for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                    pixels[y*width+x]=new Color32(17,20,23,raw[((low+y)*w+left+x)*4]);
                var name=new Texture2D(width,height,TextureFormat.RGBA32,false,false){wrapMode=TextureWrapMode.Clamp};
                name.SetPixels32(pixels);name.Apply(false,true);return name;
            }
            finally
            {
                if(oldBmp!=IntPtr.Zero)SelectObject(dc,oldBmp);
                if(oldFont!=IntPtr.Zero)SelectObject(dc,oldFont);
                if(bmp!=IntPtr.Zero)DeleteObject(bmp);
                if(font!=IntPtr.Zero)DeleteObject(font);
                DeleteDC(dc);
            }
        }
    }
    // A single render pass at export resolution. Buttons, chat, the mouse pointer and the
    // screen aspect ratio never enter the PNG. The resulting texture is reused until exit.
    internal sealed class TrialPoster35
    {
        readonly TrialAtlas35 book;
        readonly TrialReport35 r;
        readonly bool portrait;
        readonly int fmt;
        float dx,dy,scale;
        static readonly Color silver=new Color32(181,189,197,255),warm=new Color32(246,232,205,255),
            red=new Color32(255,73,54,255),gold=new Color32(255,196,83,255),ash=new Color32(178,182,187,255),
            ink=new Color32(17,20,23,255),dark=new Color32(69,69,72,255);
        Color Accent=>!r.win?ash:r.score==35?gold:r.score>=18?red:r.score>0?warm:silver;
        internal TrialPoster35(TrialAtlas35 data,TrialReport35 report,int format)
        {book=data;r=report;fmt=format;portrait=format==1;}
        void Set(float x=0,float y=0,float factor=1){dx=x;dy=y;scale=factor;}
        Rect Box(float x,float y,float w,float h)=>new Rect(dx+x*scale,dy+y*scale,w*scale,h*scale);
        void Draw(string key,float x,float y,float sx=1,float sy=1)
        {
            var s=book[key];
            Graphics.DrawTexture(Box(x+s.ox*sx,y+s.oy*sy,s.w*sx,s.h*sy),book.atlas,book.UV(s),0,0,0,0);
        }
        void Fill(float x,float y,float w,float h,Color color)
        {
            Graphics.DrawTexture(Box(x,y,w,h),Texture2D.whiteTexture,new Rect(0,0,1,1),0,0,0,0,
                new Color(color.r*.5f,color.g*.5f,color.b*.5f,.5f));
        }
        void Line(string text,float x,float y,float max,bool code=false,float sx=1,float sy=1)
        {
            string prefix=code?"c":"n";float sum=0;
            foreach(char ch in text)sum+=book[prefix+ch].advance;
            float stretch=Mathf.Min(sx,max/Mathf.Max(sum,1));
            foreach(char ch in text)
            {
                var key=prefix+ch;Draw(key,x,y,stretch,sy);x+=book[key].advance*stretch;
            }
        }
        void Bar(float x,float y,float w,float h)
        {
            uint seed=r.id=="T"?1u:17u;
            for(int i=0;i<12;i++)seed+=(uint)((i+1)*(r.values[i]+3));
            float Next(){seed=unchecked(seed*1664525+1013904223);return seed*(1f/4294967296f);}
            for(float p=x;p<x+w;){float bw=1.28f+Mathf.Floor(Next()*(portrait?4.7f:4.4f));
                Fill(p,y,bw,h,ink);p+=bw+1.5f+Next()*3;}
        }
        void Player(Texture2D name,float x,float y,float max,float height)
        {
            if(name==null){Draw("player",x,y);return;}
            float h=Mathf.Min(height,Mathf.Max(24,max*name.height/name.width));
            float w=Mathf.Min(max,h*name.width/name.height);
            Graphics.DrawTexture(Box(x,y-h*.5f,w,h),name);
        }
        void Layer(Texture2D digits,Texture2D name)
        {
            Set();
            if(portrait)Draw("badge"+r.RankKey,-430,140,1,.94f);
            else Draw("badge"+r.RankKey,0,0);
            if(portrait)Set(-10,136,.81f);
            Graphics.DrawTexture(Box(67,336,digits.width*.5f,digits.height*.5f),digits);
            int right=r.score<10?491:674;
            Draw("crest"+r.RankKey,right-92,0);
            float step=(right+102-87)/35f;
            for(int i=0;i<35;i++)
            {
                var color=i<r.score?Accent:dark;
                for(int j=0;j<12;j++)
                    Fill(87+step*i+5.4f*(12-j)/12f,633+j,step-(i%5==4?6:3.7f),1.04f,color);
            }
            for(int i=1;i<=7;i++)Fill(84+step*(5*i)-3,651,1.3f,5,new Color32(134,133,131,255));
            Draw("cap",right+118,636);
            if(portrait)Set(-31,47,1.035f);else Set();
            Line(r.kills.ToString("D2",CultureInfo.InvariantCulture),88,769,83);
            Line(r.deaths.ToString("D2",CultureInfo.InvariantCulture),224,769,83);
            Line(r.cs.ToString(CultureInfo.InvariantCulture),354,769,132);
            Line(r.Amount,544,769,207); Line(r.Timer,802,769,220);
            if(portrait)Set(-21,194,.854f);else Set();
            for(int i=0;i<3;i++)
            {
                int x=88+416*i;Draw("sum"+Contract35.Sum(r.values,i*4,4),x,0);
                for(int j=0;j<4;j++)Draw(r.id+(4*i+j)+"_"+r.values[4*i+j],x+37+88*j,964);
            }
            Set();
            if(portrait)
            {
                Fill(63,731,106,5,Accent);Fill(0,1116,1080,6,Accent);
                Player(name,133,1190,321,41);
                Draw("op"+r.hero,659,1191,1.04f,1.12f);Draw("lv"+r.level,1009,1192,1.16f,1.16f);
                Line(r.code,67,1288,380,true,1.23f,1.19f);Bar(481,1268,302,43);
            }
            else
            {
                for(int i=0;i<245;i+=2)Fill(1341-i*66f/245,835+i,10,2.02f,Accent);
                Player(name,1435,900,254,38);
                Draw("op"+r.hero,1509,970);Draw("lv"+r.level,1839,972);
                Line(r.code,1377,1034,314,true);Bar(1703,1019,137,28);
            }
        }
        internal Texture2D Compose()
        {
            var was=RenderTexture.active;bool srgb=GL.sRGBWrite;
            Texture2D bg=null,digits=null,name=null,result=null; RenderTexture buffer=null;
            try
            {
                bg=TrialAtlas35.Read(r.id+(portrait?"P":fmt==2?"UHD":"HD")+".jpg");
                digits=TrialAtlas35.Read("rank"+r.score+".png");
                try{name=TrialAlias35.Name(r.player);}catch(Exception){Debug.LogWarning("CC35 using local player label");}
                int width=bg.width,height=bg.height;
                buffer=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                RenderTexture.active=buffer;
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                GL.PushMatrix();
                try
                {
                    float w=portrait?1080:1920,h=portrait?1350:1080;
                    GL.LoadPixelMatrix(0,w,h,0);GL.Clear(true,true,Color.black);
                    Graphics.DrawTexture(new Rect(0,0,w,h),bg);Layer(digits,name);
                }
                finally{GL.PopMatrix();}
                result=new Texture2D(width,height,TextureFormat.RGB24,false,false){name="Trial report",wrapMode=TextureWrapMode.Clamp};
                result.ReadPixels(new Rect(0,0,width,height),0,0,false);result.Apply(false,false);
                return result;
            }
            catch{if(result!=null)Object.Destroy(result);throw;}
            finally
            {
                GL.sRGBWrite=srgb;RenderTexture.active=was;
                if(buffer!=null)RenderTexture.ReleaseTemporary(buffer);
                if(bg!=null)Object.Destroy(bg);if(name!=null)Object.Destroy(name);if(digits!=null)Object.Destroy(digits);
            }
        }
    }
}
#endif
