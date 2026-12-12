# Study #242 H61-A · Odzyskiwanie linii i koszt sterowania

**PARTIAL · wariant eksperymentalny OFF.** Po zmianie sterownika M6 ukończył 20/24 znanych przejazdów oraz 9/12 nowych. Cel niezależny wynosił 10/12. Do #243 rekomenduję ustawienie 30 przy 10 ms, z priorytetem odzyskiwania równowagi po przejęciu motocykla w ruchu. Podnoszenie prędkości pozostaje przedwczesne.

Baza `694cdb178b920fa1dd63bbaa864f6690d26bb1d1`. H25 domyślny, Exact C pozostaje odniesieniem, M6 = M1 C bez zmian fizyki. Bez merge. [Dane i instrukcja odtworzenia](../../../data/experiments/speedway242/README.md) · [Sterownik](../../../tools/speedway-h26/Lateral240.cs) · [Plany i próby](../../../tools/speedway-h26/Study242.cs)

## Porównanie końcowe

| Miara | M6 z #241 | H61-A 30 |
|---|---:|---:|
| Znane, start zatrzymany — do 30 / pełne | 16 / 9 z 16 | 16 / 14 z 16 |
| Znane, rolling — do 30 / pełne | 6 / 5 z 8 | 6 / 6 z 8 |
| Znane, wszystkie — do 30 / pełne | 22 / 14 z 24 | 22 / 20 z 24 |
| Nowe, start zatrzymany — do 30 / pełne | 8 / 5 z 8 | 8 / 7 z 8 |
| Nowe, rolling — do 30 / pełne | 2 / 1 z 4 | 2 / 2 z 4 |
| Nowe, wszystkie — do 30 / pełne | 10 / 6 z 12 | 10 / 9 z 12 |
| Nominalna meta czterech okrążeń | 69,175 s | 69,220 s |
| Najwyższa prędkość | 87,55 km/h | 87,53 km/h |
| Najmniejsza odległość swept / prześwit | 1,417 m / 28,0 mm | 1,707 m / 26,0 mm |
| Czas obliczeń / CPU procesu | 2,047 / 2,219 s | 1,884 / 1,922 s |
| Alokacje skumulowane | 690,4 MB | 577,3 MB |
| Prognozy kandydatów + opóźnienia | 29 097 + 1188 | 22 708 + 1189 |
| P50 / P95 / P99 / max decyzji w ms | 0,685 / 0,708 / 0,864 / 1,061 | 0,535 / 0,552 / 0,727 / 1,102 |
| FAST50, nominalnie | 0/1188 | 0/1189 |

M6 w znanym zestawie pochodzi z archiwum #241. Pozostałe wartości porównawcze zmierzono ponownie. Dla kosztu użyto pełnych biegów z ostatnim recovery, po rozgrzaniu, bez zapisu szczegółowego logu w pętli. Wyniki na jednym hoście, bez statystycznego przedziału ufności. FAST50 nie miał przekroczeń także w porównaniach transferowych.

![Pełne ukończenia](../../../data/experiments/speedway242/transfer.svg)

## Trzy mechanizmy odmów

Porównano dziesięć odrzuconych przejazdów z oryginalnymi komendami i skrótami. Poniżej są wczesne momenty diagnostyczne. Nie są granicą matematycznej odzyskiwalności. Kąt dodatni oznacza ruch ku zewnętrznej. Odległości dotyczą środka pojazdu, legalność rozstrzyga niezależny obrys swept.

