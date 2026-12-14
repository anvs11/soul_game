using System;
using Game.Combat;
using Game.Contracts;
using Game.Core;
using Game.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    internal sealed partial class CityShelterRooms
    {
        private static readonly string[] Names={"Нож","Катана","Кувалда","Пистолет","ПП","Карабин","Автомат","Дробовик","Лук"};
        private static readonly string[] Icons={"Knife","Katana","Hammer","Gun","SubmachineGun","Carbine","Rifle","Shotgun","Bow"};
        private static readonly string[] Roles={"Экономия сил","Серия ударов","Контроль","Универсальный","Плотный огонь","Дальний бой","Очереди","Ближний бой","Тишина"};
        private static readonly string[] Left={"Лёгкое лезвие","Быстрый клинок","Дробитель","Экономичный","Шквал","Меткий стрелок","Штурмовой","Зачистка","Охотник"};
        private static readonly string[] Right={"Заточенный клинок","Рассекающий клинок","Тяжёлый удар","Скорострельный","Контролируемый огонь","Быстрый затвор","Тактический","Концентрация","Тяжёлая стрела"};

        private void Develop(CityFamily family,CityTier preview,bool confirm=false,string message="")
        {
            Clear("Развитие оружия");
            var s=profile().Session;
            int id=(int)family;
            bool melee=id<3, owns=s.Owns(family,preview);
            CityTier active=s.Level(family);
            int balance=s.Snapshot.Profile.ConfirmedCrystals;
            var module=s.SelectedModule;
            void TextAt(string value,int x,int y,int width,int height,int size,int color=0xffeed9)
            {
                var t=Stage5PreviewView.Label("Описание",content.transform,new Vector2(x,y),new Vector2(width,height),size);
                t.text=value;
                t.color=CityPixels.Tint(color);
                t.resizeTextForBestFit=true;
                t.resizeTextMinSize=12;
                t.resizeTextMaxSize=size;
            }
            Button Btn(string label,int x,int y,int width,Action click,bool highlight=false)
            {
                var b=Stage5PreviewView.Button(label,content.transform,new Vector2(x,y),click);
                var rect=(RectTransform)b.transform;
                rect.sizeDelta=new Vector2(width,38);
                var text=b.GetComponentInChildren<Text>();
                text.rectTransform.sizeDelta=rect.sizeDelta-new Vector2(6,0);
                text.fontSize=16;
                text.resizeTextForBestFit=true;
                text.resizeTextMinSize=12;
                text.resizeTextMaxSize=16;
                b.GetComponent<Image>().color=CityPixels.Tint(highlight?0x936031:0x30534f);
                return b;
            }
            void Choose(CityFamily f)=>Develop(f,s.Level(f)==CityTier.I?CityTier.II:s.Level(f));
            Btn("Ближнее",-333,131,110,()=>Choose(CityFamily.Knife),melee);
            Btn("Дальнее",-216,131,110,()=>Choose(CityFamily.Pistol),!melee);
            for(int j=0;j<(melee?3:6);j++)
            {
                int row=melee?j:j+3;
                var f=(CityFamily)row;
                int y=86-44*j;
                Btn(Names[row]+"  ·  "+(s.Known(f)?s.Level(f).ToString():"?"),-255,y,180,()=>Choose(f),row==id);
                Stage5PreviewView.Icon(content.transform,CityIcons.Get(Icons[row],row==id?preview:s.Level(f)),new Vector2(-368,y),36);
            }
            Btn("К верстаку",-275,-189,186,RenderWorkshop);
            Btn("Модули CITY",275,-189,186,Modules);
            TextAt($"{balance} кр.  ·  {s.Components} комп.",278,194,225,38,18,0x98e7d2);
            string rarity=id is 1 or 5 or 8?"редкое":id is 2 or 6 or 7?"эпическое":id==4?"необычное":"обычное";
            TextAt($"{Names[id]}  ·  {rarity}  ·  {Roles[id]}  ·  сейчас {active}",118,140,536,32,19,0xffcf82);
            string tag=module switch {CityModule.Handling=>"Баланс",CityModule.Fire=>"Огонь",CityModule.Piercing=>"Пробитие",CityModule.Toxic=>"Токсин",_=>"Стандарт"};
            if(new CityStats(family,preview,module).Module!=module)tag+=" (не применяется)";
            TextAt("Модуль · "+tag,118,113,528,26,16,0x9fd9d4);
            Btn("I",-114,78,49,()=>Develop(family,CityTier.I),preview==CityTier.I);
            Btn("II",-57,78,51,()=>Develop(family,CityTier.II),preview==CityTier.II);
            Btn("A · "+Left[id],69,78,190,()=>Develop(family,CityTier.A),preview==CityTier.A);
            Btn("Б · "+Right[id],278,78,213,()=>Develop(family,CityTier.B),preview==CityTier.B);
            string Stats(CityTier level,CityModule mod)
            {
                var v=new CityStats(family,level,mod);
                string result=$"{v.Direct():0.##} урона · {v.Interval:0.##} с";
                if(melee)return family switch
                {
                    CityFamily.Katana=>$"{v.Damage}/{v.Damage}/{v.Finish} · силы 16/16/21\n{v.Interval:0.###}/{v.Interval:0.###}/{v.FinishInterval:0.###} с · окно {v.Window:0.##} с",
                    CityFamily.Hammer=>result+$" · силы {v.Cost}\nЗамах {v.Charge:0.##} с · стан {v.Stun:0.##} с",
                    _=>result+$" · силы {v.Cost}"
                };
                if(family==CityFamily.Bow)return $"{v.Direct():0.#}–{v.Direct(1):0.#} · натяжение {v.Charge:0.##} с";
                if(family==CityFamily.Pistol)
                {
                    var p=new CityStats(family,level,mod,true);
                    return result+$" · перез. {v.Reload:0.##} с\nГородской {p.Direct():0.#} · {p.Interval:0.##} с · 10 вместо 8";
                }
                if(family==CityFamily.Shotgun)result=$"5×{v.Direct():0.#} = {5*v.Direct():0.#} · ±{2*v.Spread:0.#}° · {v.Interval:0.##} с";
                if(family==CityFamily.Rifle)result+=$" · ±{v.Spread:0.##}°";
                return result+$"\nМагазин {v.Capacity} · перез. {v.Reload:0.##} с";
            }
            void Row(string caption,int y,string text,int color)
            {
                TextAt(caption,-75,y,133,42,16,color);
                TextAt(text,192,y,383,44,16,color);
            }
            Row("База I",34,Stats(CityTier.I,CityModule.Standard),0xadbcbc);
            Row("Сейчас "+active,-12,Stats(active,module),0xffeed9);
            Row("Просмотр "+preview,-58,Stats(preview,module),0x9fe5bb);
            int price=CityProgressionSession.Price(preview),parts=CityProgressionSession.Parts(preview);
            bool locked=!s.Known(family) || preview!=CityTier.II && !s.Owns(family,CityTier.II);
            string status=!s.Known(family)?"Сначала найдите предмет в CITY":owns?
                (active==preview?"Активно":"Открыто"):locked?"Сначала откройте II":
                balance<price || s.Components<parts?"Недостаточно ресурсов":"Доступно";
            if(!owns)status+=$"  ·  {price} кр. + {parts} комп.";
            TextAt(message==""?status:message,118,-99,530,32,17,0xffcf82);
            bool paid=!owns && !locked && balance>=price && s.Components>=parts;
            bool select=owns && active!=preview && preview is CityTier.A or CityTier.B;
            if(!paid && !select)return;
            var key=new ProgressionCommandKey(null,Guid.NewGuid().ToString("N"));
            var owner=content;
            Btn(select?"Выбрать бесплатно":confirm?"Подтвердить списание":"Купить",60,-137,300,()=>
            {
                if(owner!=content || !panel.gameObject.activeInHierarchy)return;
                if(paid && !confirm){Develop(family,preview,true);return;}
                var result=s.Develop(key,family,preview,select);
                Develop(family,preview,false,result.Failure==ProgressionFailure.None?
                    (s.Level(family)==preview?"Выбрано":"Открыто · выбор сохранён"):Stage5Runtime.Describe(result.Failure));
            },true);
            if(confirm)Btn("Отмена",302,-137,152,()=>Develop(family,preview));
        }
    }
}
