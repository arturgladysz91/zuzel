# H60-A1 · Mechanika i koszt sterowania

Status PROVISIONAL. Zakres obejmuje tor wykonania H59-A w narzędziu H26. Poniższe liczby opisują ten tor i zdefiniowany zbiór parametrów do strojenia. Nie przypisujemy kosztu całego repozytorium jednemu zawodnikowi.

## Stan i interfejs

Podstawą jest ReducedPlant236.State. Dla M0 liczę 23 niezależne skalary mechaniczne. XY i wektor prędkości dają 4, yaw i roll z prędkościami 4, skręt 1, prędkości obręczy i wału 2, pozycja względna zawodnika i jej pochodna 6, pitch i jego pochodna 2, wysokość i prędkość pionowa 2, wysunięcie buta i jego prędkość 2. Razem z masą i względną pozycją zawodnika daje to wspólny środek masy. Zmiana pozycji działa przez siły i transport pędu w Balance239.

Osobno zapisujemy czas, aktywną komendę, kursor FIFO, historię oczekujących żądań, czas braku przedniego podparcia, położenie na torze, zegar decyzji i stan certyfikacji. FrontLoad jest kopią pomiaru dla M0, Ax pozostaje filtrowanym pomocniczym stanem zgodności, HeightBias stałą inicjalizacji. Cel statycznego obciążenia i relaksacja pitch są nadpisywane przez kontakt dynamiczny. Warianty algebraiczne korzystają z tych pól. M5 zastępuje dwa stany heave przez dynamiczny filtr Ax i FrontLoad, przechowuje też ostatnią różnicę wysokości dla prędkości kontaktu. M4 oblicza wysokość z geometrii tylnego koła, jej różnica także jest pamięcią numeryczną. Liczby poniżej pomijają pamięć różnicową. Nie zmniejszono rozmiaru współdzielonego rekordu.

| Wariant | Stany mechaniczne | Kanały żądania | Fizyczne w rejestrze / empiryczne | Odpowiedź |
|---|---:|---:|---:|---|
| M0 / A | 23 | 6 | 23 / 19 | Pełna noga zredukowana |
| B | 23 | 6 | 19 / 15 | Geometria i ruch pozostają, zerowa reakcja |
| M1 / C i D | 22 | 6 | 22 / 18 | Prędkość buta wyliczana na bieżąco |
| M2 | 21 + do 2 | 5 | 23 / 19 | Z bez celu wysokości |
| soft | 23 | 6 | 23 / 19 | 80% sztywności aktuatora |
| M3 | 20 + do 2 | 5 | 22 / 18 | C i pasywne Z |
| M4 | 18 + do 2 | 5 | 22 / 18 | M3 bez dynamicznego heave |
| pitch | 21 | 6 | 23 / 19 | Dynamiczny pitch, algebraiczne Z motocykla |
| M5 | 23 | 6 | 22 / 18 | R2, pojedynczy filtr obciążenia i relaksacja pitch |
| axle | 24 | 6 | 23 / 19 | Para filtrów osi |

W M2–4 wyzerowano wyłącznie żądanie siły sprężystej Z. Początkowa prędkość względna wygasa pod działaniem dotychczasowego tłumika. Dla rolling trzeba zachować obie współrzędne podczas przejścia. Nie ma impulsu zerującego prędkość. W M1 prędkość wysunięcia jest wyjściem algebraicznym, a jej zapis służy diagnostyce. Geometria masowa nogi nadal wpływa na obrys. Wersja D ogranicza składową cierną do rzutu na oś podłużną. Nadal wymaga pomiaru poślizgu.

Sześć kanałów oznacza skręt, Drive, XYZ i lewy but. W #240 i tutaj tylko dwa są szybko optymalizowane. W zwycięskim biegu cel Z jest stały, but schowany, X i Y zależą od sytuacji. Interfejs pozostaje zgodny z Command215. Sterownik ma 10 liczb Tune239 poza identyfikatorem i dwoma wyłączonymi nadpisaniami oraz 7 pól liczbowych Policy240 poza Tune, Mode i Atlas. Wśród 17 pól Foot, Slide i LaunchCeiling mają wartość zero w biegu. Nowy start dodaje próg przełączenia, wzmocnienie i stały czas wyprzedzenia 0,24 s. Badamy też dyskretne wybory rampy, stałej techniki i kadencji. Zmniejszenie liczby nastaw sterownika nie zostało wykazane.

