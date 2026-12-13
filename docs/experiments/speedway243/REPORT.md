# Study #243 · H62-A · Równowaga, napęd i długi poślizg

**PARTIAL. Rekomendacja do #244 obejmuje plan 10 z zachowaniem M6 i kroku 10 ms.** Kandydat poprawił odporność we wszystkich trzech grupach, odzyskał 4,23 s napędzanego poślizgu od startu i wykorzystał większy moment na prostej. Pozostaje zależny od przygotowania wejścia. Po przejęciu identycznego stanu #241 poradził sobie gorzej niż pierwotny M6. Dwa odzyskane starty w ruchu z #242 skończyły się później utratą prześwitu.

[Źródła, konfiguracje, telemetria i odtwarzanie](../../../data/experiments/speedway243/README.md) · [Sterownik](../../../tools/speedway-h26/Lateral240.cs) · [Próby](../../../tools/speedway-h26/Study243.cs)

Baza `experiment/speedway-242` przy `6103a721c671d825b88764a9da390aa274332aaa`. H25 pozostaje domyślny. Exact C pozostaje odniesieniem mechanicznym. Bez merge. Jedyny model M6, niezmienione geometria, opony, biomechanika, silnik, przełożenie, sprzęgło, limity aktuatorów i guardy. Próby kończą się przed przyjęciem kroku naruszającego margines obrysu 0,50 m, wymagany dodatni prześwit lub podparcie przodu. Nie ma resetów, zadawania stanu, dodatkowych sił ani hamulca.

## Wynik porównań

| Źródła | Pełne H61-A → H62-A | Ze startu | W ruchu | Osiągnięcie 30 km/h | Stabilne okno H62-A | Stabilny koniec H62-A |
|---|---:|---:|---:|---:|---:|---:|
| #241 | 20 → 22 / 24 | 14 → 15 / 16 | 6 → 7 / 8 | 22 → 23 | 23 | 22 |
| #242 | 9 → 10 / 12 | 7 → 8 / 8 | 2 → 2 / 4 | 10 → 12 | 12 | 10 |
| #243 | 11 → 12 / 12 | 8 → 8 / 8 | 3 → 4 / 4 | 11 → 12 | 12 | 12 |

Każdy ukończony bieg ma cztery przecięcia mety i osiem odzyskań do +22 m. Dla #241 i #242 sprawdzono identyczność źródeł z zapisanymi wynikami H61-A. Niezależną kwalifikację stanowi wyłącznie #243. Przed strojeniem zamrożono osiem startów i cztery udane przygotowania. Zwykłe przejęcia przy 29,0 i 29,8 km/h oraz trudniejsze przy 6,1 i 6,6 km/h zachowują czas, stan i FIFO. Na 08–10 oba sterowniki ukończyły biegi. Na 11 baza upadła po 1,38 s od przejęcia przy 21,76 km/h, H62-A ustabilizował się po 2,20 s i ukończył bieg. Minimum obrysu na 12 nowych przejazdach H62-A wyniosło 0,993 m, prześwit 26,7 mm. Jedna dodatkowa wygrana para przy tak małej próbie nie przesądza o populacji.

Przyjęte kryterium dynamiczne wymaga przez 0,30 s prędkości co najmniej 30 km/h, dodatniego nacisku przodu, |roll| < 0,8 rad, |roll rate| < 1 rad/s i |prędkości poprzecznej względem toru| < 3 m/s. Osobno oceniono ostatnie 0,30 s. W nowych parach H61-A uzyskał 11/12 według obu miar. Dla dwóch wcześniejszych zestawów H61-A dostępna jest historyczna miara 30 km/h. Nie przypisujemy jej znaczenia dynamicznego.

Odzyskano #241/01, 13 i 22, utracono wcześniej poprawny 12 po 24,59 s. Wciąż nie udaje się 23. W #242 odzyskano 02. Przejęcia 10 i 11 osiągnęły stabilne okno po 2,46 i 2,24 s, następnie nastąpiła odmowa po 37,99 i 26,12 s przy 63,47 i 61,93 km/h. We wszystkich czterech nieukończonych biegach H62-A na znanych źródłach zawiódł prześwit lewego podnóżka.

## Trzy mechanizmy porażek H61-A

