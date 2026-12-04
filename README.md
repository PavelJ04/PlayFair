# Playfair

Úloha č. 2 z kryptologie. Program šifruje a dešifruje text šifrou Playfair.

Napsáno v C# (.NET 8), GUI je v Avalonii, takže to jde spustit na Windows i na Macu.

## Spuštění

Je potřeba mít nainstalované .NET SDK 8 nebo novější.

```
cd Playfair
dotnet run
```

## Soubory

- `Playfair/Sifra.cs` - samotná šifra (filtrace, tabulka, šifrování, dešifrování)
- `Playfair/MainWindow.axaml` - vzhled okna
- `Playfair/MainWindow.axaml.cs` - obsluha tlačítek a výpisy
- `Playfair/App.axaml`, `Program.cs` - spuštění aplikace

## Jak to funguje

- Tabulka 5x5: nejdřív písmena klíče (každé jen jednou), pak zbytek abecedy.
- CZ: v tabulce chybí W, nahrazuje se V. EN: chybí J, nahrazuje se I.
- Text se upraví jako u afinní šifry: bez diakritiky, velká písmena, bez speciálních znaků, mezera = `XMEZERAX`, číslice = slovo (`5` = `XPETX`).
- Text se rozdělí na dvojice. Když jsou ve dvojici dvě stejná písmena, vloží se mezi ně `Q`. Lichý konec se doplní `Q`. Když je to písmeno samo `Q`, použije se `X`.
- `X` není hlavní výplň, protože je ve značkách `XMEZERAX` a při dešifrování by nešlo poznat, které X je výplň.
- Pravidla pro dvojici: stejný řádek = posun doprava, stejný sloupec = posun dolů, jinak se prohodí sloupce (obdélník). Při dešifrování opačně.
- Při dešifrování se výplň odstraní (Q mezi dvěma stejnými písmeny a na konci) a značky se převedou zpátky na mezery a čísla.
- Výstup je po pěticích.
