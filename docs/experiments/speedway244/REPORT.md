# Badanie #244 H63-A · Przyspieszanie i prędkość na prostej

**PARTIAL.** B2e skrócił czas do 40 km/h o 29,1% i spełnił trzy cele startowe. Na długiej prostej M6 osiągnął 120 km/h po 85,82 m. Na Motoarenie najszybszy pełny bieg osiągnął 91,13 km/h. Pogorszenie odporności do 8/12 przy dotychczasowym tempie wyklucza zastąpienie planu 10.

[Wyniki wszystkich prób](../../../data/experiments/speedway244/trials.json) · [Odcinki i kwalifikacja](../../../data/experiments/speedway244/gates.json) · [Napęd i opóźnienie](../../../data/experiments/speedway244/propulsion.json) · [Odtworzenie](../../../data/experiments/speedway244/README.md)

Baza `experiment/speedway-243` przy `1cdeb6f73c99f4b0e7e9ac52e748edd17f9bf2a3`. H25 pozostaje domyślny, Exact C odniesieniem mechanicznym. Całość dotyczy eksperymentalnego M6 w trybie MODEL. Nie kwalifikuje natywnej autonomii S ani zgodności empirycznej. Bez merge i bez kampanii #245.

## Zmiana względem planu 10

Poniższe dwa ciągłe biegi mają ten sam start, cel prostej 90,825 km/h, cel łuku 67,461 km/h, decyzje co 60 ms, FIFO 50 ms, krok główny 10 ms i siedem propozycji skrętu, warunkowo dziewięć. Odległość do pierwszej próbki progu jest sumą drogi XY. Czas wyścigu interpoluje czwarte przecięcie mety. Pełny Drive i koszt obejmują całą próbę do odzyskania +22 m po ósmym łuku.

| Parametr | H62-A | H63-A B2e | Zmiana |
|---|---:|---:|---:|
| 0–10 km/h, s / m | 0,98 / 1,25 | 0,74 / 0,74 | −0,24 / −0,51 |
| 0–20 km/h, s / m | 1,79 / 4,58 | 1,24 / 2,84 | −0,55 / −1,74 |
| 0–40 km/h, s / m | 3,23 / 16,56 | 2,29 / 11,77 | −0,94 / −4,79 |
| 0–60 km/h, s / m | 4,52 / 34,32 | 3,66 / 30,80 | −0,86 / −3,52 |
| 0–80 km/h, s / m | 5,58 / 55,00 | 4,81 / 53,25 | −0,77 / −1,75 |
| Cztery okrążenia, s | 69,051 | 68,088 | −0,963 |
| Szczyt biegu, km/h | 88,58 | 89,60 | +1,02 |
| Pełny Drive, s | 2,34 | 6,18 | +3,84 |
| Obroty przy 80 km/h, obr./min | 6304 | 6272 | −32 |
| Poślizg tyłu przy 80 km/h | 0,224 | 0,218 | −0,006 |
| Najdłużej bez podparcia przodu, s | 0,11 | 0,11 | 0 |
| Największa szczelina przodu, mm | 3,990 | 3,989 | −0,001 |
| Ukończenia #243 | 12/12 | 8/12 | −4 |
| Wall po rozgrzaniu, s | 1,981 | 1,942 | −0,039 |
| Alokacje, MB | 563,92 | 553,47 | −10,45 |
| Prognozy propozycji ze sprawdzeniami mieszania | 21 917 | 21 473 | −444 |

![Prędkość i przyspieszenie na starcie](../../../data/experiments/speedway244/launch.png)

## Co ograniczało przyspieszenie

**CONTROLLER LIMIT.** [Lateral240.cs](../../../tools/speedway-h26/Lateral240.cs) ogranicza bazowy cel 1,7 razy błąd prędkości do zakresu −3,4…4,1 m/s². Dodatkowe 2 m/s² planu 10 wymagają m.in. odpowiedniej prędkości, nacisku przodu i małej krzywizny. Przy ruszaniu bazowa komenda to min(0,70, 0,44 + 0,07v). Powyżej fazy balansowania jest środkiem zbioru kandydatów, a nie ogólnym limitem. Kara za przekroczenie poślizgu 0,16 oraz dopasowanie do celu sprzyjają poziomowi około 0,75.

