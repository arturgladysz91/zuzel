# Study #241 H60-A · Minimalna fizyka wyścigowa

**PARTIAL · PROVISIONAL · domyślnie OFF.** Eksperymentalnym kandydatem M6 jest konfiguracja M1 z trójosiowym modelem, skutecznym podparciem, pełnym tarciem i poprawioną korektą startu, krok 10 ms. M0 z tą samą korektą pozostaje obowiązkową kontrolą. H25 pozostaje domyślny, Exact C odniesieniem mechanicznym. Bez merge. Baza `2288d96128e975e995fd3883b14e8317e1dd066a`.

**Najważniejszy wynik dotyczy sterowania.** Na nowym zestawie 24 przypadków liczba ukończeń wzrosła z 2 do 14 już po zmianie startu. Usunięcie bezwładności wysuwania nogi zachowało te 14 ukończeń. Brakuje sześciu do celu. Żaden wariant nie uzyskał kwalifikacji silnika gry.

[Audyt mechanizmów i nastaw](AUDIT.md) · [Dane, konfiguracje i procedura odtworzenia](../../../data/experiments/speedway241/README.md) · [Implementacja](../../../tools/speedway-h26/Study241.cs)

![Prędkość w ośmiu łukach i wyniki tych samych 24 prób](../../../data/experiments/speedway241/comparison.svg)

## Decyzja

| Model | Dynamic states | Commands | Calibration parameters | Launch success | Corner qualification | Race completion | Robustness | Race time | CPU | Verdict |
|---|---:|---:|---:|---|---|---|---|---:|---:|---|
| M0 frozen | 23 | 6 | 19 | 5/24 | 75 w #240 | 4 + 8 | 2/24 | 69,636 | 2,266 | kontrola |
| M0 poprawiony start | 23 | 6 | 19 | 22/24 | 75 | 4 + 8 | 14/24 | 69,175 | 2,156 | zachować |
| M1 C | 22 | 6 | 18 | 22/24 | 75 | 4 + 8 | 14/24 | 69,175 | 2,141 | kandydat |
| M1 D | 22 | 6 | 18 | 17/24 diag. | 75 | — | — | — | — | DNF w poślizgu |
| M2 | 21–23 | 5 | 19 | 17/24 diag. | 75 | 4 + 8 | — | 69,186 | 2,141 | utrata próby z butem |
| M3 | 20–22 | 5 | 18 | 17/24 diag. | 75 | 4 + 8 | — | 69,186 | 2,250 | utrata próby z butem |
| M4 | 18–20 | 5 | 18 | — | — | — | — | — | — | odrzucony mechanicznie |
| M5 R2 | 23 | 6 | 18 | 16/24 diag. | 75 | — | — | — | — | brak wheelie w teście |
| M6 = M1 C | 22 | 6 | 18 | 22/24 | 75 | 4 + 8 | 14/24 | 69,175 | 2,141 | PARTIAL |

Czas i CPU procesu w sekundach, nominalny start zatrzymany przy 10 ms. 4 + 8 oznacza cztery przekroczenia mety i osiem odzyskań +22 m. M6 wskazuje tę samą próbę. Diag. oznacza dotarcie do +12 m na starszych stanach, bez porównywania z niezależnym osiągnięciem 30 km/h. Kwalifikacja pasma oznacza osobny przejazd, próg minimum cel minus 4 km/h i przyrost ponad 1 km/h do +22 m. Kreska oznacza nieprzeprowadzony etap. Liczby kalibracji dotyczą rejestru porównawczego z audytu. Brak empirycznej kalibracji całego modelu.

