using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        private readonly bool[] itemUsed=new bool[3];
        private const int CookieHealing=10, TeaHealing=5;
        private static readonly string[] ItemNames={"Héroe legendario","Galletas","Té tibio"};
        private static readonly string[] ItemDescriptions={
            "Un bocado digno de una leyenda.\nRecupera toda tu vida.",
            "Crujientes y recién hechas.\nRecuperan "+CookieHealing+" HP (media barra).",
            "Una pausa cálida en medio del combate.\nRecupera "+TeaHealing+" HP (un cuarto de barra)."
        };
        private static readonly int[] ItemHealing={MaxHealth,CookieHealing,TeaHealing};
        private GameObject targetsView,itemsView;
        private readonly Text[] targetNames=new Text[3],targetVitals=new Text[3],itemLabels=new Text[3];
        private readonly Image[] targetBars=new Image[3],targetRows=new Image[3],itemRows=new Image[3];
        private readonly Button[] targetButtons=new Button[3],inventoryButtons=new Button[3];
        private RectTransform targetSoul,itemSoul;
        private Text itemDescription,confirmCaption;
        private Button confirmCommand;
        private GameObject commandFooter;
        private int selectedItem;

        private void BuildCommandMenus()
        {
            targetsView=Node("Boss Selection",panel.transform,Vector2.zero,new Vector2(710,210));
            itemsView=Node("Inventory",panel.transform,Vector2.zero,new Vector2(710,210));
            for(int i=0;i<3;i++)
            {
                int index=i;float y=55-i*55;
                targetButtons[i]=MenuRow("Choose "+Name(i),targetsView.transform,new Vector2(0,y),new Vector2(700,48),()=>ChooseTarget(index));
                targetRows[i]=targetButtons[i].GetComponent<Image>();
                targetNames[i]=MenuLabel(Name(i).ToUpperInvariant(),targetButtons[i].transform,new Vector2(-205,0),new Vector2(205,42),25);
                var empty=BattleUI.Image("HP Empty",targetButtons[i].transform,new Vector2(60,0),new Vector2(200,16),new Color(.38f,.06f,.08f));
                targetBars[i]=BattleUI.Image("HP Remaining",empty.transform,Vector2.zero,new Vector2(200,16),new Color(.2f,.85f,.35f));
                targetBars[i].rectTransform.pivot=new Vector2(0,.5f);
                targetBars[i].rectTransform.anchoredPosition=new Vector2(-100,0);
                targetVitals[i]=MenuLabel("",targetButtons[i].transform,new Vector2(250,0),new Vector2(160,42),22);
                targetVitals[i].alignment=TextAnchor.MiddleRight;

                inventoryButtons[i]=MenuRow("Inspect "+ItemNames[i],itemsView.transform,new Vector2(-170,y),new Vector2(350,48),()=>SelectItem(index));
                itemRows[i]=inventoryButtons[i].GetComponent<Image>();
                itemLabels[i]=MenuLabel(ItemNames[i],inventoryButtons[i].transform,new Vector2(20,0),new Vector2(290,42),23);
            }
            targetSoul=MenuSoul(targetsView.transform);itemSoul=MenuSoul(itemsView.transform);
            BattleUI.Image("Description Divider",itemsView.transform,new Vector2(30,0),new Vector2(2,170),new Color(.35f,.3f,.2f));
            itemDescription=MenuLabel("",itemsView.transform,new Vector2(198,0),new Vector2(295,185),22);
            itemDescription.alignment=TextAnchor.UpperLeft;
            commandFooter=Node("Command Footer",panel.transform,new Vector2(0,-122),new Vector2(700,44));
            var cancel=Choice("VOLVER [X]",commandFooter.transform,new Vector2(-165,0),new Vector2(260,44),CancelCommand);
            confirmCommand=Choice("CONFIRMAR [Z]",commandFooter.transform,new Vector2(165,0),new Vector2(290,44),ConfirmCommand);
            cancel.navigation=new Navigation{mode=Navigation.Mode.None};
            confirmCommand.navigation=new Navigation{mode=Navigation.Mode.None};
            confirmCaption=confirmCommand.GetComponentInChildren<Text>();
            HideCommandMenus();
        }
        private static Button MenuRow(string name,Transform parent,Vector2 pos,Vector2 size,UnityEngine.Events.UnityAction click)
        {
            var go=Node(name,parent,pos,size);go.AddComponent<Image>().color=Color.clear;
            var b=go.AddComponent<Button>();b.transition=Selectable.Transition.None;b.navigation=new Navigation{mode=Navigation.Mode.None};b.onClick.AddListener(click);return b;
        }
        private static Text MenuLabel(string value,Transform parent,Vector2 pos,Vector2 size,int font)
        {var t=Label(value,parent,pos,size,font);t.text=value;t.alignment=TextAnchor.MiddleLeft;return t;}
        private static RectTransform MenuSoul(Transform parent)
        {
            var go=Node("Selection Soul",parent,Vector2.zero,new Vector2(20,18));
            var heart=go.AddComponent<PixelSoulGraphic>();heart.color=Gold;heart.raycastTarget=false;return (RectTransform)go.transform;
        }
        private void HideCommandMenus()
        {targetsView.SetActive(false);itemsView.SetActive(false);commandFooter.SetActive(false);}
        private void MenuHeading(string value)
        {message.rectTransform.anchoredPosition=new Vector2(0,120);message.rectTransform.sizeDelta=new Vector2(710,40);message.text=value;}
        private void ShowPlayerCommands()
        {
            HideCommandMenus();message.rectTransform.anchoredPosition=new Vector2(0,25);message.rectTransform.sizeDelta=new Vector2(710,180);
            message.text="Has superado la ronda\nElige atacar o usar un objeto";
            intro.SetCombatHud(Health,true,"[Z] ATACAR  |  [C] OBJETOS: "+Potions+" disponibles");
        }
        private void ShowTarget()
        {
            HideCommandMenus();targetsView.SetActive(true);commandFooter.SetActive(true);MenuHeading("Elige tu objetivo");
            targetSoul.anchoredPosition=new Vector2(-330,55-target*55);
            for(int i=0;i<3;i++)
            {
                bool alive=BossHealth[i]>0,selected=i==target;
                targetButtons[i].interactable=alive;targetNames[i].color=!alive?BattleUI.Muted:selected?Gold:Color.white;
                targetRows[i].color=selected?new Color(1,.8f,.2f,.08f):Color.clear;
                targetBars[i].rectTransform.sizeDelta=new Vector2(200*Mathf.Clamp01(BossHealth[i]/(float)BossMaxHealth),16);
                targetVitals[i].text=alive?BossHealth[i]+" / "+BossMaxHealth:"DERROTADO";
                targetVitals[i].color=alive?Color.white:BattleUI.Muted;
            }
            confirmCommand.interactable=BossHealth[target]>0;confirmCaption.text="ATACAR [Z]";
            intro.SetCombatHud(Health,true,"↑ ↓ Elegir jefe  |  Z / Enter Confirmar  |  X / Esc Volver");
        }
        public void SelectItem(int index)
        {if(Phase!=TurnPhase.Items||index<0||index>=3||itemUsed[index])return;selectedItem=index;ShowItems();}
        private int FirstAvailableItem(){for(int i=0;i<3;i++)if(!itemUsed[i])return i;return 0;}
        private void ShowItems()
        {
            HideCommandMenus();itemsView.SetActive(true);commandFooter.SetActive(true);MenuHeading("OBJETOS  |  "+Potions+" / 3");
            itemSoul.gameObject.SetActive(Potions>0);itemSoul.anchoredPosition=new Vector2(-330,55-selectedItem*55);
            for(int i=0;i<3;i++)
            {
                inventoryButtons[i].interactable=!itemUsed[i];
                itemLabels[i].text=ItemNames[i]+(itemUsed[i]?" — usado":"");
                itemLabels[i].color=itemUsed[i]?BattleUI.Muted:i==selectedItem?Gold:Color.white;
                itemRows[i].color=i==selectedItem&&Potions>0?new Color(1,.8f,.2f,.08f):Color.clear;
            }
            int recovered=Mathf.Min(ItemHealing[selectedItem],MaxHealth-Health);
            itemDescription.text=Potions==0?"No quedan objetos.\nPuedes volver para atacar.":ItemDescriptions[selectedItem]+"\n\n"+(Health==MaxHealth?"Tu salud está completa.":"HP: "+Health+" → "+(Health+recovered)+" / "+MaxHealth);
            confirmCommand.interactable=Potions>0&&!itemUsed[selectedItem]&&Health<MaxHealth;confirmCaption.text="USAR [Z]";
            intro.SetCombatHud(Health,true,"↑ ↓ Examinar objeto  |  Z / Enter Usar  |  X / Esc Volver");
        }
        public void UseSelectedItem()
        {
            if(Phase!=TurnPhase.Items||itemUsed[selectedItem]||Health>=MaxHealth||lastActionFrame==Time.frameCount)return;
            lastActionFrame=Time.frameCount;
            int recovered=Mathf.Min(ItemHealing[selectedItem],MaxHealth-Health);
            Health+=recovered;itemUsed[selectedItem]=true;Potions--;
            Result("Usaste "+ItemNames[selectedItem]+".\nRecuperaste "+recovered+" HP.  ("+Health+" / "+MaxHealth+")");
        }
        public void CancelCommand()
        {if(Phase!=TurnPhase.Target&&Phase!=TurnPhase.Items)return;Phase=TurnPhase.Player;ShowPlayerCommands();}
        private void ConfirmCommand(){if(Phase==TurnPhase.Items)UseSelectedItem();else RequestAttack();}
        private void MoveMenuSelection(int direction)
        {
            if(Phase==TurnPhase.Target)
            {do{target=(target+direction+3)%3;}while(BossHealth[target]<=0);ShowTarget();}
            else if(Phase==TurnPhase.Items&&Potions>0)
            {do{selectedItem=(selectedItem+direction+3)%3;}while(itemUsed[selectedItem]);ShowItems();}
        }
    }
}
