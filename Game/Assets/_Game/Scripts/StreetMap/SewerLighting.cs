using System;
using UnityEngine;

namespace Game.StreetMap
{
    internal sealed class SewerLighting : MonoBehaviour
    {
        private Transform hero;
        private SpriteRenderer shell;
        private static readonly int Organism=Shader.PropertyToID("_Organism");
        internal void Track(SpriteRenderer body)=>shell=body;
        private Material darkness;
        private static readonly int Lantern = Shader.PropertyToID("_Lantern");

        internal void Initialize(Transform target, Sprite sprite)
        {
            hero = target;
            var shader = Resources.Load<Shader>("SewerDarkness");
            if (shader == null) throw new InvalidOperationException("Missing sewer darkness shader.");
            darkness = new Material(shader);
            var renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = darkness;
            renderer.sortingOrder = 100;
            var bounds = StreetMapLayout.CameraBounds;
            transform.position = bounds.center;
            transform.localScale = new Vector3((bounds.width + 40) / sprite.bounds.size.x,
                (bounds.height + 40) / sprite.bounds.size.y, 1);
            LateUpdate();
        }

        internal void IlluminateCrossing(Vector2 center) =>
            darkness.SetVector("_BridgeRoom",new Vector4(center.x,center.y,1,0));

        private void LateUpdate()
        {
            if(darkness==null)return;
            if(hero!=null)darkness.SetVector(Lantern,hero.position);
            Vector4 glow=Vector4.zero;
            if(shell!=null && shell.enabled && shell.gameObject.activeInHierarchy)
            {
                var point=shell.transform.position;
                glow=new Vector4(point.x,point.y,1,0);
            }
            darkness.SetVector(Organism,glow);
        }

        private void OnDestroy()
        {
            if (darkness != null) Destroy(darkness);
        }
    }
}