| Gate | Ocena M6 | Uzasadnienie |
|---|---|---|
| A integralność | PARTIAL | Powtarzalne taśmy, FIFO 50 ms, budżety sił, moc, brak podparcia w powietrzu i swept spełnione w sprawdzonych przebiegach. Pełny bilans energii układu z podparciem pozostaje niezamknięty. |
| B mechanika | PARTIAL | Obciążony but, slide, wheelie, zmiana nacisków i recovery zachowane w oddzielnych świadkach. Transfer otwartej taśmy poślizgu zawodzi. |
| C redukcja | PASS | Jedna niezależna zmienna mniej i jeden współczynnik netto mniej w rejestrze. |
| D sport | PASS | Pasmo 75, ciągły napędzany poślizg, 69,175 s i maksymalnie 87,55 km/h. Brak ogranicznika prędkości. Potencjał 110–120 pozostaje niezmierzony. |
| E odporność | FAIL | 22/24 do 30 km/h, 14/24 do końca, brak klastra 10–12 km/h po korekcie. |
| F wydajność | PASS | 2,082 s, 690,4 MB, FAST50 bez przekroczeń w pomiarze i transferze. |
| Native S | INCONCLUSIVE | MODEL nie jest oryginalnym światem Box2D. Nie przeprowadzano kwalifikacji 5/5 trzech okrążeń. |

## Ablacje i mechanika

Wykorzystano 15 scenariuszy Exact C z #237. Odtworzono ich tożsamość ruchu przed zastosowaniem tego samego stanu mechanicznego i taśmy w każdym wariancie. 180 prób obejmuje 11 konfiguracji i kontrolę przyczepności. Wszystkie odmowy są zachowane. Błąd na urwanym prefiksie nie kwalifikuje próby.

- A, C i D ukończyły po 11/15. W established slide maksymalne błędy roll wyniosły 2,27°, 2,04° i 2,19°, a impulsy 28,98, 30,56 i 30,91 Ns. Wariant B bez siły kontaktu zatrzymał się po 0,16 z 0,65 s na kompresji buta. Zachowano obrys i warunek legalności. W held-boot-load C wytrzymał 0,75 s przy impulsie 110,4 Ns i błędzie 7,30° wobec 6,02° A.
- C zastępuje dynamikę wysunięcia równaniem silnie tłumionego ruchu. Siła sterująca i rzut sprężystej reakcji na kierunek wysuwania dają szybkość ograniczoną do 1 m/s oraz dostępnego zakresu. Wspólny budżet tułowia i nogi pozostaje 700 N i 350 W. Zewnętrzna reakcja zależy od rzeczywistej szczeliny, prędkości, sprężyny, tłumienia i tarcia. Ramię kontaktu działa na trzy osie. Wynik sił pionowych zmienia naciski przez heave i pitch. Przy braku kompresji reakcja znika.
- Przy styku składowa styczna jest proporcjonalna do ujemnej prędkości stycznej dzielonej przez jej wygładzoną normę. D zachowuje rzut na kierunek podłużny. Praca tarcia jest niedodatnia, a siła przy zerowym ruchu wynosi zero. Limit to 0,32 N względem normalnej N buta. Boot238 jest podzbiorem strat Tyres. Nie podnosi limitu opon. Model prędkości wysunięcia uwzględnia jedynie sprężysty składnik normalny jako sprzężenie zwrotne. Nie dowodzi to pełnej pasywności całego układu wewnętrznego.
- M2 i M3 ukończyły 10/15. Usunięcie aktywnej odpowiedzi Z powoduje utratę prześwitu w held-boot-load. Zmniejszenie sztywności do 80% również daje 10/15. M4 i sam pitch dały 7 i 6 ukończeń oraz około 36° i 37° błędu w established slide. M5 i dwa filtry osi ukończyły po 9. M5 w próbie pełnego startu utrzymał najwyższą szczelinę przodu około −0,2 mm. M0 i M1 osiągnęły +11,6 mm i odmowę po 0,44 s. Guard 0,18 s nadal działa. Przy częściowym starcie M1 po dodatniej szczelinie 4,2 mm kończy z 451 N na przodzie. Nie uzasadnia to akceptacji nieprzerwanego pełnego Drive.
- Na trzech długich taśmach #240 M0 powtórzył wszystkie digests. M1 i D ukończyły bieg i pasmo 75 przy zerowym impulsie buta. W obciążonym slide-09 M1 odpadł na 536,5 m, D na 537,7 m. A dojechał do 632,6 m. M2 i M3 odpadły na wszystkich trzech taśmach. Sterowanie z reakcją na własny stan odzyskało bieg dla obu. D i oba warianty pasywnej wysokości nie odzyskały specjalnej próby ślizgowej w tym budżecie.

