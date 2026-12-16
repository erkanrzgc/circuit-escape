using UnityEngine;
using UnityEngine.UI;

public sealed partial class FacilityGame
{
    EnergyWallet wallet;
    bool checking, died, lampOn;
    int earned;
    float shieldTime;
    SpriteRenderer tokenView, workLight;
    Vector2Int tokenCell;
    bool Sprint => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
    int HintLimit => wallet.Has(3) ? 4 : 3;

    void SaveWallet()
    {
        wallet.unlocked=unlocked;
        if(!checking && !demo) wallet.Write(EnergyWallet.SavePath);
    }

    void DrawShop(Transform card)
    {
        TextAt(card,graduation ? "Training complete" : "Upgrade station",0,204,740,58,34,White);
        TextAt(card,(earned>0 ? $"+{earned} earned     /     " : "")+$"{wallet.credits} energy credits",0,157,720,34,21,Amber);
        for(int i=0;i<EnergyWallet.Prices.Length;i++)
        {
            int id=i;
            int y=114-i*43;
            TextAt(card,EnergyWallet.Names[i],-253,y,216,38,18,White,TextAnchor.MiddleLeft);
            TextAt(card,EnergyWallet.Details[i],18,y,310,36,16,Dim,TextAnchor.MiddleLeft);
            int price=EnergyWallet.Prices[i];
            bool available=!wallet.Has(i) && wallet.credits>=price;
            ButtonAt(card,wallet.Has(i) ? "Owned" : $"Buy   {price}",281,y,157,()=>Purchase(id),available,available);
        }
        ButtonAt(card,"Main menu",0,-205,294,LeaveShop,true);
    }

    void LeaveShop()
    {
        // After graduation the player returns to the menu, where Play is now unlocked.
        graduation=false;
        Show(Mode.Menu);
    }

    void Purchase(int i)
    {
        if(!wallet.Buy(i)) return;
        earned=0; SaveWallet(); PlaySound("activate"); DrawUi();
    }

    void SpawnRewards()
    {
        tokenView=workLight=null;
        if(training) return;
        tokenCell=new Vector2Int(sector.Index%2==0 ? 3 : 8,sector.Height-2);
        if((wallet.tokens&(1<<sector.Index))==0)
        {
            tokenView=Tile("credit",tokenCell,2);
            if(carts.Contains(tokenCell)) tokenView.enabled=false;
        }
        if(wallet.Has(6)) workLight=LightAt(player,5,new Color(.8f,.97f,1,.25f));
    }

    void Credit(int amount)
    {
        if(amount==0) return;
        SaveWallet();
        Message($"+{amount} energy credits");
        PlaySound("activate");
    }

    bool ElectricHit(string reason)
    {
        if(shieldTime>0) return false;
        if(!wallet.shield) { Fail(reason); return true; }
        wallet.shield=false;
        SaveWallet(); shieldTime=2;
        PlaySound("relay");
        Message("Shield discharged   /   Move to safety");
        return false;
    }
}
