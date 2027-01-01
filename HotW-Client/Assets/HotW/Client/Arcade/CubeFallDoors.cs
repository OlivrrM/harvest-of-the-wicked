using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    sealed partial class CubeFall
    {
        // Both cameras draw the same local coordinates. U runs across the sill,
        // D points out of the room, Y is height above the host floor.
        bool projectRoom,roomSolid;
        int outwardX,outwardZ;
        float baseY;
        V RoomPoint(V v)
        {
            float y=131+v.Z*.82f+v.Y*.74f;
            return new V(160+v.X*(.830f+y*.001f),y,v.Z);
        }
        // Interpolate world Z across each projected face. A taller object
        // can hide the cube many pixels above the object's ground footprint.
        void DepthPlane(V a,V b,V c)
        {
            float x=b.X-a.X,y=b.Y-a.Y,u=c.X-a.X,v=c.Y-a.Y;
            float det=x*v-y*u;
            if(Mathf.Abs(det)<.0001f)
            {
                if(orthographicRoom)p.Actor(a.Z);
                return;
            }
            float dx=((b.Z-a.Z)*v-(c.Z-a.Z)*y)/det;
            float dy=((c.Z-a.Z)*x-(b.Z-a.Z)*u)/det;
            float origin=a.Z-a.X*dx-a.Y*dy;
            if(orthographicRoom)p.Actor(origin,dx,dy);
            else p.Surface(origin,dx,dy);
        }
        void DoorAxes(int side,float floor)
        {
            outwardX=ServiceMaze.DX[side];outwardZ=ServiceMaze.DZ[side];baseY=floor;
        }
        V Jamb(float u,float d,float y)
        {
            if(!projectRoom)
            {
                // Recess the shutter into the last grid cell along the wall.
                d=84-(84-d)*.62f;
                y*=.45f;
            }
            return new V(d*outwardX-u*outwardZ,baseY-y,d*outwardZ+u*outwardX);
        }
        void Sill(float l,float r,float near,float far,float y,int c)
        {
            Face(Jamb(l,near,y),Jamb(r,near,y),Jamb(r,far,y),Jamb(l,far,y),c);
        }
        void PanelFace(float l,float r,float d,float low,float top,int c)
        {
            Face(Jamb(l,d,low),Jamb(r,d,low),Jamb(r,d,top),Jamb(l,d,top),c);
        }
        void DoorSolid(float l,float r,float near,float far,float low,float top,int c)
        {
            roomSolid=projectRoom && top>1;
            float u=l>0?l:r;
            if(projectRoom && outwardX!=0)u=outwardX>0?l:r;
            if(roomSolid)
            {
                float opposite=u==l?r:l;
                Face(Jamb(opposite,near,low),Jamb(opposite,far,low),
                    Jamb(opposite,far,top),Jamb(opposite,near,top),Shade(c,115));
                PanelFace(l,r,outwardZ>0?near:far,low,top,Shade(c,139));
            }
            Face(Jamb(u,near,low),Jamb(u,far,low),Jamb(u,far,top),Jamb(u,near,top),Shade(c,119));
            PanelFace(l,r,projectRoom && outwardZ>0?far:near,low,top,Shade(c,178));
            Sill(l,r,near,far,top,c);
            Line(Jamb(l,near,top),Jamb(r,near,top),Shade(c,314));
            roomSolid=false;
        }
        // A short inclined steel shutter set into the shaft wall. Each strip
        // sits on the same moving slab as the rails. The leaf retracts on approach.
        void DrawServiceDoor(float floor,float light)
        {
            DoorAxes(serviceSide,floor);
            // A flush maintenance panel in the shaft's own violet paint.
            int steel=PixelScreen.Blend(Void,0x393274,light);
            int dark=PixelScreen.Blend(Void,0x211a4c,light);
            float across=x*outwardZ-z*outwardX,along=x*outwardX+z*outwardZ;
            float open=deck==serviceDeck ?
                Ease((along-42)/26)*Ease((35-Mathf.Abs(across))/19)*Ease((56-floor)/44):0;
            if(entry>0)open=Mathf.Max(open,Ease(entry*3));
            int lit=PixelScreen.Blend(steel,0xb4b990,open);
            Sill(-23,23,61,84,0,dark);
            Sill(-20,20,63,84,0,PixelScreen.Blend(dark,0x020207,open));
            DoorSolid(-20,20,63,66,0,1,steel);
            for(int k=-4;k<=4;k++)Sill(k*4-1,k*4+1,63,66,1,dark);
            for(int k=9;k>=0;k--)
            {
                float v=k*1.6f+open*16;
                if(v>=16)continue;
                float t=Mathf.Min(16,v+1.6f);
                Face(Jamb(-17,66+v,v*.85f),Jamb(17,66+v,v*.85f),
                    Jamb(17,66+t,t*.85f),Jamb(-17,66+t,t*.85f),Shade(steel,166+k*3));
                if(k%5==0)Line(Jamb(-17,66+v,v*.85f),Jamb(17,66+v,v*.85f),steel);
            }
            DoorSolid(-21,21,81,85,0,17,dark);
            DoorSolid(-9,9,79,83,15,18,steel);
            Sill(-5,5,79,81,18,lit);
            Sill(4,7,79,81,18,PixelScreen.Blend(steel,0x877db9,light*.74f));
            for(int i=-1;i<=1;i+=2)
            {
                float a=i*19;
                DoorSolid(a-2,a+2,65,82,0,6,steel);
                DoorSolid(a-2,a+2,74,82,6,14,steel);
                DoorSolid(a-2,a+2,79,83,14,17,steel);
                Sill(a-1,a+1,66,71,6,dark);
            }
        }

        // One battered fire door held open against its stop. The hinge and
        // free edge have matching footprints in ServiceMaze.Solid.
        V Leaf(float t,float y,float offset)
        {
            return Jamb(ServiceMaze.Hinge(activeSide)*(ServiceMaze.HalfDoor+ServiceMaze.Swing*t-offset),
                leafLimit-ServiceMaze.Reach*t,y);
        }
        int activeSide,leafLimit;
        void Inset(float l,float r,float b,float t,int c)
        {
            Face(Leaf(l,b,1),Leaf(r,b,1),Leaf(r,t,1),Leaf(l,t,1),c);
        }
        void OpenLeaf(int side,int limit,int tile,int lamp)
        {
            activeSide=side;leafLimit=limit;
            int h=side==2?24:36;
            int iron=Shade(tile,97);
            Face(Leaf(0,0,0),Leaf(1,0,0),Leaf(1,h,0),Leaf(0,h,0),Shade(tile,43));
            // Seal the end grain and the hinge all the way into the jamb.
            for(int i=0;i<2;i++)
                Face(Leaf(i,0,0),Leaf(i,0,3),Leaf(i,h,3),Leaf(i,h,0),Shade(tile,69));
            Inset(.05f,.95f,2,h-2,iron);
            Inset(.1f,.9f,3,6,Shade(tile,58));
            Inset(.26f,.72f,h-13,h-5,0x050809);
            Inset(.3f,.69f,h-12,h-11,Shade(lamp,92));
            if(side==clueSide && clue==RoomClue.Glass)
            {
                // A split across the little inspection pane.
                Line(Leaf(.31f,h-6,1),Leaf(.54f,h-10,1),Shade(lamp,120));
                Line(Leaf(.54f,h-10,1),Leaf(.47f,h-13,1),Shade(lamp,95));
                Line(Leaf(.54f,h-10,1),Leaf(.69f,h-8,1),Shade(lamp,99));
            }
            Inset(.11f,.89f,h-19,h-16,Shade(tile,35));
            Line(Leaf(.14f,h-16,1),Leaf(.86f,h-16,1),Shade(lamp,128));
            Face(Leaf(0,h,0),Leaf(1,h,0),Leaf(1,h,3),Leaf(0,h,3),Shade(tile,175));
            Line(Leaf(1,h,1),Leaf(1,0,1),Shade(tile,150));
            Line(Leaf(0,h,0),Leaf(1,h,0),Shade(lamp,128));
        }
        // The camera sees the north face head on, the two side passages
        // in section, and the near passage cut away to keep the cube visible.
        void DrawPassage(int side,int tile,int lamp,bool seen)
        {
            DoorAxes(side,0);
            int limit=outwardX!=0?ServiceMaze.W:ServiceMaze.H;
            int w=ServiceMaze.HalfDoor,edge=limit+ServiceMaze.Threshold;
            int height=side==0?51:side==2?18:33;
            int casing=Shade(tile,167),concrete=Shade(tile,104);
            int far=edge+37;
            // A continuation of the floor beyond the wall, fading into black.
            Sill(-w-4,w+4,limit-3,far,0,0x020303);
            for(int i=0;i<9;i++)
                Sill(-w,w,limit-5+i*3,limit-2+i*3,0,Shade(tile,119-i*14));
            if(side==0)
            {
                PanelFace(-w,w,edge+18,0,56,0x020404);
                for(int i=-1;i<=1;i+=2)
                {
                    int u=i*w;
                    Face(Jamb(u,edge+17,0),Jamb(u,limit,0),Jamb(u,limit,height),
                        Jamb(u,edge+17,height),Shade(tile,i>0?40:67));
                }
            }
            if(outwardX!=0)
            {
                // Wall on the far side of the tunnel, with a receding baseboard.
                float u=-outwardX*w;
                Face(Jamb(u,limit,0),Jamb(u,far,0),Jamb(u,far,height),Jamb(u,limit,height),Shade(tile,48));
                Line(Jamb(u,limit,3),Jamb(u,far,3),0x070909);
            }
            DoorSolid(-w,w,limit-4,limit,0,1,seen?Shade(lamp,132):Shade(tile,201));
            for(int j=-1;j<=1;j+=2)
            {
                float u=j*w;
                float l=j<0?u-6:u,r=l+6;
                // The nearer jamb is cut short on the east/west walls.
                int h=outwardX*j>0?10:height;
                DoorSolid(l,r,limit-6,edge+10,0,h,concrete);
                DoorSolid(l,r,limit-6,limit-2,0,h,casing);
                DoorSolid(l-1,r+1,limit-7,limit,0,6,Shade(tile,71));
                Line(Jamb(u,limit-6,6),Jamb(u,limit-6,h),Shade(tile,225));
                if(outwardX!=0)
                    DoorSolid(l,r,edge+6,edge+11,0,h,Shade(tile,69));
            }
            if(side==0)
            {
                DoorSolid(-w-6,w+6,limit-6,edge, height-2,height+5,concrete);
                DoorSolid(-10,10,limit-8,limit-5,height-2,height+2,Shade(tile,66));
                PanelFace(-8,8,limit-8,height-1,height+1,Shade(lamp,174));
            }
            else if(side==2)
                DoorSolid(-w-6,w+6,edge+13,edge+16,12,16,concrete);
            roomSolid=true;
            OpenLeaf(side,limit,tile,lamp);
            roomSolid=false;
        }
    }
}