W 36 kontrolowanych próbach direction zmiana współczynnika względnego z 0,87 na 1 zwiększyła początkową tylną zdolność siłową startu z 1092 do 1255 N. Przy 80 km/h w ciągu 0,20 s Drive 0 / 0,5 / 1 dał końcowe Fx −24 / 564 / 1149 N, slip −0,005 / 0,134 / 0,300 oraz straty kontaktowe 398 / 678 / 1329 J. Przy pełnym starcie przez 0,43 s przesunięcie celu do przodu o 0,10 m zmniejszyło maksymalną szczelinę z 15,89 do 5,07 mm. To odrębne wymuszenia od archiwalnych taśm. Przy zerowym nacisku przodu nie zarejestrowano jego siły bocznej. Zależność od prędkości dla ustalonego promienia wynika z a = v²/R. Nie dodano strat zależnych od fazy toru.

## Rozdzielenie przyczyn

W Corner239 i Lateral240 poniżej 2 m/s mieszano korektę kursu z dodatnim sprzężeniem od roll i jego prędkości. Przy małej prędkości kierunek ruchu jest wrażliwy na minimalne przesunięcia. Dodatnia korekta mogła pogłębić przechył przed przejęciem sterowania przez wyszukiwanie. W held-01 przy 6,66 km/h roll wynosił −0,102 rad, przy 10,37 km/h już −0,375 mimo odwrócenia skrętu. Próg 4 m/s zmienia Drive dopiero przy 14,4 km/h, po najczęstszym klastrze odmów.

Na 24 diagnostycznych źródłach #240 porównano 11 ustawień dla sześciu modeli. M0 ukończył 5/24 w bazie, 3/24 z wyszukiwaniem od zera, 13/24 z korektą −2 do 2 m/s, 14/24 do 4 m/s, 17/24 ze wzmocnieniem −6 do 4 m/s. Do 6 m/s przy −4 obie wersje gazu dały 13/24. Wybrano żądanie skrętu −6 × (roll + 0,24 s × roll rate) na stanie prognozowanym po realizacji kolejki. Nie zmieniono ograniczeń skrętu, gazu ani stanu na przełączeniu. Wpływ znaku, usunięcia członu kursu i wzmocnienia jest częściowo wspólny.

W 156 próbach podparcia badano 13 stojących stanów, trzy modele i cztery przygotowania. Położenie początkowe buta rozwiązano na rzeczywistej ścieżce z zadanej szczeliny. Do zwolnienia sprzęgła zawodnik utrzymuje tę pozycję, następnie żąda cofnięcia. Przy M1 z nogą schowaną lub 3 mm nad podłożem było 13/13, przy styku i 1 mm kompresji po 12/13. W nominalnym styku M1 osiągnął około 30 N. To wykonalna opcja krótkiego oczekiwania. Nie wykazano konieczności jej stosowania ani długotrwałego postoju. Zostawiono wspólne, niezmienione źródła startu.