| Próba | 10 km/h | 20 km/h | 40 km/h | 60 km/h | 80 km/h |
|---|---:|---:|---:|---:|---:|
| A, P0 | 0,98 / 1,25 | 1,79 / 4,58 | 3,23 / 16,56 | 4,52 / 34,32 | 5,58 / 55,00 |
| B, P0 | 0,74 / 0,74 | 1,32 / 3,25 | 2,75 / 15,16 | 4,05 / 33,12 | 5,05 / 52,57 |
| C, P0 | 0,73 / 0,73 | 1,30 / 3,19 | 2,74 / 15,19 | 4,04 / 33,18 | 5,08 / 53,51 |

Jednostki to s / m. [B](../../../tools/speedway-h26/Drive244.cs) utrzymuje rozbieg wału, dopóki sprzęgło nie przenosi dodatniego momentu lub obroty pozostają powyżej granicy pełnego załączenia. Potem otwiera Drive zależnie od prognozowanego nacisku przodu, pitch z wyprzedzeniem, przechyłu i wykorzystania siły tylnego kontaktu. W fazie mieszania ta sama reguła zastępuje rampę w części balansującej. C dodaje do żądania X do 45 mm przez ograniczony aktuator XYZ, wygasza korektę między 4 a 8 m/s. Szczyt szczeliny spadł do 3,21 mm, brak podparcia do 0,10 s. Zysk czasowy do 40 był równy jednej próbce, do 80 stracono trzy. Nie ma stałej przewagi przygotowania X.

**TRACTION LIMIT.** [Kontakt M6](../../../tools/speedway-h26/ReducedPlant236.cs) korzysta z [funkcji opony](../../../tools/speedway-h26/GamePhysics232.cs) Fx = C z / √(1 + z² + y²). C zależy od nacisku z wykładnikiem 0,04, y od znormalizowanej prędkości bocznej. Zmienna z dzieli różnicę prędkości obwodowej i podłoża przez skalę zależną od prędkości, bezwładności i relaksacji kontaktu 30 ms. Przy stałych C, y i prędkości siła rośnie asymptotycznie. Nie ma skończonego poślizgu maksimum. Zwiększenie poślizgu pochłania energię i zmniejsza dostępną siłę boczną.

| Nacisk N | Prędkość m/s | y | Fx przy 0,16 / 0,30 / 0,50, N |
|---:|---:|---:|---:|
| 800 | 10 | 0 | 315 / 550 / 796 |
| 1200 | 10 | 0 | 322 / 583 / 899 |
| 1200 | 25 | 0 | 731 / 1169 / 1504 |
| 1200 | 25 | 1 | 537 / 919 / 1286 |

Przy 25 m/s i 1200 N bez bocznego uślizgu stosunek 0,30 wymaga około 386 Nm na kontakt i rozprasza 8,77 kW. Dla 0,50 byłoby to 496 Nm i 18,81 kW. Drugi punkt przekracza ustalony potencjał mapy silnika. To przekroje równania opony bez narzucania stanu. Przy niemal zerowej prędkości mianownik √(u² + 0,5²) pozwala odczytać nawet 11,8. B korzysta wtedy z siły kontaktu.

Diagnostyczne wyłączenie samej kary w A skróciło 0–40 do 3,06 s i 0–80 do 5,32 s. W oknie 1,5–2,0 s średnia siła wzrosła z 607 do 678 N, przyspieszenie z 3,82 do 4,30 m/s² i straty opon z 1,94 do 2,48 kW. To częściowa przyczyna. W B2e uzyskano w tym samym czasie 877 N, 5,61 m/s² i 4,36 kW. Nie są to identyczne prędkości po zmianie komend.

![Drive, RPM, poślizg i nacisk](../../../data/experiments/speedway244/traction.png)

## Wybór napędu i granica wheelie

P1 zastępuje dodatni cel w stabilnym oknie rezerwą siły wzdłużnej po odjęciu zapotrzebowania bocznego, ograniczoną błędem prędkości. P2 porównuje dostępne 1,00 i 0,75 przy większej prędkości w tym oknie. Zastępuje karę za surowy poślizg i dopasowanie do arbitralnego przyspieszenia nagrodą za prognozowany przyrost prędkości. Zachowuje ocenę sterowania, odchylenia bocznego, prześwitu i przechyłu. Wymaga rezerwy do celu po opóźnieniu i horyzoncie skrętu, obu nacisków oraz braku pilnej korekty. Poza tym oknem wraca ocena planu 10. Dla techniki z wysuwaną nogą zachowano oryginalną strategię w całej próbie.

