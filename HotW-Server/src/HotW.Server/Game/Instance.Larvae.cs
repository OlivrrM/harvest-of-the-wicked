using HotW.Shared;

namespace HotW.Server.Game;

public sealed partial class Instance
{
    const float BodyReach = LarvaPose.Pitch * LarvaPose.Links;

    static bool HuntsGrub(ServerEntity hunter, ServerEntity prey) =>
        hunter.TypeId == EntityTypes.WashedLarvae && prey.TypeId == EntityTypes.Maggot;

    // Aim the centre of the jaws at the grub's projected position at contact.
    // The marked step and the real bite are both fixed before the wind-up.
    bool StalkGrub(NpcEntity n, ServerEntity t, ItemDef w, float distance, ref float goalX, ref float goalZ)
    {
        if (distance > 6) return false;
        float cooldown = Balance.AttackCooldown(w, n.Ctx.Haste);
        float delay = MeleeSim.NpcWindup(cooldown);
        float lead = delay + MeleeSim.SwingDuration(cooldown) * MeleeSim.BiteContact;
        float dx = n.LeadX * lead, dz = n.LeadZ * lead;
        float scale = Math.Min(1, 1.05f / Math.Max(.01f, MathF.Sqrt(dx*dx + dz*dz)));
        float x = t.X, z = t.Z;
        Collision.Move(Map, ref x, ref z, dx*scale, dz*scale, t.Radius, t.Faction);
        if (SpaceAt(x,z) == n.Space && WalkLineClear(n,x,z)) { goalX=x; goalZ=z; }
        if (distance > w.Range + t.Radius + .45f || n.Sim.Stun > 0 || n.Sim.AttackCooldown > 0 ||
            n.Swing != null || !n.Ctx.CanAttack || !CanHit(n,t)) return false;

        float reach = Dist(n.X,n.Z,goalX,goalZ);
        float centre = w.Range * (1 - MeleeSim.BiteRadius);
        float step = reach - centre;
        // Close the gap first instead of biting at the very edge of reach.
        if (step > .88f) return false;
        float aim = MathF.Atan2(goalZ-n.Z,goalX-n.X);
        x=n.X; z=n.Z;
        bool blocked = Collision.Move(Map,ref x,ref z,MathF.Cos(aim)*step,MathF.Sin(aim)*step,n.Radius,n.Faction);
        if (blocked || SpaceAt(x,z)!=n.Space || !LineOfSight(x,z,t.X,t.Z))
        {
            if (!MeleeSim.Hits(MeleeStyle.Bite,n.X,n.Z,w.Range,aim,aim,goalX,goalZ,t.Radius)) return false;
            x=n.X; z=n.Z;
        }
        PrepareMelee(n,aim,x,z,delay);
        return true;
    }

    static int LastPart(ServerEntity t) => (t as NpcEntity)?.Body?.Count ?? 0;

    static void HitCircle(ServerEntity t, int part, out float x, out float z, out float r)
    {
        x=t.X; z=t.Z; r=t.Radius;
        if (part==0) return;
        var pose=((NpcEntity)t).Body;
        x+=pose.X[part-1];
        z+=pose.Z[part-1];
        r*=part==5 ? .48f : part==4 ? .77f : 1.04f;
    }

    // Find a clear, slightly curved resting pose. Don't spawn a tail across a wall.
    bool PlaceLarva(NpcEntity n)
    {
        var b=n.Body=new LarvaPose { Count=LarvaPose.Links };
        n.LinkDamage=new int[LarvaPose.Links];
        for (int attempt=0; attempt<16; attempt++)
        {
            float angle=n.Sim.Facing + attempt*MathF.PI/8;
            float x=0,z=0;
            for (int i=0;i<b.Count;i++)
            {
                float a=angle+.38f*MathF.Sin(i*1.4f);
                x-=MathF.Cos(a)*LarvaPose.Pitch; z-=MathF.Sin(a)*LarvaPose.Pitch;
                if (Collision.Overlaps(Map,n.X+x,n.Z+z,n.Radius,n.Faction) || SpaceAt(n.X+x,n.Z+z)!=n.Space) break;
                b.X[i]=x; b.Z[i]=z;
                if (i==b.Count-1) { n.Sim.Facing=angle; return true; }
            }
        }
        return false;
    }

