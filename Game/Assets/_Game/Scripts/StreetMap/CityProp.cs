using Game.AI;
using UnityEngine;

namespace Game.StreetMap
{
    // Prefabs use a unit-wide pixel sprite and a separate footprint. No random calls in the art pass.
    public sealed class CityProp : MonoBehaviour
    {
        public enum Kind { Sedan, Signal, Bin, Rack, Fridge, Trolley, Desk, Cooler, Pump, Drain, Workbench, Chair, Meat, Boxes, Treadmill, Table }
        [SerializeField] private Kind kind;
        [SerializeField] private bool high;
        private SpriteRenderer face;
        private Transform hero;
        private float foot;
        internal bool BlocksSight => high;
        internal static CityProp Skin(GameObject shell,Kind type,Vector2 size,Transform player)
        {
            var prop = Put(shell.transform.parent,type,shell.transform.position,size,player);
            shell.GetComponent<SpriteRenderer>().enabled = false;
            prop.transform.SetParent(shell.transform,true);
            return prop;
        }

        internal static void Sample(StreetMapScreen screen, int district, int seed)
        {
            var room = screen.MapRooms[1];
            var hero = screen.Player.transform;
            var center = room.Center;
            var types = district switch
            {
                0 => new[]{Kind.Sedan,Kind.Bin,Kind.Signal},
                1 => new[]{Kind.Fridge,Kind.Rack,Kind.Trolley},
                2 => new[]{Kind.Desk,Kind.Cooler,Kind.Chair},
                _ => new[]{Kind.Pump,Kind.Drain,Kind.Pump}
            };
            var shells = screen.GetComponentsInChildren<BoxCollider2D>();
            foreach (var shell in shells)
            {
                if (!room.Bounds.Contains(Vector2Int.FloorToInt(shell.transform.position))) continue;
                Kind? type = shell.name switch
                {
                    "Сгоревшая машина" => Kind.Sedan,
                    "Стеллаж с продуктами" => shell.transform.position.x<center.x ? Kind.Rack : Kind.Fridge,
                    "Столы и перегородка" => Kind.Desk,
                    "Труба и решётка" => Kind.Pump,
                    "Упавший светофор" => Kind.Signal,
                    "Горящая бочка" => Kind.Bin,
                    _ => null
                };
                if (type.HasValue && shell.GetComponentInChildren<CityProp>()==null) Skin(shell.gameObject,type.Value,shell.bounds.size,hero);
            }

            foreach(var gate in screen.GetComponentsInChildren<DoorController>())
                if(room.Bounds.Contains(Vector2Int.FloorToInt(Vector2.MoveTowards(gate.transform.position,center,.8f))))
                    gate.DressShutter();
            if(district==0)
            {
                var b=room.Bounds;
                foreach(int edge in new[]{b.yMin-1,b.yMax})
                for(int x=b.xMin+2;x<b.xMax-1;x++)
                {
                    var c=new Vector2Int(x,edge);
                    var next=c+(edge<b.yMin?Vector2Int.up:Vector2Int.down);
                    bool Open(Vector2Int v)=>screen.RoomContours?.IsWalkable(v) ?? StreetMapLayout.IsWalkable(v);
                    if(Open(c)||!Open(next)||Open(c+Vector2Int.right)||Open(c+Vector2Int.left)) continue;
                    CityFittings.Place(screen.transform,"Sacks",new Vector2(x+.5f,edge+.5f),1.25f,.94f);
                    break;
                }
            }
            if(district is 1 or 2 or 3)
            {
                var b=room.Bounds;
                for(int y=b.yMin-1;y<=b.yMax;y++)
                for(int x=b.xMin-1;x<=b.xMax;x++)
                {
                    var c=new Vector2Int(x,y);
                    bool Open(Vector2Int v)=>screen.RoomContours?.IsWalkable(v) ?? StreetMapLayout.IsWalkable(v);
                    if(Open(c) || !(Open(c+Vector2Int.up)||Open(c+Vector2Int.down)||Open(c+Vector2Int.right)||Open(c+Vector2Int.left))) continue;
                    int slot=(int)((uint)(x+y+seed)%8);
                    string key=district switch {
                        2=>slot==0?"Cabinet":slot==4?"Partition":"Glass",
                        3=>slot==0?"Ladder":slot==4?"Fan":slot==2?"PipeRun":"Pipe",
                        _=>(x+y+seed)%5==0?"Fridge":"Rack"};
                    var wall=CityFittings.Place(screen.transform,key,new Vector2(x+.5f,y+.5f),1,1,1);
                    if(district==3 && (x<b.xMin||x>=b.xMax) && key.StartsWith("Pipe"))
                        wall.transform.rotation=Quaternion.Euler(0,0,90);
                    if(district==3 && key=="PipeRun" && y==b.yMax)
                    {
                        Vector2 valve=wall.transform.position;
                        CityFittings.Place(screen.transform,"Seep",valve+Vector2.down,1.35f,.83f,-4);
                        var mist=CityFittings.Place(screen.transform,"Steam",valve,1,1,2);
                        var drop=CityFittings.Place(screen.transform,"Drop",valve,.32f,.32f,2);
                        wall.gameObject.AddComponent<CityLeak>().Bind(drop,mist);
                    }
                }
            }
            if(district==3)
            {
                screen.GetComponentInChildren<SewerLighting>()?.IlluminateCrossing(center+Vector2.down*1.5f);
                foreach(var tile in screen.GetComponentsInChildren<SpriteRenderer>())
                {
                    if(!room.Bounds.Contains(Vector2Int.FloorToInt(tile.transform.position))) continue;
                    if(tile.name=="Переход над водой")
                    {
                        var s=tile.bounds.size;
                        CityFittings.Place(screen.transform,s.x>s.y?"Bridge":"Across",tile.transform.position,s.x,s.y,-3);
                    }
                    if(tile.name=="Грязная вода") tile.color=new Color(.18f,.46f,.34f);
                }
            }
            // Only use tested side pockets. Preserve the central axes, search points and door lanes.
            Physics2D.SyncTransforms();
            int mask=LayerMask.GetMask("World");
            int variant=(int)(((uint)seed + ((uint)seed>>3))%3);
            Vector2[][] schemes={
                new Vector2[]{new(-4.3f,3.8f),new(4.3f,-2),new(-3.6f,-3.6f),new(4.1f,3.6f)},
                new Vector2[]{new(5.1f,4.6f),new(-5.4f,3.6f),new(-5.4f,-1.7f),new(4.4f,-3.7f)},
                new Vector2[]{new(-5.4f,-3.8f),new(-4.1f,3.5f),new(5.4f,-3.3f),new(4.5f,3.7f)}
            };
            int placed=0;
            for(int attempt=0;attempt<204;attempt++)
            {
                int n=(attempt*73+variant*31)%200;
                var offset=attempt<4 ? schemes[variant][attempt] :
                    new Vector2((n%10*.5f+2.6f)*((n/10)%2==0?1:-1),(n/40*.75f+2.25f)*((n/20)%2==0?1:-1));
                var kind = types[placed];
                bool partition=district==2 && placed==0;
                var size = kind switch
                {
                    Kind.Sedan => new Vector2(1.65f,2.7f),
                    Kind.Signal => new Vector2(2.4f,.65f),
                    Kind.Desk when partition => new Vector2(2.8f,.8f),
                    Kind.Desk => new Vector2(2.7f,1.3f),
                    Kind.Fridge or Kind.Rack => new Vector2(1.05f,2.1f),
                    Kind.Cooler => new Vector2(.76f,1.1f),
                    _ => new Vector2(1.12f,1.05f)
                };
                Vector2 pos = center+offset;
                if (Physics2D.OverlapBox(pos,size+Vector2.one*1.9f,0,mask) ||
                    screen.RoomContours?.Overlaps(pos,size+Vector2.one)==true ||
                    !CityDistrictDressing.HasClearance(screen.CatalogRoom,offset,size)) continue;
                var prop = Put(screen.transform,kind,pos,size,hero);
                prop.name=kind.ToString();
                if(district==0 && placed==1) prop.face.sprite=CityFittings.Art("Refuse");
                if(district==1 && placed==1) prop.face.sprite=CityFittings.Art("Produce");
                if(district==2)
                    screen.GetComponent<Stage5PreviewController>()?.Tile("Ковёр отдела",pos,size+Vector2.one*.7f,new Color(.17f,.26f,.31f),-4);
                if(district==0 && placed==1 && variant==2) prop.face.sprite=CityFittings.Art("Blocks");
                if(partition)
                {
                    prop.face.sprite=CityFittings.Art("Glass");
                    prop.high=true;
                }
                prop.gameObject.layer=LayerMask.NameToLayer("World");
                prop.gameObject.AddComponent<BoxCollider2D>().size=prop.face.sprite.bounds.size;
                Physics2D.SyncTransforms();
                if (++placed>=2) break;
            }
            if(district==1)
            {
                foreach(var tile in screen.GetComponentsInChildren<SpriteRenderer>())
                    if(tile.name=="Касса" && room.Bounds.Contains(Vector2Int.FloorToInt(tile.transform.position)))
                        CityFittings.Place(screen.transform,"Till",tile.transform.position,1.35f,.86f,2);
            }
            if (placed<2) Debug.Log($"CITY sample {district} seed={seed} clearance limited props={placed}");
            Vector2[] pockets={new(-3.2f,4.7f),new(-2.2f,5.25f),new(4.8f,-4),new(6.5f,3.8f),new(-6.7f,-3.6f)};
            for (int i=0;i<5;i++)
            {
                var point=pockets[(i+variant)%5];
                Vector2 pos=center+new Vector2(point.x,variant==1?-point.y:point.y);
                if(screen.RoomContours?.Overlaps(pos,Vector2.one)==true) pos=center+point*.7f;
                var tile = Put(screen.transform,district==2 ? Kind.Chair : district==1 ? Kind.Boxes : Kind.Drain,pos,
                    district is 0 or 3 ? new Vector2(.82f,.42f) : new Vector2(.74f,.67f));
                if(district==2)
                {
                    string detail=i switch {0=>"Cabinet",1 or 3=>"Monitor",_=>"Overturned"};
                    tile.face.sprite=CityFittings.Art(detail);
                    tile.transform.localScale=i==0?new Vector3(1.48f,.78f,1):new Vector3(.91f,.86f,1);
                    tile.transform.rotation=Quaternion.Euler(0,0,i*71);
                    for(int sheet=0;sheet<(i%3)+1;sheet++)
                    {
                        var paper=CityFittings.Place(screen.transform,"Desk",pos+new Vector2(.42f+sheet*.16f,.12f*sheet),.24f,.32f,-4);
                        paper.sprite=CityActorArt.Solid;
                        paper.color=new Color(.8f,.8f,.68f);
                        paper.transform.rotation=Quaternion.Euler(0,0,45*sheet+i*13);
                    }
                }
                if(district==3 && i%2==0)
                {
                    CityFittings.Place(screen.transform,"Seep",pos,2,1.3f,-5);
                    tile.face.sprite=CityFittings.Art("Coupling");
                    tile.transform.rotation=Quaternion.Euler(0,0,i*43-18);
                }
                tile.face.sortingOrder=-4;
                tile.face.color=district==2?new Color(.85f,.9f,.95f,.95f):new Color(.65f,.7f,.7f,.72f);
            }
        }

