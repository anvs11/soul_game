using UnityEngine;

namespace Game.UI
{
    // Bottom-left pixel coordinates. Textures are built once when a room is opened.
    internal sealed class CityPixels
    {
        private readonly int w,h;
        private readonly Color32[] pixels;
        internal CityPixels(int width,int height)
        {
            w=width; h=height;
            pixels=new Color32[w*h];
        }
        internal static Color32 Tint(int rgb) => new((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        internal void Dot(int x,int y,int rgb,byte alpha)
        {
            var c=Tint(rgb);
            c.a=alpha;
            pixels[y*w+x]=c;
        }
        internal void Box(int x,int y,int width,int height,int rgb)
        {
            var c=Tint(rgb);
            int start=Mathf.Max(0,x),end=Mathf.Min(w,x+width);
            for (int j=Mathf.Max(y,0);j<Mathf.Min(y+height,h);j++)
                for(int i=start;i<end;i++) pixels[j*w+i]=c;
        }
        internal void Frame(int x,int y,int a,int b,int fill,int edge=0x171723,int light=0)
        {
            Box(x,y,a,b,edge);
            Box(x+1,y+1,a-2,b-2,fill);
            if(light!=0) Box(x+1,y+b-2,a-2,1,light);
        }
        internal void Line(int x,int y,int dx,int dy,int rgb,int width=1)
        {
            int steps=Mathf.Max(1,Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy)));
            for(int i=0;i<=steps;i++) Box(x+i*dx/steps,y+i*dy/steps,width,width,rgb);
        }
        internal void Oval(int x,int y,int a,int b,int rgb,byte alpha=255)
        {
            for(int j=-b;j<=b;j++)
            {
                int r=Mathf.RoundToInt(a*Mathf.Sqrt(1f-j*j/(float)(b*b)));
                if(alpha==255) Box(x-r,y+j,r*2+1,1,rgb);
                else if(y+j>=0 && y+j<h)
                {
                    var c=Tint(rgb);
                    c.a=alpha;
                    for(int k=Mathf.Max(0,x-r);k<=Mathf.Min(w-1,x+r);k++) pixels[(y+j)*w+k]=c;
                }
            }
        }
        internal void Glow(int x,int y,int radius,int rgb,float power)
        {
            Color c=Tint(rgb);
            for(int j=Mathf.Max(y-radius,0);j<Mathf.Min(y+radius,h);j++)
            for(int i=Mathf.Max(x-radius,0);i<Mathf.Min(x+radius,w);i++)
            {
                float f=1-((x-i)*(x-i)+(y-j)*(y-j))/(float)(radius*radius);
                if(f<=0) continue;
                int index=j*w+i;
                var src=pixels[index];
                if(src.a==0) continue;
                pixels[index]=Color.Lerp(src,c,power*f*f*f);
            }
        }
        // Lowest opaque row in bottom-left coordinates. Recorded before Finish() makes the
        // texture unreadable, so callers can derive foot/ground anchors from the art itself.
        internal int LowestOpaqueRow(byte threshold=8)
        {
            for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                    if(pixels[y*w+x].a>=threshold) return y;
            return -1;
        }
        internal Color32[] CopyPixels() => (Color32[])pixels.Clone();
        internal Texture2D Finish(string name)
        {
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false)
                {name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            t.SetPixels32(pixels); t.Apply(false,true);
            return t;
        }
        internal Sprite Unit(string name)
        {
            var s=Sprite.Create(Finish(name),new Rect(0,0,w,h),Vector2.one*.5f,w,0,SpriteMeshType.FullRect);
            s.name=name;
            return s;
        }
    }
}
