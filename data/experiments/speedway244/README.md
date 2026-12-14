# H63-A · Materiał do odtworzenia

[Raport](../../../docs/experiments/speedway244/REPORT.md) · [Próby](trials.json) · [Bramki i odcinki](gates.json) · [Napęd](propulsion.json) · [Sumy SHA-256](SHA256SUMS)

Baza `1cdeb6f73c99f4b0e7e9ac52e748edd17f9bf2a3`. Zamrożenie 12 źródeł w `fc25d1b9`, wybór B2e w `8134ed23`. Windows x64, SDK 10.0.101, target .NET 8, Python 3.13. W katalogu głównym pełnego checkoutu wykonaj poniższe polecenia. Weryfikacja czyta istniejące dowody.

```powershell
dotnet restore SpeedwayManager.sln -m:1
dotnet build SpeedwayManager.sln -c Release --no-restore --warnaserror -m:1
dotnet build tools/speedway-h26/H26.csproj -c Release --no-restore --warnaserror -m:1
$d='data/experiments/speedway244'
$env:SPEEDWAY_BOX2D_NO_WORLDS='1'
dotnet tools/speedway-h26/bin/Release/net8.0/H26.dll accel-244 . $d verify
python tools/speedway-h26/results244.py $d
```

## Wytworzenie danych

Użyj pustego katalogu obok `speedway243`. Po `accel-244 . $d` kolejno przekaż poniższe argumenty. Każdy wiersz to oddzielne wywołanie. Listy rozdzielone przecinkiem stanowią jeden argument. Finalny wariant jest ustalony przed regression i paired. Czasy CPU, wall, alokacje, identyfikatory TRX i metadane plików mogą się różnić. Replay porównuje skrót przebiegu, koniec, stację, przyczynę zatrzymania i oba minima.

```text
freeze
potential
screen A,spin,B,C base 1
screen B1,B2,C1,C2 90 2
screen A,B2,C2 100 2
screen B2,C2 110 2
screen B2,C2 120 2
screen B2e,C2e 90 2
screen B2e,C2e 100 2
screen B2e base 2
controlled B2e
screen B2e 110 2
screen B2e 120 2
coast B2e 12.68
race B2e
regression B2e
paired B2e
edges
```

Następnie w PowerShell, z matplotlib 3.11.2 do rysowania, użyj poniższych poleceń. Przy generowaniu w innym katalogu zachowaj dostęp do sąsiedniego archiwum #243 i skopiuj ten README. Katalog discovery jest roboczy. Do publikacji wystarczy jego coverage.json skopiowany przez skrypt do katalogu wyników testów.

```powershell
./tools/speedway-h26/check244.ps1 "$d/regression"
dotnet tools/speedway-h26/bin/Release/net8.0/H26.dll accel-244 . $d verify "$d/regression" > "$d/regression/replays.txt"
python tools/speedway-h26/plot244.py $d
python tools/speedway-h26/results244.py $d --write
```

## Jak czytać dane

- `sealed.json` zawiera osiem startów i cztery stany osiągnięte przez plan 10. Indeksy Radical47 od 1229. Pliki prep zawierają oryginalny start, czas, komendy i końcowy stan przygotowania. Prefix w Root obejmuje także oczekujące polecenia. Oba ramiona mają identyczne źródła, sprawdzane przez results244.py.
- Pliki `run-*.json.gz` zawierają Root, Receipt, End, config, koszty, energię i summary. Komendy mają zegar Requested i Time aktywacji. Odstępy decyzji 60 ms, kolejka 50 ms, krok główny 10 ms z podziałem przy zdarzeniach. Wartości split liczą czas od danego źródła do pierwszego zaakceptowanego progu oraz sumę odcinków XY. Null oznacza brak osiągnięcia. Wyścig mierzy czwarte przecięcie mety, a kontynuacja testowa obejmuje odzyskanie do +22 m za ósmym łukiem.
- `screen` ma lokalne cele w nazwie, base to 90,8253 km/h. A jest kontrolą, spin usuwa karę diagnostycznie. B i C oznaczają sposób startu, cyfra regułę napędu, e dopuszczenie przy rezerwie na łuku startowym. W lab-WOT komenda po FIFO jest zawsze pełna. Lab-controlled używa B2e z celem laboratoryjnym 150. Pole Default w plant.json to źródło parametrów kontaktu, bezwładność koła w M6 daje nadrzędne WheelInertia = 0,70.
- `race-A` i `race-B2e` to pomiar nominalny. `fast` to B2e przy celu 100. `known-fresh` obejmuje #243, `dnf` indeksuje połączone #241 i #242 od zera, `hold` to niezależne pary na dwóch łukach. O ukończeniu decyduje Receipt.Stop. Row.Qualified dotyczy tylko pierwszego łuku. Failure.Part ma znaczenie diagnostyczne dla odmowy prześwitu, nie dla odmowy granicy. Ostatnia próbka w tail jest odrzucona i nie wchodzi do agregatów.
- W points zapisano wybrane kanały zaakceptowanych kroków. Drive jest aktywny w kroku, Kph to prędkość końcowa, Along to zmierzone przyspieszenie styczne. Gap dodatni oznacza uniesienie, Air to bieżący czas utraty podparcia. Jednostki SI z wyjątkami km/h, obr./min i gapMM w mm. WheelNm to moment przekazany przez sprzęgło po przełożeniu i sprawności. W edges zapisano obie granice swept z odtworzenia komend. Minimum z obu jest sprawdzane względem oryginalnego certyfikatu.
- Trójki w propulsion i profilach prostych to minimum, średnia próbek i maksimum. Wartości seconds i full są sumami czasu. Przyspieszenie do szczytu mierzy drogę do próbki maksimum, wliczając chwilowe modulacje. Preparation wskazuje PrincipalReleaseStation z #236. Zakresy coast są podane w stacji referencyjnej, a pozycja InnerMeters jest mierzona od wewnętrznej krawędzi do środka. Nie należy utożsamiać jej z marginesem obrysu.
