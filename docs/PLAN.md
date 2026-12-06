# Plan: aplikacja do etykiet (Zebra LP2844, 50×30 mm)

## Wymagania (od klienta)
- Etykiety 50 mm × 30 mm, rolka **jedna kolumna**.
- Tylko tekst: 1 linijka z zawijaniem (spacja, `-`, `_`) albo 2–3 osobne linijki.
- Baza wpisanych tekstów: podpowiedzi w trakcie pisania, edycja bazy.
- Drukarka Zebra LP2844 (EPL2, 203 dpi, termiczna bezpośrednia) po USB.
- Windows 11, jeden komputer, użytkownik ma uprawnienia administratora.
- Aplikacja desktopowa, jeden plik `.exe`.

## Drukowanie bez sterownika Zebry
- Drukarka dodana w Windows jako **„Generic / Text Only”** na porcie USB (`USB001`).
- Aplikacja wysyła gotowe polecenia **EPL2** jako RAW (`OpenPrinter`/`WritePrinter`, winspool).
- Etykieta renderowana w aplikacji do bitmapy 1-bit i wysyłana poleceniem `GW`
  (polskie znaki, dowolna czcionka, podgląd = wydruk).
- 203 dpi = 8 punktów/mm → 50×30 mm = **400×240 punktów** (`Q240,24`).
- Obszar druku: rolka jest prowadzona środkiem głowicy (LP2844: 104 mm = 832 punkty), więc etykieta
  zaczyna się (głowica − etykieta) / 2 od krawędzi. Program wysyła `q832` i `R216,0` – `R` ustawia bufor
  na całą głowicę i przesuwa początek układu na lewą krawędź etykiety. (Samo `q` też centruje, ale `R`
  wysłane po nim je unieważnia – tak było wcześniej: `q400` + `R0,0` drukowało od lewej krawędzi głowicy.)
- Drukarki prowadzące rolkę krawędzią (ZT231, też 104 mm): ustawienie „Prowadzenie rolki” (środek / lewa / prawa
  krawędź głowicy) daje `R0,0` albo `R432,0` zamiast `R216,0`.
- Ustawienia kalibracji: przesunięcie X/Y, ciemność (`D`), prędkość (`S`), przerwa.

## Technologia
| Element | Wybór |
|---|---|
| Język / UI | C# .NET 10 (LTS), WPF |
| Wynik | jeden plik `.exe` (self-contained, single-file, win-x64) |
| Baza | SQLite w `%APPDATA%\LabelPrinter\` |
| Budowanie | GitHub Actions (Windows), wydania z tagów `v*` |

## Funkcje v1
- Pole tekstowe z podpowiedziami (fragment, bez wielkości liter i polskich znaków,
  sortowanie: częstość + ostatnie użycie).
- Tryb układu: Auto (zawijanie 1–3 linijki) / Ręczny (2–3 linijki).
- Automatyczne dopasowanie rozmiaru czcionki, wyrównanie, pogrubienie.
- Podgląd na żywo, liczba kopii, Drukuj (Enter / Ctrl+P).
- Każdy wydruk zapisuje tekst w bazie / podbija licznik.
- Okno bazy: wyszukiwanie, edycja, usuwanie, dodawanie, druk z listy, import/eksport CSV.
- Obrót wydruku o 90° w prawo / w lewo (wąskie, długie etykiety): układ i podgląd „do czytania”, obrót
  bitmapy dopiero przy wysyłaniu do drukarki; ustawienie w `settings.json`.
- Ustawienia: wybór drukarki, kalibracja, wydruk testowy, domyślna czcionka.

## Etapy
1. ✅ Szkielet + wysyłanie EPL RAW + wydruk testowy i kalibracja (exe testowe dla klienta).
2. ✅ Silnik etykiety: zawijanie, dopasowanie czcionki, podgląd, konwersja do `GW` + testy.
3. ✅ Baza SQLite, podpowiedzi, okno edycji bazy.
4. ✅ Interfejs: okno główne (podpowiedzi, podgląd, drukowanie), okno bazy (edycja, import/eksport CSV),
   ustawienia drukarki jako osobne okno, ikona, pomoc; budowanie exe w GitHub Actions.
5. Test u klienta: instalacja drukarki „Generic / Text Only”, kalibracja na rolce, poprawki.

## Otwarte
- Przerwa między etykietami czy czarny znacznik? (domyślnie przerwa 3 mm, do kalibracji)