1. **Stan przejęcia i zbyt późne odwijanie.** #241/23 przy przejęciu ma już prędkość przechyłu −0,55 rad/s. Przy maksymalnym skręcie +0,611 rad motocykl nadal przewraca się w lewo. W #241/22 i #242/10–11 pojawia się odwrotna sytuacja. Silny skręt zatrzymuje przechył, po czym następuje odbicie do +2,49…+3,72 rad/s. W #242/10 przy 1,07 s kąt kierownicy sięga +0,611 rad, a przy 1,43 s wynosi jeszcze +0,326 rad mimo zmiany znaku roll. Poślizg napędu sam tego nie wyjaśnia.
2. **Oscylacja w łuku.** W #241/01, 13 oraz #242/02 przy 63–68 km/h przechył w odrzuconym kroku wynosi od −0,99 do −0,95 rad. Drive wynosi odpowiednio 0,00 / 0,83 / 0,19. Przód pozostaje obciążony. Problemem jest brak miejsca na wyhamowanie ruchu kątowego. W 13 mała końcowa prędkość przechyłu nie przywraca już prześwitu.
3. **Utrata podparcia w przygotowaniu ślizgu.** Przy 3,60 s roll to −0,68 rad. Przy 3,78 s żądane przyspieszenie poprzeczne to −0,66 m/s², aktualne +12,96, przewidywane średnie +3,72. To różne miary czasowe. Zmiana kierunku korekty przychodzi już podczas gwałtownego odbicia. Przy 3,90 s oba naciski wynoszą zero, a sterownik nadal żąda Drive 0,75. Redukcja do 0,635 zlecona w 3,96 s wchodzi w 4,01 s. W 4,02 s żądany jest ponownie pełny Drive, który nie zdąży wejść. Ostatni przyjęty stan to 4,04 s i 49,94 km/h. Przy 4,05 s szczelina przodu wynosi 43,35 mm, roll rate +4,07 rad/s, pitch rate +0,21 rad/s, czas bez podparcia 0,19 s. To narusza 0,18 s przed właściwym łukiem. Ruch pionowy obu kół i szybkie prostowanie wskazują na sprzężoną utratę kontaktu. Brak dowodu, że wydłużenie limitu pozwoliłoby bezpiecznie wylądować.

![Przejęcie 11 i nacisk przedniego koła w przygotowaniu ślizgu](../../../data/experiments/speedway243/balance.svg)

## Co zmienia plan 10

Ustawienie 30 z #242 zachowuje transport boczny, podejmowanie decyzji co 60 ms i FIFO 50 ms. Siedem propozycji skrętu na poziom gazu rośnie warunkowo do dziewięciu, m.in. przy wysunięciu nogi. W technice z aktywnym użyciem nogi waga korekty transportu wynosi 35% już podczas przygotowania. Podczas zwykłego biegu pozostaje pełna. Cel prędkości jest bez zmian.

Ocena pojedynczej prognozy uwzględnia największą szczelinę i czas bez nacisku, końcowy pitch rate, szczyt |roll rate|, prześwit przy dużym przechyle i zapas na dalsze opadanie. W nominalnym biegu 404 oceny z 21 917 prognoz wykazały chwilowy brak kontaktu dłuższy o ponad 10 ms od stanu końcowego lub szczyt prędkości przechyłu wyższy o ponad 0,5 rad/s. To liczba wariantów komend, nie wypadków. Zgodność chwilowego przyspieszenia z celem pozostaje składnikiem oceny. Sama końcówka prognozy pomija część zagrożeń.

Po mieszaniu balansowania z Search sprawdzana jest odpowiedź na wybraną komendę. Spośród 236 sprawdzeń na 36 znanych źródłach odrzucono pięć, wszystkie w 23, którego to nie uratowało. Brak podstaw, by uznać mieszanie za główną przyczynę. Przy prędkości poniżej 5,5 m/s, silnym przeciwstawnym skręcie i przechyle dodatkowe 0,26 s prognozy po FIFO sprawdza skutki odwijania. Na nowym 11 w 1,26 s H62-A zażądał −0,55 zamiast +0,538 rad. Zmiana zaczęła działać po 50 ms z ograniczoną szybkością kierownicy. Pięć interwencji wystarczyło. W 23 nie pojawiła się taka możliwość odwrócenia skrętu. To ograniczenie tej reakcji, bez dowodu fizycznej niemożliwości ratunku.

A to H61-A. B dodaje ocenę odciążenia i kontrolę mieszania. C dodaje przygotowanie postawy zależnie od zapasu przyspieszenia i nacisku, do 45 mm do przodu. Na próbie ślizgu A/B/C zostały zatrzymane przez guard po 4,04 / 4,07 / 4,07 s przy 49,94 / 51,22 / 51,04 km/h. B i C reagują za słabo na narastające odbicie. Dopiero połączenie oceny przechyłu i łagodniejszego przygotowania linii w rodzinie B dało pełny manewr. Nie wyizolowano udziału każdego współczynnika. Plan 10 nie wymaga przesuwania ciała do przodu. Podczas samodzielnego startu ślizgu dopuszcza 0,11 s bez nacisku i 3,99 mm szczeliny, potem w 0,39 s przód przenosi 685 N. Osobna mechaniczna taśma częściowego startu daje 0,17 s, 4,20 mm i końcowe 451 N.

