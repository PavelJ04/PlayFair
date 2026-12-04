using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Playfair;

public class ChybaVstupuException : Exception
{
    public ChybaVstupuException(string zprava) : base(zprava) { }
}

public enum Jazyk { CZ, EN }

public static class Sifra
{
    public const string ZnackaMezera = "XMEZERAX";

    // index v poli = cislice
    public static readonly string[] ZnackyCisel =
    {
        "XNULAX", "XJEDNAX", "XDVAX", "XTRIX", "XCTYRIX",
        "XPETX", "XSESTX", "XSEDMX", "XOSMX", "XDEVETX",
    };

    private const string Cislice = "0123456789";

    // CZ: tabulka bez W (W se nahradi V), EN: tabulka bez J (J se nahradi I)
    public static string Abeceda(Jazyk jazyk)
    {
        if (jazyk == Jazyk.CZ)
            return "ABCDEFGHIJKLMNOPQRSTUVXYZ";
        return "ABCDEFGHIKLMNOPQRSTUVWXYZ";
    }

    public static string NahradChybejiciPismeno(string text, Jazyk jazyk)
    {
        if (jazyk == Jazyk.CZ)
            return text.Replace('W', 'V');
        return text.Replace('J', 'I');
    }

    // vyplnovy znak do dvojice stejnych pismen a na konec liche delky
    // X se nepouziva jako hlavni, protoze je ve znackach (XMEZERAX), pak by neslo poznat, co je vypln
    public static char Vypln(char predchozi)
    {
        if (predchozi == 'Q')
            return 'X';
        return 'Q';
    }

