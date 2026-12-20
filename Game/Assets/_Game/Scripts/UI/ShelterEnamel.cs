using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    internal static class ShelterEnamel
    {
        private static Sprite sober, amber;
        internal static Button Make(string title, Transform parent, Vector2 position, Action action)
        {
            var b=Stage5PreviewView.Button(title,parent,position,action);
            bool primary=title=="Через дверь в CITY"||title=="Дальше"||title=="Подтвердить";
            b.image.sprite=primary?(amber??=Plate(true)):(sober??=Plate(false));
            b.image.type=Image.Type.Sliced; b.image.color=Color.white;
            var c=b.colors;
            c.normalColor=Color.white; c.highlightedColor=new Color(.83f,1f,.96f); c.selectedColor=new Color(.70f,1f,.91f);
            c.pressedColor=new Color(.65f,.73f,.70f); c.disabledColor=new Color(.60f,.62f,.60f,.7f); b.colors=c;
            var text=b.GetComponentInChildren<Text>(); text.fontStyle=FontStyle.Bold;
            text.color=new Color32(250,237,204,255); text.raycastTarget=false;
            return b;
        }
        private static Sprite Plate(bool primary)
        {
            const int n=16; var t=new Texture2D(n,n,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var p=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                int edge=Mathf.Min(Mathf.Min(x,n-1-x),Mathf.Min(y,n-1-y));
                int rgb=edge==0?0x101c23:edge==1?(primary?0xbf9452:0x688780):edge==2?(y>=n/2?0x74847a:0x263336):primary?0x4e3e32:0x243b3d;
                if((x==3||x==12)&&(y==3||y==12))rgb=primary?0xfacd80:0xb8c3ad;
                p[y*n+x]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            }
            t.SetPixels32(p);t.Apply(false,true);
            return Sprite.Create(t,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(5,5,5,5));
        }
    }
}