## Ile daje dodatkowy napęd

H61-A ogranicza żądane przyspieszenie do 4,1 m/s². Przy dużym zapasie prędkości kandydat około 0,73–0,75 dobrze odpowiada temu celowi i ogranicza koszt poślizgu powyżej 0,16. Później maleje sam zapas prędkości. Na szybkiej prostej silnik i przyczepność pozwalają na więcej. Plan 10 podnosi lokalne żądanie maksymalnie o 2 m/s² na prostej bez przygotowania nogi, z uwzględnieniem prędkości, zapasu do celu, przechyłu, nacisku przodu i poślizgu tyłu. Niedostatecznie ograniczone podbicie w ustawieniu 9 naruszyło margines toru w specjalnym ślizgu.

| Odcinek i czas próby | Cel km/h | Czas do celu s | Droga do celu m | Koniec km/h | Droga ogółem m | Pełny Drive s |
|---|---:|---:|---:|---:|---:|---:|
| Start, 3,30 s | 40 | 3,23 / 3,23 | 16,56 / 16,56 | 41,13 / 41,13 | 17,35 / 17,35 | 0 / 0 |
| Od 34,46, 1,30 s | 50 | 1,10 / 1,10 | 12,95 / 12,95 | 53,25 / 53,27 | 15,82 / 15,82 | 0 / 0 |
| Od 61,23, 1,30 s | 75 | 0,86 / 0,74 | 16,27 / 13,98 | 80,60 / 82,05 | 25,84 / 26,36 | 0 / 0,30 |
| Wyjście od 67,73, 1,50 s | 85 | 1,22 / 1,10 | 25,63 / 22,93 | 87,16 / 88,02 | 32,34 / 32,60 | 0,06 / 0,24 |

W obu tabelach kolejność to H61-A / H62-A. Czasy do progu liczone są do pierwszej próbki, odległość po XY. Stany w ruchu pochodzą z komend nominalnego biegu #242 w 2,84 / 4,64 / 12,38 s. Ostatnie okno zaczyna się 1,21 m przed geometrycznym końcem łuku i obejmuje przyspieszanie po wyjściu.

| Odcinek | Moment na kole Nm | Wheelspin | RPM | Min. przód N | Min. tył N | Maks. dodatnia szczelina mm | Min. prześwit mm |
|---|---:|---:|---:|---:|---:|---:|---:|
| Start | 193 / 193 | 0,991 / 0,991 | 3101 / 3101 | 0 / 0 | 651 / 651 | 3,99 / 3,99 | 163 / 163 |
| 34,46 | 242 / 242 | 0,340 / 0,340 | 3818 / 3819 | 243 / 242 | 915 / 916 | 0 / 0 | 109 / 109 |
| 61,23 | 248 / 264 | 0,209 / 0,225 | 5553 / 5731 | 314 / 97 | 869 / 697 | 0 / 0 | 178 / 178 |
| Wyjście | 236 / 244 | 0,185 / 0,193 | 5913 / 5999 | 224 / 58 | 826 / 817 | 0 / 0 | 137 / 137 |

Pierwsze trzy wielkości to średnie całego okna. Moment wynika z momentu sprzęgła, przełożenia i sprawności. Wartość RearSlip przy ruszaniu rośnie do 11,80 przy małej prędkości odniesienia. Nie należy traktować tego jako stałego poślizgu po rozpędzeniu. Na szybszych odcinkach szczyty momentu H62-A to 383 i 390 Nm. Bezpieczny przyrost osiągnięto kosztem rezerwy przodu, szczególnie na wyjściu. Próby wskazują osiągalny wynik dla tych stanów. Nie wyznaczają fizycznego maksimum motocykla.

![Drive, prędkość i moment na szybkiej prostej](../../../data/experiments/speedway243/drive.svg)

## Długi napędzany poślizg

**Test A.** Z komend M6 #241 odtworzono stan w 6,08 s przy około 69,18 km/h, na stacji 493,895 m, 19,27 m przed wejściem. Żądanie z 6,06 s oczekuje do 6,11 s. Wszystkie trzy ramiona dzielą pełny stan, czas, pojedynczą oczekującą komendę i ten sam cel techniki.

| Sterownik | Najdłużej s | Łącznie s | Wynik |
|---|---:|---:|---|
| M6 #241 | 3,52 | 4,88 | Wyjście 70,24 i +22 m 75,09 km/h |
| H61-A | 1,47 | 2,35 | Odmowa prześwitu po 5,29 s od przejęcia |
| H62-A | 2,59 | 4,13 | Odmowa marginesu toru po 6,34 s od przejęcia |

