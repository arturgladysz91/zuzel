# H61-A · Materiał do odtworzenia

[Raport](../../../docs/experiments/speedway242/REPORT.md) · [SHA-256](SHA256SUMS) · [Zestawienie](summary.json)

Pełny checkout na Windows x64, SDK zgodne z repozytorium i runtime .NET 8. Z katalogu głównego zbuduj Release. Poniższe polecenia sprawdzają opublikowane dane bez zapisu nowych wyników.

```powershell
dotnet build tools/speedway-h26/H26.csproj -c Release
$env:SPEEDWAY_BOX2D_NO_WORLDS='1'
$d='data/experiments/speedway242'
dotnet tools/speedway-h26/bin/Release/net8.0/H26.dll recovery-242 . $d verify
python tools/speedway-h26/results242.py $d
```

Dla nowej kampanii wskaż świeży katalog jako czwarty argument programu. Następne argumenty podano w kolejności wykonania. Zapisy są jednokrotne. Tryb verify działa na wszystkich run-*.json.gz w danym katalogu. Log dołączono w regression/replays.txt. Skrypt Python sprawdza istniejące dowody, opcja --write służy wyłącznie do przygotowania nowego pakietu.

```text
freeze
diagnose
screen 1,2,3,4,5,6 2,3,5,6,15,22,23,4,9,16,19 early
screen 1,3,7,8,9,10,11 0,1,20 late
screen 12,13,14,15,16,17 0,1,20 reserve
screen 18,19,20,21,22 0,1,20 preview
screen 21,23,24 0,1,2,3,5,6,15,20,22,23,4,9,16,19 compare
screen 25,26,27 0,1,2,3,5,6,15,20,22,23,4,9,16,19 compare2
screen 28,29 22,23,2,4,19 rolling
known 25
known 30
blind 30
representative 30
profiles
contact
verify
```

- sealed.json i prep-* zawierają 12 zamrożonych źródeł oraz cztery przyspieszenia wykonane przed strojeniem. Źródła znane są w ../speedway241/sealed.json, a wyniki bazowe w ../speedway241/transfer.json.gz, ramię M1 z i=1. Przy ich odczycie model jest ustawiany na M1 przy zachowaniu pozycji, masy, przyczepności, stanu i FIFO.
- loss-* zawiera wyłącznie dziesięć niepowodzeń. Odtworzenie sprzężenia zwrotnego sprawdza zgodność wszystkich komend i skrótów z archiwami #241. Połącz decisions i Costs po czasie, Motion według najbliższego końca kroku. Kąt względem toru w stronę zewnętrzną dla jazdy do przodu wynika z asin(Outward / prędkość w m/s). Measurement podaje pozycję środka. SweptOuter i minima całego obrysu mają osobną semantykę. YawRate, Heading, Direction, Steering i Drive to stany i wymuszenia rzeczywiste. Request działa po 50 ms. Koszty alternatyw zapisano tylko dla skończonych wyników Search. Samo balansowanie nie generuje listy kandydatów.
- screen-* podaje 214 krótkich prób, końcowe próbki, komendy i skróty. Wiążąca definicja ustawień 1–30 jest w Study242.cs. Wczesne wyniki zapisano przed dodaniem następnych pól. Selective obowiązuje od 25, próg domyślny 1,53, Lead 0,24 s, Rescue 0, ConditionalNine tylko dla 30. Parametry niewykorzystywane w danej próbie nie zmieniają jej ruchu.
- known.json.gz to pierwszy finalista 25. known-30.json.gz to końcowy kandydat. blind.json.gz zawiera pary baza i finalista. Każdy klucz odsyła do run-{key}.json.gz. Receipt zawiera stan początkowy, pełną kolejkę, mesh, zegar, warunki zakończenia i oczekiwany skrót. Root dostarcza różnicę masy. W oknach marker jest czasem przecięcia +22 m, straight maksimum od poprzedniego wyjścia do wejścia. Pole Row.PeakStraight jest lokalne, peak globalne. Row.Qualified dotyczy pierwszego łuku. full oznacza osiągnięcie całego żądanego horyzontu. W biegu wymagane są cztery czasy mety i osiem markerów. stable oznacza osiągnięcie 30 km/h tylko w zestawieniu transferowym. W screen obowiązuje osobne końcowe okno stabilności.
- representative.json zawiera szeregowe pomiary na wspólnym hoście. profile-* pochodzi z odtworzenia komend po pomiarze. Szczegóły zachowano dla przykładów 02 i 20, osobnego łuku 75 i ślizgu. contact.json zachowuje pojedynczy test odciążenia z mechaniczną taśmą standing-partial-launch z #237. Odczyty czasu i pamięci są diagnostyką. Nie wchodzą do skrótów.
- regression zawiera kontrolę MODEL z blokadą światów, natywne kontrole bez blokady, wykaz odpowiedzialności i odtworzenia. Filtr MODEL to klasy z #241 i Recovery242Tests. Natywny filtr jest identyczny jak w #241.
