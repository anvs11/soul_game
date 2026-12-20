using System.Collections.Generic;
using Game.Actors;
using static Game.AI.CityBossTuning;
using UnityEngine;

namespace Game.AI
{
    public sealed partial class CityHeavyBoss
    {
        private sealed class Tendril
        {
            internal LineRenderer line;
            internal Vector2[] path;
            internal float born, width;
            internal int cast;
        }
        private readonly List<Tendril> vines = new();
        private readonly bool[] bound = new bool[3];
        private float absorbAt, rollAt, vineHitAt, slowAt;
        private bool flooded;
        internal bool CoreOpen => phase == Phase.Core && !IsDead;
        internal float Coverage { get; private set; }
        internal int VineCount => vines.Count;
        internal int Pools => ground.Count;
        private SpriteRenderer nucleus;
        private Material vineMaterial;

        private void AcidChase(float dt)
        {
            if (Stage == 3 && clock >= absorbAt && ground.Exists(x => x.Delay <= clock))
            {
                SignalWarning();
                Switch(Phase.Absorb,1);
                return;
            }
            if (clock >= actionAt)
            {
                Toss();
                actionAt = clock + AcidInterval/(Stage == 3 ? 1.4f : 1);
            }
            if (Stage == 3 && clock >= rollAt)
            {
                aim = FacingHero();
                Warn(Body.position,1);
                Switch(Phase.AcidRoll,.5f);
                return;
            }
            if (Stage == 3 || ToHero.magnitude > 6 || CoverBlocksHero) Pursue((Stage == 3 ? 2.65f : 1.4f)*dt,dt);
            else if (ToHero.magnitude < 4) Travel(-FacingHero(),dt,dt);
        }

        private void Toss()
        {
            if (ground.Count >= PoolLimit) return;
            Vector2 offset = Stage > 1 ? FacingHero()*.55f : Vector2.zero;
            if (Physics2D.OverlapCircle(HeroPosition+offset,.25f,World)) offset = Vector2.zero;
            PlaceGround(HeroPosition+offset,1.45f,.85f,AcidLifetime,false,true);
        }

        private static Texture2D bark;
        private static Texture2D VineSkin()
        {
            if(bark!=null)return bark;
            var p=new Game.UI.CityPixels(48,24);
            for(int x=0;x<48;x++)
            {
                int y=12+Mathf.RoundToInt(2*Mathf.Sin(x*Mathf.PI/24));
                p.Oval(x,12,1,11,0xdbe883,53);
                p.Box(x,0,1,1,0xc3ca84);
                p.Box(x,23,1,1,0xc3ca84);
                p.Box(x,y-5,1,10,0x443650);
                p.Box(x,y-3,1,7,0x8a834d);
                p.Box(x,y+2,1,1,0xfffdcc);
            }
            for(int j=0;j<3;j++)
            {
                int x=5+16*j,s=j==1?-1:1;
                p.Line(x,12,5,10*s,0x4a3641,3);
                p.Line(x+1,13,5,9*s,0xffeca3);
                p.Oval(x,12,4,4,0x4e3b46);
                p.Oval(x,13,3,3,0xe6e495);
                p.Box(x-1,14,2,1,0xffffff);
            }
            bark=p.Finish("Thorn and sap");
            bark.wrapModeU=TextureWrapMode.Repeat;
            return bark;
        }

        private void StartVines()
        {
            aim = FacingHero();
            SignalWarning();
            Switch(Phase.VineWindup,1);
            if (vineMaterial == null) vineMaterial = new Material(Shader.Find("Sprites/Default")) {mainTexture=VineSkin()};
            int count = Stage == 2 ? 5 : 8;
            for (int i=0;i<count;i++)
            {
                Vector2 dir = Quaternion.Euler(0,0,Stage == 2 ? (i-2)*18 : i*45)*aim;
                float width = Stage == 2 ? .14f : .32f;
                float length = WallDistance(Body.position,dir,36,width);
                int steps = Mathf.Max(1,Mathf.CeilToInt(length/.32f));
                var path = new Vector2[steps+1];
                var line = new GameObject("Лоза").AddComponent<LineRenderer>();
                line.transform.SetParent(transform.parent,false);
                line.sharedMaterial = vineMaterial;
                line.textureMode=LineTextureMode.Tile;
                line.sortingOrder = 2;
                line.positionCount = path.Length;
                line.startWidth = line.endWidth = 2f*(width+.32f);
                line.startColor = line.endColor = new Color(1,.54f,.18f,.59f);
                for (int j=0;j<=steps;j++)
                {
                    float d = length*j/steps;
                    var point = Body.position + dir*d + Vector2.Perpendicular(dir)*(.10f*Mathf.Sin(3*d));
                    if (j>0 && Physics2D.CircleCast(path[j-1],width,(point-path[j-1]).normalized,
                        Vector2.Distance(path[j-1],point),World))
                    {
                        System.Array.Resize(ref path,j);
                        line.positionCount = j;
                        break;
                    }
                    path[j] = point;
                    line.SetPosition(j,point);
                }
                vines.Add(new Tendril { line=line, path=path, born=actionAt, width=width, cast=Stage-1 });
            }
        }