    // Each joint trails the preceding one. Bend limits stop a turn from folding the tip through the thorax.
    void TrailLarva(NpcEntity n,float ox,float oz)
    {
        if (ox==n.X && oz==n.Z) return;
        var b=n.Body;
        float x=0,z=0,prev=MathF.Atan2(oz-n.Z,ox-n.X);
        for (int i=0;i<b.Count;i++)
        {
            float a=MathF.Atan2(oz-n.Z+b.Z[i]-z,ox-n.X+b.X[i]-x);
            // Let the neck turn first. A reversal otherwise pulls the body backwards through the jaws.
            float limit=i==0 ? 1.38f : .87f;
            float delta=MathF.Atan2(MathF.Sin(a-prev),MathF.Cos(a-prev));
            if (i==0 && MathF.Abs(delta)>limit)
                limit=MathF.Max(limit,MathF.Abs(delta)-Dist(n.X,n.Z,ox,oz)*3.6f);
            a=prev+Math.Clamp(delta,-limit,limit);
            float dx=LarvaPose.Pitch*MathF.Cos(a), dz=LarvaPose.Pitch*MathF.Sin(a);
            float px=n.X+x,pz=n.Z+z;
            Collision.Move(Map,ref px,ref pz,dx,dz,n.Radius*(i>=3?.64f:.95f),n.Faction);
            prev=MathF.Atan2(pz-n.Z-z,px-n.X-x);
            x=b.X[i]=px-n.X; z=b.Z[i]=pz-n.Z;
        }
    }

    // One committed counterstep following a cut. Keep the normal cooldown and
    // recovery, and leave a window to dodge sideways after the bite is marked.
    bool TryCounterbite(NpcEntity n,ServerEntity t,ItemDef w,float distance)
    {
        if (n.CounterbiteUntil<=Time || w.Id!=Items.PincerBite || n.IsStatic || n.Def.Speed<=0 ||
            n.Sim.Stun>0 || n.Sim.AttackCooldown>0 || n.Swing!=null || !n.Ctx.CanAttack ||
            distance>w.Range+Balance.LarvaCounterStep || !CanHit(n,t)) return false;
        float dx=t.X-n.X, dz=t.Z-n.Z;
        float lead=distance>w.Range ? .26f : .12f;
        dx+=n.LeadX*lead; dz+=n.LeadZ*lead;
        float aim=MathF.Atan2(dz,dx);
        float step=Math.Clamp(MathF.Sqrt(dx*dx+dz*dz)-w.Range*.62f,0,Balance.LarvaCounterStep);
        float x=n.X,z=n.Z;
        if (step>0 && (Collision.Move(Map,ref x,ref z,MathF.Cos(aim)*step,MathF.Sin(aim)*step,n.Radius,n.Faction)
            || SpaceAt(x,z)!=n.Space || !LineOfSight(x,z,t.X,t.Z))) return false;
        n.CounterbiteUntil=0;
        n.AdvanceReadyAt=Time+MeleeSim.AdvanceCooldown;
        PrepareMelee(n,aim,x,z,Balance.LarvaCounterWindup);
        return true;
    }

    // The cut costs the unspent HP in the discarded section. Overkill on a link
    // never transfers to the head. Only the head can award a kill or loot.
    int Sever(NpcEntity n,byte part,int amount)
    {
        int i=part-1;
        if (i>=n.Body.Count) return 0;
        int threshold=Balance.LarvaCutDamage(n.MaxHp,i);
        int lost=Math.Min(threshold-n.LinkDamage[i],amount);
        n.LinkDamage[i]+=lost;
        if (n.LinkDamage[i]==threshold)
        {
            // Hits still deal full damage. Credit every hit already paid for
            // in the shed region, including any previous cuts closer to the tip.
            int remaining=0;
            for (int k=i;k<LarvaPose.Links;k++)
                remaining+=Balance.LarvaSectionHp(n.MaxHp,k)-n.LinkDamage[k];
            int shed=Math.Max(0,remaining);
            n.LinkDamage[i]+=shed;
            lost+=shed;
            n.Body.Count=(byte)i;
            n.CounterbiteUntil=Time+2.4;
        }
        return Math.Min(n.Hp-1,lost);
    }
}
