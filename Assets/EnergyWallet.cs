using UnityEngine;

[System.Serializable]
public sealed class EnergyWallet
{
    const string Key="Facility.Credits.v1";
    public int credits, upgrades, clears, perfect, independent, repairs, tokens;
    public bool certified, shield;
    public static readonly string[] Names={"Fast charge","Battery capacity","Drive motor","Hint module","Surge shield","Amber chassis","Work light"};
    public static readonly string[] Details={"+30% charge speed","+20% runtime","+10% movement speed","+1 hint per sector","Blocks one electric hit","Warm enamel finish","F toggles a wide beam"};
    public static readonly int[] Prices={100,150,200,50,75,100,150};

    public static EnergyWallet Load() => JsonUtility.FromJson<EnergyWallet>(PlayerPrefs.GetString(Key,"{}")) ?? new EnergyWallet();
    public void Save()
    {
        PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

    public bool Has(int i) => i==4 ? shield : (upgrades&(1<<i))!=0;
    public bool Buy(int i)
    {
        if(i<0 || i>=Prices.Length || Has(i) || credits<Prices[i]) return false;
        credits-=Prices[i];
        if(i==4) shield=true;
        else upgrades|=1<<i;
        return true;
    }
    public int Graduate()
    {
        if(certified) return 0;
        certified=true;
        credits+=100;
        return 100;
    }
    public int Award(ref int flags,int id,int amount)
    {
        if((flags&(1<<id))!=0) return 0;
        flags|=1<<id;
        credits+=amount;
        return amount;
    }
    public int Clear(int sector,bool noHints,bool noDeaths)
    {
        int result=Award(ref clears,sector,100);
        if(noHints) result+=Award(ref independent,sector,50);
        if(noDeaths) result+=Award(ref perfect,sector,25);
        return result;
    }
}
