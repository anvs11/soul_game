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
                0 => new[]{Kind.Sedan,Kind.Signal,Kind.Bin},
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
                if (type.HasValue) Skin(shell.gameObject,type.Value,shell.bounds.size,hero);
            }

            // Only use tested side pockets. Preserve the central axes, search points and door lanes.
            Physics2D.SyncTransforms();
            int mask=LayerMask.GetMask("World");
            var candidates = new[]{new Vector2(-4.3f,3.8f),new Vector2(4.3f,-2),new Vector2(-3.6f,-3.6f),
                new Vector2(4.1f,3.6f),new Vector2(-5.4f,-1.7f),new Vector2(5.1f,4.6f)};
            int placed=0;
            int variant=(int)((uint)(seed*31+district*13)%2);
            foreach (var offset in candidates)
            {
                var kind = types[(placed+1+variant)%3];
                var size = kind switch
                {
                    Kind.Signal => new Vector2(2.4f,.65f),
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
                prop.gameObject.layer=LayerMask.NameToLayer("World");
                prop.gameObject.AddComponent<BoxCollider2D>().size=prop.face.sprite.bounds.size;
                Physics2D.SyncTransforms();
                if (++placed>=2) break;
            }
            if (district==1)
            {
                Put(screen.transform,Kind.Trolley,center+new Vector2(2.6f,-5.7f),new Vector2(1,.92f));
            }
            if (placed<2) Debug.Log($"CITY sample {district} seed={seed} clearance limited props={placed}");
            for (int i=0;i<5;i++)
            {
                Vector2 pos = center+new Vector2((i-2)*2.6f,((i+seed)&1)==0 ? 5.85f : -5.85f);
                var tile = Put(screen.transform,district==2 ? Kind.Chair : district==1 ? Kind.Boxes : Kind.Drain,pos,
                    district is 0 or 3 ? new Vector2(.82f,.42f) : new Vector2(.74f,.67f));
                tile.face.sortingOrder=-4;
                tile.face.color=new Color(.65f,.7f,.7f,.6f);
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
            var sprite = Art(type);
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
            face.sortingOrder = behind ? 4 : 2;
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
}