| ID | t [s] | km/h | wew. / zew. [m] | boczna [m/s] | kąt [°] | Ay cel / wynik [m/s²] | roll / pochodna [rad, rad/s] |
|---|---:|---:|---:|---:|---:|---:|---:|
| 02 | 2,40 | 27,3 | 8,97 / 3,35 | 1,94 | 14,8 | 2,48 / 1,75 | −0,17 / −0,21 |
| 03 | 2,40 | 30,1 | 7,56 / 4,57 | 2,69 | 18,8 | 2,79 / 1,95 | −0,19 / −0,23 |
| 05 | 2,40 | 29,3 | 7,91 / 4,30 | 1,98 | 14,1 | 2,52 / 1,80 | −0,17 / −0,20 |
| 06 | 2,40 | 28,0 | 8,65 / 3,48 | 2,10 | 15,7 | 2,39 / 1,71 | −0,16 / −0,21 |
| 15 | 2,40 | 29,4 | 8,24 / 3,90 | 2,64 | 18,9 | 2,81 / 1,99 | −0,19 / −0,24 |
| 00 | 25,62 | 67,4 | 3,47 / 12,95 | 1,79 | 5,5 | 9,02 / 5,97 | −0,65 / −0,59 |
| 01 | 15,96 | 72,6 | 3,09 / 9,59 | −0,82 | −2,3 | 11,20 / 11,16 | −0,83 / −0,24 |
| 20 | 24,12 | 73,3 | 3,11 / 9,45 | −1,18 | −3,3 | 11,26 / 10,86 | −0,84 / −0,15 |
| 22 | 0,66 | 6,7 | 7,10 / 6,13 | −0,18 | −5,5 | 0,10 / 0,46 | −0,12 / −0,59 |
| 23 | 0,66 | 7,1 | 4,99 / 7,93 | −0,07 | −2,0 | 0,09 / 0,34 | −0,14 / −0,69 |

**1. Spóźniona reakcja na wynoszenie.** Przy 2,40 s wykorzystanie przodu wynosiło 11–14%, tyłu 38–42%. Prześwit przekraczał 178 mm. Długi lookahead i mnożenie poprawki kąta przez v² dawały za małe żądanie na wczesnej prostej. W 02 przy 2,58 s koszt wybranej komendy wynosił 0,116 wobec 0,181 dla najlepszej z innym gazem. Sterownik zachował Drive 0,75 mimo prognozy ruchu na zewnątrz 2,25 m/s. W H61-A przy tym samym czasie cel wzrósł z 2,86 do 5,26 m/s². Przy 3,30 s składowa boczna spadła do 0,75 m/s, przy 4,50 s wyniosła −2,41 m/s. Wszystkie pięć źródeł ukończyło pełne biegi.

Próg 4 m/s powodował skok żądania skrętu od 0,251 do −0,007 rad w 02 i od 0,112 do −0,003 w 15. Zmiana gazu wynosiła około +0,05, celu Ay około +0,07 i lean około −0,007 rad. Kierunek prędkości zmieniał się ciągle. W 05 skok skrętu wyniósł tylko około 0,015 rad. Samo wygładzenie (5) i kontrola bez wygładzenia (6) straciły wszystkie pięć przypadków. Samo wyprzedzenie transportu (1) i połączenie (3) uratowały pięć krótkich odcinków. To przemawia za główną rolą transportu. Nadmierny gaz nie był konieczną przyczyną.

![Odzyskiwanie linii 02](../../../data/experiments/speedway242/recovery.svg)

**2. Oscylacja przechyłu blisko nasycenia.** W 01 i 20 docelowy lean zbliżał się do −0,90 rad, a prześwit spadł do 40 i 38 mm. W 01 przy 15,96 s przód wykorzystał 86% budżetu, a wybrany skręt 0,276 rad miał koszt 0,413 wobec 0,478 z innym Drive. Po 0,24 s osiągnięto 97% wykorzystania przodu. Po odbiciu roll rate przeszedł od +1,94 do −3,64 rad/s. W 00 przy 25,62 s decyzja o skręcie 0,275 rad i Drive 0,724 zapadła mimo 90% wykorzystania przodu. Chwilowe 112 mm prześwitu skrywało narastającą oscylację. Horyzont około 76 ms i lokalna ekstrapolacja podłoża nie wystarczały. Finalista ukończył 00 i 20, w 01 odmowa nastąpiła ponownie po 72,21 s. Utracono wcześniej poprawny 13. Łącznie znane odmowy prześwitu zmalały z pięciu do czterech. Na nowych przypadkach wzrosły z dwóch do trzech.

