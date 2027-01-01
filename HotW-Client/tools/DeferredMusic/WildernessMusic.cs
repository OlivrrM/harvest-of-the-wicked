using UnityEngine;
using HotW.Shared;

namespace HotW.Client
{
    // Biome playlists use the server's terrain assignment. Roads and water
    // can cross biomes without a change in the visible ground tile.
    internal sealed class WildernessMusic
    {
        static readonly string[] WestWood = { "WestWood/Interlude" };
        static string[] Tracks(int biome)
        {
            switch (biome)
            {
                case FactionId.Wicked: return WestWood;
                default: return null;
            }
        }

        const float Volume = .185f;
        readonly System.Random random = new System.Random();
        readonly AudioSource source;
        int region;
        string lastTrack;
        float wait;

        public WildernessMusic(GameObject owner)
        {
            source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0;
            source.volume = 0;
        }

        public void Tick(WorldView view, bool indoors, float dt)
        {
            int biome = view.Local.Biome;
            int x = Mathf.FloorToInt(view.Local.RenderX);
            int z = Mathf.FloorToInt(view.Local.RenderZ);
            if (indoors || view.Console.Active || view.Local.Hp <= 0 ||
                ZoneInfo.Find(view.World.Zones, x, z) != null ||
                view.World.Map.GroundAt(x,z) == GroundType.Void)
                biome = FactionId.None;

            // Only count listening time outdoors. Repeated border crossings
            // cannot skip the quiet period or keep restarting the first bar.
            if (biome != region)
            {
                region = biome;
                if (source.clip != null)
                {
                    source.Stop();
                    source.clip = null;
                    wait = random.Next(210,451);
                }
                if (region != FactionId.None)
                    wait = Mathf.Max(wait, random.Next(50,141));
            }
            string[] tracks = Tracks(region);
            if (tracks == null || tracks.Length == 0) return;
            if (source.isPlaying)
            {
                // Fade out on the approach to a settlement, before crossing it.
                float edge = 1f;
                foreach (ZoneInfo zone in view.World.Zones)
                {
                    float dx = view.Local.RenderX - Mathf.Clamp(view.Local.RenderX,zone.X,zone.X+zone.W);
                    float dz = view.Local.RenderZ - Mathf.Clamp(view.Local.RenderZ,zone.Z,zone.Z+zone.H);
                    edge = Mathf.Min(edge, Mathf.Clamp01(Mathf.Sqrt(dx*dx+dz*dz)/7f));
                }
                source.volume = Mathf.MoveTowards(source.volume, Volume*edge, dt*.32f);
                return;
            }
            if (source.clip != null)
            {
                source.clip = null;
                wait = random.Next(210,451);
            }
            wait -= dt;
            if (wait > 0) return;

            int i = random.Next(tracks.Length);
            if (tracks.Length > 1 && tracks[i] == lastTrack)
                i = (i + random.Next(1,tracks.Length)) % tracks.Length;
            lastTrack = tracks[i];
            source.clip = Resources.Load<AudioClip>("HotW/Music/" + lastTrack);
            if (source.clip == null)
            {
                Debug.LogWarning("Missing wilderness music " + lastTrack);
                wait = 120;
                return;
            }
            source.volume = 0;
            source.Play();
        }
    }
}
