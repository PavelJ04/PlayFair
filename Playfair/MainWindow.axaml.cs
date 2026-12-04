using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace Playfair;

public partial class MainWindow : Window
{
    private readonly TextBlock[] bunky = new TextBlock[25];

    public MainWindow()
    {
        InitializeComponent();

        for (int i = 0; i < 25; i++)
        {
            bunky[i] = new TextBlock
            {
                FontSize = 18,
                FontWeight = FontWeight.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            gridTabulka.Children.Add(new Border
            {
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(1),
                Child = bunky[i],
            });
        }

        buttonSifruj.Click += ButtonSifruj_Click;
        buttonDesifruj.Click += ButtonDesifruj_Click;
    }

    private Jazyk VybranyJazyk() => radioEN.IsChecked == true ? Jazyk.EN : Jazyk.CZ;

    private void ZobrazTabulku(string klic, Jazyk jazyk)
    {
        char[,] tabulka = Sifra.VytvorTabulku(klic, jazyk);
        for (int i = 0; i < 25; i++)
            bunky[i].Text = tabulka[i / 5, i % 5].ToString();
        textBlockKlic.Text = "Klíč po úpravě: " + Sifra.FiltrujKlic(klic, jazyk);
    }

    private void ButtonSifruj_Click(object? sender, RoutedEventArgs e)
    {
        string otevreny = textBoxOtevrenyText.Text ?? "";
        string klic = textBoxKlic.Text ?? "";
        Jazyk jazyk = VybranyJazyk();
        try
        {
            textBoxVysledek.Text = Sifra.Sifruj(otevreny, klic, jazyk);
            ZobrazTabulku(klic, jazyk);
            textBoxFiltrovany.Text = Sifra.FiltrujText(otevreny, jazyk);
            textBoxBigramy.Text = string.Join(" ", Sifra.RozdelNaBigramy(Sifra.PripravText(otevreny, jazyk)));

            textBlockFiltrovanyNadpis.Text = "Vyfiltrovaný text:";
            textBlockVysledekNadpis.Text = "Zašifrovaná zpráva:";
            ZobrazStav("", false);
        }
        catch (ChybaVstupuException ex)
        {
            ZobrazStav(ex.Message, true);
        }
    }

    private void ButtonDesifruj_Click(object? sender, RoutedEventArgs e)
    {
        string sifrovany = textBoxSifrovanyText.Text ?? "";
        string klic = textBoxKlic.Text ?? "";
        Jazyk jazyk = VybranyJazyk();
        try
        {
            textBoxVysledek.Text = Sifra.Desifruj(sifrovany, klic, jazyk);
            ZobrazTabulku(klic, jazyk);
            List<string> bigramy = Sifra.DesifrujNaBigramy(sifrovany, klic, jazyk);
            textBoxBigramy.Text = string.Join(" ", bigramy);
            textBoxFiltrovany.Text = Sifra.OdstranVypln(bigramy);

            textBlockFiltrovanyNadpis.Text = "Dešifrováno bez výplně (před obnovením mezer a čísel):";
            textBlockVysledekNadpis.Text = "Dešifrovaná zpráva:";
            ZobrazStav("", false);
        }
        catch (ChybaVstupuException ex)
        {
            ZobrazStav(ex.Message, true);
        }
    }

    private void ZobrazStav(string zprava, bool chyba)
    {
        textBlockStav.Text = zprava;
        textBlockStav.Foreground = chyba ? Brushes.Red : Brushes.Black;
    }
}
