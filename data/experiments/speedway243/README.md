# H62-A · Dane i odtworzenie

[Raport](../../../docs/experiments/speedway243/REPORT.md) · [Sumy SHA-256](SHA256SUMS) · [Wyniki grup](summary.json) · [Napęd](acceleration.json) · [Ślizg](sustained.json)

Baza `6103a721c671d825b88764a9da390aa274332aaa`. Pełny checkout, Windows x64, .NET 8, Python 3.10+ ze standardową biblioteką. W katalogu głównym uruchom poniższe polecenia w PowerShell. Ostatnie dwa czytają opublikowane pliki bez ich nadpisywania.

```powershell
dotnet build tools/speedway-h26/H26.csproj -c Release --warnaserror
$env:SPEEDWAY_BOX2D_NO_WORLDS='1'
$d='data/experiments/speedway243'
dotnet tools/speedway-h26/bin/Release/net8.0/H26.dll dynamic-243 . $d verify
python tools/speedway-h26/results243.py $d
```

Każde z 74 archiwów run-* zawiera Root, Receipt i End. Replay pobiera model M6, masę, stan, stację, zegar, krok i komendy. Sprawdza skrót, stan końcowy, drogę, oba minima i przyczynę zatrzymania. Jeden przykład można odtworzyć przez `dotnet tools/speedway-h26/bin/Release/net8.0/H26.dll authority-240 . $d replay "$d/run-slide.json.gz"`. Czasy wykonania i alokacje są diagnostyczne. Wykresy i zestawienia można przeliczyć za pomocą results243.py z opcją --write w kopii danych.

## Generowanie od zera

Zastosuj osobny pusty katalog wynikowy w miejsce $d. Kolejne argumenty po `dynamic-243 . $d` podano poniżej. Każdy wiersz odpowiada jednemu wywołaniu aplikacji. Polecenia screen przyjmują dwie listy rozdzielone przecinkami.

```text
freeze
diagnose
screen 0,1,2,3,4,5 slide,k22,k23,b10,b11 initial
screen 6,7,8 k22,k23,b10,b11 unwind
screen 6,9 slide,band,k13,k2,k4,b3,nominal check
drive
screen 10 k1,k13,k22,k23,b2,b10,b11,k2,b3,nominal,band traction
final
contact
known
paired
profiles
verify
```

- sealed.json i prep-* zawierają źródła i cztery przygotowania. Indeks Radical47 od 877. Wspólne dla obu ramion są masa, przyczepność, stan, stacja, faza zegara i cała kolejka. 08–09 przygotowano sterownikiem H61-A, 10–11 starszym sterownikiem. Brak podmiany stanu przy przekazaniu.
- failure-* obejmuje ostatnie 200 kroków lub mniej, łącznie z krokiem odrzuconym. Oryginalny Receipt i opis prześwitu w ../speedway242/run-{key}.json.gz. W Requested komenda powstaje, w Time zaczyna działać. W frames Drive to wymuszenie użyte w kroku, Steer jest kątem po integracji. Naciski i siły w N, odległości w m, kąty w radianach. FrontGap dodatni oznacza szczelinę.
- screen-* zawiera 67 wyników, parametry, stan końcowy, skróty i komendy. k i b indeksują odpowiednio źródła #241 i #242 od zera. Definicje w Study243.cs, brakujące we wczesnych zapisach ReleaseLead i Traction mają wartości 0 i false. Id 0 to H61-A, 10 to finalista, −1 to M6 #241 w teście A. Wersja fizyki M6 korzysta z mechanicznej konfiguracji M1 z #241.
- known.json.gz zawiera kolejno 24 i 12 prób. Bazowe pary pochodzą z ../speedway242/known-30.json.gz i co drugiej pozycji blind.json.gz od indeksu 1. paired.json.gz zawiera pary 0, 10 dla każdego nowego źródła. Klucz key wskazuje run-{key}.json.gz. stable to historyczne osiągnięcie 30 km/h. settled to czas do pierwszego stabilnego okna, lastStable ocenia ostatnie 0,30 s. Null w historycznych zestawieniach oznacza brak pomiaru. full wymaga osiągnięcia końca całej próby. Row.Qualified ocenia pierwszy łuk.
- final.json obejmuje bieg, 75, ślizg od zera i trzy przejęcia z #241. profile-* ograniczono do początkowych 4,2 s wybranych przejazdów. contact.json zachowuje mechaniczny test częściowego startu. Dane run-drive-* zawierają cztery pary z oknami 3,30 / 1,30 / 1,30 / 1,50 s. W acceleration.json targetTimeDistance to czas i droga do pierwszej próbki spełniającej cel. Trójki wartości w acceleration.json i sustained.json podają minimum, średnią i maksimum. beta i alpha to bezwzględne kąty motocykla względem ruchu i uślizgu tyłu.
- regression zawiera wyniki TRX, pokrycie podziału CI i listę odtworzeń. Filtr MODEL rozszerza #242 o Dynamic243Tests. Kontrole natywne zachowują filtr #242. Skrypt porównuje z bazą nazwę, status i komunikat każdego testu. Nie wymaga ponownego uruchamiania historycznych prób.
