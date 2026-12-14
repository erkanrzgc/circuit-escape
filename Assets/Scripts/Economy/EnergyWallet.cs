using UnityEngine;
using System.IO;

[System.Serializable]
public sealed class EnergyWallet
{
    const string Imported="Facility.SaveImported.v1";
    public static string SavePath => Path.Combine(Application.persistentDataPath,"Progress.json");
    public int unlocked;
    public int credits, upgrades, clears, perfect, independent, repairs, tokens;
    public bool certified, shield;
    public static readonly string[] Names={"Fast charge","Battery capacity","Drive motor","Hint module","Surge shield","Amber chassis","Work light"};
    public static readonly string[] Details={"+30% charge speed","+20% runtime","+10% movement speed","+1 hint per chapter","Blocks one electric hit","Warm enamel finish","F toggles a wide beam"};
    public static readonly int[] Prices={100,150,200,50,75,100,150};

    public static EnergyWallet Load()
    {
        if(PlayerPrefs.GetInt(Imported)==1) return Read(SavePath);
        // Import once. A missing file thereafter means the user reset the campaign.
        EnergyWallet profile;
        if(File.Exists(SavePath)) profile=Read(SavePath);
        else
        {
            profile=Decode(PlayerPrefs.GetString("Facility.Credits.v1","{}"));
            profile.unlocked=PlayerPrefs.GetInt("Facility.Stage.v1",0);
            if(!profile.Write(SavePath)) return profile;
        }
        PlayerPrefs.SetInt(Imported,1);
        PlayerPrefs.Save();
        return profile;
    }

    static EnergyWallet Decode(string json)
    {
        try { return JsonUtility.FromJson<EnergyWallet>(json) ?? new EnergyWallet(); }
        catch(System.ArgumentException e) { Debug.LogWarning(e.Message); return new EnergyWallet(); }
    }

    public static EnergyWallet Read(string path)
    {
        if(!File.Exists(path)) return new EnergyWallet();
        try { return Decode(File.ReadAllText(path)); }
        catch(System.Exception e) when(e is IOException || e is System.UnauthorizedAccessException)
        {
            Debug.LogWarning("Cannot read campaign: "+e.Message);
            return new EnergyWallet();
        }
    }

    public bool Write(string path)
    {
        string temp=path+".tmp";
        try
        {
            File.WriteAllText(temp,JsonUtility.ToJson(this,true));
            if(File.Exists(path)) File.Replace(temp,path,null);
            else File.Move(temp,path);
            return true;
        }
        catch(System.Exception e) when(e is IOException || e is System.UnauthorizedAccessException)
        {
            Debug.LogWarning("Cannot save campaign: "+e.Message);
            return false;
        }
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
    // Stars are the best result so far: cleared, cleared without hints, cleared without failing.
    public int Stars(int sector)
    {
        int bit=1<<sector, count=0;
        foreach(int flags in new[]{clears,independent,perfect}) if((flags&bit)!=0) count++;
        return count;
    }
    public int TotalStars()
    {
        int total=0;
        for(int i=0;i<FacilitySector.Count;i++) total+=Stars(i);
        return total;
    }
    public int Clear(int sector,bool noHints,bool noDeaths)
    {
        int result=Award(ref clears,sector,100);
        if(noHints) result+=Award(ref independent,sector,50);
        if(noDeaths) result+=Award(ref perfect,sector,25);
        return result;
    }
}
