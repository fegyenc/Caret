# Pierwsze kroki z Caret

Caret to spokojny edytor Markdown dla Windows. Zamienia też dokumenty Word, Excel, PowerPoint, PDF i e-maile z programu Outlook na czysty Markdown. Wszystko dzieje się na Twoim komputerze: bez konta, bez chmury, bez AI.

## Pisanie

- **Nowa notatka** (na górze paska bocznego) zaczyna notatkę. Przyciski **Wizualny**, **Kod** i **Podział** (w prawym górnym rogu) przełączają między sformatowaną stroną, czystym Markdownem i oboma widokami obok siebie.
- Kilka dokumentów otwiera się jako *karty*. `Ctrl+W` zamyka kartę, `Ctrl+Tab` przełącza między nimi, a `Ctrl+K` przenosi do dowolnego pliku w Twoim folderze.
- **Akapit > Ramka** zmienia akapit pod kursorem w kolorową ramkę: notatkę, wskazówkę, coś ważnego, ostrzeżenie lub przestrogę (także w menu prawego przycisku). Zapisuje się ją tak jak w GitHubie (`> [!NOTE]` w pierwszym wierszu cytatu), więc plik pozostaje zwykłym Markdownem; ramka zostaje w podglądzie oraz w PDF, HTML i Wordzie.
- **Biblioteka > Szablony** przechowuje Twoje szablony. **Dodaj szablony startowe** wprowadza zestaw w języku interfejsu: pisma, CV, raport, protokół, przemówienie i prezentację.
- Pisownia jest sprawdzana wbudowanym sprawdzaniem pisowni systemu Windows, bez połączenia z internetem. Kliknij prawym przyciskiem myszy podkreślony wyraz, aby zobaczyć propozycje.
- Twoja praca jest zapisywana na bieżąco (**Ustawienia > Ogólne > Zapisywanie automatyczne**) i odzyskiwana po awarii.
- **Obrazy z internetu** w notatce nie są wczytywane, dopóki o tym nie zdecydujesz: pasek nad notatką proponuje **Wczytaj obrazy** (dla tej notatki) lub **Zawsze wczytuj**. Wczytanie obrazu informuje jego stronę, że notatkę otwarto, i skąd; dopóki nie są wczytane, notatka, którą ktoś Ci wyśle, nie może zdradzić, kiedy ją czytasz. *Ustawienia* > **Obrazy z internetu**: Pytaj (domyślnie), Zawsze wczytuj lub Nigdy nie wczytuj. Obrazy z Twojego komputera są pokazywane zawsze.
- Gdzie jest plik? Kliknij plik prawym przyciskiem w **Ostatnie**, w **Ulubione** lub na stronie startowej albo użyj menu **Plik** dla otwartego pliku: **Pokaż w Eksploratorze plików** otwiera jego folder z zaznaczonym plikiem, a **Kopiuj jako ścieżkę** i **Kopiuj łącze do pliku** kopiują jego położenie.

## Konwersja

**Dokumenty i skany** (pasek boczny) zamienia pliki Word, Excel, PowerPoint, PDF i CSV na Markdown, a **E-maile z programu Outlook** zamieniają całą korespondencję e-mailową w jeden czysty plik. Zobacz temat *Konwersja dokumentów i e-maili*.

## Recenzja i przemówienia

- **Recenzja** dodaje komentarze, porównuje dwie wersje pliku i pozwala zaakceptować lub odrzucić każdą zmianę. Zobacz *Recenzja: komentarze i zmiany*.
- **Znaczniki przemówienia** pomagają przygotować wystąpienie: pauzy, tempo, akcenty, czas, teleprompter. Zobacz *Znaczniki przemówienia*.

## Udostępnianie

**Plik** > **Eksportuj** zapisuje HTML, PDF i zwykły tekst oraz prawdziwy **Dokument Word (.docx)** z nagłówkami, listami, tabelami, obrazami, przypisami, równaniami oraz komentarzami i śledzonymi zmianami z recenzji. Zobacz *Eksport do Worda*. **Markdown z obrazami (.zip)** wkłada notatkę i jej obrazy do jednego pliku zip, z linkami do obrazów zamienionymi w kopii na względne, aby można było wysłać go komuś razem z obrazami (Windows otwiera zip bez dodatkowego programu). Obrazy z internetu (linki http) nie są kopiowane: osoba, która dostanie zip, musi być online, aby je zobaczyć. Notatka i jej plik się nie zmieniają. **Tabele (Excel, CSV)** zapisuje tabele notatki: skoroszyt Excel dostaje wszystkie, każdą w arkuszu nazwanym od nagłówka nad nią, z liczbami jako liczbami (1 234,50 lub 12 %) i kodami jako tekstem (NIP, 007); plik CSV dostaje tabelę przy kursorze. **Zbierz obrazy obok tej notatki** (menu Plik) idzie o krok dalej dla notatki, którą zachowasz: kopiuje obrazy, do których notatka odwołuje się z innych miejsc, do folderu images obok niej i zamienia linki na względne (Ctrl+Z przywraca stare linki, ale skopiowane pliki zostają w folderze images), aby kopia folderu z notatką była kompletna. Nowe instalacje już wklejają obrazy obok notatki; zobacz *Ustawienia*.

W opcjach PDF można dodać znak wodny (WERSJA ROBOCZA, POUFNE lub dowolny wpisany tekst), tekst nagłówka, tekst stopki i numery stron (1 / 3). Są drukowane na każdej stronie i dodawane tylko na czas eksportu: notatka się nie zmienia. Własny nagłówek, stopka lub numery stron zastępują nagłówek i stopkę przeglądarki (datę, tytuł i adres).

**Edycja** > **Kopiuj jako rysunek tekstowy** umieszcza w schowku tabelę spod kursora narysowaną liniami (**Tabela**) albo jej liczby lub liczby z listy typu „Jabłka: 12” jako słupki z bloków (**Wykres słupkowy**). Przydaje się w e-mailu, czacie lub zgłoszeniu, gdzie tabela Markdown ani obraz się nie nadają; wyrównuje się w czcionce o stałej szerokości oraz w Outlooku i Wordzie. Notatka się nie zmienia.

## Gdzie co jest

- **Ustawienia** (koło zębate w prawym górnym rogu lub `Ctrl+,`): język, kolory, układ, pisownia, recenzja i więcej. Pole wyszukiwania znajduje ustawienie po nazwie.
- **Pomoc** (to menu) zawiera te tematy, łącze do zgłoszenia problemu i stronę Informacje.
- Caret trzyma własne ustawienia i kopie niezapisanej pracy we własnym folderze. Nigdy nie przenosi ani nie zmienia Twoich dokumentów, dopóki ich nie zapiszesz.

## Coś nie działa albo czegoś brakuje?

Wybierz **Pomoc > Zgłoś problem**. Otworzy się strona projektu w serwisie GitHub, gdzie możesz opisać, co się stało, albo o coś poprosić. Caret nigdy nie wysyła niczego sam.