## Rejestr kalibracji

Liczymy wymienne współczynniki mechaniki porównawczej, nie każdą stałą numeryczną. Dla M0 są to:

- 10 aktywnych pól Parameters — współczynnik tarcia, przełożenie, wykładnik obciążenia, tłumienie roll, sprężyna i tłumik zawodnika, limit sprzęgła, szybkość skrętu i dwie frakcje niepodpartego przyspieszenia.
- 3 współczynniki reakcji kół — 150 kN/m, 1500 Ns/m i 2 mm narastania.
- 8 parametrów buta — 25 kN/m, 420 Ns/m, μ 0,32, przejście tarcia 0,045 m/s, napęd 460, opór 88, ograniczniki 6000 i 60. M1 wymienia ostatnie dwa na prędkość graniczną 1 m/s. B pomija cztery współczynniki kontaktu.
- 2 wspólne limity 700 N i 350 W. Przełożenie, szybkość skrętu i te dwa limity przyjmujemy jako specyfikację. Pozostałe wartości wymagają danych empirycznych. R2 zamiast trzech parametrów pionowych wykorzystuje czasy odpowiedzi 35 i 60 ms, axle ma dwa czasy osi.

Poza tym rejestrem są wspólne dane sprzętu i toru, a także stałe praw konstytutywnych. W szczególności masa motocykla i zawodnika, ułamek i masa zredukowana, tensor, promień, rozstaw, ramiona, wysokość siedzenia, bezwładność koła i wału, mapa Engine500, sprawność, opór łożyska, straty wału 0,0085 i 0,0007, początek i zakres sprzęgła 1500 i 2500 rpm, skale boczne 0,115 i 0,104, parametry RearWheelParameters, minimalna relaksacja, opór bazowy i kwadratowy, geometria kapsuł i granice Steering217. Stałe ścieżki Leg216 to trzy wektory FoldedShoe, PathFirst i PathSecond oraz masa 2,6 kg. Ich zachowanie jest potrzebne także do porównań obrysu. Nie ma nowej walidacji na pomiarach rzeczywistych. Wartości w tabeli to budżet strojenia tego badania, dolne ograniczenie całości przyszłej kalibracji.

## Mechanizmy i decyzje