        internal static CityProp Put(Transform parent, Kind type, Vector2 center, Vector2 size, Transform player=null)
        {
            var template = Resources.Load<CityProp>("CityProps/"+type);
            if (template == null) throw new System.InvalidOperationException("Missing CITY prop "+type);
            var prop = Instantiate(template,parent);
            prop.transform.position = center;
            prop.hero = player;
            prop.foot = center.y-size.y/2;
            prop.face = prop.GetComponent<SpriteRenderer>();
            var sprite = type is Kind.Sedan or Kind.Desk or Kind.Rack or Kind.Fridge ?
                CityFittings.Art(type.ToString()) : Art(type);
            prop.face.sprite = sprite;
            prop.transform.localScale = new Vector3(size.x,size.y/sprite.bounds.size.y,1);
            prop.face.sortingOrder = 2;
            return prop;
        }

        private void LateUpdate()
        {
            if (hero == null) return;
            bool behind = hero.position.y>foot && face.bounds.max.y+.45f>hero.position.y &&
                Mathf.Abs(hero.position.x-transform.position.x)<face.bounds.extents.x+.4f;
            face.sortingOrder = behind ? 5 : 2;
            face.color = behind ? new Color(1,1,1,.62f) : Color.white;
        }

        internal static Sprite Art(Kind type)
        {
            string[] rows = type switch
            {
                Kind.Sedan => new[]{"..oooooo..",".owcccswo.",".ocffccco.","oocoooocoo","ofowfffofo","ofowfffofo",".occccfco.",".occcffco.",".offfffco.","oooffffooo","ofoooooofo",".orccccro.",".oooooooo."},
                Kind.Signal => new[]{".........ooooooo","oo.......orfscco","ossssssssooffooo","oo.......ooooooo"},
                Kind.Bin => new[]{".oooooooo.","owccccccco","offffffffo","ooccccccoo","ocoffffoco","ocoffffoco","offffffffo",".oo....oo."},
                Kind.Rack => new[]{"oooooooo","owssocco","orrrcwwo","offffffo","occwwsso","occwwsso","offffffo","ossrrwwo","ossrrwwo","offffffo","owcccsso","owcccsso","offffffo","orrwwcco","orrwwcco","oooooooo"},
                Kind.Fridge => new[]{"oooooooo","owwwwwwo","ocowccco","ococcwco","ocowccco","osssssso","ocowccco","ococcwco","osssssso","ocowccco","ococcwco","offffffo","ooowwroo","oooooooo"},
                Kind.Trolley => new[]{"..rrrrrr..","...o..o...","occcccccco","ocfcfcfcfo","occcccccco",".cfcfcfcf.",".cccccccc.",".oo....oo."},
                Kind.Desk => new[]{"ooooooooooooooooo","osssssssosssswoso","osooooososoooooso","osocccososocccoso","osooooososoooooso","oswwwwososswwwoso","offfffffofffffffo","..oooo.....oooo..","..ocfo.....ocfo..","..oooo.....oooo.."},
                Kind.Cooler => new[]{".oooo.","ocwwco","ocwcco","occcco",".occo.","owwwwo","oforfo","offffo","owwwwo","offffo","oooooo"},
                Kind.Pump => new[]{"..ooooo..",".ocwwcco.","oocccccoo","ccooroocc","wworwroww","ccooroocc","oocccccoo",".offfffo.",".ooooooo."},
                Kind.Drain => new[]{"oooooooo","ocococoo","ocococoo","ocococoo","oooooooo"},
                Kind.Workbench => new[]{"oooooooooooo","ofscffcfccfo","ofscffcfccfo","offffccffffo","owwwwwwwwwwo","ossooossscco","offffffffffo","oo........oo"},
                Kind.Chair => new[]{"oooooo","ocscco","offffo","osssso","offffo","oo..oo"},
                Kind.Meat => new[]{"ccccccc","...w...","..owo..",".orsro.",".orrro.",".osrro.","..oro..","..oro..","...o..."},
                Kind.Boxes => new[]{"....oooooo","....oswwso","ooooocffco","oswwsooooo","ocffcoswso","oooooofffo","offffofffo","oooooooooo"},
                Kind.Treadmill => new[]{"oooooooo","owccrwwo","ooossooo","ooffffoo","ocoffoco","ocoffoco","ocoffoco","ocoffoco","ocoffoco","ooossooo","oooooooo"},
                _ => new[]{"..oo....oo..",".offo..offo.","oooooooooooo","oswwssscwwso","osccsssrssso","offffffffffo","oooooooooooo",".offo..offo.","..oo....oo.."}
            };
            Color32 tint = type switch
            {
                Kind.Sedan or Kind.Bin => new Color32(83,122,110,255),
                Kind.Cooler or Kind.Fridge or Kind.Desk => new Color32(94,187,209,255),
                Kind.Pump or Kind.Drain => new Color32(111,144,139,255),
                _ => new Color32(103,158,142,255)
            };
            return CityActorArt.Get("prop_"+type,tint,rows);
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("CITY/Build missing sample props")]
        public static void BuildMissing()
        {
            const string folder = "Assets/_Game/Resources/CityProps";
            System.IO.Directory.CreateDirectory(folder);
            UnityEditor.AssetDatabase.Refresh();
            foreach (Kind type in System.Enum.GetValues(typeof(Kind)))
            {
                var path = folder+"/"+type+".prefab";
                if (System.IO.File.Exists(path)) continue;
                var obj = new GameObject(type.ToString(),typeof(SpriteRenderer));
                var prop = obj.AddComponent<CityProp>();
                prop.kind = type;
                prop.high = type is Kind.Sedan or Kind.Rack or Kind.Fridge or Kind.Pump or Kind.Bin;
                UnityEditor.PrefabUtility.SaveAsPrefabAsset(obj,path);
                DestroyImmediate(obj);
            }
        }
#endif
    }

    internal sealed class CityLeak : MonoBehaviour
    {
        private SpriteRenderer drop,mist;
        private Vector3 origin;
        internal void Bind(SpriteRenderer drip,SpriteRenderer vapor)
        {
            drop=drip; mist=vapor; origin=transform.position;
        }
        private void Update()
        {
            float t=Time.time+origin.x*.37f;
            float water=Mathf.Repeat(t,1.4f);
            drop.enabled=water<.55f;
            drop.transform.position=origin+Vector3.down*(.28f+2.35f*water*water);
            float puff=Mathf.Repeat(t*.3f,1);
            mist.transform.position=origin+new Vector3(.28f*Mathf.Sin(6*puff),.35f-puff,0);
            mist.transform.localScale=Vector3.one*(.38f+1.6f*puff);
            mist.color=new Color(1,1,1,Mathf.Sin(Mathf.PI*puff));
        }
    }
}