    public static string OdstranDiakritiku(string text)
    {
        string rozlozeny = text.Normalize(NormalizationForm.FormD);
        var vysledek = new StringBuilder();
        foreach (char znak in rozlozeny)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(znak) != UnicodeCategory.NonSpacingMark)
                vysledek.Append(znak);
        }
        return vysledek.ToString();
    }

    public static string FiltrujText(string text, Jazyk jazyk)
    {
        string upraveny = OdstranDiakritiku(text.Replace("\r\n", "\n")).ToUpper();
        var znaky = new StringBuilder();
        foreach (char znak in upraveny)
        {
            if ((znak >= 'A' && znak <= 'Z') || Cislice.Contains(znak))
                znaky.Append(znak);
            else if (char.IsWhiteSpace(znak))
                znaky.Append(' ');
        }
        return NahradChybejiciPismeno(znaky.ToString().Trim(), jazyk);
    }

    // z klice zustanou jen pismena, kazde jen jednou
    public static string FiltrujKlic(string klic, Jazyk jazyk)
    {
        string upraveny = NahradChybejiciPismeno(OdstranDiakritiku(klic).ToUpper(), jazyk);
        string abeceda = Abeceda(jazyk);
        var vysledek = new StringBuilder();
        foreach (char znak in upraveny)
        {
            if (abeceda.Contains(znak) && !vysledek.ToString().Contains(znak))
                vysledek.Append(znak);
        }
        return vysledek.ToString();
    }

    public static char[,] VytvorTabulku(string klic, Jazyk jazyk)
    {
        string upravenyKlic = FiltrujKlic(klic, jazyk);
        if (upravenyKlic == "")
            throw new ChybaVstupuException("Zadejte klíč (alespoň jedno písmeno).");

        string poradi = upravenyKlic;
        foreach (char znak in Abeceda(jazyk))
        {
            if (!poradi.Contains(znak))
                poradi += znak;
        }

        var tabulka = new char[5, 5];
        for (int i = 0; i < 25; i++)
            tabulka[i / 5, i % 5] = poradi[i];
        return tabulka;
    }

    private static string[] Znacky(Jazyk jazyk)
    {
        var znacky = new string[ZnackyCisel.Length];
        for (int i = 0; i < ZnackyCisel.Length; i++)
            znacky[i] = NahradChybejiciPismeno(ZnackyCisel[i], jazyk);
        return znacky;
    }

    public static string NahradMezeryACisla(string filtrovanyText, Jazyk jazyk)
    {
        string[] znacky = Znacky(jazyk);
        var vysledek = new StringBuilder();
        foreach (char znak in filtrovanyText)
        {
            if (znak == ' ')
                vysledek.Append(ZnackaMezera);
            else if (Cislice.Contains(znak))
                vysledek.Append(znacky[znak - '0']);
            else
                vysledek.Append(znak);
        }
        return vysledek.ToString();
    }

    public static string ObnovMezeryACisla(string text, Jazyk jazyk)
    {
        string[] znacky = Znacky(jazyk);
        var vzor = new Regex(ZnackaMezera + "|" + string.Join("|", znacky));
        return vzor.Replace(text, nalez =>
        {
            if (nalez.Value == ZnackaMezera)
                return " ";
            return Array.IndexOf(znacky, nalez.Value).ToString();
        });
    }

    // rozdeli text na dvojice, mezi dve stejna pismena vlozi vypln, lichy konec doplni
    public static List<string> RozdelNaBigramy(string text)
    {
        var bigramy = new List<string>();
        int i = 0;
        while (i < text.Length)
        {
            char a = text[i];
            if (i + 1 < text.Length && text[i + 1] != a)
            {
                bigramy.Add("" + a + text[i + 1]);
                i += 2;
            }
            else
            {
                bigramy.Add("" + a + Vypln(a));
                i += 1;
            }
        }
        return bigramy;
    }

    public static string PripravText(string otevrenyText, Jazyk jazyk)
    {
        return NahradMezeryACisla(FiltrujText(otevrenyText, jazyk), jazyk);
    }

    private static void Najdi(char[,] tabulka, char znak, out int radek, out int sloupec)
    {
        for (int r = 0; r < 5; r++)
        {
            for (int s = 0; s < 5; s++)
            {
                if (tabulka[r, s] == znak)
                {
                    radek = r;
                    sloupec = s;
                    return;
                }
            }
        }
        throw new ChybaVstupuException($"Znak {znak} není v tabulce.");
    }

    private static int Mod5(int x) => ((x % 5) + 5) % 5;

    // posun = +1 pri sifrovani, -1 pri desifrovani
    private static string PrevedBigram(char[,] tabulka, string bigram, int posun)
    {
        Najdi(tabulka, bigram[0], out int r1, out int s1);
        Najdi(tabulka, bigram[1], out int r2, out int s2);

        // 1. stejny radek -> posun doprava (doleva)
        if (r1 == r2)
            return "" + tabulka[r1, Mod5(s1 + posun)] + tabulka[r2, Mod5(s2 + posun)];
        // 2. stejny sloupec -> posun dolu (nahoru)
        if (s1 == s2)
            return "" + tabulka[Mod5(r1 + posun), s1] + tabulka[Mod5(r2 + posun), s2];
        // 3. obdelnik -> prohodi se sloupce
        return "" + tabulka[r1, s2] + tabulka[r2, s1];
    }

    public static string RozdelPoPeticich(string text)
    {
        var skupiny = new List<string>();
        for (int i = 0; i < text.Length; i += 5)
            skupiny.Add(text.Substring(i, Math.Min(5, text.Length - i)));
        return string.Join(" ", skupiny);
    }

    public static string Sifruj(string otevrenyText, string klic, Jazyk jazyk)
    {
        char[,] tabulka = VytvorTabulku(klic, jazyk);
        string pripraveny = PripravText(otevrenyText, jazyk);
        if (pripraveny == "")
            throw new ChybaVstupuException("Po vyfiltrování nezbyl žádný text k šifrování.");

        var sifrovany = new StringBuilder();
        foreach (string bigram in RozdelNaBigramy(pripraveny))
            sifrovany.Append(PrevedBigram(tabulka, bigram, 1));
        return RozdelPoPeticich(sifrovany.ToString());
    }

    // desifruje, ale necha vypln i znacky - pro vypis bigramu v GUI
    public static List<string> DesifrujNaBigramy(string sifrovanyText, string klic, Jazyk jazyk)
    {
        char[,] tabulka = VytvorTabulku(klic, jazyk);
        string abeceda = Abeceda(jazyk);

        string ciste = "";
        foreach (char znak in sifrovanyText.ToUpper())
        {
            if (char.IsWhiteSpace(znak))
                continue;
            if (!abeceda.Contains(znak))
                throw new ChybaVstupuException(
                    $"Zašifrovaný text obsahuje znak {znak}, který v tabulce není.");
            ciste += znak;
        }
        if (ciste == "")
            throw new ChybaVstupuException("Zadejte zašifrovaný text.");
        if (ciste.Length % 2 != 0)
            throw new ChybaVstupuException("Zašifrovaný text musí mít sudý počet písmen.");

        var bigramy = new List<string>();
        for (int i = 0; i < ciste.Length; i += 2)
            bigramy.Add(PrevedBigram(tabulka, ciste.Substring(i, 2), -1));
        return bigramy;
    }

    // vypln poznam tak, ze je druha v dvojici a dalsi dvojice zacina stejnym pismenem (nebo je to konec)
    public static string OdstranVypln(List<string> bigramy)
    {
        var vysledek = new StringBuilder();
        for (int i = 0; i < bigramy.Count; i++)
        {
            char a = bigramy[i][0];
            char b = bigramy[i][1];
            vysledek.Append(a);

            bool posledni = i == bigramy.Count - 1;
            bool jeVypln = b == Vypln(a) && (posledni || bigramy[i + 1][0] == a);
            if (!jeVypln)
                vysledek.Append(b);
        }
        return vysledek.ToString();
    }

    public static string Desifruj(string sifrovanyText, string klic, Jazyk jazyk)
    {
        List<string> bigramy = DesifrujNaBigramy(sifrovanyText, klic, jazyk);
        return ObnovMezeryACisla(OdstranVypln(bigramy), jazyk);
    }
}