Strategia utrzymuje geometrię linii H59-A. Technika przygotowuje postawę według prędkości i żądanej krzywizny. Dynamiczne wyszukiwanie ocenia wyłącznie Drive i skręt. W 72 próbach przesiewowych każdy wariant dostał te same 12 planów. M1 z nowym startem pokonał manewr w 13,466 s, przy stałym X i neutralnym Z w 13,461 s, a przy dodatkowym odświeżaniu co trzecią decyzję w 13,474 s. Wolniejsza aktualizacja zwykłej techniki z reakcją awaryjną powyżej 0,8 rad/s dała bieg 69,176 s, bez widocznego zysku CPU. Brak podstaw do dodatkowego poszukiwania pozycji anatomicznych.

## Sport i transfer

M1 ukończył pasma 60, 65, 70 i 75. Pierwsze ustawienie 70 nie zakwalifikowało się. Drugi wzorzec z #240 dał minimum 70,25 km/h. Dwa ustawienia 75 dały odpowiednio około 74,0 i 72,9. Pierwsze miało wejście 74,07, minimum 73,97, wyjście 74,85 i +22 m 78,74 km/h. Ograniczony test 80 dał 0/4 z odmową granicy toru. Nie wyznacza to granicy możliwości. Nie rozwijano wyższych celów. Osobna próba slide M1 z aktywnym butem ukończyła łuk i recovery w 14,286 s przy minimum 69,47 km/h, impulsie 1101 Ns i 3,52 s ciągłego napędzanego poślizgu, 4,88 s łącznie. Obowiązuje definicja Slides240 z progami Drive 0,30, przyspieszenia 1,5 m/s², beta 0,07 rad, kąta tylnego poślizgu 0,09 rad i dodatniego slip 0,05.

Oba ustawienia liczby propozycji ukończyły dwa łuki na M0–3. Wynik nominalny M1 na 10 ms to 19,643 / 36,152 / 52,660 / 69,175 s. Ostatnie recovery nastąpiło po 71,241 s. Minimalne certyfikowane odległości wyniosły 1,417 m od granicy i 28,03 mm nad ziemią. Przekroczenia 10 / 20 / 40 / 60 / 80 km/h wystąpiły po 0,98 / 1,77 / 3,21 / 4,51 / 5,80 s na dystansach 1,25 / 4,50 / 16,49 / 34,53 / 59,74 m.

| Łuk | Poprzedzająca prosta max | Wejście | Min | Wyjście | +22 m |
|---|---:|---:|---:|---:|---:|
| 1 | 80,71 | 76,45 | 67,42 | 67,78 | 83,41 |
| 2 | 87,55 | 80,39 | 67,37 | 67,66 | 83,66 |
| 3 | 87,51 | 80,22 | 67,27 | 67,71 | 83,39 |
| 4 | 87,52 | 80,36 | 67,21 | 67,69 | 83,76 |
| 5 | 87,51 | 80,17 | 67,16 | 67,69 | 83,44 |
| 6 | 87,52 | 80,30 | 67,30 | 67,74 | 83,70 |
| 7 | 87,46 | 80,09 | 67,43 | 67,74 | 83,43 |
| 8 | 87,47 | 80,21 | 67,40 | 67,73 | 83,14 |

W km/h. Maksimum pierwszego okna i prostej startowej to w tym przypadku 80,71, maksimum całej próby 87,55. W pierwszym łuku mediana promienia z krzywizny prędkości wyniosła 36,66 m, przyspieszenia dośrodkowego 9,75 m/s², wartości bezwzględnych roll 43,73°, prędkości roll 0,14 rad/s, yaw rate 0,50 rad/s, beta 4,11° i tylnego kąta poślizgu 4,94°. Mediany wheelspin 0,075, nacisków 632 i 823 N oraz wykorzystania tyłu 64,4%. Straty całej próby to 201,8 kJ kontaktu, 170,4 oporów, 127,8 silnika, 39,2 sprzęgła i przekładni oraz 6,1 łożyska. Brak pełnego bilansu heave, pitch i pracy wewnętrznej wyklucza ścisły certyfikat energetyczny.

