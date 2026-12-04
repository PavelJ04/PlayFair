using System;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Playfair;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        buttonSifruj.Click += Sifruj_Click;
        buttonDesifruj.Click += Desifruj_Click;
    }

    Jazyk VybranyJazyk() => radioEN.IsChecked == true ? Jazyk.EN : Jazyk.CZ;

    void Sifruj_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            string text = textBoxOtevrenyText.Text ?? "", klic = textBoxKlic.Text ?? "";
            Jazyk jazyk = VybranyJazyk();
            textBoxVysledek.Text = Sifra.Sifruj(text, klic, jazyk);
            textBoxBigramy.Text = string.Join(" ", Sifra.Bigramy(Sifra.PripravText(text, jazyk)));
            ZobrazTabulku(klic, jazyk);
            textBlockChyba.Text = "";
        }
        catch (Exception ex)
        {
            textBlockChyba.Text = ex.Message;
        }
    }

    void Desifruj_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            string text = textBoxSifrovanyText.Text ?? "", klic = textBoxKlic.Text ?? "";
            Jazyk jazyk = VybranyJazyk();
            textBoxVysledek.Text = Sifra.Desifruj(text, klic, jazyk);
            textBoxBigramy.Text = string.Join(" ", Sifra.DesifrujBigramy(text, klic, jazyk));
            ZobrazTabulku(klic, jazyk);
            textBlockChyba.Text = "";
        }
        catch (Exception ex)
        {
            textBlockChyba.Text = ex.Message;
        }
    }

    void ZobrazTabulku(string klic, Jazyk jazyk)
    {
        string tab = Sifra.VytvorTabulku(klic, jazyk);
        var radky = new string[5];
        for (int r = 0; r < 5; r++)
            radky[r] = string.Join(" ", tab.Substring(r * 5, 5).ToCharArray());
        textBoxTabulka.Text = string.Join("\n", radky);
    }
}
