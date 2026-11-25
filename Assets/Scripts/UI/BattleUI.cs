using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BattleTime.UI
{
    // Shared, resolution-independent styling for combat and presentation screens.
    public static class BattleUI
    {
        public static readonly Color Gold=new Color(1,.79f,.23f);
        public static readonly Color Ink=new Color(.035f,.034f,.065f,.98f);
        public static readonly Color Muted=new Color(.63f,.65f,.73f);
        public static GameObject Node(string name,Transform parent,Vector2 p,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);
            var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=p;r.sizeDelta=size;return go;
        }
        public static Image Image(string name,Transform parent,Vector2 p,Vector2 size,Color color)
        {var i=Node(name,parent,p,size).AddComponent<Image>();i.color=color;i.raycastTarget=false;return i;}
        public static Text Label(string name,string value,Transform parent,Vector2 p,Vector2 size,int font,Color color)
        {
            var t=Node(name,parent,p,size).AddComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text=value;t.fontSize=font;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;
        }
        public static Image Panel(string name,Transform parent,Vector2 p,Vector2 size,Color edge)
        {
            var i=Image(name,parent,p,size,edge);Image("Inset",i.transform,Vector2.zero,size-Vector2.one*4,Ink);
            // Bright corner brackets frame the quieter border.
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)
            {
                Image("Corner",i.transform,new Vector2(x*(size.x*.5f-12),y*(size.y*.5f-1)),new Vector2(24,3),edge);
                Image("Corner",i.transform,new Vector2(x*(size.x*.5f-1),y*(size.y*.5f-10)),new Vector2(3,20),edge);
            }
            return i;
        }
        public static Button Button(string value,Transform parent,Vector2 p,Vector2 size,UnityEngine.Events.UnityAction action)
        {
            var image=Panel(value,parent,p,size,new Color(.5f,.4f,.2f));image.raycastTarget=true;
            var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;b.transition=Selectable.Transition.None;
            var label=Label("Caption",value,image.transform,Vector2.zero,size-new Vector2(48,4),27,Gold);
            var cursor=Label("Cursor","◆",image.transform,new Vector2(-size.x*.5f+25,0),new Vector2(24,32),20,Gold);
            var feedback=image.gameObject.AddComponent<BattleButtonFeedback>();feedback.Initialize(b,image,label,cursor);
            b.onClick.AddListener(action);return b;
        }
    }
    public sealed class BattleButtonFeedback:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler
    {
        private Button button;private Image edge;private Text label,cursor;private bool hover,selected;private float amount;
        public void Initialize(Button b,Image e,Text l,Text c){button=b;edge=e;label=l;cursor=c;}
        public void OnPointerEnter(PointerEventData e){hover=true;}public void OnPointerExit(PointerEventData e){hover=false;}
        public void OnSelect(BaseEventData e){selected=true;}public void OnDeselect(BaseEventData e){selected=false;}
        private void Update()
        {
            if(button==null)return;
            amount=Mathf.MoveTowards(amount,button.interactable&&(hover||selected)?1:0,Time.unscaledDeltaTime*8);
            edge.color=Color.Lerp(new Color(.42f,.35f,.2f),BattleUI.Gold,amount);
            label.color=button.interactable?Color.Lerp(BattleUI.Gold,Color.white,amount):BattleUI.Muted;
            cursor.color=new Color(1,.8f,.25f,amount);label.rectTransform.anchoredPosition=new Vector2(amount*8,0);
        }
    }
}