Przy celu 90 km/h P1 i P2 z B osiągnęły po wyjściu 87,15 i 88,64 km/h. Obie wersje osiągnęły 40 w 2,75 s. Lokalna geometria przy bramce wciąż wykazuje krzywiznę poprzedniego łuku. Wariant e dopuszcza wcześniejszy wybór P2 również poniżej tempa łuku przy żądaniu bocznym poniżej połowy dostępnego limitu. Reguła działa na podstawie stanu, bez sprawdzania numeru łuku. Przy celu 100 B2e i C2e dały 2,29 i 2,26 s do 40, jednakowo 4,81 s do 80 oraz 90,99 i 90,05 km/h po wyjściu. B2e kończy dwa łuki w 20,87 wobec 20,92 s i nie potrzebuje dodatkowej komendy X.

**WHEELIE LIMIT.** Pełne żądanie od pierwszej decyzji zaczęło działać w 0,05 s. Sprzęgło otwiera przekazanie momentu w 0,24 s. Przy takim rozbiegu maksymalne obroty wyniosły 11 979, a moment chwilowy za sprzęgłem 564 Nm. Próba zatrzymała się przy 6,63 km/h po 0,45 s i 0,17 m, ze szczeliną do 9,22 mm w zaakceptowanej części. Kolejny krok naruszył 0,18 s. Potrzebna jest modulacja rozbiegu, lecz rampa przez cały zakres do 4 m/s okazała się zbyt ostrożna.

W P2 niewielkie odciążenie ma niski koszt. Dłuższy lot z rosnącą szczeliną i pitch rate zwiększa koszt, równoczesny brak obu nacisków otrzymuje osobną karę, duży roll rate wzmacnia ocenę ryzyka przy małym nacisku. Prognoza zawiera minimalny nacisk, maksymalne Air, Gap, |roll rate| i kontrolę zapasu prześwitu. To heurystyka wyboru. Niezależny guard nadal odrzuca zbyt długi lot. Nie zmieniono pitch, heave, obciążeń, sił ani limitów aktuatorów.

## Laboratorium

[Prosta styczna](../../../tools/speedway-h26/Strip244.cs) zachowuje położenie, kierunek drogi i szerokość przy starcie, ten sam kontakt, nawierzchnię i pełne kapsuły. Brak kolejnego łuku. Dla prób z jazdy odtworzono stany planu 10 na tej prostej wraz z zegarem i FIFO do pierwszego przekroczenia progu. Potem kierowanie pozostało aktywne, a nowe komendy otrzymały Drive 1. Czas od przejęcia zawiera oczekiwanie na aktywację. B2e z postoju ma laboratoryjny cel 150 km/h.

| Początek | 100 km/h, s / m | 110, s / m | 120, s / m | Szczyt, km/h | Najdłuższy pełny Drive, s |
|---|---:|---:|---:|---:|---:|
| B2e od zera | 4,66 / 58,19 | 5,08 / 70,46 | 5,56 / 85,82 | 150,12 | 6,96 |
| WOT od 40 | 2,48 / 47,62 | 2,90 / 59,89 | 3,38 / 75,25 | 164,14 | 7,93 |
| WOT od 60 | 1,61 / 35,69 | 2,03 / 47,96 | 2,51 / 63,32 | 163,87 | 6,99 |
| WOT od 80 | 0,83 / 20,71 | 1,25 / 32,98 | 1,73 / 48,34 | 163,37 | 5,91 |

B2e osiąga w laboratorium 40 / 60 / 80 po 2,21 / 3,07 / 3,87 s i 10,91 / 22,83 / 38,40 m. Przy 100 / 110 / 120 ma 8165 / 8743 / 9263 obr./min, 409 / 393 / 365 Nm, poślizg 0,270 / 0,237 / 0,200, przód 160 / 181 / 209 N, tył 1283 / 1262 / 1215 N i przyspieszenie 6,78 / 6,28 / 5,47 m/s². W trzech próbach WOT z jazdy minimum przodu wyniosło 145 / 112 / 52 N. Nie wystąpiła dodatnia szczelina ani przerwa w podparciu. Próby zakończył zadany czas, odpowiednio 8 / 7 / 6 s. Pełne rozkłady dla każdego zakresu zawiera [propulsion.json](../../../data/experiments/speedway244/propulsion.json).

