using UnityEngine;

namespace HotW.Client
{
    // The tube takes a little 320 x 224 framebuffer. Top-left drawing coordinates.
    sealed class PixelScreen
    {
        public const int W = 320, H = 224;
        public readonly Texture2D Texture;
        readonly Color32[] pixels = new Color32[W * H];

        public PixelScreen()
        {
            Texture = new Texture2D(W,H,TextureFormat.RGBA32,false);
            Texture.filterMode = FilterMode.Point;
            Texture.wrapMode = TextureWrapMode.Clamp;
        }
        public void Clear() { System.Array.Clear(pixels,0,pixels.Length); }
        public void Capture(Color32[] buffer){System.Array.Copy(pixels,buffer,pixels.Length);}
        public void Slide(Color32[] buffer,int x,int y)
        {
            int w=W-Mathf.Abs(x);
            if(w<=0)return;
            for(int j=Mathf.Max(0,y);j<Mathf.Min(H,H+y);j++)
                System.Array.Copy(buffer,(H-1-j+y)*W+Mathf.Max(0,-x),pixels,(H-1-j)*W+Mathf.Max(0,x),w);
        }
        public void Present()
        {
            Texture.SetPixels32(pixels);
            Texture.Apply(false);
        }
        static Color32 Rgb(int c) { return new Color32((byte)(c >> 16),(byte)(c >> 8),(byte)c,255); }
        // A single reusable depth surface belongs to the stationary room.
        // During a pan the cube is in the passage between the two baked views.
        float[] roomDepth;
        bool writingDepth,testingDepth;
        float origin,du,dv;
        public void ResetDepth()
        {
            if(roomDepth==null)roomDepth=new float[W*H];
            for(int i=0;i<roomDepth.Length;i++)roomDepth[i]=-1000;
        }
        public void Surface(float z,float dx,float dy)
        {
            origin=z;du=dx;dv=dy;writingDepth=true;
        }
        public void Actor(float z,float dx=0,float dy=0)
        {
            origin=z;du=dx;dv=dy;testingDepth=true;
        }
        public void EndDepth(){writingDepth=testingDepth=false;}
        // Spill from the white cube falls on the floor. Leave intervening
        // geometry opaque even when the cube disappears entirely behind it.
        public void Spill(int x,int y,int strength)
        {
            const int radius=29;
            for(int j=Mathf.Max(0,y-21);j<=Mathf.Min(H-1,y+21);j++)
            for(int i=Mathf.Max(0,x-radius);i<=Mathf.Min(W-1,x+radius);i++)
            {
                int d=(i-x)*(i-x)+2*(j-y)*(j-y);
                if(d>=radius*radius)continue;
                int k=(H-1-j)*W+i;
                if(roomDepth[k]>-999)continue;
                int glow=(radius*radius-d)*strength/(800+5*d);
                Color32 c=pixels[k];
                pixels[k]=new Color32((byte)Mathf.Min(255,c.r+glow),(byte)Mathf.Min(255,c.g+glow),
                    (byte)Mathf.Min(255,c.b+glow*4/5),255);
            }
        }
        int left,top,right=W,bottom=H;
        // Temporary bounds for an actor vanishing behind a passage wall.
        public void Clip(int l=0,int t=0,int r=W,int b=H)
        {
            left=Mathf.Max(0,l);top=Mathf.Max(0,t);
            right=Mathf.Min(W,r);bottom=Mathf.Min(H,b);
        }
        public void Box(int x,int y,int w,int h,int c)
        {
            int l = Mathf.Max(left,x), r = Mathf.Min(x+w,right), t = Mathf.Max(top,y), b = Mathf.Min(bottom,y+h);
            if (l >= r || t >= b) return;
            Color32 color = Rgb(c);
            for (int j=t; j<b; j++)
            {
                int k=(H-1-j)*W;
                if(writingDepth)
                {
                    float depth=origin+(j+.5f)*dv+(l+.5f)*du;
                    for(int i=l;i<r;i++,depth+=du)
                    {
                        if(depth+.1f<roomDepth[k+i])continue;
                        roomDepth[k+i]=depth;
                        pixels[k+i]=color;
                    }
                }
                else if(testingDepth)
                {
                    float z=origin+(j+.5f)*dv+(l+.5f)*du;
                    for(int i=l;i<r;i++,z+=du)if(z>=roomDepth[k+i])pixels[k+i]=color;
                }
                else for (int i=l;i<r;i++) pixels[k+i]=color;
            }
        }
        public void Dot(int x,int y,int c) { Box(x,y,1,1,c); }
        // Blend into the live ripples, still respecting the normal actor depth test.
        public void MixDot(int x,int y,int c,float amount)
        {
            if(amount<=0 || x<0 || x>=W || y<0 || y>=H)return;
            if(amount<1)
            {
                Color32 under=pixels[(H-1-y)*W+x];
                c=Blend((under.r<<16)|(under.g<<8)|under.b,c,amount);
            }
            Dot(x,y,c);
        }
        public void Disc(int x,int y,int radius,int c)
        {
            for (int j=-radius;j<=radius;j++)
            {
                int half=(int)Mathf.Sqrt(radius*radius-j*j);
                Box(x-half,y+j,half*2+1,1,c);
            }
        }
        public static int Blend(int a,int b,float t)
        {
            return ((int)Mathf.Lerp(a>>16,b>>16,t)<<16) |
                ((int)Mathf.Lerp((a>>8)&255,(b>>8)&255,t)<<8) | (int)Mathf.Lerp(a&255,b&255,t);
        }
        const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!.-:+/<>?";
        // Five-bit rows for a compact signwriter's alphabet.
        static readonly string[] Glyphs = {
            "0E11111F111111","1E11111E11111E","0F10101010100F","1E11111111111E","1F10101E10101F",
            "1F10101E101010","0F10101711110F","1111111F111111","0E04040404040E","0702020202120C",
            "11121418141211","1010101010101F","111B1515111111","11191513111111","0E11111111110E",
            "1E11111E101010","0E11111115120D","1E11111E141211","0F10100E01011E","1F040404040404",
            "1111111111110E","11111111110A04","1111111515150A","11110A040A1111","11110A04040404","1F01020408101F",
            "0E11131519110E","040C040404040E","0E11010204081F","1E01010E01011E","02060A121F0202",
            "1F10101E01011E","0E10101E11110E","1F010204080808","0E11110E11110E","0E11110F01010E",
            "04040404040004","00000000000606","0000001F000000","00040000000400","0004041F040400",
            "01020204080810","02040810080402","08040201020408","0E110102040004"
        };
        static readonly byte[,] Font = MakeFont();
        static byte[,] MakeFont()
        {
            byte[,] f=new byte[128,7];
            for(int i=0;i<Glyphs.Length;i++) for(int y=0;y<7;y++)
                f[Alphabet[i],y]=System.Convert.ToByte(Glyphs[i].Substring(y*2,2),16);
            return f;
        }
        public void Text(string s,int x,int y,int c,int size=1,bool centre=false,bool logo=false)
        {
            if(centre)x-=(s.Length*6-1)*size/2;
            for(int i=0;i<s.Length;i++) for(int j=0;j<7;j++)
            {
                int bits=Font[s[i]&127,j];
                int shift=logo?(6-j)*size/4:0;
                for(int k=0;k<5;k++) if((bits&(16>>k))!=0)
                    Box(x+i*6*size+k*size+shift,y+j*size,size+(logo?1:0),size,c);
            }
        }
    }
}
