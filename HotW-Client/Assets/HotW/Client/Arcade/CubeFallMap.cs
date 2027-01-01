using HotW.Shared;

namespace HotW.Client
{
    sealed partial class CubeFall
    {
        // One cell per room, with north at the top. Read the same links as
        // movement without asking the pathfinder to solve the floor.
        void DrawServiceMap()
        {
            const int span=84;
            int size=maze.Size,step=span/(size-1);
            int pad=(span-step*(size-1))/2;
            int radius=step>=14?2:1,link=step>=14?3:1;
            const int bg=0x080e0f, trim=0x4b6260, node=0x78918c, visited=0xb7ccad;
            const int cube=0xffffff, exit=0xff7458;
            // Keep the cube clear of the inset. A wide dead band prevents
            // repeated side changes while crossing the centre of the room.
            if(maze.Z<14 && maze.Slide<=ServiceMaze.Pan/2)
            {
                if(maze.X>38)mapLeft=true;
                if(maze.X<-38)mapLeft=false;
            }
            int x=mapLeft?15:PixelScreen.W-span-16,y=15;
            p.Box(x-8,y-8,span+17,span+31,trim);
            p.Box(x-7,y-7,span+15,span+29,bg);
            int left=x+pad,top=y+pad;
            for(int r=0;r<maze.Count;r++)
            {
                int u=left+r%size*step,v=top+r/size*step;
                if(maze.Open(r,1))p.Box(u+1,v-link/2,step-1,link,trim);
                if(maze.Open(r,2))p.Box(u-link/2,v+1,link,step-1,trim);
                p.Box(u-radius,v-radius,radius*2+1,radius*2+1,maze.Seen[r]?visited:node);
            }
            // A hollow exit keeps both marks readable in the last room.
            int ex=left+maze.Hole%size*step,ey=top+maze.Hole/size*step;
            int cx=left+maze.Room%size*step,cy=top+maze.Room/size*step;
            int rim=radius+2;
            p.Box(ex-rim,ey-rim,rim*2+1,rim*2+1,exit);
            p.Box(ex-rim+1,ey-rim+1,rim*2-1,rim*2-1,bg);
            int half=maze.Hole==maze.Room?radius:radius+1;
            p.Box(cx-half,cy-half,2*half+1,2*half+1,cube);
            int line=y+span+11;
            p.Box(x-4,line-4,span+9,1,trim);
            p.Box(x+2,line+1,5,5,cube);
            p.Text("YOU",x+11,line,cube);
            p.Box(x+45,line,7,7,exit);
            p.Box(x+46,line+1,5,5,bg);
            p.Text("EXIT",x+56,line,exit);
        }
    }
}
