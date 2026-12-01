using SessionDiplomacyApp.Enums;
using SessionDiplomacyApp.Interfaces;

namespace SessionDiplomacyApp.Models;

public class Excuse : IPrintable
{
    public const int CredibilityLossPerUse = 15;

    public const int WornOutUses = 3;

    public string Text { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public ExcuseType Type { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public int Credibility { get => throw new NotImplementedException(); private set => throw new NotImplementedException(); }

    public int TimesUsed { get => throw new NotImplementedException(); private set => throw new NotImplementedException(); }

    public bool IsWornOut { get => throw new NotImplementedException(); }

    internal Excuse(string text, ExcuseType type, int credibility)
    {
        throw new NotImplementedException();
    }

    public void Use()
    {
        throw new NotImplementedException();
    }

    public string PrintToDisplay()
    {
        throw new NotImplementedException();
    }
}