**ENGINE LIMIT i GEARING LIMIT.** Drive skaluje mapę momentu wału i zmienia straty pompowania. Nie jest pomiarem kąta przepustnicy ani siłą na podłożu. [Engine500](../../../tools/shared-world-speedway/Engine500.cs) osiąga 57 Nm przy 7500 obr./min i zero przy 12 000. Po przełożeniu 8 i sprawności 0,94 daje do 429 Nm w stanie ustalonym. Przejściowo wał oddaje energię przez sprzęgło do 75 Nm po stronie silnika. Przy 120 km/h i promieniu 0,33 m bez poślizgu potrzeba około 7717 obr./min. Nawet z poślizgiem zapas wystarcza. Przy 164,14 km/h obroty zbliżają się do 11 313, opór 40 + 0,20v² to około 456 N, przyspieszenie wciąż dodatnie około 0,55 m/s². To osiągnięty dolny pułap możliwości na długiej prostej. Nie ustalono prędkości równowagi.

## Motoarena i przygotowanie do łuku

**ROAD GEOMETRY LIMIT.** Trasa od startu do pierwszego wejścia ma 79 m stacji, od pierwszego wyjścia do drugiego wejścia 62 m. Rzeczywista droga zależy od linii. Poniżej B2e dla kolejnych celów. Pierwsza prosta jest taka sama we wszystkich czterech próbach. Od drugiego poziomu szczyt na kolejnej prostej nie rośnie. Dla 100, 110 i 120 otrzymano identyczny skrót całych dwóch łuków `91CD6BAA…AB63F`. Każda próba dotarła przez drugi łuk do wyjścia +22 m.

| Odcinek i cel km/h | Szczyt km/h | Do szczytu m | Pełny Drive s | RPM maks. | Min. przód N | Śr. poślizg od 20 km/h | Swept wew. / zew. m | Prześwit mm | Redukcja przed wejściem m | Wejście km/h |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Start, 90–120 | 84,20 | 59,90 | 1,80 | 9907 | 0 | 0,285 | 3,578 / 1,699 | 73,77 | 26,31 | 78,49 |
| Po łuku, 90 | 88,72 | 32,60 | 0,60 | 7177 | 0 | 0,100 | 4,241 / 6,036 | 81,15 | 41,44 | 81,13 |
| Po łuku, 100 | 90,99 | 29,30 | 0,72 | 7407 | 0 | 0,108 | 4,112 / 6,048 | 70,96 | 35,55 | 82,33 |
| Po łuku, 110 | 90,99 | 29,30 | 0,72 | 7407 | 0 | 0,108 | 4,112 / 6,048 | 70,96 | 35,55 | 82,33 |
| Po łuku, 120 | 90,99 | 29,30 | 0,72 | 7407 | 0 | 0,108 | 4,112 / 6,048 | 70,96 | 35,55 | 82,33 |

Redukcja to największy spadek aktywnego Drive między próbkami prostej, według #236. Może ją poprzedzać lub po niej następować kolejna modulacja. Dla celu 100 pierwsza decyzja o zejściu z ciągłego pełnego napędu w końcowej fazie przyspieszania zapadła przy stacji 632,56 m, czyli 40,00 m przed wejściem. Po chwilowym powrocie do 1 największa redukcja nastąpiła przy 637,01 m. Szczyt przypadł 32,78 m przed wejściem. Po wyjściu maksymalna przerwa w podparciu przodu wyniosła 0,02 s i szczelina do 0,36 mm. Przejazd obejmował kolejno 67,74 na wyjściu, 90,99 na prostej, 82,33 na wejściu, minimum 67,42, wyjście 67,68 oraz 87,35 km/h po następnych 22 m.

![Przejazd z wyjścia do drugiego łuku](../../../data/experiments/speedway244/entry.png)

W obu sterownikach pozostaje plan v² = v² łuku + 2 × 4,523 × max(0, odległość do wykrytej krzywizny − 7 m), ograniczony celem prostej. Krzywizna jest próbkowana co 3 m. Plan wyprzedza rzeczywiste zwalnianie. To wyjaśnia przekroczenie celu łuku już przy geometrycznym wejściu.

W 12,68 s odtworzono identyczny stan, w tym oczekującą komendę. Nowe polecenia z Drive 0 zaczynają działać w 12,77 s. Druga gałąź używa pełnego sterowania B2e. Z odjęciem gazu szczyt to 89,27 zamiast 90,99 km/h. Poniższe okna pokazują fazy próby bez napędu po reakcji.