Zamrożono 16 stojących i 8 rolling przed strojeniem. Zastosowano ciąg Radical47 od indeksu 317, zmiany położenia, masy, postawy, prędkości kątowych oraz względną przyczepność 0,91–1. Przygotowania 8/8 z M0 zachowały FIFO. Wszystkie trzy ramiona dostały te same osiągnięte stany. Nie dostrajano na transferze. Stabilizację definiujemy operacyjnie jako dojście do 30 km/h.

| Ramię | Stojące do 30 / pełne | Rolling do 30 / pełne | DNF |
|---|---:|---:|---:|
| M0 frozen | 1 / 0 | 4 / 2 | 22 |
| M0 po korekcie | 16 / 9 | 6 / 5 | 10 |
| M1 po korekcie | 16 / 9 | 6 / 5 | 10 |

M1 i poprawiony M0 ukończyły te same przypadki z tymi samymi czasami. Mediana stojących 69,162 s, zakres 69,004–69,332. Mediana rolling 68,673 s, zakres 68,484–68,845 od chwili przejęcia. Pięć odmów granicy wystąpiło przy 39–48 km/h, trzy odmowy prześwitu przy 67–68 i dwie po rolling przy 14–19. Największy wspólny problem to przejęcie linii po rozpędzeniu. Nie oszacowano niezależnego wpływu masy i grip z tego wieloczynnikowego zestawu.

## Profilowanie

| Mesh M1 | Meta s | Wall s | CPU s | MB alokacji | P50 / P95 / P99 / max ms | FAST50 |
|---|---:|---:|---:|---:|---|---|
| 5 ms | 69,165 | 3,431 | 3,609 | 808,2 | 0,704 / 0,852 / 1,104 / 1,586 | 0/1188 |
| 10 ms | 69,175 | 2,082 | 2,141 | 690,4 | 0,701 / 0,752 / 1,028 / 1,459 | 0/1188 |
| 20 ms | 69,133 | 1,647 | 1,672 | 653,7 | 0,699 / 0,747 / 0,972 / 1,845 | 0/1187 |

Przy 10 ms wykonano 7126 kroków właściwych w 40,37 ms i 149049 kroków prognoz w 732,91 ms. Z 772,27 ms decyzji wyszukiwanie zajęło 736,78 ms, w tym 0,88 ms budowy komend i 714,75 ms prognoz kandydatów. 29097 kandydatów, średnio 25,49 prognozy z opóźnieniem na decyzję, 24,56 µs na prognozę kandydata, 5,67 µs na właściwy krok i 28,24 µs na decyzję poniżej 4 m/s. Geometria statyczna zajęła 1232,82 ms, same granice swept po przygotowaniu danych 0,41 ms. Rejestracja próbek i energii 3,74 ms, GC 44/14/2 i 11,09 ms pauz. Archiwizacja szczegółowej próby przed optymalizacją kosztowała 186 ms poza zegarem biegu. Czasy są zagnieżdżone. CPU procesu obejmuje szerszy zakres niż Wall pętli.

Pierwsza wersja M1 zajęła 2,189 s i alokowała 880,3 MB. Po pomiarze wykorzystano raz policzony punkt buta i jego kolumnę prędkości. Zachowano identyczne skróty trajektorii dla wszystkich trzech kroków. Wspólna geometria i wyłączony log decyzji były już dostępne. Zmniejszenie propozycji z 9 do 7 dało 69,177 s, 1,914 s wall i 575,6 MB. Bez niezależnej walidacji tej wersji pozostawiono 9. Cztery niezależne instancje po rozgrzaniu kosztowały 2,521 s wall i 9,656 s CPU bez przekroczeń. Pomiar nie obejmuje rywalizacji ani kontaktu między zawodnikami.

## Odpowiedzi i dalsza architektura

