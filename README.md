# Menedżer Zadań i Projektów dla małego zespołu

**Autor:** Dmytro Poleshchuk (nr albumu: 73809)  
**Przedmiot:** Programowanie obiektowe

## Struktura repozytorium
- `src/` – model domenowy (12 klas OOP, 3 interfejsy, 3 typy `enum`) oraz wersja konsolowa z testami `TC-01–TC-08`
- `gui/` – graficzny interfejs użytkownika (**Avalonia UI**) oraz warstwa bazy danych **SQLite (CRUD)** (`DatabaseService.cs`, `menedzer.db`)
- `73809_Dokumentacja.pdf` – pełna dokumentacja projektu

## Uruchomienie
Aplikacja GUI (Avalonia UI + SQLite, kompiluje klasy z `src/`):
```bash
dotnet run --project gui
```

Wersja konsolowa (testy deterministyczne):
```bash
dotnet run --project src
```

## Lista klas w projekcie (ponad 10 klas)
**Model domenowy (`src/` – 12 klas):**
1. `Osoba` (`src/Osoba.cs`)
2. `Czlonek_Zespolu` (`src/Osoba.cs`)
3. `Element_Pracy` – klasa abstrakcyjna (`src/ElementyPracy.cs`)
4. `Zadanie_Bazowe` – klasa abstrakcyjna (`src/ElementyPracy.cs`)
5. `Zadanie_Programistyczne` (`src/ElementyPracy.cs`)
6. `Zadanie_Krytyczne` (`src/ElementyPracy.cs`)
7. `Spotkanie_Projektowe` (`src/ElementyPracy.cs`)
8. `Projekt` (`src/Projekt.cs`)
9. `Menedzer_Projektow` (`src/MenedzerProjektow.cs`)
10. `Rejestr_Komentarzy` (`src/Rejestry.cs`)
11. `Analizator_Tagow` (`src/Rejestry.cs`)
12. `Raporter_Konsolowy` (`src/Rejestry.cs`)

**Warstwa danych i GUI (`gui/`):**
- `DatabaseService`, `KomentarzRekord`, `TagRekord`, `DaneZBazy` (`gui/DatabaseService.cs`)
- `MainWindow` (`gui/MainWindow.axaml.cs`)
- `App` (`gui/App.axaml.cs`)

**Interfejsy (`src/Interfaces.cs`):** `I_Przypisywalny`, `I_Terminowy`, `I_Raportowalny`  
**Typy wyliczeniowe (`src/Enums.cs`):** `Status_Zadania`, `Priorytet_Zadania`, `Rola_Czlonka`