| Stacja m | Śr. przyspieszenie m/s² | Fx tyłu N | Roll rad | Kąt uślizgu tyłu rad | Środek od wew. m | Straty opon kW |
|---|---:|---:|---:|---:|---:|---:|
| 635,5–650 | −1,56 | −70 | 0,065 | 0,005 | 5,23 | 0,10 |
| 650–663 | −1,79 | −115 | −0,078 | −0,003 | 5,41 | 0,12 |
| 663–672,55 | −2,07 | −110 | −0,573 | −0,057 | 5,36 | 1,65 |
| Od 672,55 do końca próbki przed 689 | −2,67 | −91 | −0,808 | −0,103 | 3,66 | 3,74 |

Przed wejściem po odjęciu gazu pozostało 79,06 km/h. Na stacjach 650–663 opory ruchu rozpraszały średnio 3,47 kW. Dołączały ujemna siła tyłu i następnie straty podczas skrętu. Po zmianie linii, kąta i sił równocześnie nie można przypisać całego wzrostu opóźnienia samej linii. W 2,6 s obserwacji brak dowodu na stałe 4,52 m/s². Do zwolnienia ze 100 do 82,33 przy 1,8 m/s² potrzeba około 69 m, nawet bez FIFO. To ilustracja zapotrzebowania przy stałym opóźnieniu, a nie fizyczny zakaz 100 km/h na innych liniach. Nie przesunięto sztucznie redukcji ani nie dodano hamulca.

## Odporność i ograniczenia

| Grupa | Baza | B2e | Uwagi |
|---|---:|---:|---|
| Znane #243, cztery okrążenia | 12/12 | 8/12 | 5/8 z postoju i 3/4 z jazdy |
| Cztery wcześniejsze DNF | 0/4 | 2/4 | odzyskane #241/12 i #242/11 |
| Nowe, cel 100, oba wejścia osiągnięte | 12/12 | 12/12 | 8 z postoju i 4 z jazdy |
| Nowe, drugi łuk i odzyskanie +22 m | 12/12 | 11/12 | DNF 00 po drugim wejściu |

Na #243 mediana mety ukończonych wyniosła 68,032 s, zakres 66,701–68,234 s od źródła. Nie ma porównania procentowego pomijającego DNF. Na 04 i 06 po 33,09 i 41,54 s nastąpiła odmowa podparcia. Oba koła straciły kontakt, |roll rate| osiągnęło w końcowym oknie odpowiednio 7,50 i 5,32 rad/s. Na 07 po 24,64 s zabrakło prześwitu prawego podnóżka. Na trudnym rolling 11 po 2,55 s zawiódł margines toru przy 26,75 km/h. Na #241/23 i #242/10 nadal zawodzi lewy podnóżek po 1,29 i 27,79 s. Każde nieukończenie zachowano.

Zamrożone źródła #244 obejmują zmianę masy, przyczepności, położenia startowego, postawy i małych prędkości kątowych. Rolling przygotował H62-A przy 44,18 / 45,34 / 15,90 / 17,69 km/h. W ośmiu nowych parach od zera mediana do 40 / 60 / 80 zmalała z 3,235 / 4,515 / 5,535 do 2,285 / 3,665 / 4,785 s. Dla wszystkich 12 par mediana szczytu na drugiej prostej wzrosła z 89,15 do 90,63, a wejścia z 81,18 do 82,04 km/h. W 00 po 16,28 s dalsza jazda została odrzucona. [Końcowe próbki](../../../data/experiments/speedway244/regression) wskazują jednoczesny lot obu kół i gwałtowny przechył przy Drive 0,248. To inny mechanizm niż wheelie przy WOT z postoju, gdzie tył nadal przenosił 1490 N.

**NUMERICAL LIMIT.** W 00 odrzucony krok daje FrontAirSeconds = 0,18000000000002814 s, tuż nad ścisłym progiem 0,18. Jest to przypadek graniczny reprezentacji czasu. Szczeliny 82 i 86 mm, oba naciski równe zero oraz roll rate 4,21 rad/s nie dają podstaw do uznania kontrolowanego lądowania. Wynik pozostał DNF. Nie poszerzono tolerancji i nie badano kolejnej siatki.

