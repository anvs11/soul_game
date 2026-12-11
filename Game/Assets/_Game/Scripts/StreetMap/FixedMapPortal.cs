using Game.Actors;
using UnityEngine;

namespace Game.StreetMap
{
    public sealed class FixedMapPortal : MonoBehaviour
    {
        private SpriteRenderer skin;
        internal Vector2? ReservedPosition { get; set; }
        internal RectInt RoomBounds { get; set; } = StreetMapLayout.Rooms[4].Bounds;
        public bool IsOpen {get;private set;}
        public void Initialize(Sprite sprite)
        {skin=gameObject.AddComponent<SpriteRenderer>();skin.sprite=sprite;skin.color=Color.cyan;skin.sortingOrder=4;skin.enabled=false;}
        public bool TryOpen(PlayerCombatFacade hero)
        {
            if(IsOpen)return true;
            if(hero==null || hero.IsDead)return false;
            Vector2 origin=hero.transform.position;
            if(!RoomBounds.Contains(Vector2Int.FloorToInt(origin)))origin=RoomBounds.center;
            for(int ring=0;ring<4;ring++)for(int step=0;step<16;step++)
            {
                float angle=step*Mathf.PI/8;
                var point=origin+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(2.5f+ring);
                if (ReservedPosition.HasValue && (point - ReservedPosition.Value).sqrMagnitude < 3.2f * 3.2f) continue;
                if(!Available(point,origin,RoomBounds))continue;
                return OpenAt(point);
            }
            return false;
        }
        internal bool OpenAt(Vector2 point)
        {
            if (IsOpen) return true;
            transform.position = point;
            IsOpen = true;
            skin.enabled = true;
            return true;
        }
        public static bool Available(Vector2 point,Vector2 origin) =>
            Available(point, origin, StreetMapLayout.Rooms[4].Bounds);

        private static bool Available(Vector2 point,Vector2 origin,RectInt r)
        {
            if(point.x<r.xMin+1 || point.x>r.xMax-1 || point.y<r.yMin+1 || point.y>r.yMax-1)return false;
            Physics2D.SyncTransforms();
            if(Physics2D.CircleCast(origin,.45f,(point-origin).normalized,Vector2.Distance(point,origin),LayerMask.GetMask("World")))return false;
            foreach(var collider in Physics2D.OverlapCircleAll(point,.7f))
            {
                if(collider.isTrigger)continue;
                if(collider.gameObject.layer==LayerMask.NameToLayer("World"))return false;
                var receiver=collider.GetComponentInParent<DamageReceiver>();if(receiver!=null && !receiver.IsDead)return false;
            }
            return true;
        }
    }
}