Problem dotyczy także samego prowadzenia w łuku. H62-A odzyskuje część zdolności, lecz na tym wejściu nie dorównuje #241. Czasy obu przerwanych prób obejmują tylko zaakceptowane kroki.

**Test B.** Jedna ciągła próba od pierwotnego startu do +22 m zajęła 14,32 s. Wejście 69,57 km/h, minimum próbek wewnątrz łuku 69,58, wyjście 70,18, po kolejnych 22 m 74,14. Margines obrysu 0,957 m, prześwit 37,3 mm. Slides240 bez zmian wymaga w łuku Drive ≥ 0,30, v²κ ≥ 1,5 m/s², bezwzględnej różnicy kierunków ≥ 0,07 rad, |kąta uślizgu tyłu| ≥ 0,09 rad i RearSlip ≥ 0,05.

Od 8,99 do 13,22 s uzyskano **4,23 s bez przerwy**, łącznie 4,93 s. W ciągłym odcinku rzeczywisty Drive wynosił 0,319–0,387, średnio 0,352. Średni bezwzględny kąt motocykla względem ruchu wynosił 6,55°, kąt uślizgu tylnej opony 7,29°, wheelspin 0,143, nacisk tyłu 717 N i buta 186 N. Prędkość 70,19–70,82 km/h, straty opon 22,41 kJ w tym odcinku i 47,60 kJ w całym manewrze. Jest to podtrzymywany częściowym gazem ślizg z obciążonym tyłem i podparciem butem. Brakuje niezależnego pomiaru rzeczywistej techniki. Żadna próbka klasyfikowanego ślizgu nie osiągnęła Drive 0,75.

![Profil ślizgu, kąty i poślizg wzdłużny](../../../data/experiments/speedway243/slide.svg)

## Tempo, koszt i decyzja

Czasy mety 19,634 / 36,095 / 52,604 / **69,051 s**, osiem odzyskań do 71,10 s. Szczyt 88,58 km/h, minima łuków 67,24–67,51. Nominalny pełny Drive wzrósł z 0,48 do 2,34 s. Najdłuższy ślizg pierwszego nominalnego łuku skrócił się z 0,54 do 0,30 s. W paśmie 75 wejście 74,03, minimum 74,01, wyjście 74,95 i +22 m 78,93 km/h. Najdłuższy poślizg 1,02 s, łącznie 3,88 s. Pasmo zachowane według #240.

Szeregowy pomiar po rozgrzaniu dał 1,876 s wall i 563,9 MB przy 1,884 s i 577,3 MB w #242. P99 decyzji 0,681 ms, maksimum 0,835 ms. FAST50 bez przekroczeń w biegu, próbach specjalnych i zbiorach kwalifikacyjnych. Nominalnie 1185 decyzji, 21 910 ocen kandydatów i siedem sprawdzeń mieszania, wobec 22 708 prognoz propozycji w #242. Pojedynczy pomiar nie rozstrzyga małej różnicy wall.

Budżet obejmuje A/B/C, dziesięć ustawień poza bazą, 67 zapisanych krótkich prób, osiem okien napędu, jednego finalistę i jedną niezależną kwalifikację. Dwa wywołania przesiewu przerwało błędne rozpoznanie nazwy band jako indeksu. Nawet przy doliczeniu wszystkich 14 rozpoczętych lub planowanych pozycji tych wywołań łączna liczba pozostaje poniżej 120. Po kwalifikacji nie było strojenia. Bez kampanii 20 ms i dodatkowych audytów historycznych.

**Do #244** można rozpocząć ograniczone badania większych prędkości na prostych z pomiarem zapasu przodu. Przed podniesieniem tempa całego biegu trzeba odzyskać wyjście w teście A i sprawdzić oscylację przy późnym lewym przechyle. Plan 10 zachowuje najwięcej sprawdzonych korzyści bez rozbudowy mechaniki. Ograniczony transfer ślizgu i późne odmowy uzasadniają ocenę PARTIAL mimo spełnienia progów liczbowych w pełnych manewrach.

## Kontrole i publikacja

Restore, build rozwiązania i Release H26 z ostrzeżeniami jako błędami przeszły. MODEL z blokadą światów Box2D zwrócił 88 zaliczeń i 10 odmów. Wszystkie 96 wyników bazowych zachowuje nazwy, statusy i komunikaty, a dwa nowe testy przeszły. Natywne kontrole 28/28. Podział CI pokrywa 3281 testów bez braków i powtórzeń, kontrola zgodności objęła 39 odbiorców, testy narzędzi CI 7/7. Odtworzono z komend 74/74 archiwa, w tym obie odmowy testu A. [Dowody lokalne](../../../data/experiments/speedway243/regression) · [Hosted CI dla publikacji](https://github.com/arturgladysz91/zuzel/actions?query=branch%3Aexperiment%2Fspeedway-243).