Pasmo 75 osiągnęło wejście 75,45, minimum 74,47, wyjście 74,94 i +22 m 78,88 km/h. W specjalnym manewrze od zera pozostały 4,23 s ciągłego napędzanego poślizgu, łącznie 4,93 s. Transfer z identycznego stanu #241 w 6,08 s pozostaje bez zmian, z odcinkiem 2,59 s i odmową granicy po 6,34 s. Oba skróty prób ślizgu są identyczne z #243. To efekt zachowania starego sterowania dla techniki z nogą. Nie wykazano transferu nowej strategii napędu do ślizgu.

## Decyzja

- **A PASS.** Wszystkie trzy cele startowe osiągnięte. Czas przy pełnym Drive i dodatnim przyspieszeniu w całej próbie nominalnej wzrósł z około 2,33 do 6,18 s. Najdłuższy ciągły odcinek wzrósł z 0,06 do 1,50 s.
- **B PASS w laboratorium, FAIL na Motoarenie.** Przy celu 100 cztery okrążenia zajęły 67,850 s z maksimum 91,13 km/h. Pełny Drive 6,86 s. Nie osiągnięto 100, 110 ani 120 na torze.
- **C PASS dla ukończonych biegów, FAIL jako gwarancja dla zestawu.** Minimalny swept nominalnie 1,699 m, prześwit 27,2 mm. Przy celu 100 odpowiednio 1,699 m i 25,8 mm. Odnotowano pięć nominalnych próbek z zerowymi naciskami obu kół, do dwóch z rzędu, wobec sześciu próbek w A. W szybszym pełnym biegu takich próbek nie było. Odrzuconych kroków nigdy nie zaliczano.
- **D FAIL.** Czas, pasmo 75 i długi poślizg przeszły. Znane ukończenia 8/12 pozostają poniżej 11/12. Wszystkie osiem nowych startów B2e osiągnęło 80, co nie wystarcza do potwierdzenia odporności na dalszych okrążeniach.
- **E PASS na tym hoście.** FAST50 bez przekroczeń. Nominalne P99 / maksimum decyzji B2e 0,710 / 0,859 ms, 1170 decyzji. Przy celu 100 czas wall 1,931 s i 548,3 MB. Pojedyncza rozgrzana para nie rozstrzyga małej różnicy wall względem H62-A.

Do #245 rekomenduję **B2e jako wariant do badania szybkiego wejścia, z planem 10 jako kontrolą odporności**. Pierwszeństwo ma utrzymanie równowagi po redukcji i przy przejęciu z jazdy. Samo podniesienie celu prostej nie usuwa ograniczenia. Nie rekomenduję zmiany modelu silnika, przełożenia ani domyślnej konfiguracji.

## Zakres i weryfikacja

Trzy sposoby startu oraz trzy reguły napędu w dziesięciu zapisanych konfiguracjach, wliczając kontrolę i próbę bez kary za poślizg. Cel prędkości to warunek próby. Zapisano 22 krótkie przesiewy na torze, sześć okien laboratoryjnych i dwa porównania odjęcia gazu. B2e i C2e porównano przed wyborem jednego finalisty. Pozostałe 46 archiwów to trzy biegi pomiarowe, 19 ukierunkowanych regresji i 24 przejazdy w 12 nowych parach. Dwa dodatkowe rozgrzania, cztery przygotowania do startu w ruchu i powtórzenie autonomiczne nie są niezależnymi wynikami. Nie było strojenia po kwalifikacji ani kampanii 20 ms.

[Implementacja](../../../tools/speedway-h26/Study244.cs) · [Testy](../../../tests/CoreSim.Tests/Acceleration244Tests.cs) · [Lokalne dowody](../../../data/experiments/speedway244/regression) · [GitHub Actions dla gałęzi](https://github.com/arturgladysz91/zuzel/actions?query=branch%3Aexperiment%2Fspeedway-244)

Restore oraz oba buildy Release z ostrzeżeniami jako błędami przeszły. MODEL dał 91 zaliczeń i 10 odmów uruchomienia Box2D przy aktywnej blokadzie. Wszystkie 98 nazw, wyników i komunikatów z #243 zachowano, trzy nowe testy przeszły. Kontrole natywne 28/28. Podział CI pokrył 3284 przypadki bez braków i powtórzeń, zgodność 39 odbiorców potwierdzona, testy narzędzi CI 7/7. Ponowne uruchomienie autonomiczne B2e przy celu 100 odtworzyło wszystkie komendy, próbki i koniec. Oddzielny replay z taśm komend objął 76/76 archiwów, w tym odmowy. Baza i specjalne ślizgi mają zgodne skróty z #243. Nie zmieniano danych historycznych ani oczekiwań CI.
