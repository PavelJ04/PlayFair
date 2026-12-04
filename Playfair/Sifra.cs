using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Playfair;

public enum Jazyk { CZ, EN }

public static class Sifra
{
    const string Mezera = "XMEZERAX";
    static readonly string[] Cisla = { "XNULAX", "XJEDNAX", "XDVAX", "XTRIX", "XCTYRIX", "XPETX", "XSESTX", "XSEDMX", "XOSMX", "XDEVETX" };

    // CZ: tabulka bez W (W -> V), EN: tabulka bez J (J -> I)
    static string Abeceda(Jazyk jazyk) => jazyk == Jazyk.CZ ? "ABCDEFGHIJKLMNOPQRSTUVXYZ" : "ABCDEFGHIKLMNOPQRSTUVWXYZ";
    static string Nahrad(string text, Jazyk jazyk) => jazyk == Jazyk.CZ ? text.Replace('W', 'V') : text.Replace('J', 'I');

    // vypln je Q, ne X - X je ve znackach (XMEZERAX) a neslo by poznat, co je vypln
    static char Vypln(char pismeno) => pismeno == 'Q' ? 'X' : 'Q';

    // FormD rozlozi c s hackem na c + hacek, hacek pak neprojde podminkou
    public static string FiltrujText(string text, Jazyk jazyk)
    {
        var sb = new StringBuilder();
        foreach (char z in text.Replace("\r\n", "\n").Normalize(NormalizationForm.FormD).ToUpper())
        {
            if ((z >= 'A' && z <= 'Z') || (z >= '0' && z <= '9'))
                sb.Append(z);
            else if (char.IsWhiteSpace(z))
                sb.Append(' ');
        }
        return Nahrad(sb.ToString().Trim(), jazyk);
    }

    // tabulka 5x5 jako retezec 25 znaku: nejdriv klic (kazde pismeno jednou), pak zbytek abecedy
    public static string VytvorTabulku(string klic, Jazyk jazyk)
    {
        string abeceda = Abeceda(jazyk);
        string tabulka = "";
        foreach (char z in FiltrujText(klic, jazyk))
            if (abeceda.Contains(z) && !tabulka.Contains(z))
                tabulka += z;
        if (tabulka == "")
            throw new Exception("Zadejte klíč (alespoň jedno písmeno).");
        foreach (char z in abeceda)
            if (!tabulka.Contains(z))
                tabulka += z;
        return tabulka;
    }

    public static string PripravText(string text, Jazyk jazyk)
    {
        var sb = new StringBuilder();
        foreach (char z in FiltrujText(text, jazyk))
        {
            if (z == ' ')
                sb.Append(Mezera);
            else if (z >= '0' && z <= '9')
                sb.Append(Nahrad(Cisla[z - '0'], jazyk));
            else
                sb.Append(z);
        }
        return sb.ToString();
    }

    static string ObnovMezeryACisla(string text, Jazyk jazyk)
    {
        string vzor = Mezera;
        foreach (string c in Cisla)
            vzor += "|" + Nahrad(c, jazyk);
        return Regex.Replace(text, vzor, nalez =>
        {
            for (int i = 0; i < 10; i++)
                if (nalez.Value == Nahrad(Cisla[i], jazyk))
                    return i.ToString();
            return " ";
        });
    }

    public static List<string> Bigramy(string text)
    {
        var bigramy = new List<string>();
        int i = 0;
        while (i < text.Length)
        {
            char a = text[i];
            if (i + 1 < text.Length && text[i + 1] != a)
            {
                bigramy.Add($"{a}{text[i + 1]}");
                i += 2;
            }
            else
            {
                bigramy.Add($"{a}{Vypln(a)}");
                i += 1;
            }
        }
        return bigramy;
    }

    // smer = 1 pri sifrovani, -1 pri desifrovani (+5 kvuli zapornym cislum u %)
    static string Prevod(string tab, string bigram, int smer)
    {
        int i1 = tab.IndexOf(bigram[0]), i2 = tab.IndexOf(bigram[1]);
        int r1 = i1 / 5, s1 = i1 % 5, r2 = i2 / 5, s2 = i2 % 5;

        if (r1 == r2) // stejny radek -> posun v radku
            return $"{tab[r1 * 5 + (s1 + smer + 5) % 5]}{tab[r2 * 5 + (s2 + smer + 5) % 5]}";
        if (s1 == s2) // stejny sloupec -> posun ve sloupci
            return $"{tab[(r1 + smer + 5) % 5 * 5 + s1]}{tab[(r2 + smer + 5) % 5 * 5 + s2]}";
        return $"{tab[r1 * 5 + s2]}{tab[r2 * 5 + s1]}"; // obdelnik -> prohodit sloupce
    }

    public static string Sifruj(string text, string klic, Jazyk jazyk)
    {
        string tab = VytvorTabulku(klic, jazyk);
        string pripraveny = PripravText(text, jazyk);
        if (pripraveny == "")
            throw new Exception("Zadejte text k šifrování.");

        string vysledek = "";
        foreach (string bigram in Bigramy(pripraveny))
            vysledek += Prevod(tab, bigram, 1);

        string poPeticich = "";
        for (int i = 0; i < vysledek.Length; i++)
            poPeticich += (i > 0 && i % 5 == 0 ? " " : "") + vysledek[i];
        return poPeticich;
    }

    public static List<string> DesifrujBigramy(string text, string klic, Jazyk jazyk)
    {
        string tab = VytvorTabulku(klic, jazyk);
        string ciste = Regex.Replace(text.ToUpper(), @"\s", "");
        foreach (char z in ciste)
            if (!tab.Contains(z))
                throw new Exception($"Znak {z} není v tabulce.");
        if (ciste == "" || ciste.Length % 2 == 1)
            throw new Exception("Zašifrovaný text musí mít sudý počet písmen.");

        var bigramy = new List<string>();
        for (int i = 0; i < ciste.Length; i += 2)
            bigramy.Add(Prevod(tab, ciste.Substring(i, 2), -1));
        return bigramy;
    }

    public static string Desifruj(string text, string klic, Jazyk jazyk)
    {
        List<string> b = DesifrujBigramy(text, klic, jazyk);
        string vysledek = "";
        for (int i = 0; i < b.Count; i++)
        {
            vysledek += b[i][0];
            // vypln: Q (X) na druhem miste, kdyz dalsi dvojice zacina stejnym pismenem nebo je to konec
            bool jeVypln = b[i][1] == Vypln(b[i][0]) && (i == b.Count - 1 || b[i + 1][0] == b[i][0]);
            if (!jeVypln)
                vysledek += b[i][1];
        }
        return ObnovMezeryACisla(vysledek, jazyk);
    }
}