        private static bool Touches(Tendril vine, Vector2 p)
        {
            for (int i=1;i<vine.path.Length;i++)
            {
                var a = vine.path[i-1];
                var d = vine.path[i]-a;
                var closest = a + d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude));
                if (Vector2.Distance(p,closest) <= vine.width+.32f) return true;
            }
            return false;
        }

        private void TickVines()
        {
            for (int i=vines.Count-1;i>=0;i--)
            {
                var vine = vines[i];
                float age = clock-vine.born;
                if(age<0)
                {
                    vine.line.startColor=vine.line.endColor=new Color(1,.48f,.13f,.54f+.3f*Mathf.Abs(Mathf.Sin(age*9)));
                    continue;
                }
                if (age >= 10) { Destroy(vine.line.gameObject); vines.RemoveAt(i); continue; }
                bool live = age < 5;
                vine.line.startWidth = vine.line.endWidth = 2f*(vine.width+.32f);
                vine.line.startColor = vine.line.endColor = live ?
                    new Color(.68f+.16f*Mathf.Sin(age*8),1,.38f) :
                    new Color(.74f,.52f,.37f,Mathf.Lerp(.95f,.48f,Mathf.Clamp01(age-9)));
                if (!Touches(vine,HeroPosition)) continue;
                if (live && !bound[vine.cast])
                {
                    bound[vine.cast] = true;
                    HeroStatuses?.TryApply(new ActorStatusEffect(ActorId,"vine"+vine.cast,ActorStatusKind.Root,2));
                }
                if (clock >= vineHitAt) { HurtHero(live ? 4 : 2); vineHitAt = clock+.5f; }
            }
        }

        private void SlowAcid()
        {
            if (clock < slowAt) return;
            slowAt = clock+.2f;
            HeroStatuses?.TryApply(new ActorStatusEffect(ActorId,"acid"+clock,ActorStatusKind.Slow,.23f,slowMultiplier:.75f));
        }

        private void AcidCycle(float dt)
        {
            switch (phase)
            {
                case Phase.VineWindup:
                    Skin.color = new Color(.75f,1,.48f);
                    if (clock < actionAt) return;
                    Skin.color = baseColor;
                    shotAt = clock;
                    if (Stage == 2) Switch(Phase.Surge,3);
                    else Switch(Phase.Flood,1);
                    break;
                case Phase.Surge:
                    if (clock >= actionAt) FinishSpecial(AcidInterval);
                    else if (clock >= shotAt) { Toss(); shotAt += AcidInterval/2; }
                    break;
                case Phase.Flood:
                    if (clock < actionAt) return;
                    if (!flooded) { Flood(); flooded = true; actionAt = clock+1.6f; }
                    else { absorbAt = clock+12; rollAt = clock+4; OpenCore(); }
                    break;
                case Phase.Core:
                    if (clock >= actionAt) { nucleus.enabled = false; Switch(Phase.Chase); }
                    break;
                case Phase.AcidRoll:
                    if (clock < actionAt) return;
                    cue.enabled = false;
                    if (clock-actionAt >= PoliceRoll/(1.5f*PoliceSpeed) || Travel(aim,Mathf.Min(PoliceSpeed*dt,PoliceRoll/1.5f-(clock-actionAt)*PoliceSpeed),dt)<.001f)
                    { rollAt = clock+4; Switch(Phase.Chase); }
                    break;
                case Phase.Absorb:
                    float absorb = Mathf.Clamp01(1+clock-actionAt);
                    Skin.transform.localScale = Vector3.one*(1+.25f*absorb);
                    foreach (var e in ground)
                    {
                        e.Marker.transform.position = Vector2.Lerp(e.Center,Body.position,absorb);
                        e.Marker.transform.localScale = Vector3.one*(e.BaseScale*(1-absorb));
                        e.Marker.color = new Color(e.BaseColor.r,e.BaseColor.g,e.BaseColor.b,e.BaseColor.a*(1-absorb));
                        if (e.Payload != null) e.Payload.enabled = false;
                    }
                    if (clock < actionAt) return;
                    foreach (var e in ground)
                    {
                        Destroy(e.Marker.gameObject);
                        if (e.Payload != null) Destroy(e.Payload.gameObject);
                    }
                    ground.Clear();
                    Skin.transform.localScale = Vector3.one;
                    contacted = false;
                    Warn(Body.position,1);
                    Switch(Phase.Ring,3.5f);
                    break;
                case Phase.Ring:
                    float radius = (clock-actionAt+3.5f)*10;
                    cue.sprite=Game.UI.CityCombatInk.Frame(Game.UI.CityMark.Shock,0);
                    PaintCircle(cue,Body.position,radius,new Color(.85f,1,.36f,.88f));
                    if (!contacted && Mathf.Abs(ToHero.magnitude-radius)<.55f)
                    {
                        contacted = true;
                        if (HeroMotor.GetComponent<PlayerDodgeController>()?.IsDodging != true) HurtHero(16);
                    }
                    if (clock >= actionAt) { cue.enabled=false; absorbAt=clock+12; OpenCore(); }
                    break;
            }
        }

        private void OpenCore()
        {
            nucleus ??= CreateMarker("Открытое ядро",Color.white,true);
            nucleus.sortingOrder = 6;
            PaintCircle(nucleus,Body.position,.45f,new Color(1,.83f,.21f));
            Switch(Phase.Core,2);
        }

        // Flood-fill the component containing the player. Reserve a reachable refuge before adding pools.
        private void Flood()
        {
            var cells = new List<Vector2>();
            var seen = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            var start = Vector2Int.RoundToInt(HeroPosition-arenaCenter);
            if (Physics2D.OverlapCircle(arenaCenter+(Vector2)start,.4f,World)) start = Vector2Int.RoundToInt(Body.position-arenaCenter);
            queue.Enqueue(start);
            var steps = new[]{Vector2Int.up,Vector2Int.down,Vector2Int.right,Vector2Int.left};
            while (queue.Count>0)
            {
                var cell = queue.Dequeue();
                if (!seen.Add(cell) || Mathf.Abs(cell.x)>13 || Mathf.Abs(cell.y)>11) continue;
                Vector2 p = arenaCenter+(Vector2)cell;
                if (Physics2D.OverlapCircle(p,.4f,World)) continue;
                cells.Add(p);
                foreach (var step in steps)
                    if (!Physics2D.CircleCast(p,.4f,step,1,World)) queue.Enqueue(cell+step);
            }
            if (cells.Count == 0) return;
            bool Covered(Vector2 p,float margin) => ground.Exists(e => Vector2.Distance(e.Center,p)<e.Radius+margin);
            Vector2 refuge = HeroPosition;
            foreach (var p in cells)
            {
                float distance = Vector2.Distance(p,HeroPosition);
                if (distance>4 || Covered(p,.5f) || vines.Exists(v => Touches(v,p)) ||
                    Physics2D.CircleCast(HeroPosition,.4f,(p-HeroPosition).normalized,distance,World)) continue;
                refuge = p;
                break;
            }
            var covered = cells.ConvertAll(p => Covered(p,0));
            int total = covered.FindAll(x=>x).Count;
            // Precompute neighbourhoods once. Greedy selection counts only newly covered cells.
            var candidates = new List<(Vector2 point,List<int> indices)>();
            foreach (var center in cells)
            {
                Vector2 delta = refuge-HeroPosition;
                Vector2 nearest = HeroPosition+delta*Mathf.Clamp01(Vector2.Dot(center-HeroPosition,delta)/Mathf.Max(.001f,delta.sqrMagnitude));
                if (Covered(center,0) || Vector2.Distance(center,nearest)<FloodRadius+.65f) continue;
                var indices = new List<int>();
                for (int j=0;j<cells.Count;j++)
                    if ((center-cells[j]).sqrMagnitude <= FloodRadius*FloodRadius) indices.Add(j);
                candidates.Add((center,indices));
            }
            while (total<cells.Count*.70f && ground.Count<PoolLimit)
            {
                int best = -1, gain = 0;
                for (int i=0;i<candidates.Count;i++)
                {
                    int score = 0;
                    foreach (var index in candidates[i].indices) if (!covered[index]) score++;
                    if (score > gain) { gain = score; best = i; }
                }
                if (best < 0) break;
                var chosen = candidates[best];
                PlaceGround(chosen.point,FloodRadius,1.6f,AcidLifetime,false,true);
                foreach (var index in chosen.indices) covered[index] = true;
                total += gain;
                candidates.RemoveAt(best);
            }
            Coverage = (float)total/cells.Count;
        }

        private void ClearAcid()
        {
            if (nucleus != null) nucleus.enabled = false;
            foreach (var v in vines) if (v.line != null) { v.line.enabled=false; Destroy(v.line.gameObject); }
            vines.Clear();
            if (vineMaterial != null) Destroy(vineMaterial);
        }
    }
}