| Aktywność i mechanizm | Znaczenie sportowe i sterowanie | Próba, koszt i werdykt |
|---|---|---|
| M0, dwa kontakty kół | Patches wyznaczają ramiona, szczeliny, prędkości normalne, toczenia i poprzeczne, siły zależą od normalnej i wspólnego budżetu. Linia i gaz zmieniają wykorzystanie. | Próbki direction potwierdzają zależność od μ i Drive. KEEP. Koszt w Advance. |
| M0, napęd | Wał i obręcz przechowują energię. 13 iteracji bisekcji rozwiązuje moment sprzęgła, stratę przekładni i reakcję kontaktu. Nie ma osobnej komendy hamowania. | Zmiana gazu zmienia poślizg, moc strat i kierunek siły. KEEP. Brak uzasadnienia usunięcia wirników. |
| M0, opory | Rzut na prędkość, opory toczenia i aerodynamiczne są już zagregowane. Pompowanie i łożysko mają własne bilanse. | Coast ma mierzalne straty. AGGREGATE w dotychczasowej postaci. SoilShare zero, brak osobnej deformacji w zwycięskim biegu. INSUFFICIENT EVIDENCE dla jej przyszłej postaci. |
| M0, obroty przestrzenne | Związek prędkości Eulera i bryły, dźwignie, momenty, transport wału, koła, masy zawodnika i bazy. Symetryczny układ 3×3 z podatnością pitch. | M4 i pitch pogarszają ślizg, M5 traci uniesienie. KEEP. Osobnej ablacji każdego składnika żyroskopowego tutaj nie wykonano. |
| M0, pitch i heave | Ściskanie i jednostronne tłumienie, zmiana nacisków i możliwości skrętu. Wrażliwe na gaz i pozycję. | Przy pełnym Drive występuje dodatnia szczelina i odmowa. KEEP. Filtry M5 i axle DIAGNOSTIC ONLY. |
| M0, XYZ | Względne sprężyny i tłumiki, budżet siły i mocy oraz podparcie częścią przyspieszenia. Postawa zarządza naciskiem i roll. | M2 odrzuca obciążony but. KEEP odpowiedź wysokości, REDUCE szybkie komendy przez zależną od stanu technikę. |
| M0, noga | Współrzędna wysunięcia, prędkość, jakobian, masa efektywna zależna od położenia, opory i ograniczniki. Wymaga koordynacji z roll. | W nominalnym biegu impuls buta zerowy. W próbie z butem B nie przechodzi. REDUCE eksperymentalnie do M1, zachować kontakt i straty. |
| M0, geometria | SpatialBike36 buduje kapsuły motocykla, tułowia, głowy, kończyn i buta. Rzut na niezależny tor, dolna granica swept i certyfikat drugiej pochodnej dla podwozia. | KEEP. 1,233 s na statyczne sprawdzanie. Nie zmniejszono brył ani marginesów. |
| M0, decyzje | Strategia ogląda dostępną geometrię, technika oblicza postawę, sterowanie prognozuje opóźnienie FIFO i propozycje gazu oraz skrętu. | REDUCE. Siedem propozycji zamiast dziewięciu zbliża tempo przy mniejszej liczbie prognoz. Wymaga nowego holdoutu. |
| Wyłączone H59-A | Atlas, viability, cele wymuszenia większego slip w funkcji kosztu, ogranicznik launch, odrębna próba lądowania Wheelie240. | DIAGNOSTIC ONLY. Główny guard 0,18 s zachowany. Nie obciążają nominalnej pętli wyszukiwaniem tych wariantów. |
| FreeRider239 i Pads239 | Swobodne równania pędu, pady tułowia, kierownicy i podnóżków, dodatkowe sprzężenia. | DIAGNOSTIC ONLY. Nieaktywne w M0. Nie zaliczamy ich wyłączenia jako zysku. |
| Exact C | Pełne wektory pędu, orientacja przestrzenna, jawny transport kończyny, reakcje uogólnione i kontrole zakresów. | KEEP jako odniesienie. REMOVE FROM GAME CANDIDATE jako obowiązkowy solver wszystkich biegów. |
| Przyszła prezentacja | Wizualne zgięcie kolana, łokci, palców, tułowia i wyraz reakcji. | ANIMATION ONLY po zachowaniu fizycznego obrysu, mas i punktów styku. |

Ocena numeryczna używa predyktora i punktu środkowego. Po integracji obowiązują limity orientacji, położenia zawodnika, wysunięcia od −0,14 do 1,14, kompresji do 85 mm, utraty przedniego podparcia, prześwitu i odległości 0,50 m. Obserwacje Force, Rotation, Details238, energia, kąty poślizgu, krzywizna, czas i statystyki nie są dodatkowymi stopniami swobody. Część jest wykorzystywana jako sygnały sprzężenia zwrotnego.

Wspólny koszt pojedynczego kroku i koszt kandydata mierzymy w [analysis.json](../../../data/experiments/speedway241/analysis.json). Czasy poszczególnych operacji wewnątrz jednego Evaluate pozostają nierozdzielone. Nie przypisujemy całego kosztu jednemu równaniu. W [screen.json.gz](../../../data/experiments/speedway241/screen.json.gz) są liczniki każdego wariantu dopuszczonego do sterowania. Dla odrzuconych mechanicznie dostępne są tylko koszty kroków w [mechanics.json.gz](../../../data/experiments/speedway241/mechanics.json.gz).