**3. Przejęcie trudnego stanu rolling.** W 22 i 23 motocykl miał już ujemny roll i roll rate oraz skręt około −0,14 rad. Zanim dostępny był przeciwny skręt, w 23 prędkość roll przekroczyła 1 rad/s co do modułu. W 22 nastąpiło odbicie i przechył na drugą stronę. Wydłużenie wyprzedzenia i dodatkowy gaz (28–29) nie zapewniły odzyskania. Nie udowodniono fizycznej nieodzyskiwalności. Nie wymieniono źródeł na łatwiejsze.

## Sterowanie i budżet

Utrzymano 60 ms między decyzjami i FIFO 50 ms. Na początku działa −6 × (roll + 0,24 × roll rate) na stanie prognozowanym po realizacji kolejki. Płynne mieszanie żądań sterowania w paśmie 4 ± 0,7 m/s zaczyna się do 0,5 m/s wcześniej zależnie od prędkości bocznej. Bez resetowania stanu.

Pressure242 używa odległości do granicy, w stronę której porusza się pojazd. Uwzględnia transport przez 0,60 s oraz składnik v_b²/(2a), gdzie a jest oszacowaniem rezerwy po odjęciu żądania krzywizny, z dolną skalą 2 m/s². To wskaźnik decyzji, bez funkcji certyfikacji. Wzrost celu ma znak prędkości bocznej i wzmocnienie 1,3 s⁻¹. Działa na wczesnej prostej i przy ryzyku na obu krawędziach. W silnej przyczepności powyżej 15 m/s pozostaje dotychczasowe prowadzenie z ochroną prześwitu.

Sterownik filtruje stosunek dostępnych sił opon do nacisku z poprzedniego kroku. Przy wartości poniżej 1,49 korzysta z dodatkowej korekty celu w łuku zależnej od dostępnej przyczepności, do 1,4 m/s. Szacuje utratę prześwitu przez 0,20 s z roll rate i ramienia 0,40 m, odchyla cel lean do 0,04 rad i przy zagrożeniu w przechyle wydłuża prognozę do 120 ms. Wyższa przyczepność pozostawia reakcję na przewidywany prześwit poniżej 20 mm. Progi są empirycznymi nastawami modelu. Pełny obrys, tarcie, siły i integracja pozostały bez zmian. Nie dodano ogranicznika Drive. Brak skończonego kosztu powoduje jawną próbę ratunkową z odjęciem gazu i skrętem równoważącym. Licznik Fallbacks obejmuje też nieważną prognozę opóźnienia. Dwa zdarzenia w 01 oraz po jednym w blind-10 i blind-11. Wszystkie te przejazdy zakończyły się odmową.

Trzy rodziny wyszukiwania, 30 zestawów, 214 krótkich prób, dwóch finalistów. W porównaniu 14 źródeł przez 31 s dziewięć propozycji (26) osiągnęło horyzont w 10, siedem (25) w 12, adaptacyjne (27) w 11. Wszystkie miały 9 końcowych okien z |roll rate| poniżej 1 rad/s, |składowej bocznej| poniżej 3 m/s i prześwitem ponad 10 mm w ostatnich 35 próbkach. Sam horyzont nie stanowi dowodu stabilizacji.

Na pełnym znanym zestawie siedem propozycji z szerszym zakresem działania wydłużonej prognozy dało 17/24. Finalista 30 uzyskał 20/24 dzięki łącznej zmianie progu aktywacji i liczby propozycji. W przedziale oszacowania od 1,49 do 1,55 powyżej 12 m/s używa dziewięciu, w pozostałych sytuacjach siedmiu. Nie da się przypisać całej poprawy samej liczbie propozycji. Siedem wystarcza nominalnie. Warunkowa rezerwa jest uzasadniona jako część przebadanego rozwiązania.