1. Szczegółowość przekracza potrzeby gry lokalnie w napędzie nogi. Nie ma podstaw do odrzucenia modelu przestrzennego.
2. Zbędne okazały się wielokrotne obliczenia tej samej geometrii buta. W nominalnym biegu jego siła była zerowa. Nie oznacza to zbędności kontaktu.
3. Można uprościć dynamikę wysuwania i rzadziej przeliczać postawę w spokojnych fazach.
4. Zachować wspólną masę i środek ciężkości, XY i prędkość, niezależne yaw i roll z bezwładnością, pitch i heave, naciski, kontakt buta, przeciwskręt, wirniki, silnik, przełożenie, sprzęgło, wspólny limit opon, opory, geometrię i FIFO.
5. Dokładna biomechanika kolana nie jest potrzebna do tych manewrów. Jej osobna dynamika już nie była aktywna w M0.
6. Efektywne podparcie wystarcza do wybranych manewrów sterowanych, transfer komend pozostaje ograniczony.
7. Rzut tarcia tylko na oś podłużną nie uzyskał równorzędnej kwalifikacji. Pozostawić pełną styczną.
8. Dwie współrzędne wystarczają do nominalnego biegu. Zachować odpowiedź Z w świetle obciążonego buta.
9. Zachować pitch i heave w jednym ciągłym modelu do czasu lepszego testu redukcji.
10. R2 nie uzyskał przewagi z zachowaniem wheelie.
11. Poprawę startu dała korekta sterowania. Nie wykazano dodatkowej poprawy przez M1.
12. Wystarczają dwie szybkie komendy. Sama redukcja nogi nie zmniejszyła wymaganego budżetu strojenia.
13. Usunięto jeden współczynnik netto mechaniki w badanym rejestrze. Sterowanie startem nadal wymaga dobrania nastaw.
14. Mechanika po optymalizacji kosztuje podobnie jak M0. Największą oszczędność daje ograniczenie prognoz.
15. Zachowano dynamiczny przechył, poślizg pod napędem, odciążenie i powrót nacisku oraz wyjście z przyspieszeniem. Pozostają odmowy i ograniczenia bilansu.
16. Dalsza baza badawcza M1 C przy 10 ms, z równoległą kontrolą M0. Bez awansu produkcyjnego.
17. Najważniejsze ograniczenie to odporność prowadzenia po ruszeniu i przy przejęciu rolling.

W przyszłości lokalne próbki nawierzchni powinny trafiać do budżetu opon, a ustawienia sprzętu do modelu napędu i mas. Obrys i jawne stany nadają się do wspólnego snapshotu, rozstrzygania kolizji i upadków. Strategia może dobierać linię, atak i obronę, umiejętności mogą zmieniać jakość obserwacji, decyzji i techniki. Prezentacja odczytuje stan bez wpływu na wynik. Nie testowano jeszcze różnych torów ani wspólnego świata.

## Regresja i CI

Restore z wyłączonym audytem NuGet i build Release z ostrzeżeniami jako błędami zakończyły się powodzeniem. Powtórzono 92 wyniki MODEL z bazy wraz z powodami 10 odmów Box2D. Dwa nowe testy przeszły, co daje 84 zaliczenia i 10 oczekiwanych odmów. Bez blokady 94/94, native controls 28/28. Discovery 3277 unikalnych przypisań. Odtworzono 101/101 archiwów z samych komend, również po optymalizacji. [Dowody lokalne](../../../data/experiments/speedway241/regression).

[Uruchomienia dla tej gałęzi](https://github.com/arturgladysz91/zuzel/actions?query=branch%3Aexperiment%2Fspeedway-241) należy rozpatrywać względem [identycznego workflow bazy](https://github.com/arturgladysz91/zuzel/actions/runs/48879681688). W bazie wystąpiły dwie niezgodności hashy core, 40 niepowodzeń i 5 błędów kalibracji oraz różnice względem przypiętego historycznego drzewa danych. Status opublikowanego SHA jest zewnętrzny względem tego dokumentu. Bez zielonego CI brak promocji.