## Transfer, sport i decyzja

Nowe osiem startów i cztery rolling przygotowano przed strojeniem od indeksu 593 ciągu Radical47. Wszystkie cztery przygotowania M1 osiągnęły stan ruchu. Zachowano pierwotne komendy przygotowania H59-A i kolejkę. Test wykonano raz dla pary M6 i planu 30. H61-A odzyskał 03, 06, 07 i 09, stracił 02. Oba ramiona straciły 10 i 11. Mediany ukończonych biegów zatrzymanych wyniosły 69,249 i 69,272 s, rolling 68,786 i 69,397 s. W rolling baza ma tylko jedno ukończenie. Na znanych startach finalista osiągnął medianę 69,231 s i rozrzut 69,046–74,642 s, w rolling 68,726 i 68,534–68,912 s. Na trudnej nawierzchni odzyskanie stabilności może kosztować kilka sekund.

![Profil prędkości obu sterowników](../../../data/experiments/speedway242/speed.svg)

Czasy mety H61-A przy 10 ms wyniosły 19,693 / 36,189 / 52,722 / 69,220 s. Osiem odzyskań zakończono po 71,28 s. Prosta startowa 80,82 km/h, następne 87,46–87,53, minima łuków 67,26–67,60 km/h. Czas przy pełnym Drive w obu nominalnych próbach 0,48 s. Utrzymano tempo nominalne przy około 22% mniej prognoz kandydatów. Przy 5 ms meta po 69,209 s. Przy 20 ms odmowa prześwitu po 8,45 s wyklucza ten krok.

Osobny łuk 75 dał wejście 74,14, minimum 74,11, wyjście 74,81 i +22 m 78,81 km/h. Kryterium #240 wymaga minimum 71 i wzrostu o ponad 1 km/h do +22 m. Zarejestrowano 0,90 s ciągłego napędzanego poślizgu i 3,66 s łącznie według Slides240. W specjalnej próbie długiego poślizgu utrata podparcia przodu zatrzymała motocykl przed łukiem po 4,04 s przy 49,9 km/h. Nie potwierdzono zachowania 3,52 s ciągłego ślizgu. Osobna mechaniczna taśma częściowego startu dała 4,20 mm uniesienia, 0,17 s utraty podparcia i 451 N na końcu. Nie stanowi potwierdzenia autonomicznego lądowania w próbie ślizgu.

**Znane warunki PASS, nowe FAIL, sport PARTIAL, koszt PASS.** Nowym próbom brakuje jednego osiągnięcia 30 km/h i jednego pełnego przejazdu. Nie zamknięto pełnego bilansu energii. Zachowano 0,50 m swept i dodatni wymagany prześwit na zaakceptowanych krokach, a odmowy zatrzymują próbę. Brak kwalifikacji native S i promocji produkcyjnej.

## Kontrole

Release restore i build z ostrzeżeniami jako błędami przeszły. MODEL odtwarza 94 wyniki bazy i dodaje dwa poprawne testy, czyli 86 zaliczeń oraz 10 oczekiwanych odmów konstrukcji Box2D. Natywne kontrole 28/28, 3279 unikalnych przypisań CI, 39 zgodnych odbiorców historycznych, 7 testów narzędzi CI. Odtworzono z komend wszystkie 78 nowych archiwów run-*. Bez powtarzania 101 archiwów #241 ani modyfikacji dawnych hashy. [Kontrole lokalne](../../../data/experiments/speedway242/regression) · [Hosted CI przypisane do publikacji](https://github.com/arturgladysz91/zuzel/actions?query=branch%3Aexperiment%2Fspeedway-242).
